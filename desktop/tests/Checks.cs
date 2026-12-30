using System;
using System.IO;
using System.Linq;
using System.Text;
namespace ThreadKite
{
    internal static partial class Checks
    {
        static int Count;
        internal static void Assert(bool ok,string title) { if(!ok) throw new Exception("FAIL "+title); Count++; }
        [STAThread]
        static int Main(string[] args) {
            Console.OutputEncoding=new UTF8Encoding(false);
            try {
                string home=J.Env("CODEX_HOME",Path.Combine(J.Home,".codex"));
                if(args.Contains("parity")) {
                    var src=new Codex(home,new Storage(Storage.DefaultFolder).Catalog());
                    var tasks=src.Read(J.Now,true);
                    Console.WriteLine("SNAPSHOT "+J.Serializer().Serialize(tasks.Select(s=>new{key=J.Hash(s.Id),group=J.Hash(s.Project),status=s.Status,questions=s.Pending.Count(q=>!q.Soft),sub=s.Children.Count}).ToArray()));
                    return 0;
                }
                if(args.Contains("live")) {
                    using (var db=new Db(Journal.Versioned(home,"state"))) {
                        Console.WriteLine("SQLite threads: "+db.One("SELECT COUNT(*) total FROM threads WHERE archived=0").N("total"));
                        Console.WriteLine("SQLite statement: "+db.One("SELECT ? AS z","纸鸢 🪁").S("z"));
                    }
                }
                Full(args,home);
                Console.WriteLine("PASS "+Count+" assertions");
                return 0;
            } catch(Exception e) { Console.Error.WriteLine(e);return 1; }
        }
        static partial void Full(string[] args,string home);
    }
}
