using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Obj=System.Collections.Generic.Dictionary<string,object>;
namespace ThreadKite
{
    internal static partial class Checks
    {
        static string area;
        static string FileAt(string name) {return Path.Combine(area,name);}
        static string Json(object value){return J.Serializer().Serialize(value);}
        static string Lines(string name,params object[] rows) {
            string path=FileAt(name);
            File.WriteAllLines(path,rows.Select(o=>Json(o)),new UTF8Encoding(false));
            return path;
        }
        static partial void More(string[] args) {
            area=Path.GetFullPath(Path.Combine("qa","fixture-"+Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(area);
            try {
                CheckSettings();CheckAppearanceOptions();CheckJournal();CheckAdapters();CheckSql();
                if(args.Contains("tray"))TrayTest();
            } finally {
                string parent=Path.GetFullPath("qa");
                if(String.Equals(Path.GetDirectoryName(area),parent,StringComparison.OrdinalIgnoreCase) && Path.GetFileName(area).StartsWith("fixture-") && (File.GetAttributes(area)&FileAttributes.ReparsePoint)==0)
                    Directory.Delete(area,true);
            }
        }
        static void CheckSettings() {
            var s=new Session("Codex","sample","C:\\Example","示例","title");
            s.Begin("old",J.Now,"initial");s.End("done",J.Now);
            var pref=Pref.Legacy(new Obj{{"alias","别名"},{"note","注释"},{"star",true},{"collected","old"}});
            Assert(pref.Star && pref.Alias=="别名" && pref.Note=="注释" && pref.PutAway(s),"legacy preference");
            s.Begin("new",J.Now,"again");Assert(!pref.PutAway(s),"resurface");
            s.Pending.Add(new Prompt{Key="1",Questions=new List<string>{"需要回复？"}});
            s.End("done",J.Now);var c=new Card(s,pref,0,false,"01");
            Assert(!c.CanCollect && c.Lane==0,"pending first");
            pref.Handled.Add("1");Assert(c.CanCollect && c.Lane==3,"mark processed");
            var db=new Storage(area);db.Load(false);
            Assert(db.State.Theme=="system","theme default");
            db.State.FontPercent=115;db.State.Theme="dark";db.State.Preferences[s.Key]=pref;db.State.For(s).Note="secret note 归档";
            Assert(db.Save(),"dpapi save");
            string file=FileAt("state.dpapi");
            Assert(!Encoding.UTF8.GetString(File.ReadAllBytes(file)).Contains("secret note"),"encrypted on disk");
            db.State.Sort="time";Assert(db.Save(),"atomic replace");
            var reload=new Storage(area);reload.Load(false);
            Assert(reload.State.FontPercent==115,"font setting persisted");
            Assert(reload.State.Theme=="dark" && reload.State.Sort=="time" && reload.State.For(s).Note=="secret note 归档" && reload.State.For(s).Star,"restored");
            File.WriteAllBytes(file,new byte[]{1,2,3});var locked=new Storage(area);locked.Load(false);
            Assert(locked.ReadError && !locked.Save() && File.ReadAllBytes(file).Length==3,"corrupt file protected");
            File.Delete(file);
            var demo=Reader.Sample(J.Now);var view=new View(new Options());view.Bind(demo);
            Assert(view.Scope().Count==9,"no imported history in home");
            Assert(View.Totals(view.Scope()).SequenceEqual(new[]{1,3,1,4}),"bucket totals");
            view.Opt.HideCompleted=true;Assert(view.Scope().Count==5,"open only");
            view.Select("all");Assert(view.Scope().Count==10,"history");
            view.Source="Codex";Assert(view.Scope().Count==5,"provider");
            view.Query="分页";Assert(view.Scope().Count==1,"query");
            view.Opt.Private=true;view.Bind(demo);Assert(view.Scope().Count==0,"private search");
            Assert(Words.Plain("API_KEY=abc123 user@example.test 13412345678").Split(new[]{"[已隐藏]"},StringSplitOptions.None).Length==4,"redaction");
            Assert(Words.Parts(J.Read("[{\"type\":\"reasoning\",\"text\":\"hidden\"},{\"type\":\"text\",\"text\":\"allowed\"}]"))=="allowed","visible message types");
            Assert(Words.Request("## Files\n[file](abc)\n## My request:\n测试")=="测试","request extraction");
            string doc=FileAt("readme.md");File.WriteAllText(doc,"private");
            Assert(FileRef.Safe(doc,area) && !FileRef.Safe(doc,FileAt("other")),"workspace only");
            Assert(!FileRef.Safe(FileAt("..\\readme.md"),area) && !FileRef.Safe("\\\\invalid\\a.md",area) && !FileRef.Safe(FileAt("a.exe"),area),"unsafe links");
            Assert(FileRef.Parse("[文档]("+doc.Replace('\\','/')+")",new[]{area}).Count()==1,"markdown links");
        }
        static void CheckJournal() {
            long at=J.Now-40000;
            var s=new Session("Codex","fake");s.Begin("t",at,"");
            var reader=new TurnReader(s,null,new string[0]){Current="t"};
            reader.Visible(new Obj{{"type","agentMessage"},{"id","ask"},{"questions",new[]{new Obj{{"title","第一问"}},new Obj{{"title","第二问"}}}}},at);
            reader.Visible(new Obj{{"type","agentMessage"},{"phase","commentary"},{"text","请确认普通进展不产生新问题"}},at+5);
            Assert(s.Pending.Count==2,"structured questions survive progress");
            reader.Visible(new Obj{{"type","agentMessage"},{"phase","analysis"},{"text","hidden"}},at+7);
            Assert(s.Log.Count==1,"exclude private phases");
            for(int i=0;i<2;i++) {
                var reply=Json(new[]{new{questionItemId=Json(new object[]{"request_user_input_async","ask",i}),answer="hidden"}});
                reader.Visible(new Obj{{"type","userMessage"},{"text","<send_user_message_question_reply>"+reply+"</send_user_message_question_reply>"}},at+10);
                Assert(s.Pending.Count==1-i && s.Goal=="","clear matched question");
            }
            reader.Visible(new Obj{{"type","agentMessage"},{"phase","final_answer"},{"text","请在原会话完成验证。"}},at+19);
            Assert(s.Pending.Count==1 && s.Pending[0].Soft,"possible followup");
            reader.Visible(new Obj{{"type","userMessage"},{"text","完成"}},at+23);
            Assert(s.Pending.Count==0 && s.AwaitingUpdate,"clear possible");
            string file=Lines("events.jsonl", new {type="event_msg",timestamp=at,payload=new {type="task_started",thread_id="fake",turn_id="t2"}},
                new {type="event_msg",timestamp=at+50,payload=new {type="item_completed",thread_id="fake",turn_id="t2",item=new{type="UserMessage",content=new[]{new{type="text",text="新问题"}}}}},
                new {type="event_msg",timestamp=at+100,payload=new {type="item_completed",thread_id="fake",turn_id="t2",item=new{type="AgentMessage",phase="commentary",text="新进展"}}},
                new {type="event_msg",timestamp=at+150,payload=new {type="task_complete",thread_id="other",turn_id="t2",last_agent_message="忽略"}},
                new {type="event_msg",timestamp=at+200,payload=new {type="task_complete",thread_id="fake",turn_id="t2",last_agent_message="新答复"}});
            File.AppendAllText(file,"{\"invalid");
            reader.Tail(file,0,false);
            Assert(s.Status=="done" && s.Goal=="新问题" && s.Body=="新答复" && s.Log.Count==2,"projection tail");
            Assert(s.Older.Count>0 && s.Turn==J.Digest(s.Key,"t2"),"turn transfer");
            s.Begin("t3",at+300,"task");s.Until=at+90000;s.Finish(at+1700);
            Assert(s.Status=="waiting","sleep");
            s.Begin("t4",at+400,"task");s.Finish(at+901000);Assert(s.Status=="quiet","stale");
            string folder=Path.Combine(area,"sessions","2026","11","01");Directory.CreateDirectory(folder);
            string id=Guid.NewGuid().ToString();
            Lines(Path.Combine(folder,"rollout-"+id+".jsonl"),new{type="session_meta",payload=new{id=id,cwd=area}},
                new{type="event_msg",timestamp=at,payload=new{type="task_started",turn_id="x"}},
                new{type="event_msg",timestamp=at+20,payload=new{type="user_message",message="task"}},
                new{type="event_msg",timestamp=at+100,payload=new{type="task_complete",last_agent_message="yes"}});
            var fallback=new Codex(area,null).Read(at+500,false);
            Assert(fallback.Count==1 && fallback[0].Body=="yes" && fallback[0].Status=="done","Codex file fallback");
        }
        static void CheckAdapters() {
            long at=J.Now-13000L;
            var ask=new {type="tool_use",name="AskUserQuestion",id="ask",input=new{questions=new[]{new{question="Continue?"}}}};
            string claude=Lines("claude.jsonl",
                new{type="user",timestamp=at,uuid="first",sessionId="cc",cwd=area,message=new{role="user",content="Write docs"}},
                new{type="assistant",timestamp=at+1,message=new{role="assistant",content=new object[]{new{type="thinking",text="hidden"},ask},stop_reason="tool_use"}},
                new{type="assistant",isSidechain=true,timestamp=at+2,message=new{role="assistant",content="hidden",stop_reason="end_turn"}});
            var s=Adapters.Claude(claude);
            Assert(s.Pending.Count==1 && s.Log.Count==0 && s.Goal=="Write docs","Claude question");
            File.AppendAllLines(claude,new[]{Json(new{type="user",timestamp=at+3,message=new{role="user",content=new[]{new{type="tool_result",tool_use_id="ask",content="secret"}}}}),
                Json(new{type="assistant",timestamp=at+4,message=new{role="assistant",content="done",stop_reason="end_turn"}})});
            s=Adapters.Claude(claude);Assert(s.Status=="done" && s.Pending.Count==0 && s.Log.Count==1 && s.Body=="done","Claude result");
            string gemini=Lines("gemini.jsonl",new {sessionId="gem",summary="Gemini task"},new{id="1",type="user",content="hello",timestamp=at},
                new{id="2",type="gemini",content=new object[]{new{thought=true,text="hidden"},new{text="old"}},timestamp=at+1},
                new{id="3",type="gemini",content="discard",timestamp=at+3},
                new Obj{{"$rewindTo","3"}},new Obj{{"$patch",new{id="2",content="kept"}}});
            s=Adapters.Gemini(gemini);Assert(s.Status=="answered" && s.Body=="kept" && s.Log.Count==1,"Gemini rewind and patch");
            var snapshot=Lines("gemini.json",new{sessionId="gm",messages=new object[]{new{id="u",type="user",timestamp=at,content="hi"},new{id="a",type="gemini",timestamp=at+1,content=new object[]{new{thought=true,text="hidden"},new{text="visible"}}}}});
            Assert(Adapters.Gemini(snapshot).Body=="visible","Gemini snapshot");
            string copilot=Lines("copilot.jsonl",new{type="session.start",timestamp=at,data=new{sessionId="cp",cwd=area}},
                new{type="user.message",id="u",timestamp=at,data=new{content="Test"}},
                new{type="assistant.message",agentId="other",timestamp=at+1,data=new{content="hidden"}},
                new{type="session.task_complete",timestamp=at+2,data=new{summary="succeeded"}});
            s=Adapters.Copilot(copilot);Assert(s.Status=="done" && s.Body=="succeeded" && s.Log.Count==1,"Copilot");
            string open=Lines("opencode.json",new{info=new{id="ses_abcde",title="Example",directory=area},messages=new object[]{
                new{info=new{role="user",time=new{created=at}},parts=new[]{new{type="text",text="title"}}},
                new{info=new{role="assistant",finish="stop",time=new{completed=at+2}},parts=new object[]{new{type="text",synthetic=true,text="hidden"},new{type="text",text="ok"}}}}});
            s=Adapters.OpenCode(open);Assert(s.Body=="ok" && s.Status=="done","OpenCode export");
            string feed=Lines("feed.jsonl",new{harness="BuildKit",id="build",turn="a",status="waiting",question="Run?",at=at},
                new{harness="BuildKit",id="build",turn="a",status="done",summary="ok",at=at+350},
                new{harness="BuildKit",id="build",turn="a",status="failed",summary="earlier",at=at+120},
                new{harness="Bad/Name",id="id",status="done",summary="skip",at=at+200});
            var custom=Adapters.Feed(feed);Assert(custom.Count==1 && custom[0].Status=="done" && custom[0].Pending.Count==0 && custom[0].Body=="ok","feed order");
        }
        [DllImport("winsqlite3.dll",ExactSpelling=true)]static extern int sqlite3_open_v2(byte[] name,out IntPtr db,int flags,IntPtr vfs);
        [DllImport("winsqlite3.dll",ExactSpelling=true)]static extern int sqlite3_exec(IntPtr db,byte[] sql,IntPtr callback,IntPtr arg,IntPtr err);
        [DllImport("winsqlite3.dll",ExactSpelling=true)]static extern int sqlite3_close(IntPtr db);
        // The test assembly alone can create a fresh synthetic database, isolated from every real data source.
        static void FixtureDb(string name,string sql) {
            string file=FileAt(name);
            Assert(!File.Exists(file) && Path.GetDirectoryName(file)==area,"new fixture only");
            IntPtr db;
            Assert(sqlite3_open_v2(Encoding.UTF8.GetBytes(file+"\0"),out db,6,IntPtr.Zero)==0,"create fixture");
            try {Assert(sqlite3_exec(db,Encoding.UTF8.GetBytes(sql+"\0"),IntPtr.Zero,IntPtr.Zero,IntPtr.Zero)==0,"fixture schema");}
            finally{sqlite3_close(db);}
        }
        static void CheckSql() {
            FixtureDb("state_50.sqlite",@"create table threads(id,name,cwd,project_id,archived,updated_at,source);create table thread_spawn_edges(parent_thread_id,child_thread_id);
                create table projects(id,name,position); create table project_roots(project_id,path);
                insert into projects values ('a','Project A',2);insert into project_roots values('a','C:\Work');
                insert into threads values('00000000-0000-0000-0000-000000000001','Main','C:\Work\sub',null,0,1800000000,'cli');
                insert into threads values('00000000-0000-0000-0000-000000000002','Child','C:\Work','a',0,1800000000,'cli');
                insert into threads values('00000000-0000-0000-0000-000000000003','Other','C:\Other',null,1,1800000000,'cli');
                insert into thread_spawn_edges values('00000000-0000-0000-0000-000000000001','00000000-0000-0000-0000-000000000002');");
            FixtureDb("thread_history_11.sqlite",@"create table thread_turns(thread_id,turn_id,status,started_at,completed_at,root_turn_id,rollout_ordinal);
                create table thread_items(thread_id,turn_id,item_type,item_json,created_at_ms,completed_at_ms,rollout_ordinal);
                insert into thread_turns values('00000000-0000-0000-0000-000000000001','t','inProgress',1800000000,null,null,2);
                insert into thread_turns values('00000000-0000-0000-0000-000000000002','sub','completed',1800000001,1800000003,'t',3);
                insert into thread_items values('00000000-0000-0000-0000-000000000001','t','agentMessage','{""type"":""agentMessage"",""text"":""Here""}',1800000001000,null,5);
                insert into thread_items values('00000000-0000-0000-0000-000000000001','t','sleep','{""durationMs"":120000}',1800000002000,null,6);");
            File.WriteAllText(FileAt("state_8.sqlite"),"");
            var snap=new Codex(area,null).Read(1800000004000L,true);
            Assert(snap.Count==1 && snap[0].Project=="Project A" && snap[0].Status=="waiting" && snap[0].Children.Count==1 && snap[0].Body=="Here","SQLite projection");
            using(var db=new Db(FileAt("state_50.sqlite"))) {
                bool refused=false;try{db.Rows("CREATE TABLE blocked (id)");}catch(IOException){refused=true;}
                Assert(refused && !db.Columns("blocked").Any(),"read only");
            }
            FixtureDb("open.sqlite",@"create table session(id,title,directory,time_updated,parent_id);create table message(id,time_created,session_id,data);create table part(id,message_id,data);
               insert into session values('ses_abcde','OpenCode','C:\Work',1800000000,null);
               insert into message values('a',1800000000,'ses_abcde','{""role"":""assistant"",""finish"":""stop""}');
               insert into part values('a','a','{""type"":""text"",""text"":""visible""}');");
            Assert(Adapters.OpenDatabase(FileAt("open.sqlite")).Single().Body=="visible","OpenCode SQLite");
        }
        static void TrayTest() {
            var app=Application.Current??new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            if(!app.Resources.MergedDictionaries.Any())Theme.Start();
            var storage=new Storage("");var board=new Board(storage,true,false);
            app.MainWindow=board;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
            var watch=Stopwatch.StartNew();
            int phase=0;
            timer.Tick+=delegate{
                Assert(!board.IsVisible && !board.IsActive,"hidden startup");
                if(watch.ElapsedMilliseconds>12000)throw new Exception("tray timeout");
                if(board.Model.Data.At==0)return;
                if(phase++==0)board.ChangeTheme("dark");
                else if(phase==2)board.ChangeTheme("light");
                else if(phase==3)board.ChangeTheme("system");
                else {
                    Assert(board.Model.Cards.Count==10,"background refresh");
                    Assert(Theme.Dark==Theme.SystemDark(),"Windows theme");
                    timer.Stop();board.ExitApp();
                }
            };
            board.Start(true);timer.Start();app.Run();
        }
    }
}
