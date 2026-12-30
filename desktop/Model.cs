using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Obj = System.Collections.Generic.Dictionary<string,object>;

namespace ThreadKite
{
    internal static class Words
    {
        public static string Cut(string text, int n) {
            if(String.IsNullOrEmpty(text) || n<1) return "";
            if(text.Length<=n) return text;
            int stop=n-1;
            if(stop>0 && Char.IsHighSurrogate(text[stop-1])) stop--;
            return text.Substring(0,stop).TrimEnd()+"…";
        }
        public static string Plain(string s,int limit=700) {
            if(String.IsNullOrWhiteSpace(s)) return "";
            s=Cut(s,24000);
            try {
                foreach(var pair in Scrub) s=pair.Key.Replace(s,pair.Value);
                return Cut(s.Trim(),limit);
            } catch(RegexMatchTimeoutException) {return "已隐藏过长的内容";}
        }
        static readonly List<KeyValuePair<Regex,string>> Scrub = new List<KeyValuePair<Regex,string>>();
        static void Rule(string pattern, string replacement) {
            Scrub.Add(new KeyValuePair<Regex,string>(new Regex(pattern,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(80)),replacement));
        }
        static Words() {
            Rule(@"<(system-reminder|environment_context|local-command-stdout|command-message|context|think|thinking|analysis|reasoning|tool_result|send_user_message_question_reply|developer_instructions)\b[^>]*>[\s\S]*?(?:</\1>|$)", " ");
            Rule(@":codex-file-citation\{[^}\n]*\}|::browser-complete\{[^}\n]*\}|\uE200[^\uE201]*\uE201"," ");
            Rule(@"```[\s\S]*?(?:```|$)","[代码]");
            Rule(@"!?\[([^\]]{1,256})\]\((?:[^()\n]|\([^()\n]*\))+\)","$1");
            Rule(@"(?:https?|file|codex)://[^\s)>\]]+","[链接]");
            Rule(@"(?:[a-z]:[\\/]|/(?:home|users|mnt|private|var|tmp|opt)/)[^,\r\n，。；<>""`]*","[路径]");
            Rule(@"-----BEGIN [A-Z ]*PRIVATE KEY-----[\s\S]*|\b(?:sk-|gh[pousr]_|github_pat_|AKIA|xox[baprs]-|AIza)[\w-]{10,}|\beyJ[\w-]{6,}\.[\w-]+\.[\w-]+\b","[已隐藏]");
            Rule(@"(?:authorization|password|passwd|secret|token|api[_-]?key|验证码|密码|动态码|verification code|otp)[""'\s:=：为]+(?:bearer\s+)?[^\s""'，,。；]+|\bbearer\s+\S+","[已隐藏]");
            Rule(@"[\w.+-]+@[\w.-]+\.[a-z]{2,}|(?<!\d)1[3-9]\d{9}(?!\d)|^\s*\d{4,8}\s*$","[已隐藏]");
            Rule(@"(?m)^\s*#{1,6}\s+|\*\*|__|`","");
            Rule(@"[\u0000-\u001f\u007f\u202a-\u202e\u2066-\u2069]"," ");
            Rule(@"\s+"," ");
        }
        public static string Parts(object raw) {
            if(raw is string) return (string)raw;
            var one=raw as Obj;
            var list=one==null?J.Items(raw):one.Get("parts")==null?new object[]{one}:J.Items(one.Get("parts"));
            var parts=new List<string>();
            foreach(var item in list) {
                if(item is string) { parts.Add((string)item); continue; }
                var entry=item as Obj;
                if(entry==null || entry.B("thought") || entry.Get("thinking")!=null) continue;
                string type=entry.S("type").ToLowerInvariant();
                if(type=="" || type=="text" || type=="input_text" || type=="output_text") parts.Add(entry.S("text"));
            }
            return String.Join("\n",parts);
        }
        public static string Request(string raw) {
            var parts=Regex.Split(raw??"",@"(?i)##\s*my request:\s*");
            string s=parts[parts.Length-1].Trim();
            return s.StartsWith("<") || s.StartsWith("# AGENTS.md instructions",StringComparison.OrdinalIgnoreCase)?"":Plain(s,260);
        }
        public static string Age(long at,long now) {
            if(at<=0) return "时间未知";
            long d=Math.Max(0,now-at);
            if(d<60000) return "刚刚";
            if(d<3600000) return (d/60000)+" 分钟前";
            if(d<86400000) return (d/3600000)+" 小时前";
            if(d<604800000) return (d/86400000)+" 天前";
            var t=J.LocalTime(at);
            return t.ToString(t.Year==DateTime.Now.Year?"MM/dd":"yyyy/MM/dd");
        }
        public static string Date(long at) {return at>0?J.LocalTime(at).ToString("MM/dd HH:mm"):"—"; }
        public static string Followup(string text) {
            if (Regex.IsMatch(text,"请先不要|请勿|无需你|无需回复|不用回复|不需要你|你不需要|已收到你的|验证通过|已完成验证")) return "";
            if(Regex.IsMatch(text,"请(?:你|您|手动|直接|在|回到|点击|打开|先|确认|回复|选择|补充|上传|允许|提供|批准|授权|登录|告诉我|接管)|还需要你|正在等你|需要你(?:确认|选择|登录|手动|接管|回复|提供|补充|授权|批准)|等你(?:回复|确认|批准)")) return "可能需要你操作";
            return "";
        }
    }

    internal class FileRef
    {
        public string PathName, Root;
        public string Name { get {return Path.GetFileName(PathName);} }
        public static string Clean(string p) { return (p??"").Replace(@"\\?\", "").Replace('/','\\').TrimEnd('\\'); }
        public static string Leaf(string path) {
            string p=Clean(path); return p.Substring(p.LastIndexOf('\\')+1);
        }
        public static bool Inside(string file,string root) {
            if(String.IsNullOrEmpty(file) || String.IsNullOrEmpty(root)) return false;
            string prefix=Clean(root), child=Clean(file);
            return prefix.Length>2 && (String.Equals(child,prefix,StringComparison.OrdinalIgnoreCase) ||
                child.StartsWith(prefix+"\\",StringComparison.OrdinalIgnoreCase));
        }
        public static bool Safe(string file,string root) {
            try {
                if(file==null || root==null || !Regex.IsMatch(file,@"^[A-Za-z]:\\") ||
                    !Regex.IsMatch(root,@"^[A-Za-z]:\\") || file.Substring(2).IndexOf(':')>=0 ||
                    file.IndexOfAny(new char[]{'"','*','?','|','<','>'})>=0 || file.Split('\\').Contains("..")) return false;
                if(!Regex.IsMatch(file,@"(?i)\.(?:html?|md|pdf|xlsx?|pptx?|docx?|png|jpe?g|webp|gif|svg|zip|csv|txt|mp[34]|mov|webm|wav|flac|json|epub|odt)$")) return false;
                file=Path.GetFullPath(file);
                if(!Inside(file,Path.GetFullPath(root)) || new DriveInfo(file.Substring(0,1)).DriveType==DriveType.Network) return false;
                var loc=Path.GetPathRoot(file);
                foreach(string part in file.Substring(loc.Length).Split('\\')) {
                    if (part.Length==0 || part.StartsWith(".") || part.TrimEnd(' ','.')!=part) return false;
                    loc=Path.Combine(loc,part);
                    if((File.GetAttributes(loc)&FileAttributes.ReparsePoint)!=0) return false;
                }
                return File.Exists(file);
            } catch(Exception) { return false; }
        }
        public bool Valid() {return Safe(PathName,Root);}
        public static IEnumerable<FileRef> Parse(string raw,IEnumerable<string> roots) {
            if(String.IsNullOrEmpty(raw)) yield break;
            foreach(Match m in Regex.Matches(Words.Cut(raw,28000),@"!?\[[^\]]{1,160}\]\(([^)\n]{3,850})\)|:codex-file-citation\{[^}\n]*?path=""([^""]+)""[^}\n]*\}")) {
                string path=J.First(m.Groups[1].Value,m.Groups[2].Value).Trim().Trim('<','>');
                try { path=Uri.UnescapeDataString(path.Split('#')[0]); } catch (UriFormatException) {continue;}
                path=Regex.Replace(path,@"(?i)^(?:file:///|/(?=[a-z]:))","").Replace('/','\\');
                string root=roots.FirstOrDefault(r=>Inside(path,r));
                if(root!=null && Safe(path,root)) yield return new FileRef{PathName=path,Root=root};
            }
        }
    }

    internal class Entry
    {
        public string Kind="", Text="", Name="";
        public long Time;
        public Entry(string kind,string text,long at) {Kind=kind;Text=text;Time=at;}
    }
    internal class Prompt
    {
        public string Key="", Title="", Hint="";
        public long Time;
        public bool Soft;
        public List<string> Questions=new List<string>();
    }
    internal class Session
    {
        public string Key="", Id="", Source="", Project="", Group="", Cwd="", Title="", Turn="", Goal="", Check="", Status="unknown";
        public long Started, Ended, Activity, EventTime, Until;
        public int Queued, ProjectOrder=500;
        public bool NativePin, Unread, AwaitingUpdate;
        public List<Entry> Log=new List<Entry>(), Older=new List<Entry>(), Children=new List<Entry>();
        public List<Prompt> Pending=new List<Prompt>();
        public List<FileRef> Files=new List<FileRef>();
        public bool Terminal { get {return Status=="done" || Status=="failed" || Status=="interrupted" || Status=="history";} }
        public Session(string source,string id,string root="",string project="",string title="") {
            Id=id;Source=source;Key=J.Digest(source.ToLowerInvariant().Split(' ')[0],id);Cwd=FileRef.Clean(root);
            Title=Words.Plain(title,86);
            Project=Words.Plain(J.First(project,FileRef.Leaf(root),source),60);
            Group=J.Digest("project",J.First(Cwd,Source+"/"+Project).ToLowerInvariant().Replace('\\','/'));
            Turn=J.Digest(Key,"initial");
        }
        public string Body {
            get {
                if(AwaitingUpdate) return "已收到补充信息，等待下一条进展。";
                if(Log.Count>0) return Log[0].Text;
                if(Goal.Length>0) return Goal;
                switch(Status) {
                    case "interrupted": return "本轮会话已中断，尚未收到最终答复。";
                    case "failed":return "本轮执行失败，可在原会话中查看原因。";
                    case "done":return "本轮会话已结束。";
                    case "history":return "已导入的历史会话。";
                    default: return "尚无文字进展。";
                }
            }
        }
        public string Revision {
            get {return J.Hash(Turn+"|"+EventTime+"|"+Status+"|"+Queued+"|"+String.Join(",",Pending.Select(p=>p.Key))+"|"+Body);}
        }
        public static string StateLabel(string state) {
            switch(state) {
                case "reply":return "待回复"; case "running":return "运行中"; case "quiet":return "暂无进展";
                case "waiting":return "等待中"; case "queued":return "排队中"; case "interrupted":return "已中断";
                case "failed":return "执行失败"; case "done":return "已完成";case "history":return "历史会话";
                case "answered":return "已有回复"; case "soft":return "待确认"; default:return "状态未知";
            }
        }
        public static int Lane(string status) {
            switch(status) {
                case "reply":return 0;case "soft":return 2;
                case "running":case "waiting":case "queued":return 1;
                case "done":case "answered":case "history":return 3;
                default:return 2;
            }
        }
        public void Begin(string key,long at,string goal) {
            string turn=J.Digest(Key,key);
            if(Turn!=turn) {
                if(Log.Count>0 || Started!=0) Older.Insert(0,new Entry(Status,Words.Cut(Body,190),Math.Max(EventTime,Activity)));
                Older=Older.Take(3).ToList();
                Turn=turn;Started=at;Ended=0;Until=0;Log.Clear();Files.Clear();Pending.Clear();Children.Clear();Goal="";AwaitingUpdate=false;
            }
            Goal=J.First(Words.Request(goal),Goal);
            if(Title.Length==0) Title=Words.Cut(Goal,62);
            Tick(at,"running"); EventTime=Math.Max(at,EventTime);
        }
        public void Tick(long at,string state="") {
            Activity=Math.Max(Activity,at);
            if(!String.IsNullOrEmpty(state)) Status=state;
        }
        public void End(string state,long at) {
            Tick(at,state); Ended=at;EventTime=Math.Max(EventTime,at);AwaitingUpdate=false;
        }
        public void Say(string raw,long at,string kind="update",IEnumerable<string> roots=null) {
            string text=Words.Plain(raw,950);
            Tick(at);
            if(text.Length==0) return;
            AwaitingUpdate=false; EventTime=Math.Max(at,EventTime);
            if(Log.Count==0 || Log[0].Text!=text) Log.Insert(0,new Entry(kind,text,at));
            if(Log.Count>65) Log.RemoveAt(Log.Count-1);
            if(raw.IndexOf("](",StringComparison.Ordinal)>=0 || raw.Contains(":codex-file-citation"))
                foreach(var f in FileRef.Parse(raw,roots??new[]{Cwd})) {
                    if(!Files.Any(x=>String.Equals(x.PathName,f.PathName,StringComparison.OrdinalIgnoreCase))) Files.Insert(0,f);
                    if(Files.Count>12) Files.RemoveAt(12);
                }
        }
        public void Ask(string key,long time,IEnumerable<string> items,bool soft=false) {
            var qs=items.Select(x=>Words.Plain(x,620)).Where(x=>x.Length>0).Take(10).ToList();
            if(qs.Count==0) return;
            var p=new Prompt{ Key=J.Digest(Turn,key),Title=Words.Cut(qs[0],66),Questions=qs,Time=time,Soft=soft };
            Pending.RemoveAll(x=>x.Key==p.Key); Pending.Insert(0,p);
            Tick(time); EventTime=Math.Max(time,EventTime);
        }
        public void Answer(string key,long time) {
            string id=J.Digest(Turn,key); Tick(time);
            if(Pending.RemoveAll(p=>p.Key==id)>0) { Status="running"; AwaitingUpdate=true;EventTime=Math.Max(time,EventTime); }
        }
        public void Finish(long now) {
            if(Title=="") Title=J.First(Words.Cut(Goal,60),"未命名会话");
            if(Status=="running" && Until>now) Status="waiting";
            if(Status=="running" && Activity>0 && now-Activity>=900000L) Status="quiet";
            if(EventTime==0) EventTime=Activity;
        }
    }
    internal class Snapshot
    {
        public long At=J.Now;
        public List<Session> Tasks=new List<Session>();
        public List<string> Warnings=new List<string>();
        public bool Problem;
        public int ReadMs;
    }
}
