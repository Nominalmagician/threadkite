using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Obj = System.Collections.Generic.Dictionary<string,object>;

namespace ThreadKite
{
    internal sealed class Codex
    {
        readonly string home;
        readonly Obj guide;
        readonly Dictionary<string,Cache> cache=new Dictionary<string,Cache>();
        class Cache { public string Signature; public Session Value; public long At; }
        public Codex(string folder,Obj catalog) { home=folder; guide=catalog; }
        static bool Internal(Obj r) {
            return r.O("source").Get("subagent")!=null ||
                Regex.IsMatch(r.S("thread_source")+" "+r.S("source"),@"\b(?:subagent|guardian_review|memory_consolidation)\b") ||
                (r.S("agent_path")!="" && r.S("agent_path")!="/root");
        }
        public static string Status(string status) {
            switch(status) {
                case "completed": return "done";
                case "interrupted":case "cancelled":case "canceled":return "interrupted";
                case "failed": return "failed";
                case "inProgress":case "in_progress":return "running";
                default: return "unknown";
            }
        }
        static Session Assign(Obj r,List<Obj> projects,Obj guide) {
            string id=r.S("id"), cwd=FileRef.Clean(r.S("cwd")), owner=guide.O("sharedRoot").S(id);
            Obj root=projects.FirstOrDefault(p=>p.S("id")==r.S("project_id")) ??
                projects.FirstOrDefault(p=>p.S("id")==owner && FileRef.Inside(cwd,p.S("path"))) ??
                projects.FirstOrDefault(p=>FileRef.Inside(cwd,p.S("path")));
            var s=new Session("Codex",id,cwd,root.S("name"),Words.Request(J.First(r.S("name"),r.S("title"))));
            if(root!=null) { s.Group=J.Digest("project",root.S("id").ToLowerInvariant()); s.ProjectOrder=(int)root.N("pos"); }
            s.NativePin=r.B("is_pinned");
            return s;
        }
        static Obj Last(Db hist,string id,string turn) {
            return hist.One("SELECT created_at_ms,completed_at_ms,item_type,CASE WHEN item_type='sleep' THEN item_json END AS sleep,rollout_ordinal AS ord FROM thread_items WHERE thread_id=? AND turn_id=? ORDER BY rollout_ordinal DESC LIMIT 1",id,turn);
        }
        static string Previous(Db hist,string id,string turn) {
            var msg=hist.Rows("SELECT item_json FROM thread_items WHERE thread_id=? AND turn_id=? AND item_type='agentMessage' ORDER BY rollout_ordinal DESC LIMIT 4",id,turn)
                 .Select(r=>J.Parse(r.S("item_json"))).FirstOrDefault(m=>m.S("delivery")!="async" && m.S("phase")!="analysis");
            return Words.Plain(J.First(msg.S("text"),Words.Parts(msg.Get("content"))),210);
        }
        static long At(Obj turn,Obj item) {
            return Math.Max(Math.Max(turn.At("started_at"),turn.At("completed_at")),Math.Max(item.At("created_at_ms"),item.At("completed_at_ms")));
        }
        public List<Session> Read(long now,bool force) {
            string state=Journal.Versioned(home,"state"), history=Journal.Versioned(home,"thread_history");
            if (state==null || history==null) return JsonLogs(now,force);
            using(var db=new Db(state))
            using(var hist=new Db(history)) {
                var cols=db.Columns("threads");
                var turns=hist.Columns("thread_turns");
                if (!cols.Contains("id") || !turns.Contains("turn_id")) return JsonLogs(now,force);
                var select=new[]{"id","name","title","cwd","source","project_id","thread_source","originator","updated_at","updated_at_ms","agent_path","agent_nickname","is_pinned","rollout_path"}.Where(cols.Contains)
                    .Select(x=>x=="title"?"substr(title,1,1300) AS title":x);
                var rows=db.Rows("SELECT "+String.Join(",",select)+" FROM threads"+(cols.Contains("archived")?" WHERE archived=0":"")+
                    (cols.Contains("updated_at")?" ORDER BY updated_at DESC":""));
                var index=rows.ToDictionary(x=>x.S("id"));
                var projects=db.Optional("SELECT p.id,p.name,r.path,p.position AS pos FROM projects p JOIN project_roots r ON p.id=r.project_id ORDER BY length(r.path) DESC,p.position");
                var links=db.Optional("SELECT parent_thread_id p,child_thread_id c FROM thread_spawn_edges");
                var childIds=new HashSet<string>(links.Select(e=>e.S("c")));
                var unread=new HashSet<string>(db.Optional("SELECT thread_id FROM thread_read_receipts WHERE first_unread_turn IS NOT NULL AND first_unread_turn<>''").Select(r=>r.S("thread_id")));
                var queues=Db.ReadOptional(Journal.Versioned(home,"queue"),"SELECT thread_id,count(*) n FROM queued_items GROUP BY thread_id").ToDictionary(r=>r.S("thread_id"),r=>(int)r.N("n"));
                var all=new List<Session>();
                var offsets=hist.Optional("SELECT thread_id,next_rollout_byte_offset n FROM thread_history_projection_state").ToDictionary(r=>r.S("thread_id"),r=>r.N("n"));
                string sql="SELECT turn_id,status,started_at,completed_at,rollout_ordinal"+(turns.Contains("root_turn_id")?",root_turn_id":"")+" FROM thread_turns WHERE thread_id=? ORDER BY rollout_ordinal DESC LIMIT ";
                foreach(Obj row in rows) {
#if TESTS
                    var clock=System.Diagnostics.Stopwatch.StartNew();
#endif
                    string id=row.S("id"); Guid check;
                    if(!Guid.TryParse(id,out check) || childIds.Contains(id) || Internal(row)) continue;
                    var recent=hist.Rows(sql+"4",id);
                    Obj t=recent.FirstOrDefault();
                    string turn=t.S("turn_id");
                    Obj last=t==null?null:Last(hist,id,turn);
                    int queued; queues.TryGetValue(id,out queued);
                    string file=FileRef.Clean(row.S("rollout_path"));
                    if(!file.EndsWith(".jsonl",StringComparison.OrdinalIgnoreCase) ||
                        !Path.GetFileName(file).Contains(id) || file.Contains(@"\..\") ||
                        !FileRef.Inside(file,Path.Combine(home,"sessions"))) file="";
                    long offset; offsets.TryGetValue(id,out offset);
                    Session s=Assign(row,projects,guide);
                    string signature=String.Join("|",turn,t.S("status"),t.S("completed_at"),last.S("ord"),last.S("completed_at_ms"),row.S("updated_at_ms"),row.S("updated_at"),s.NativePin,s.Title,s.Project,s.Group,offset,queued,unread.Contains(id),Journal.Fingerprint(file));
                    Cache cached;
                    bool children=links.Any(l=>l.S("p")==id);
                    if(!force && cache.TryGetValue(id,out cached) && cached.Signature==signature &&
                        now-cached.At< (children && cached.Value.Status=="running"?9000L:180000L) &&
                        !(cached.Value.Status=="running" && now-cached.Value.Activity>=900000) &&
                        !(cached.Value.Status=="waiting" && now>=cached.Value.Until)) {
                        all.Add(cached.Value); continue;
                    }
                    s.Unread=unread.Contains(id);
                    var roots=projects.Where(p=>p.S("id")==row.S("project_id") || FileRef.Inside(s.Cwd,p.S("path"))).Select(p=>FileRef.Clean(p.S("path"))).Concat(new[]{s.Cwd}).Where(x=>x.Length>3).Distinct().ToList();
                    var reader=new TurnReader(s,guide,roots){Current=turn};
                    if(t!=null) {
                        s.Begin(turn,t.At("started_at"),"");
                        var notes=hist.Rows("SELECT item_json,created_at_ms FROM thread_items WHERE thread_id=? AND turn_id=? AND item_type IN ('agentMessage','userMessage') ORDER BY rollout_ordinal DESC LIMIT 256",id,turn);
                        notes.Reverse();
                        foreach(var r in notes) reader.Visible(J.Parse(r.S("item_json")),r.At("created_at_ms"));
                        s.Tick(At(t,last),Status(t.S("status")));
                        s.Ended=t.At("completed_at");s.EventTime=Math.Max(s.EventTime,s.Ended);
                        if(last.S("item_type")=="sleep" && last.At("completed_at_ms")==0) s.Until=last.At("created_at_ms")+J.Parse(last.S("sleep")).N("durationMs");
                        foreach(var old in recent.Skip(1).Where(r=>r.At("started_at")>0))
                            s.Older.Add(new Entry(Status(old.S("status")),Previous(hist,id,old.S("turn_id")),Math.Max(old.At("completed_at"),old.At("started_at"))));
                    }
                    if(file!="" && Journal.Regular(file) && new FileInfo(file).Length>offset) {
                        try { reader.Tail(file,offset,false); } catch(IOException) { }
                    }
                    if(s.Activity==0) s.Activity=Math.Max(row.At("updated_at_ms"),row.At("updated_at"));
#if TESTS
                    long beforeChild=clock.ElapsedMilliseconds;
#endif
                    s.Queued=queued;
                    if(s.Status!="running" && queued>0) s.Status="queued";
                    if(row.S("originator")=="local_history_transfer" && s.Started==0) {s.Status="history";s.Pending.Clear();}
                    if(children) foreach(var edge in links.Where(l=>l.S("p")==id)) {
                        string child=edge.S("c"); Obj meta;
                        if(!index.TryGetValue(child,out meta)) continue;
                        var sub=hist.One(sql+"1",child);
                        if(sub==null || (sub.S("root_turn_id")!=reader.Current && sub.At("started_at")<s.Started)) continue;
                        var stamp=At(sub,Last(hist,child,sub.S("turn_id")));
                        string role=FileRef.Leaf(meta.S("agent_path")),stateName=Status(sub.S("status"));
                        if(stateName=="running" && now-stamp>=900000) stateName="quiet";
                        s.Children.Add(new Entry(stateName,Previous(hist,child,sub.S("turn_id")),stamp){Name=Words.Plain(J.First(guide.O("roles").S(role),role,meta.S("agent_nickname"),"子任务"),66)});
                    }
                    Obj custom=guide.O("turns").O(reader.Current);
                    s.Title=J.First(custom.S("title"),s.Title.Length>38?guide.O("longTitles").S(id):"",s.Title);
                    s.Goal=J.First(custom.S("goal"),s.Goal);
                    s.Check=custom.S("check");
                    s.Finish(now);
                    cache[id]=new Cache{Signature=signature,Value=s,At=now};
                    all.Add(s);
#if TESTS
                    if(clock.ElapsedMilliseconds>65) Console.WriteLine("main "+beforeChild+", with children "+clock.ElapsedMilliseconds+"ms, "+s.Status+" events="+s.Log.Count+" sub="+s.Children.Count);
#endif
                }
                if(cache.Count>all.Count+100) cache.Clear();
                return all;
            }
        }
        List<Session> JsonLogs(long now,bool force) {
            var folders=Journal.Dirs(Path.Combine(home,"sessions")).SelectMany(Journal.Dirs).SelectMany(Journal.Dirs);
            var all=new List<Session>();
            foreach(var file in Journal.Recent(folders.SelectMany(x=>Journal.Files(x,"rollout-*.jsonl")))) {
                try {
                    Cache old; string stamp=Journal.Fingerprint(file);
                    if(!force && cache.TryGetValue(file,out old) && old.Signature==stamp && !(old.Value.Status=="running" && now-old.Value.Activity>=900000)) { all.Add(old.Value); continue; }
                    var meta=Journal.Lines(file,0,2,null,true).FirstOrDefault().O("payload");
                    Guid id;
                    if(!Guid.TryParse(meta.S("id"),out id) || Internal(meta)) continue;
                    var s=new Session("Codex",meta.S("id"),meta.S("cwd"),"",meta.S("title"));
                    new TurnReader(s,guide,new[]{s.Cwd}).Tail(file,0,true);
                    if(s.Activity==0) s.Activity=Journal.Stamp(file);
                    s.Finish(now);
                    cache[file]=new Cache{Signature=stamp,Value=s,At=now}; all.Add(s);
                } catch(IOException) {}
            }
            return all;
        }
    }
}
