using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace ThreadKite
{
    internal sealed class Reader
    {
        readonly Codex codex;
        readonly long demoAt;
        readonly string user, data;
        readonly HashSet<string> enabled;
        readonly Dictionary<string,Tuple<string,List<Session>>> memo=new Dictionary<string,Tuple<string,List<Session>>>();
        readonly Dictionary<string,List<Session>> previous=new Dictionary<string,List<Session>>();
        public Reader(bool demo,Storage storage) {
            if(demo) { demoAt=J.Now;return; }
            user=J.Home; data=J.Env("THREADKITE_HOME",Path.Combine(user,".threadkite"));
            enabled=new HashSet<string>(J.Env("THREADKITE_SOURCES","codex,claude,gemini,copilot,opencode,feed").ToLowerInvariant().Split(',').Select(x=>x.Trim()));
            codex=new Codex(J.Env("CODEX_HOME",Path.Combine(user,".codex")),storage.Catalog());
        }
        List<Session> Cached(string file,bool force,Func<string,List<Session>> parse,bool sqlite=false) {
            if(!Journal.Regular(file))return new List<Session>();
            string stamp=Journal.Fingerprint(file)+(sqlite?Journal.Fingerprint(file+"-wal"):"");
            Tuple<string,List<Session>> prior;
            if(!force && memo.TryGetValue(file,out prior) && stamp==prior.Item1 &&
                !prior.Item2.Any(x=>x!=null && x.Status=="running" && J.Now-x.Activity>=900000L)) return prior.Item2;
            var result=parse(file).Where(x=>x!=null).ToList();
            foreach(var s in result)s.Finish(J.Now);
            memo[file]=Tuple.Create(stamp,result);return result;
        }
        List<Session> FromFiles(IEnumerable<string> files,Func<string,Session> parse,bool force,Snapshot snap,string label) {
            var result=new List<Session>();
            foreach(var file in Journal.Recent(files)) {
                try {result.AddRange(Cached(file,force,f=>new List<Session>{parse(f)}));}
                catch(Exception) { if(!snap.Warnings.Contains(label))snap.Warnings.Add(label); }
            }
            return result;
        }
        void Add(Snapshot snap,string key,string label,Func<List<Session>> read) {
            if(!enabled.Contains(key))return;
            List<Session> list;
            try { list=read();previous[key]=list; }
            catch(Exception) {
                snap.Warnings.Add(label);
                if(!previous.TryGetValue(key,out list)) list=new List<Session>();
            }
            snap.Tasks.AddRange(list);
        }
        public Snapshot Read(bool force) {
            if(demoAt!=0)return Sample(demoAt);
            var sw=Stopwatch.StartNew();
            var snap=new Snapshot();
            if(memo.Count>800) memo.Clear();
            Add(snap,"codex","Codex",()=>codex.Read(snap.At,force));
            Add(snap,"claude","Claude Code",()=>FromFiles(
                Journal.Dirs(Path.Combine(J.Env("CLAUDE_CONFIG_DIR",Path.Combine(user,".claude")),"projects"))
                .SelectMany(x=>Journal.Files(x,"*.jsonl")).Where(p=>!Path.GetFileName(p).StartsWith("agent-")),Adapters.Claude,force,snap,"Claude Code"));
            Add(snap,"gemini","Gemini CLI",()=>FromFiles(
                Journal.Dirs(Path.Combine(J.Env("THREADKITE_GEMINI_HOME",Path.Combine(user,".gemini")),"tmp"))
                .SelectMany(x=>Journal.Files(Path.Combine(x,"chats"),"session-*.json*")).Where(p=>p.EndsWith(".json")||p.EndsWith(".jsonl")),Adapters.Gemini,force,snap,"Gemini CLI"));
            Add(snap,"copilot","Copilot CLI",()=>FromFiles(
                Journal.Dirs(Path.Combine(J.Env("COPILOT_HOME",Path.Combine(user,".copilot")),"session-state"))
                .SelectMany(x=>Journal.Files(x,"events.jsonl")),Adapters.Copilot,force,snap,"Copilot CLI"));
            Add(snap,"opencode","OpenCode",()=>{
                var result=FromFiles(Journal.Files(J.Env("THREADKITE_OPENCODE_DIR",Path.Combine(data,"opencode")),"*.json"),Adapters.OpenCode,force,snap,"OpenCode");
                string db=Environment.GetEnvironmentVariable("THREADKITE_OPENCODE_DB");
                if(!String.IsNullOrEmpty(db)) {
                    try {if(!Journal.Regular(db))throw new FileNotFoundException();result.AddRange(Cached(db,force,Adapters.OpenDatabase,true));}
                    catch(Exception){snap.Warnings.Add("OpenCode SQLite");}
                }
                return result;
            });
            Add(snap,"feed","自定义事件",()=>Cached(J.Env("THREADKITE_FEED",Path.Combine(data,"events.jsonl")),force,Adapters.Feed));
            snap.Tasks=snap.Tasks.GroupBy(x=>x.Key).Select(g=>g.OrderByDescending(x=>x.Activity).First()).ToList();
            snap.Problem=snap.Warnings.Count>0;
            snap.ReadMs=(int)sw.ElapsedMilliseconds;return snap;
        }
        public static Snapshot Sample(long epoch) {
            var snap=new Snapshot();int counter=0;
            Action<string,string,string,string,string,int> task=(source,project,title,status,body,minute)=>{
                long at=epoch-minute*60000L;
                var s=new Session(source,"sample-"+(++counter),"",project,title);
                s.Group=J.Digest("demo",project);s.ProjectOrder=counter;
                s.Begin("demo",at-1980000,title);
                s.Say(body,at,status=="done"?"result":"update");
                if(status=="reply") {
                    s.Ask("confirm",at,new[]{body});s.NativePin=true;s.Status="running";
                }
                else if(status=="done" || status=="failed" || status=="interrupted")s.End(status,at);
                else s.Status=status;
                snap.Tasks.Add(s);
            };
            task("Claude Code","极光工作台","统一导出报表的日期格式","reply","导出文件的日期格式使用 2026-12-30 还是 2026/12/30？",1);
            task("Codex","云杉设计系统","适配桌面端深色主题","running","已更新基础色板，正在检查弹窗、表格和输入框的对比度。",0);
            task("Codex","极光工作台","订单列表分页性能优化","running","已完成索引调整，正在对比不同数据量下的查询耗时。",2);
            task("Gemini CLI","数据分析","生成本周渠道数据报告","running","已合并 4 个渠道的日活数据，正在计算环比变化。",4);
            task("OpenCode","移动客户端","离线缓存同步逻辑","failed","同步测试未通过，离线编辑后出现了版本冲突。",7);
            task("Codex","接口服务","补充账户模块集成测试","done","新增 18 项测试，覆盖登录、找回密码和账户锁定流程。全部通过。",10);
            task("Copilot CLI","云杉设计系统","整理图标组件用法","done","组件示例和参数表已补齐，可在组件库中查看。",18);
            task("Codex","移动客户端","优化首屏图片加载","done","完成首屏资源压缩，初始加载体积降低了 28%。",24);
            task("Claude Code","接口服务","梳理接口兼容范围","done","已输出版本差异清单和升级说明。",59);
            task("Codex","数据分析","归档季度分析结果","history","上季度的渠道明细与统计摘要。",11500);
            var first=snap.Tasks[0];first.Goal="统一报表、列表页和 CSV 文件中的日期格式，保留原有时区。";
            first.Log.Clear();first.Log.Add(new Entry("update","已确认列表页的日期格式。导出模块可复用现有的格式化函数。",epoch-300000));
            first.Log.Add(new Entry("update","已定位导出模块，正在核对日期列的格式定义。",epoch-1680000));
            first.Children.Add(new Entry("done","已确认不同区域设置下的默认输出格式。",epoch-480000){Name="兼容性检查"});
            first.Older.Add(new Entry("done","已补齐导出模块的测试数据。",epoch-8900000));
            snap.Tasks[1].Children.Add(new Entry("running","正在核对颜色对比度。",epoch-64000){Name="可访问性检查"});
            snap.Tasks[1].Children.Add(new Entry("done","已完成颜色映射。",epoch-76800){Name="色板"});
            snap.Tasks[2].Unread=true;
            return snap;
        }
    }
}
