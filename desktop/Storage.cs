using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Obj = System.Collections.Generic.Dictionary<string,object>;

namespace ThreadKite
{
    internal static class J
    {
        public static JavaScriptSerializer Serializer()
        { return new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024, RecursionLimit = 72 }; }
        public static Obj Parse(string data)
        {
            if (String.IsNullOrEmpty(data)) return null;
            try { return Serializer().DeserializeObject(data) as Obj; }
            catch (Exception) { return null; }
        }
        public static object Read(string data) {
            if (String.IsNullOrWhiteSpace(data)) return null;
            try { return Serializer().DeserializeObject(data); } catch (Exception) { return null; }
        }
        public static object Get(this Obj o, string key)
        { object v; return o != null && o.TryGetValue(key,out v) ? v : null; }
        public static Obj O(this Obj o, string key) { return o.Get(key) as Obj; }
        public static string S(this Obj o, string key) {
            object v = o.Get(key);
            return (v is string || v is ValueType) ? Convert.ToString(v, CultureInfo.InvariantCulture) : "";
        }
        public static long N(this Obj o, string key) {
            long l; return long.TryParse(o.S(key),out l) ? l : 0L;
        }
        public static bool B(this Obj o, string key) {
            string v=o.S(key); return v=="1" || String.Equals(v, "true",StringComparison.OrdinalIgnoreCase);
        }
        public static IEnumerable<object> Items(object raw)
        { return (raw as IEnumerable<object>) ?? Enumerable.Empty<object>(); }
        public static IEnumerable<Obj> A(this Obj o,string key) { return Items(o.Get(key)).OfType<Obj>(); }
        public static string First(params string[] fields)
        { return fields.FirstOrDefault(s=>!String.IsNullOrWhiteSpace(s)) ?? ""; }
        public static long Time(object v)
        {
            if (v==null) return 0;
            double n;
            string s=Convert.ToString(v,CultureInfo.InvariantCulture);
            if (double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out n))
                return n>0 && n<253402300799000d ? (long)(n < 1.0e11 ? n*1000.0 : n) : 0;
            DateTimeOffset dt;
            return DateTimeOffset.TryParse(s,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out dt)
                ? Math.Max(0,dt.ToUnixTimeMilliseconds()) : 0;
        }
        public static long At(this Obj o,string key) { return Time(o.Get(key)); }
        public static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } }
        public static DateTime LocalTime(long t)
        { return DateTimeOffset.FromUnixTimeMilliseconds(Math.Max(0,Math.Min(t,253402214400000L))).LocalDateTime; }
        public static string Hash(string text) {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").Substring(0,24).ToLowerInvariant();
        }
        public static string Digest(params string[] parts)
        { return Hash(Serializer().Serialize(parts)); }
        public static string Home { get { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } }
        public static string Local { get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
        public static string Env(string key, string fallback)
        { return First(Environment.GetEnvironmentVariable(key),fallback); }
    }

    // The system SQLite library is used strictly in read-only mode. No provider or browser is required.
    internal sealed class Db : IDisposable
    {
        const string Dll = "winsqlite3.dll";
        const int Row=100, Done=101;
        IntPtr db;
        [DllImport(Dll, ExactSpelling=true)] static extern int sqlite3_open_v2(byte[] file, out IntPtr connection, int flags, IntPtr vfs);
        [DllImport(Dll, ExactSpelling=true)] static extern int sqlite3_busy_timeout(IntPtr connection, int ms);
        [DllImport(Dll, ExactSpelling=true)] static extern int sqlite3_prepare_v2(IntPtr connection, byte[] sql, int bytes, out IntPtr stmt, IntPtr tail);
        [DllImport(Dll, ExactSpelling=true)] static extern int sqlite3_bind_text(IntPtr stmt,int index,byte[] s,int size,IntPtr free);
        [DllImport(Dll, ExactSpelling=true)] static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Dll, ExactSpelling=true)] static extern int sqlite3_column_count(IntPtr stmt);
        [DllImport(Dll, ExactSpelling=true)] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int i);
        [DllImport(Dll, ExactSpelling=true)] static extern IntPtr sqlite3_column_name16(IntPtr stmt,int i);
        [DllImport(Dll, ExactSpelling=true)] static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(Dll, ExactSpelling=true)] static extern int sqlite3_close(IntPtr connection);
        static byte[] Utf8(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }
        public Db(string filename) {
            if (String.IsNullOrEmpty(filename) || !File.Exists(filename)) throw new FileNotFoundException();
            int rc=sqlite3_open_v2(Utf8(filename),out db,1,IntPtr.Zero); // SQLITE_OPEN_READONLY
            if (rc!=0) { Dispose(); throw new IOException("SQLite open " + rc); }
            sqlite3_busy_timeout(db,350);
            Optional("PRAGMA query_only=ON");
            Optional("PRAGMA trusted_schema=OFF");
        }
        public void Dispose() { if(db!=IntPtr.Zero) { sqlite3_close(db); db=IntPtr.Zero; } }
        public List<Obj> Rows(string sql,params string[] args)
        {
            IntPtr stmt;
            int rc=sqlite3_prepare_v2(db,Utf8(sql),-1,out stmt,IntPtr.Zero);
            if(rc!=0) throw new IOException("SQLite prepare " + rc);
            try {
                for(int n=0;n<args.Length;n++) {
                    rc=sqlite3_bind_text(stmt,n+1,Utf8(args[n]),-1,new IntPtr(-1));
                    if (rc!=0) throw new IOException("SQLite bind " + rc);
                }
                var rows = new List<Obj>();
                var columns = new string[sqlite3_column_count(stmt)];
                for(int i=0;i<columns.Length;i++) columns[i]=Marshal.PtrToStringUni(sqlite3_column_name16(stmt,i));
                while ((rc=sqlite3_step(stmt))==Row) {
                    var r = new Obj(StringComparer.OrdinalIgnoreCase);
                    for(int i=0;i<columns.Length;i++) r[columns[i]]=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,i));
                    rows.Add(r);
                }
                if(rc!=Done) throw new IOException("SQLite step " + rc);
                return rows;
            } finally { sqlite3_finalize(stmt); }
        }
        public List<Obj> Optional(string sql,params string[] args) {
            try {return Rows(sql,args);} catch(IOException) { return new List<Obj>(); }
        }
        public Obj One(string sql,params string[] args) { return Rows(sql,args).FirstOrDefault(); }
        public HashSet<string> Columns(string table) {
            return new HashSet<string>(Rows("PRAGMA table_info('"+table+"')").Select(r=>r.S("name")),StringComparer.OrdinalIgnoreCase);
        }
        public static List<Obj> ReadOptional(string file,string sql) {
            try {using(var db = new Db(file)) return db.Rows(sql); } catch (IOException) { return new List<Obj>(); }
            catch(UnauthorizedAccessException) { return new List<Obj>(); }
        }
    }

    internal class Pref
    {
        public string Alias="", Note="", Turn="", Seen="";
        public bool Star, Collected, Unpin=false;
        public List<string> Handled=new List<string>();
        public bool PutAway(Session s) {
            return Collected && (Turn==s.Turn || Turn==s.Revision || (s.Source=="Codex" && J.Digest(s.Key,Turn)==s.Turn))
                && s.Terminal && !s.Pending.Any(q=>!IsHandled(q));
        }
        public bool IsHandled(Prompt p) { return Handled.Contains(p.Key); }
        public static Pref Legacy(Obj p) {
            string turn=p.Get("collected") as string;
            return new Pref {Alias=p.S("alias"), Note=p.S("note"), Star=p.B("star"), Collected=p.B("collected") || !String.IsNullOrEmpty(turn),
                Seen=p.S("seen"), Turn=J.First(turn,p.S("forTurn")), Handled=J.Items(p.Get("handled")).OfType<string>().ToList()};
        }
    }
    // Keep the existing flat JSON schema. A temporary AppearanceOptions never contains
    // session data, window positions or other preferences.
    internal class AppearanceOptions
    {
        public const string DefaultColor="#4EB79C";
        public const int DefaultTint=45;
        public string SkinColor=DefaultColor, Typeface="system";
        public int TintPercent=DefaultTint, CardPercent=100, FontPercent=100;
        static int Percent(int value,int max) {
            return Math.Max(80,Math.Min(max,((Math.Max(0,Math.Min(max,value))+2)/5)*5));
        }
        public static int ValidFont(int value) {return Percent(value,140);}
        public static int ValidCard(int value) {return Percent(value,125);}
        public void Normalize() {
            string color;
            SkinColor=Skin.TryHex(SkinColor,out color)?color:DefaultColor;
            TintPercent=Math.Max(0,Math.Min(100,TintPercent));
            CardPercent=ValidCard(CardPercent);FontPercent=ValidFont(FontPercent);
            if(!Skin.Faces.Any(f=>f.Key==Typeface))Typeface="system";
        }
        public void CopyFrom(AppearanceOptions from) {
            SkinColor=from.SkinColor;TintPercent=from.TintPercent;Typeface=from.Typeface;
            CardPercent=from.CardPercent;FontPercent=from.FontPercent;
            Normalize();
        }
    }
    internal sealed class Options : AppearanceOptions
    {
        public string Theme="system", Layout="cards";
        public bool Tray=true, Private=false, MiniTop=true, HideCompleted=false;
        public string Sort="smart";
        public double MiniLeft=0,MiniTopAt=0,MiniHeight=496;
        public bool HasMiniPosition=false;
        public double Width=0,Height=0,Left=0,Top=0;
        public bool HasPosition=false, Maximized=false;
        public long Reviewed=0;
        public Dictionary<string,Pref> Preferences = new Dictionary<string,Pref>();
        public Pref For(Session s) {
            Pref pref;
            if(Preferences.TryGetValue(s.Key,out pref)) return pref;
            if(s.Source=="Codex" && Preferences.TryGetValue(s.Id,out pref)) {
                Preferences[s.Key]=pref; Preferences.Remove(s.Id); return pref;
            }
            return Preferences[s.Key]=new Pref();
        }
    }

    internal sealed class Storage
    {
        public readonly string Folder;
        public Options State=new Options();
        public bool ReadError, WriteError;
        public int LegacyCount;
        public static string DefaultFolder { get { return Path.Combine(J.Local,"ThreadKite","Desktop"); } }
        readonly string catalogFolder;
        public Storage(string folder,string sharedCatalog=null) { Folder=folder;catalogFolder=sharedCatalog??folder; }
        public static Storage Open(bool demo,bool preview) {
            if(demo)return new Storage("");
            if(!preview) {
                var current=new Storage(DefaultFolder);current.Load(true);return current;
            }
            return OpenPreview(DefaultFolder,Path.Combine(J.Local,"ThreadKite","DesktopPreview"));
        }
        // Use a separate state file and instance for local reviews. Never save through
        // the original store, even when both builds are running at the same time.
        internal static Storage OpenPreview(string original,string folder) {
            var preview=new Storage(folder,original);
            if(File.Exists(Path.Combine(folder,"state.dpapi")))preview.Load(false);
            else {
                var current=new Storage(original);current.Load(false);
                preview.State=current.State;
                if(current.ReadError)preview.State.Private=true;
                preview.State.Tray=false;
            }
            return preview;
        }
        public static string Decrypt(string path) {
            var info = new FileInfo(path);
            if (info.Length>20*1024*1024) throw new InvalidDataException();
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser));
        }
        public Obj Catalog() {
            var file=Path.Combine(catalogFolder,"catalog.dpapi");
            try { return File.Exists(file) ? J.Parse(Decrypt(file)) : null; } catch (Exception) { return null; }
        }
        public void Load(bool import)
        {
            if(String.IsNullOrEmpty(Folder)) return;
            string path=Path.Combine(Folder,"state.dpapi");
            if(File.Exists(path)) {
                try {
                    var saved=J.Serializer().Deserialize<Options>(Decrypt(path));
                    if(saved==null || saved.Preferences==null) throw new InvalidDataException();
                    State=saved;
                } catch(Exception) { ReadError=true; }
            } else if(import) {
                Import(Path.Combine(J.Local,"CodexParallelBoard","preferences.sqlite"));
                Import(Path.Combine(J.Env("THREADKITE_HOME",Path.Combine(J.Home,".threadkite")),"preferences.sqlite"));
                Save();
            }
            State.Normalize();
            if(!new[]{"system","light","dark"}.Contains(State.Theme)) State.Theme="system";
            if(!new[]{"cards","list","board"}.Contains(State.Layout)) State.Layout="cards";
        }
        void Import(string path) {
            if(!File.Exists(path)) return;
            foreach(var r in Db.ReadOptional(path,"SELECT id,pref FROM board_items LIMIT 10000")) {
                var p=J.Parse(r.S("pref")); if (p==null) continue;
                State.Preferences[r.S("id")]=Pref.Legacy(p);
                LegacyCount++;
            }
            var review=Db.ReadOptional(path,"SELECT value FROM config WHERE key='reviewedAt'").FirstOrDefault();
            State.Reviewed=Math.Max(State.Reviewed,review.At("value"));
        }
        public bool Save() {
            if(String.IsNullOrEmpty(Folder)) return true;
            if(ReadError) return false;
            string file=Path.Combine(Folder,"state.dpapi"), tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                Directory.CreateDirectory(Folder);
                byte[] bytes=Encoding.UTF8.GetBytes(J.Serializer().Serialize(State));
                File.WriteAllBytes(tmp, ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
                if (File.Exists(file)) File.Replace(tmp,file,null); else File.Move(tmp,file);
                WriteError=false; return true;
            } catch(Exception) {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch(IOException) {}
                WriteError=true; return false;
            }
        }
    }
}
