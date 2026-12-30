using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Obj = System.Collections.Generic.Dictionary<string,object>;

namespace ThreadKite
{
    internal static class Journal
    {
        public static bool Regular(string path) {
            try { return File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint)==0; }
            catch(Exception) {return false;}
        }
        public static IEnumerable<string> Dirs(string folder) {
            try {
                if (!Directory.Exists(folder) || (File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0) return new string[0];
                return Directory.EnumerateDirectories(folder).Where(x=>(File.GetAttributes(x)&FileAttributes.ReparsePoint)==0).Take(600).ToArray();
            } catch (Exception) { return new string[0]; }
        }
        public static IEnumerable<string> Files(string folder,string pattern) {
            try {
                if (!Directory.Exists(folder) || (File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0) return new string[0];
                return Directory.EnumerateFiles(folder,pattern,SearchOption.TopDirectoryOnly).Where(Regular).Take(1500).ToArray();
            } catch (Exception) { return new string[0]; }
        }
        public static string Versioned(string home,string kind) {
            return Files(home,kind+"_*.sqlite").Select(f=>new{Path=f,M=Regex.Match(Path.GetFileName(f),"^"+kind+@"_(\d{1,9})\.sqlite$")})
                .Where(x=>x.M.Success).OrderByDescending(x=>int.Parse(x.M.Groups[1].Value)).Select(x=>x.Path).FirstOrDefault();
        }
        public static IEnumerable<string> Recent(IEnumerable<string> files,int max=120)
        { return files.OrderByDescending(File.GetLastWriteTimeUtc).Take(max); }
        public static long Stamp(string file) {return new DateTimeOffset(File.GetLastWriteTimeUtc(file)).ToUnixTimeMilliseconds();}
        public static string Fingerprint(string file) {
            try {var stat=new FileInfo(file); return stat.Exists?stat.Length+"-"+stat.LastWriteTimeUtc.Ticks:"";} catch (Exception) {return "";}
        }
        public static FileStream Open(string file) {
            return new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan);
        }
        // Keep only a bounded slice of each line. Skip incomplete records during concurrent append.
        public static IEnumerable<Obj> Lines(string file,long offset=0,int maxMB=16,Func<string,bool> accept=null,bool head=false) {
            using (FileStream fs=Open(file)) {
                long length=fs.Length;
                long start=head ? offset : Math.Max(offset,length-maxMB*1048576L);
                if(start>=length || offset<0) yield break;
                fs.Position=start;
                long left=Math.Min(length-start,maxMB*1048576L);
                byte[] buffer=new byte[65536], line=new byte[8192]; int n=0;
                bool skip=start>offset;
                while(left>0) {
                    int size=fs.Read(buffer,0,(int)Math.Min(buffer.Length,left));
                    if(size<=0) break;
                    left-=size;
                    int index=0;
                    while(index<size) {
                        int end=Array.IndexOf(buffer,(byte)10,index,size-index);
                        int count=(end==-1?size:end)-index;
                        if(n+count>2097152) skip=true;
                        if(!skip) {
                            if(n+count>line.Length) Array.Resize(ref line,Math.Min(2097152,Math.Max(n+count,line.Length*2)));
                            Buffer.BlockCopy(buffer,index,line,n,count); n+=count;
                        }
                        if(end<0) break;
                        if(!skip && n>1) {
                            Obj o=ReadLine(line,n,accept);
                            if(o!=null) yield return o;
                        }
                        skip=false; n=0;index=end+1;
                    }
                }
                if(!skip && n>1 && fs.Position==length) {
                    Obj last=ReadLine(line,n,accept);
                    if(last!=null) yield return last;
                }
            }
        }
        static Obj ReadLine(byte[] bytes,int n,Func<string,bool> accept) {
            if(accept!=null && !accept(Encoding.UTF8.GetString(bytes,0,Math.Min(600,n)))) return null;
            return J.Parse(Encoding.UTF8.GetString(bytes,0,n).TrimStart('\ufeff'));
        }
        public static Obj Document(string file) {
            using(var fs=Open(file)) {
                if(fs.Length>16*1048576) return null;
                using(var read=new StreamReader(fs,Encoding.UTF8,true)) return J.Parse(read.ReadToEnd());
            }
        }
    }

    internal sealed class TurnReader
    {
        readonly Session s;
        readonly Obj guide;
        readonly IEnumerable<string> roots;
        public string Current="";
        public TurnReader(Session session,Obj catalog,IEnumerable<string> folders) {s=session;guide=catalog;roots=folders;}
        public void Visible(Obj item,long at) {
            string type=item.S("type").ToLowerInvariant();
            if(type!="usermessage" && type!="agentmessage") return;
            string raw=J.First(item.S("text"),Words.Parts(item.Get("content")));
            if(type=="usermessage") {
                s.Pending.RemoveAll(p=>p.Soft);
                var reply=Regex.Match(raw,@"<send_user_message_question_reply>\s*([\s\S]*?)\s*</send_user_message_question_reply>");
                if(reply.Success) {
                    foreach(var value in J.Items(J.Read(reply.Groups[1].Value)).OfType<Obj>()) {
                        var id=J.Items(J.Read(value.S("questionItemId"))).ToArray();
                        if(id.Length>=3) s.Answer(id[1]+":"+id[2],at);
                    }
                } else {
                    string goal=Words.Request(raw);
                    if(goal.Length>0) {
                        s.Goal=J.First(s.Goal,goal);
                        s.AwaitingUpdate=s.Log.Count>0;
                    }
                }
                s.EventTime=Math.Max(s.EventTime,at);
                s.Tick(at); return;
            }
            string phase=item.S("phase");
            if(phase!="" && phase!="commentary" && phase!="final_answer" && phase!="final") return;
            var questions=item.A("questions").ToList();
            if(questions.Count>0) {
                s.Pending.RemoveAll(p=>p.Soft);
                Obj curated=guide.O("questions").O(item.S("id"));
                for(int i=0;i<questions.Count;i++) {
                    string key=item.S("id")+":"+i, question=J.First(questions[i].S("title"),raw);
                    if(String.IsNullOrWhiteSpace(question)) continue;
                    s.Ask(key,at,new[]{question});
                    if(s.Pending.Count>0) {
                        s.Pending[0].Title=J.First(curated.S("title"),s.Pending[0].Title);
                        s.Pending[0].Hint=curated.S("hint");
                    }
                }
                return;
            }
            string kind=item.S("delivery")=="async"?"notice":phase=="final_answer"||phase=="final"?"result":"update";
            s.Say(raw,at,kind,roots);
            if(kind=="result" || Regex.IsMatch(raw,"已完成验证|(?:验证|提交|投递)成功|已收到.{0,8}(?:答复|回复|验证码)|无需.{0,6}(?:操作|答复|回复)"))
                s.Pending.RemoveAll(x=>x.Soft);
            if(kind!="update" && s.Pending.Count==0 && Words.Followup(raw)!="") {
                s.Ask(J.First(item.S("id"),at.ToString()),at,new[]{raw},true);
            }
        }
        static bool Accept(string head) {
            return Regex.IsMatch(head,@"""type""\s*:\s*""(?:event_msg|response_item)""") &&
                Regex.IsMatch(head,@"""type""\s*:\s*""(?:task_started|task_complete|turn_started|turn_complete|turn_aborted|turn_failed|task_failed|user_message|agent_message|message|UserMessage|AgentMessage)""") &&
                !Regex.IsMatch(head,@"""type""\s*:\s*""(?:reasoning|function_call(?:_output)?|token_count|raw_response_completed)""");
        }
        public void Tail(string file,long offset,bool classic) {
            if(!Journal.Regular(file)) return;
            foreach(Obj row in Journal.Lines(file,offset,32,Accept)) {
                var e=row.O("payload"); long at=row.At("timestamp");
                if(e==null || at<=0 || (e.S("thread_id")!="" && e.S("thread_id")!=s.Id)) continue;
                string type=e.S("type");
                if(row.S("type")=="response_item") {
                    if(!classic || type!="message") continue;
                    string text=Words.Parts(e.Get("content"));
                    if(e.S("role")=="user" && Words.Request(text)!="" && s.Goal=="") {
                        if(Current=="") { Current=J.First(e.S("id"),at.ToString()); s.Begin(Current,at,text); }
                        Visible(new Obj{{"type","userMessage"},{"text",text}},at);
                    }
                    if(e.S("role")=="assistant" && (e.S("phase")=="commentary" || e.S("phase")=="final_answer" || e.S("phase")==""))
                        Visible(new Obj{{"type","agentMessage"},{"text",text},{"phase",e.S("phase")}},at);
                    continue;
                }
                if(row.S("type")!="event_msg" || (!classic && e.S("turn_id")=="")) continue;
                bool start=type=="task_started" || type=="turn_started";
                if(!start && !new[]{"turn_complete","task_complete","turn_aborted","task_failed","turn_failed","user_message","agent_message","item_completed"}.Contains(type)) continue;
                if(type=="item_completed" && !new[]{"UserMessage","AgentMessage"}.Contains(e.O("item").S("type"))) continue;
                string turn=J.First(e.S("turn_id"),start || (type=="user_message" && s.Ended>0)?at.ToString():Current,at.ToString());
                if(turn!=Current) {
                    Current=turn; s.Begin(turn,e.At("started_at")>0?e.At("started_at"):at,"");
                }
                if(type=="item_completed") Visible(e.O("item"),at);
                else if(type=="user_message" || type=="agent_message")
                    Visible(new Obj{{"type",type=="user_message"?"userMessage":"agentMessage"},{"text",e.S("message")},{"phase",e.S("phase")}},at);
                else if(type=="turn_complete" || type=="task_complete") {
                    string answer=e.S("last_agent_message");
                    if(answer!="" && (s.Log.Count==0 || s.Log[0].Text!=Words.Plain(answer,950)))
                        Visible(new Obj{{"type","agentMessage"},{"text",answer},{"phase","final_answer"}},at);
                    s.End("done",e.At("completed_at")>0?e.At("completed_at"):at);
                } else if(!start) s.End(type=="turn_aborted"?"interrupted":"failed",at);
            }
        }
    }
}
