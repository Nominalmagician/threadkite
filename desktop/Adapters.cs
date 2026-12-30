using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Obj=System.Collections.Generic.Dictionary<string,object>;

namespace ThreadKite
{
    internal static class Adapters
    {
        static long Time(Obj r,string file) {long timestamp=r.At("timestamp");return timestamp>0?timestamp:Journal.Stamp(file);}
        public static Session Claude(string file) {
            Session s=null; string title="";
            foreach(var e in Journal.Lines(file)) {
                if(e.B("isSidechain") || e.S("agentId")!="" || e.B("isMeta")) continue;
                if(e.S("type")=="custom-title") title=Words.Plain(e.S("customTitle"),86);
                Obj m=e.O("message"); string role=m.S("role");
                if((role!="assistant" && role!="user") || role!=e.S("type")) continue;
                long at=Time(e,file);
                if(s==null) s=new Session("Claude Code",J.First(e.S("sessionId"),Path.GetFileNameWithoutExtension(file)),e.S("cwd"));
                string text=Words.Parts(m.Get("content"));
                if(role=="user") {
                    var results=m.A("content").Where(p=>p.S("type")=="tool_result").ToList();
                    foreach(var r in results) {s.Answer(r.S("tool_use_id"),at);s.Tick(at,"running");}
                    if(results.Count==0 && Words.Request(text)!="") s.Begin(J.First(e.S("uuid"),at.ToString()),at,text);
                } else if(e.B("isApiErrorMessage")) s.End("failed",at);
                else {
                    string stop=m.S("stop_reason");
                    bool done=stop=="end_turn" || stop=="stop_sequence";
                    if(text!="") s.Say(text,at,done?"result":"update");
                    var tools=m.A("content").Where(x=>x.S("type")=="tool_use").ToList();
                    foreach(var tool in tools.Where(x=>x.S("name")=="AskUserQuestion"))
                        s.Ask(J.First(tool.S("id"),at.ToString()),at,tool.O("input").A("questions").Select(q=>q.S("question")));
                    if(done) s.End("done",at);
                    else if(stop=="max_tokens") s.End("interrupted",at);
                    else s.Tick(at,tools.Count>0 || stop=="tool_use" || text==""?"running":"answered");
                }
            }
            if(s==null || (s.Log.Count+s.Pending.Count==0 && s.Started==0)) return null;
            s.Title=J.First(title,s.Title);return s;
        }
        static Obj GeminiLog(IEnumerable<Obj> lines) {
            var meta=new Obj();var list=new List<Obj>();
            Action<Obj> put=m=>{if(m.S("id")=="")return;int i=list.FindIndex(x=>x.S("id")==m.S("id")); if(i>=0)list[i]=m;else list.Add(m);};
            foreach(var row in lines) {
                var patch=row.O("$patch");
                if(row.S("$rewindTo")!="") {
                    int idx=Math.Max(0,list.FindIndex(x=>x.S("id")==row.S("$rewindTo"))); list.RemoveRange(idx,list.Count-idx);
                } else if(patch!=null) {
                    foreach(var change in new[]{patch}.Concat(patch.A("updates"))) {
                        var m=list.FirstOrDefault(x=>x.S("id")==change.S("id"));if(m==null)continue;
                        foreach(var key in new[]{"content","toolCalls","timestamp"}) if(change.ContainsKey(key)) m[key]=change.Get(key);
                    }
                    var removed=J.Items(patch.Get("removeIds")).OfType<string>(); list.RemoveAll(x=>removed.Contains(x.S("id")));
                    foreach(var id in J.Items(patch.Get("orderIds")).OfType<string>()) {
                        var m=list.FirstOrDefault(x=>x.S("id")==id); if(m!=null){list.Remove(m);list.Add(m);}
                    }
                } else if(row.O("$set")!=null || (row.S("sessionId")!="" && row.S("type")=="") || row.ContainsKey("messages")) {
                    var data=row.O("$set")??row; foreach(var kv in data) meta[kv.Key]=kv.Value;
                    if(data.ContainsKey("messages")) {list.Clear();foreach(var m in data.A("messages"))put(m);}
                } else put(row);
            }
            meta["messages"]=list;return meta;
        }
        public static Session Gemini(string file) {
            var data=file.EndsWith(".jsonl",StringComparison.OrdinalIgnoreCase)?GeminiLog(Journal.Lines(file)):Journal.Document(file);
            if(data==null || data.S("kind")=="subagent") return null;
            string folder=new FileInfo(file).Directory.Parent.Name;
            var s=new Session("Gemini CLI",J.First(data.S("sessionId"),file),"",Regex.IsMatch(folder,@"(?i)^[a-f0-9]{24,}$")?"Gemini · "+folder.Substring(0,6):folder,data.S("summary"));
            s.Group=J.Digest("project",J.First(data.S("projectHash"),folder));
            foreach(var m in data.A("messages")) {
                long at=Time(m,file);string type=m.S("type"), text=Words.Parts(m.Get("content"));
                if(type=="user") s.Begin(J.First(m.S("id"),at.ToString()),at,text);
                else if(type=="gemini") {s.Say(text,at);s.Tick(at,m.A("toolCalls").Any() || text==""?"running":"answered");}
                else if(type=="error") s.End("failed",at);
            }
            return s.Started!=0 || s.Log.Count>0?s:null;
        }
        public static Session Copilot(string file) {
            Session s=null;
            foreach(var e in Journal.Lines(file)) {
                var d=e.O("data");
                if(e.S("agentId")!="" || d.S("parentToolCallId")!="" || e.B("ephemeral"))continue;
                if(s==null) s=new Session("Copilot CLI",J.First(d.S("sessionId"),new FileInfo(file).Directory.Name),J.First(d.O("context").S("cwd"),d.S("cwd")));
                long at=Time(e,file);string text=Words.Parts(d.Get("content"));
                switch(e.S("type")) {
                    case "user.message":s.Begin(J.First(e.S("id"),at.ToString()),at,text);break;
                    case "assistant.turn_start": case "tool.execution_start": case "tool.execution_complete":s.Tick(at,"running");break;
                    case "assistant.message":s.Say(text,at);s.Tick(at,d.A("toolRequests").Any() || text==""?"running":"answered");break;
                    case "session.task_complete":s.Say(d.S("summary"),at,"result");s.End("done",at);break;
                    case "abort":case "session.abort":s.End("interrupted",at);break;
                    case "session.error":s.End("failed",at);break;
                    case "session.shutdown":if(s.Status=="running")s.End("interrupted",at);break;
                    case "assistant.turn_end":s.Tick(at);break;
                }
            }
            return s!=null && (s.Started>0 || s.Log.Count>0)?s:null;
        }
        public static Session OpenCode(string file) {return OpenRecord(Journal.Document(file));}
        public static Session OpenRecord(Obj record) {
            var info=record.O("info")??record.O("session");
            if(info.S("id")=="" || info.S("parentID")!="" || info.O("time").At("archived")>0) return null;
            var s=new Session("OpenCode",info.S("id"),info.S("directory"),"",info.S("title"));
            foreach(var row in record.A("messages")) {
                var m=row.O("info"); var time=m.O("time");
                long at=Math.Max(time.At("created"),time.At("completed")); if(at<=0) at=info.O("time").At("updated");
                string text=Words.Parts(row.A("parts").Where(p=>p.S("type")=="text" && !p.B("synthetic") && !p.B("ignored")).ToArray());
                if(m.S("role")=="user")s.Begin(J.First(m.S("id"),at.ToString()),at,text);
                if(m.S("role")!="assistant")continue;
                string end=m.S("finish");bool done=end=="stop" || end=="end_turn";
                if(text!="")s.Say(text,at,done?"result":"update");
                if(m.O("error")!=null)s.End(Regex.IsMatch(m.O("error").S("name"),"(?i)abort|cancel")?"interrupted":"failed",at);
                else if(done)s.End("done",at);
                else if(end=="length")s.End("interrupted",at);
                else s.Tick(at,end=="tool-calls" || text==""?"running":"answered");
            }
            return s.Started>0 || s.Log.Count>0?s:null;
        }
        public static List<Session> OpenDatabase(string file) {
            var result=new List<Session>();
            using(var db=new Db(file)) {
                var archive=db.Columns("session").Contains("time_archived")?" AND time_archived IS NULL":"";
                foreach(var r in db.Rows("SELECT id,title,directory,time_updated FROM session WHERE parent_id IS NULL"+archive+" ORDER BY time_updated DESC LIMIT 120")) {
                    var rows=db.Rows("SELECT id,time_created,data FROM message WHERE session_id=? ORDER BY time_created DESC,id DESC LIMIT 100",r.S("id"));rows.Reverse();
                    var messages=new List<Obj>();
                    foreach(var row in rows) {
                        var m=J.Parse(row.S("data"));if(m==null)continue;
                        m["id"]=row.S("id");if(m.O("time")==null) m["time"]=new Obj{{"created",row.N("time_created")}};
                        var parts=db.Rows("SELECT data FROM part WHERE message_id=? ORDER BY id LIMIT 128",row.S("id")).Select(x=>J.Parse(x.S("data"))).Where(x=>x.S("type")=="text").Take(16).ToList();
                        messages.Add(new Obj{{"info",m},{"parts",parts}});
                    }
                    var s=OpenRecord(new Obj{{"info",r},{"messages",messages}});if(s!=null)result.Add(s);
                }
            }
            return result;
        }
        public static List<Session> Feed(string file) {
            var map=new Dictionary<string,Session>();
            foreach(var row in Journal.Lines(file)) {
                string name=J.First(row.S("harness"),"Custom"), id=row.S("id"),turn=J.First(row.S("turn"),"1"),status=row.S("status");
                if(new[]{name,id,turn}.Any(t=>!Regex.IsMatch(t,@"^[a-zA-Z0-9][a-zA-Z0-9_.:-]{0,95}$")))continue;
                if(!new[]{"running","queued","waiting","done","failed","interrupted","reply"}.Contains(status) || (status=="waiting" && row.S("question")==""))continue;
                long at=row.ContainsKey("at")?row.At("at"):Journal.Stamp(file);if(at<=0)continue;
                string key=J.Digest(name,id);Session s;
                if(!map.TryGetValue(key,out s)) {
                    s=new Session("Feed",key,"",J.First(row.S("project"),name),row.S("title"));s.Source=name;map[key]=s;
                }
                if(at<s.Activity)continue;
                if(row.S("title")!="")s.Title=Words.Plain(row.S("title"),86);
                if(row.S("project")!="") {s.Project=Words.Plain(row.S("project"),60);s.Group=J.Digest("feed",name,s.Project);}
                s.Begin(turn,at,"");s.Pending.Clear();
                s.Say(row.S("summary"),at,status=="done"?"result":"update");
                if(status=="waiting")s.Ask(J.Digest(row.S("question")),at,new[]{row.S("question")});
                if(new[]{"done","failed","interrupted"}.Contains(status)) s.End(status,at);
                else {s.Ended=0;s.Tick(at,status=="reply"?"answered":status);}
            }
            return map.Values.OrderByDescending(x=>x.Activity).Take(120).ToList();
        }
    }
}
