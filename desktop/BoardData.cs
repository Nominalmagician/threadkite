using System;
using System.Collections.Generic;
using System.Linq;
namespace ThreadKite
{
    internal sealed class Card
    {
        public readonly Session S;
        public readonly Pref P;
        public readonly int Color;
        public readonly bool Private;
        public readonly string Number;
        public Card(Session session,Pref preference,int color,bool hide,string number) {
            S=session;P=preference;Color=color;Private=hide;Number=number;
        }
        public string Title {get{return Private?"会话 "+Number:J.First(P.Alias,S.Title);}}
        public string Project {get{return Private?"项目 "+(Color+1).ToString("00"):S.Project;}}
        public string Body {get{return Private?"内容已隐藏":Question!=null?Question.Questions[0]:S.Body;}}
        public string Source {get{return Private?"本机会话":S.Source;}}
        public Prompt Question {get{return S.Pending.FirstOrDefault(q=>!P.IsHandled(q));}}
        public string State {get{return Question==null?S.Status:Question.Soft?"soft":"reply";}}
        public int Lane {get{return Session.Lane(State);}}
        public bool Star {get{return P.Star || (S.NativePin && !P.Unpin);}}
        public bool Collected {get{return P.PutAway(S);}}
        public bool CanCollect {get{return S.Terminal && Question==null;}}
        public bool Unread {get{return P.Seen!=S.Revision && (P.Seen!="" || S.Unread);}}
        public string Ink {get{return Theme.Tone(State);}}
        public string Tag {get{return new[]{"Ready","Purple","Done","Wait","Pink","Gold","Grey"}[Color%7];}}
        public string Symbol {get{return new[]{"stack","cube","chart","code","mobile","folder","layers","music","monitor"}[Color%9];}}
        public string Status {get{return Session.StateLabel(State);}}
        public bool Matches(string query) {
            if(String.IsNullOrWhiteSpace(query))return true;
            string content=Title+" "+Project+" "+Source+" "+Status+" "+(Private?"":S.Title+" "+S.Goal+" "+Body+" "+P.Note+" "+String.Join(" ",S.Pending.Select(p=>p.Title)));
            return query.Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).All(q=>content.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);
        }
    }
    internal sealed class View
    {
        public readonly Options Opt;
        public string Page="home",Group="",Query="",Source="",Range="hour";
        public int Filter=-1;
        readonly Dictionary<string,int> numbers=new Dictionary<string,int>();
        readonly Dictionary<string,int> colors=new Dictionary<string,int>();
        public List<Card> Cards=new List<Card>();
        public Snapshot Data=new Snapshot{At=0};
        public View(Options options) { Opt=options; if(Opt.Reviewed>0) Range="last"; }
        public void Bind(Snapshot snap) {
            Data=snap;
            foreach(var s in snap.Tasks.OrderBy(x=>x.ProjectOrder).ThenBy(x=>x.Project)) {
                if(!colors.ContainsKey(s.Group))colors[s.Group]=colors.Count;
                if(!numbers.ContainsKey(s.Key))numbers[s.Key]=numbers.Count+1;
            }
            Cards=snap.Tasks.Select(s=>new Card(s,Opt.For(s),colors[s.Group],Opt.Private,numbers[s.Key].ToString("00"))).ToList();
            if(!Cards.Any(x=>x.S.Source==Source))Source="";
            if(Page=="project" && !Cards.Any(x=>x.S.Group==Group))Page="home";
        }
        public void Select(string page,string group="") {
            Page=page;Group=group;Filter=-1;Query="";
            if(page=="project")Source="";
        }
        public string Title {
            get {
                switch(Page) {
                    case "review":return "进展回顾"; case "star":return "星标关注";case "saved":return "已收好";
                    case "all":return "全部会话"; case "settings":return "设置";
                    case "project":var match=Cards.FirstOrDefault(x=>x.S.Group==Group);return match==null?"项目":match.Project;
                    default:return "任务总览";
                }
            }
        }
        public long Since {
            get {
                switch(Range) {
                    case "last":return Opt.Reviewed>0?Opt.Reviewed:J.Now-3600000L;
                    case "today":return new DateTimeOffset(DateTime.Today).ToUnixTimeMilliseconds();
                    case "week":return J.Now-604800000L;
                    default:return J.Now-3600000L;
                }
            }
        }
        public bool InPage(Card c,string page) {
            switch(page) {
                case "review":return c.S.EventTime>=Since && c.S.Status!="history";
                case "saved":return c.Collected;
                case "star":return c.Star;
                case "all":return true;
                case "project":return c.S.Group==Group;
                case "home":return !c.Collected && c.S.Status!="history" && (!Opt.HideCompleted || c.Lane!=3);
                default:return false;
            }
        }
        public List<Card> Scope() {
            return Cards.Where(c=>InPage(c,Page) && (Source=="" || Source==c.S.Source) && c.Matches(Query)).ToList();
        }
        public List<Card> Sorted(IEnumerable<Card> cards) {
            var filtered=cards.Where(c=>Filter<0 || c.Lane==Filter);
            if(Opt.Sort=="time" || Page=="review")return filtered.OrderByDescending(c=>c.S.EventTime).ToList();
            if(Opt.Sort=="project")return filtered.OrderBy(c=>c.Project).ThenByDescending(c=>c.S.Activity).ToList();
            return filtered.OrderBy(c=>c.Lane==0?0:c.Star?1:c.Lane==1?2:c.Lane==2?3:c.S.Status=="history"?6:5)
                 .ThenByDescending(c=>c.Unread).ThenByDescending(c=>c.S.Activity).ToList();
        }
        public static int[] Totals(IEnumerable<Card> cards) {
            var result=new int[4];foreach(var c in cards)result[c.Lane]++;return result;
        }
        public static string LaneTitle(int lane) {
            return new[]{"待回复","进行中","需跟进","已有结果"}[lane];
        }
        public static string LaneColor(int lane) {
            return new[]{"Danger","Ready","Wait","Done"}[lane];
        }
        public static string LaneIcon(int lane) {
            return new[]{"chat","run","alert","check"}[lane];
        }
    }
}
