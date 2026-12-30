using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using U=ThreadKite.UI;
namespace ThreadKite
{
    internal sealed partial class Board
    {
        readonly Dictionary<int,double> laneOffsets=new Dictionary<int,double>();
        readonly List<ScrollViewer> lanes=new List<ScrollViewer>();
        int limit=72;
        void DrawResults(bool keep) {
            if(workspace==null || Model.Page=="settings" || Mini)return;
            double pos=keep && scroll!=null?scroll.VerticalOffset:0;
            if(keep)for(int i=0;i<lanes.Count;i++)laneOffsets[i]=lanes[i].VerticalOffset;
            else {laneOffsets.Clear();limit=72;}
            lanes.Clear();scroll=null;
            workspace.Children.Clear();
            var scope=Model.Scope();var items=Model.Sorted(scope);
            bool review=Model.Page=="review";
            var grid=workspace.Add(U.Grid("","a a *"));
            if(review)grid.Add(ReviewBar());
            else grid.Add(Summary(View.Totals(scope)));
            grid.Add(FilterBar(items.Count),0,1);
            if(Model.Data.At==0 || items.Count==0) {
                grid.Add(Empty(),0,2);return;
            }
            string layout=review?"list":Opt.Layout;
            if(layout=="board" && Model.Filter==-1 && BoardFits) {
                grid.Add(Columns(items),0,2);
            } else {
                bool list=layout=="list";
                var rendered=items.Take(limit).ToList();
                if(list && review)rendered=rendered.OrderByDescending(c=>c.S.EventTime).ToList();
                int count=list?1:CardColumns;
                int n=(rendered.Count+count-1)/count;
                var matrix=U.Grid(String.Join(" ",Enumerable.Repeat("*",count)),String.Join(" ",Enumerable.Repeat("a",n)));
                for(int index=0;index<rendered.Count;index++) {
                    int column=index%count;
                    var c=rendered[index];
                    var element=list?ListItem(c):CardItem(c,MainWidth/count,false);
                    matrix.Add(element.Space(column==0?0:4,0,column==count-1?0:4,index/count==n-1?0:list?6:high<690?5:8),column,index/count);
                }
                var stack=U.V(matrix);
                if(rendered.Count<items.Count)
                    stack.Add(U.ActionButton("显示更多  ·  剩余 "+(items.Count-rendered.Count),"down",()=>{limit+=72;DrawResults(true);}).Space(0,5,0,16));
                matrix.Margin=U.M(0,0,0,0);
                scroll=grid.Add(U.Scroll(stack).Space(0,0,-11,0),0,2);
                stack.Margin=U.M(0,0,11,7);scroll.ScrollToVerticalOffset(pos);
            }
        }
        bool BoardFits { get {return MainWidth>=Math.Max(672,720*U.TextScale);} }
        int CardColumns {
            get {
                double target=231*Math.Max(.895,U.TextScale);
                return Math.Min(7,Math.Max(1,(int)((MainWidth-1)/target)));
            }
        }
        double CardHeight { get {return Math.Ceiling((high<690?100:110)*U.TextScale)+8;} }
        FrameworkElement Summary(int[] totals) {
            double h=BannerHeight;
            var banner=U.Grid();banner.Height=h;banner.Name="OverviewStrip";
            double space=MainWidth-10;
            bool shortLabels=space<470*U.TextScale;
            double desiredArt=space-4*Math.Max(119*U.TextScale,121);
            double art=desiredArt>=120?Math.Min(h*4.45,Math.Min(desiredArt,space*.268)):0;
            if(art>0) {
                var scene=banner.Add(new Scenery(Theme.Dark,8,true));
                scene.HorizontalAlignment=HorizontalAlignment.Right;scene.Width=art;
            }
            var metrics=banner.Add(U.Grid("* * * *").Space(4,3,art>0?art-14:4,3));
            int k=0;
            foreach(int lane in new[]{1,0,2,3}) {
                int choose=lane;bool selected=Model.Filter==lane;string name=View.LaneTitle(lane);
                string color=View.LaneColor(lane);
                var group=U.H();
                if(!shortLabels)group.Add(U.Icon(View.LaneIcon(lane),color,Math.Max(14,U.Type(15.5))).Space(0,0,6));
                group.Add(U.Text(shortLabels?new[]{"待回复","进行中","需跟进","有结果"}[lane]:name,shortLabels?11.5:12.5,selected?color:"Body",selected));
                var number=group.Add(U.Text(totals[lane].ToString(),shortLabels?15.6:18.3,selected?color:"Ink",true).Space(shortLabels?5:10,0,0,1));
                number.FontFamily=U.TitleFont;number.FontWeight=FontWeights.SemiBold;
                var btn=U.Btn(group,()=>{Model.Filter=Model.Filter==choose?-1:choose;DrawResults(false);},selected?"取消筛选":"筛选"+name+"的会话",selected?color+"Bg":"Transparent",6);
                metrics.Add(btn.Space(3,1,3,1),k);
                if(k>0) {
                    var rule=metrics.Add(U.Line(true,"Line").Space(0,9,0,9),k);
                    rule.HorizontalAlignment=HorizontalAlignment.Left;
                }
                k++;
            }
            return U.Box(banner,"Panel",9,"Line");
        }
        FrameworkElement FilterBar(int n) {
            var row=U.Grid("a * a");row.Height=Math.Max(high<690?39:44,Math.Ceiling(35*U.TextScale));
            var left=row.Add(U.H());
            left.Add(U.Text(Model.Filter<0?"会话":View.LaneTitle(Model.Filter),14,"Ink",true));
            left.Add(U.Badge(n.ToString()).Space(8));
            if(Model.Filter>=0)left.Add(U.Tool("close","取消状态筛选",()=>{Model.Filter=-1;DrawResults(false);},"Muted",false,13,22,24).Space(3));
            var right=row.Add(U.H(),2);
            var sources=Model.Cards.Select(c=>c.S.Source).Distinct().OrderBy(x=>x).ToList();
            if(sources.Count>1 && !Opt.Private) {
                var list=new List<KeyValuePair<string,string>>{Pair("","全部来源")};list.AddRange(sources.Select(x=>Pair(x,x)));
                right.Add(Choice("",J.First(Model.Source,"全部来源"),list,Model.Source,x=>{Model.Source=x;DrawResults(false);}).Space(0,0,5));
            }
            if(Model.Page!="review") {
                var sort=new List<KeyValuePair<string,string>>{Pair("smart","智能排序"),Pair("time","最近更新"),Pair("project","按项目")};
                right.Add(Choice(IsSmall?"":"sort",J.First(sort.FirstOrDefault(k=>k.Key==Opt.Sort).Value,"智能排序"),sort,Opt.Sort,x=>{Opt.Sort=x;Save();DrawResults(false);}).Space(0,0,8));
                var toggles=U.H();
                bool allowBoard=BoardFits && Model.Filter==-1;
                foreach(var item in new[]{Pair("cards","卡片视图"),Pair("list","列表视图"),Pair("board","分栏看板")}) {
                    if(item.Key=="board" && !allowBoard)continue;
                    string id=item.Key;
                    toggles.Add(U.Tool(id=="cards"?"grid":id,item.Value,()=>{Opt.Layout=id;Save();DrawResults(false);},"Muted",Opt.Layout==id || (!allowBoard && Opt.Layout=="board" && id=="cards"),15,31,25));
                }
                right.Add(U.Box(toggles,"Panel",8,"Line",3).Middle());
            } else right.Add(U.Text("按消息时间排序",12,"Muted").Space(5));
            return row;
        }
        FrameworkElement Columns(List<Card> items) {
            var grid=U.Grid("* * *"); grid.Margin=U.M(0,0,0,12);
            for(int index=0;index<3;index++) {
                int col=index;
                var chosen=items.Where(c=>col==0?c.Lane==1:col==1?c.Lane==0 || c.Lane==2:c.Lane==3).ToList();
                string tone=new[]{"Ready","Wait","Done"}[index];
                var panel=U.Grid("","41 *");
                var wrap=grid.Add(U.Box(panel,"Rail",12).Space(col==0?0:5,0,col==2?0:5),index);
                wrap.Padding=U.M(8,0,5,4);
                var head=panel.Add(U.Grid("a * a").Space(5,0,9));
                head.Add(U.Dot(tone,7));head.Add(U.Text(new[]{"进行中","待处理","已有结果"}[index],13,tone,true).Space(7),1);
                head.Add(U.Badge(chosen.Count.ToString(),tone,"Panel"),2);
                var stack=U.V().Space(0,0,3);
                foreach(var c in chosen.Take(limit))stack.Add(CardItem(c,MainWidth/3-28,true).Space(0,0,0,9));
                if(chosen.Count==0)stack.Add(U.Text("暂无会话",12,"Muted").Space(10,16,0,12));
                if(chosen.Count>limit)stack.Add(U.ActionButton("显示更多","down",()=>{limit+=72;DrawResults(true);}));
                var lane=panel.Add(U.Scroll(stack),0,1);
                lanes.Add(lane);
                if(laneOffsets.ContainsKey(index))lane.ScrollToVerticalOffset(laneOffsets[index]);
            }
            return grid;
        }
        FrameworkElement Empty() {
            bool pending=Model.Data.At==0,blank=Model.Cards.Count==0;
            string heading=pending?"正在读取本机会话":blank?Model.Data.Problem?"读取会话失败":"尚未发现会话":
                Model.Filter!=-1 || Model.Source!="" || Model.Query!=""?"没有符合条件的会话":
                Model.Page=="review"?"此时段没有新进展":Model.Page=="star"?"尚无星标会话":Model.Page=="saved"?"没有收好的会话":"当前视图没有会话";
            string help=pending?"首次读取可能需要几秒钟。":blank?"请检查本机的数据来源，或稍后刷新。":Model.Page=="star"?"点击会话右上角的星标即可添加。":
                Model.Page=="review"?"选择其他时间范围查看会话更新。":"可以更改筛选条件，或查看全部会话。";
            var mark=U.Box(U.Icon(pending?"refresh":blank?"folder":"stack","Accent",24),"Active",14, null,13);mark.HorizontalAlignment=HorizontalAlignment.Center;
            var stack=U.V(mark,U.Text(heading,16,"Ink",true).Space(0,14),U.Text(help,12.5,"Muted").Space(0,7));
            if(!pending) {
                var b=U.ActionButton(blank?"刷新":"查看全部会话",blank?"refresh":"stack",()=>{if(blank)Refresh(true);else{Model.Source="";Navigate("all");}});
                stack.Add(b.Space(0,16));
            }
            stack.VerticalAlignment=VerticalAlignment.Center; stack.HorizontalAlignment=HorizontalAlignment.Center;
            foreach(FrameworkElement el in stack.Children)el.HorizontalAlignment=HorizontalAlignment.Center;
            return stack.Space(0,0,0,12);
        }
        FrameworkElement ProjectTag(Card c,double max) {
            var label=U.Text(c.Project,11.1,c.Tag,true);label.MaxWidth=Math.Max(26,max-27);
            var wrapper=U.Box(U.H(U.Icon(c.Symbol,c.Tag,12),label.Space(4)),c.Tag+"Bg",5);wrapper.Padding=U.M(6,1,6,1);
            wrapper.HorizontalAlignment=HorizontalAlignment.Left;wrapper.VerticalAlignment=VerticalAlignment.Center;
            if(c.Project.Length*12>max-32)wrapper.Tip(c.Project);return wrapper;
        }
        FrameworkElement StatusMark(Card c,double size=12.1) {
            return U.H(U.Icon(Theme.StateIcon(c.State),c.Ink,size+2),U.Text(c.Status,size,c.Ink,true).Space(5));
        }
        Button StarButton(Card c) {
            var button=U.Btn(U.Icon("star",c.Star?"Gold":"Dim",14.7,c.Star),()=>{
                bool star=!c.Star;c.P.Star=star;c.P.Unpin=!star;
                Save(); RedrawCards();
            },c.Star?"取消星标":"添加星标","Transparent",6,26,26);
            return button;
        }
        void RedrawCards() {
            UpdateTray();
            if(Mini)DrawMini(true);
            else {DrawNavigation();DrawResults(true);if(selected!="")DrawDetails(true);}
        }
        FrameworkElement ItemButton(Card c,FrameworkElement child,bool list,bool narrow) {
            var host=U.Grid();
            var button=host.Add(U.Btn(child,()=>Open(c),"","Panel",list?9:10));
            button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            button.VerticalContentAlignment=VerticalAlignment.Stretch;
            button.BorderBrush=U.B("Line");button.BorderThickness=new Thickness(1);
            button.MouseEnter+=delegate{button.BorderBrush=U.B("Accent");};
            button.MouseLeave+=delegate{button.BorderBrush=U.B("Line");};
            AutomationProperties.SetName(button,c.Title+"，"+c.Status);
            var star=host.Add(StarButton(c).Space(0,list?0:Math.Max(3,Math.Floor((22*U.TextScale-26)/2)+6),list?31:narrow?4:6,0));star.HorizontalAlignment=HorizontalAlignment.Right;
            star.VerticalAlignment=list?VerticalAlignment.Center:VerticalAlignment.Top;
            return host;
        }
        FrameworkElement CardItem(Card c,double width,bool compact) {
            bool narrow=width<259*U.TextScale || compact;
            int pad=narrow?10:12;
            bool shortCard=high<690;
            string rows=Math.Ceiling((shortCard?20:22)*U.TextScale)+" "+Math.Ceiling((shortCard?21:23)*U.TextScale)+" * 1 "+Math.Ceiling((shortCard?21:25)*U.TextScale);
            var panel=U.Grid("",rows);
            panel.Name="CompactCard";
            panel.Height=CardHeight-8;
            panel.Margin=U.M(pad,6,pad,2);
            var meta=panel.Add(U.Grid("* a").Space(0,0,20));
            double maxTag=width-2*pad-35-64*U.TextScale;
            meta.Add(ProjectTag(c,maxTag));
            meta.Add(U.Text(Words.Age(c.S.Activity,J.Now),10.9,"Muted").Space(4,0,2),1);
            var title=panel.Add(U.Grid("a * a"),0,1);
            if(c.Unread)title.Add(U.Dot("Ready",5.5).Space(0,0,6));
            title.Add(U.Text(c.Title,narrow?13.4:13.9,"Ink",true),1);
            if(c.Title.Length*U.Type(13.4)>width-2*pad)title.Tip(c.Title);
            if(c.Collected)title.Add(U.Icon("archive","Muted",13).Space(4),2);
            var excerpt=U.Para(c.Body,12.1,c.Question!=null?"Ink":"Body",2,shortCard?16:17);
            panel.Add(excerpt,0,2);
            panel.Add(U.Line(false,"Rule"),0,3);
            var footer=panel.Add(U.Grid("a * a a"),0,4);
            footer.Add(StatusMark(c,11.2));
            footer.Add(U.Text(c.Source,11.1,"Muted").Space(7,0,3),1);
            var flags=footer.Add(U.H(),2);
            double room=width/U.TextScale;
            if(!Opt.Private) {
                if(c.P.Note!="" && room>222)flags.Add(U.Icon("note","Muted",12.5).Space(0,0,5));
                if(c.S.Children.Count!=0 && room>207)
                    flags.Add(U.H(U.Icon("children","Muted",13),U.Text(c.S.Children.Count(e=>e.Kind=="done")+"/"+c.S.Children.Count,10.7,"Muted").Space(3)).Space(0,0,4));
                else if(c.S.Files.Count>0 && room>217)flags.Add(U.H(U.Icon("folder","Muted",12),U.Text(c.S.Files.Count.ToString(),10.7,"Muted").Space(3)).Space(0,0,5));
            }
            if(room>243 || flags.Children.Count==0)footer.Add(U.Icon("arrow","Muted",14),3);
            return ItemButton(c,panel,false,narrow);
        }
        FrameworkElement ListItem(Card c) {
            bool review=Model.Page=="review";
            bool simple=MainWidth<565*U.TextScale;
            var grid=U.Grid(simple?"a * a 44":IsSmall?"104 * 80 80 44":"144 * 94 96 50","a a");grid.Margin=U.M(12,8,12,8);
            var marker=grid.Add(ProjectTag(c,simple?112:IsSmall?98:135));Grid.SetRowSpan(marker,2);marker.Margin=U.M(0,0,6);
            var heading=grid.Add(U.Grid("a *"),1);if(c.Unread)heading.Add(U.Dot("Ready",6).Space(0,0,6));
            heading.Add(U.Text(c.Title,14,"Ink",true).Space(0,0,9),1);
            grid.Add(U.Text(c.Body,12.4,"Body").Space(0,4,12),1,1);
            grid.Add(StatusMark(c),2);if(!simple)grid.Add(U.Text(c.Source,11.5,"Muted").Space(0,4,4),2,1);
            var time=grid.Add(U.Text(review?Words.Date(c.S.EventTime):Words.Age(c.S.Activity,J.Now),11.5,"Muted"),simple?2:3,simple?1:0);
            if(!simple)Grid.SetRowSpan(time,2);else time.Margin=U.M(0,4);
            var arrow=grid.Add(U.Icon("right","Muted",14),simple?3:4);arrow.HorizontalAlignment=HorizontalAlignment.Right;Grid.SetRowSpan(arrow,2);
            return ItemButton(c,grid,true,false);
        }
        FrameworkElement ReviewBar() {
            bool wrap=MainWidth<560*U.TextScale;
            var grid=U.Grid(wrap?"*":"* a",wrap?"a a a":"a a");
            var options=grid.Add(U.H());
            foreach(var range in new[]{Pair("hour","最近一小时"),Pair("today","今天"),Pair("week","近七天"),Pair("last","上次查看后")}) {
                string id=range.Key; bool active=Model.Range==id;
                var btn=options.Add(U.Btn(U.Text(range.Value,12.3,active?"Accent":"Body",active),()=>{Model.Range=id;DrawNavigation();DrawResults(false);},"",active?"Active":"Transparent",6,0,30));
                btn.Padding=U.M(IsSmall?6:10,0,IsSmall?6:10);btn.IsEnabled=id!="last" || Opt.Reviewed>0;
            }
            grid.Add(U.Text(Opt.Reviewed==0?"记录查看时间后，可筛选该时间之后的更新。":"上次查看时间  "+Words.Date(Opt.Reviewed),12,"Muted").Space(7,7),0,1);
            var mark=grid.Add(U.ActionButton("记录查看时间","check",()=>{
                Opt.Reviewed=J.Now; Save();DrawNavigation();DrawResults(false);Flash("已记录查看时间");
            }),wrap?0:1,wrap?2:0);
            if(wrap){mark.HorizontalAlignment=HorizontalAlignment.Left;mark.Margin=U.M(6,8);}else Grid.SetRowSpan(mark,2);
            return U.Box(grid,"Panel",10,"Line",IsSmall?9:14);
        }
    }
}
