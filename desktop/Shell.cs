using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Automation;
using U=ThreadKite.UI;
namespace ThreadKite
{
    internal sealed partial class Board
    {
        double SideWidth {get{return (wide<920?153:wide>=1220?179:168)+Math.Max(0,Math.Round((U.TextScale-1)*(wide<920?44:70)));}}
        double Gutter {get{return wide<920?12:wide>=1220?20:16;}}
        double FrameInset {get{return !Testing && WindowState==WindowState.Maximized?14:0;}}
        double MainWidth {get{return Math.Max(360,wide-FrameInset-SideWidth-Gutter*2);}}
        double HeaderHeight {get{return Math.Max(high<690?43:49,Math.Ceiling(42*U.TextScale));}}
        double FilterHeight {get{return Math.Max(high<690?39:44,Math.Ceiling(35*U.TextScale));}}
        double CardViewportHeight {get{return high-FrameInset-36-HeaderHeight-BannerHeight-FilterHeight;}}
        double BannerHeight {
            get {
                double h=high<650?51:high<690?56:high<740?59:high<850?63:66;
                return Math.Max(Math.Ceiling(41*U.TextScale),Math.Min(h,Math.Floor(MainWidth/10.5)));
            }
        }
        bool IsSmall {get{return MainWidth<680*Math.Max(.92,U.TextScale);}}
        internal void ReleaseVisuals() {
            ClearFlash();Content=null;lanes.Clear();laneOffsets.Clear();
            root=null;layer=null;popup=null;content=null;sidebar=null;workspace=null;
            scroll=null;navScroll=null;detailScroll=null;search=null;sync=null;dot=null;note=null;alias=null;
        }
        void DrawWindow(bool keep) {
            if(disposed)return;
            double pos=keep && scroll!=null?scroll.VerticalOffset:0,nav=keep && navScroll!=null?navScroll.VerticalOffset:0,details=keep && detailScroll!=null?detailScroll.VerticalOffset:0;
            double[] laneScrolls=lanes.Select(l=>l.VerticalOffset).ToArray();
            int focus=note!=null&&note.IsKeyboardFocusWithin?1:alias!=null&&alias.IsKeyboardFocusWithin?2:search!=null&&search.IsKeyboardFocusWithin?3:0;
            var input=focus==1?note:focus==2?alias:search;
            int cursor=input!=null?input.CaretIndex:0;
            ReleaseVisuals();
            root=U.Grid("","36 *");
            root.Background=U.B("Base");
            if(FrameInset>0)root.Margin=new Thickness(FrameInset/2);
            root.Add(Bar());
            Content=root;
            if(Mini) DrawMini(false);
            else {
                DrawMainBody();
                if(selected!="") DrawDetails(false);
                AttachEditor();
            }
            if(keep) {
                if(scroll!=null)scroll.ScrollToVerticalOffset(pos);
                for(int i=0;i<Math.Min(lanes.Count,laneScrolls.Length);i++)lanes[i].ScrollToVerticalOffset(laneScrolls[i]);
                if(navScroll!=null)navScroll.ScrollToVerticalOffset(nav);
                if(detailScroll!=null)detailScroll.ScrollToVerticalOffset(details);
                input=focus==1?note:focus==2?alias:focus==3?search:null;
                if(input!=null && !Testing && IsActive) {input.Focus();input.CaretIndex=Math.Min(cursor,input.Text.Length);}
            }
            UpdateSync();
            if(Store.ReadError)Flash("本机设置解密失败，原文件已保留");
        }
        void DrawMainBody() {
            var split=root.Add(U.Grid(SideWidth.ToString()+" *"),0,1);
            sidebar=split.Add(U.Grid());
            content=split.Add(U.Grid(),1);content.Margin=U.M(Gutter,0,Gutter,0);
            DrawNavigation(); DrawPage(false);
        }
        FrameworkElement Bar() {
            var grid=U.Grid("* a");grid.Background=U.B("Side");
            var brand=U.H(U.LogoAt(19),U.Text("纸鸢看板",12.8,"Ink",true).Space(8),!Mini?U.Text("ThreadKite",11.6,"Muted").Space(7):null);
            if((Demo || Program.Preview) && (!Mini || U.TextScale<=1.15))brand.Add(U.Badge(Demo?"演示":"预览","Wait","WaitBg",10.5).Space(8));
            grid.Add(brand.Space(Mini?12:16));
            var tools=grid.Add(U.H(),1);
            WindowChrome.SetIsHitTestVisibleInChrome(tools,true);
            if(Mini) {
                tools.Add(U.Tool("pin",Opt.MiniTop?"取消置顶":"置顶显示",()=>{Opt.MiniTop=!Opt.MiniTop;Topmost=Opt.MiniTop;Save();DrawWindow(true);},"Muted",Opt.MiniTop,15,30,26));
                tools.Add(U.Tool("expand","展开看板  Ctrl+M",()=>ShowMode(false),"Muted",false,15,32,28));
            } else {
                string target=Theme.Dark?"light":"dark";
                var themeButton=U.Tool(Theme.Symbol(target),"切换到"+Theme.Label(target)+"主题",ToggleTheme,"Body",false,17,34,27);
                themeButton.Name="ThemeToggle";
                tools.Add(themeButton.Space(0,0,6));
                tools.Add(U.Line(true).Space(1,10,9,10));
                tools.Add(U.Tool("mini","迷你窗口  Ctrl+M",()=>ShowMode(true),"Muted",false,17,34,26).Space(0,0,6));
            }
            Action<string,string,Action> caption=(symbol,hint,action)=>{
                var button=U.Tool(symbol,hint,action,"Body",false,15.5,Mini?34:43,35);button.Tag=new CornerRadius(0);
                if(symbol=="close") {
                    button.MouseEnter+=delegate{button.Background=U.B("#C74749");button.Content=U.Icon("close","#FFFFFF",16);};
                    button.MouseLeave+=delegate{button.Background=Brushes.Transparent;button.Content=U.Icon("close","Body",15.5);};
                }
                tools.Add(button);
            };
            caption("min","最小化",Minimize);
            if(!Mini)caption(WindowState==WindowState.Maximized?"restore":"max",WindowState==WindowState.Maximized?"还原":"最大化",Maximize);
            caption("close",Opt.Tray?"关闭到系统托盘":"退出纸鸢看板",Close);
            var b=U.Box(grid,"Side",0,"Line");b.BorderThickness=U.M(0,0,0,1);return b;
        }

        void Navigate(string page,string group="") {
            if(editor!=null)EndAppearance(false);
            CloseTransient();CloseDetails(false);Model.Select(page,group);
            if(sidebar!=null){DrawNavigation();DrawPage(false);}
        }
        void DrawNavigation() {
            if(sidebar==null)return;
            double pos=navScroll!=null?navScroll.VerticalOffset:0;
            sidebar.Children.Clear();
            var grid=U.Grid("","a * a");
            var border=sidebar.Add(U.Box(grid,"Side",0,"Line"));border.BorderThickness=U.M(0,0,1,0);
            var top=grid.Add(U.V().Space(11,high<620?8:12,11,0));
            string[] names={"任务总览","进展回顾","星标关注","已收好","全部会话"};
            string[] pages={"home","review","star","saved","all"},icons={"grid","history","star","archive","stack"};
            for(int i=0;i<pages.Length;i++) {
                string name=pages[i];
                int count=Model.Cards.Count(x=>Model.InPage(x,name));
                top.Add(NavButton(names[i],icons[i],count.ToString(),Model.Page==name,()=>Navigate(name),""));
            }
            top.Add(U.Line().Space(7,high<620?8:11,7,high<620?9:12));
            var groups=Model.Cards.GroupBy(c=>c.S.Group).OrderBy(g=>g.First().S.ProjectOrder).ThenBy(g=>g.First().Color).ToList();
            var heading=top.Add(U.Grid("* a").Space(12,0,12,8));
            heading.Add(U.Text("项目",12,"Muted",true));heading.Add(U.Text(groups.Count.ToString(),11.5,"Dim"),1);
            var projects=U.V().Space(11,0,5,0);
            foreach(var group in groups) {
                var c=group.First();string id=group.Key;
                var btn=NavButton(c.Project,c.Symbol,group.Count().ToString(),Model.Page=="project" && Model.Group==id,()=>Navigate("project",id),c.Tag);
                if(c.Project.Length*U.Type(12.8)>SideWidth-81)btn.Tip(c.Project);
                projects.Add(btn);
            }
            navScroll=grid.Add(U.Scroll(projects).Space(0,0,3,0),0,1);
            navScroll.ScrollToVerticalOffset(pos);
            var bottom=grid.Add(U.V().Space(11,6,11,10),0,2);
            bottom.Add(U.Line().Space(7,0,7,8));
            var settings=NavButton("设置","settings","",Model.Page=="settings",()=>Navigate("settings"),"");
            bottom.Add(settings.Tip("设置  Ctrl+,"));
        }
        Button NavButton(string name,string icon,string count,bool chosen,Action click,string tint) {
            bool project=tint!="";
            var line=U.Grid("a * a");
            line.Add(U.Icon(icon,project?tint:chosen?"Accent":"Muted",project?16:17).Space(0,0,10));
            line.Add(U.Text(name,project?12.8:13.5,chosen?"Accent":"Body",chosen).Space(0,0,5),1);
            if(count!="")line.Add(U.Text(count,12,chosen?"Accent":"Muted",chosen),2);
            var result=U.Btn(line,click,"",chosen?"Active":"Transparent",7,0,Math.Max(project?29:32,Math.Ceiling((project?25:28)*U.TextScale))).Space(0,0,0,2);
            result.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            result.Padding=U.M(11,0,11);
            AutomationProperties.SetName(result,name);return result;
        }
        void DrawPage(bool keep) {
            if(content==null)return;
            double pos=keep && scroll!=null?scroll.VerticalOffset:0;
            content.Children.Clear();
            search=null;scroll=null;sync=null;dot=null;workspace=null;
            var page=content.Add(U.Grid("",HeaderHeight.ToString()+" *"));
            var header=page.Add(U.Grid("* a"));
            var left=header.Add(U.Grid("a *").Middle());
            var title=left.Add(U.Text(Model.Title,high<690?17:18.5,"Ink",true));
            title.FontFamily=U.TitleFont;title.FontWeight=FontWeights.Bold;
            title.MaxWidth=Model.Page=="settings"?300:Math.Max(110,MainWidth-(IsSmall?275:402));
            if(Model.Page=="home" && MainWidth>695*Math.Max(1,U.TextScale))
                left.Add(U.Text(DateTime.Now.ToString("M月d日  ddd",System.Globalization.CultureInfo.GetCultureInfo("zh-CN")),12.6,"Muted").Space(14,5),1);
            var tools=header.Add(U.H(),1);
            if(Model.Page!="settings") {
                tools.Add(SearchBox().Space(0,0,9));
                tools.Add(U.Tool(Opt.Private?"hidden":"eye",Opt.Private?"显示会话内容  Ctrl+P":"隐藏会话内容  Ctrl+P",TogglePrivacy,"Muted",Opt.Private,17));
                if(MainWidth>610*Math.Max(1,U.TextScale)) {
                    tools.Add(U.Line(true).Space(7,8,13,8));dot=tools.Add(U.Dot("Ready",6.5));
                    sync=tools.Add(U.Text("",11.7,"Muted").Space(7,0,3));
                }
                tools.Add(U.Tool("refresh","立即刷新  F5",()=>Refresh(true)));
            } else {
                tools.Add(U.Tool("close","返回任务总览  Esc",()=>Navigate("home")));
            }
            workspace=page.Add(U.Grid(),0,1);
            if(Model.Page=="settings")DrawSettings();else DrawResults(false);
            if(keep && scroll!=null)scroll.ScrollToVerticalOffset(pos);
            UpdateSync();
        }
        FrameworkElement SearchBox() {
            var row=U.Grid("a * a");
            row.Add(U.Icon("search","Muted",16).Space(0,0,8));
            var holder=row.Add(U.Text(IsSmall?"搜索会话":"搜索会话或项目",12.5,"Dim"),1);holder.IsHitTestVisible=false;
            search=row.Add(new TextBox{Text=Model.Query,FontSize=U.Type(12.3),FontFamily=U.Font,VerticalContentAlignment=VerticalAlignment.Center,MaxLength=180},1);
            AutomationProperties.SetName(search,"搜索会话或项目");
            var key=row.Add(U.Badge("Ctrl K","Muted","Base",10.4),2);key.Visibility=IsSmall?Visibility.Collapsed:Visibility.Visible;
            var clear=row.Add(U.Tool("close","清除搜索",()=>{search.Clear();search.Focus();},"Muted",false,13,22,23),2);
            var container=U.Box(row,"Panel",8,"Line");container.Padding=U.M(10,0,6,0);container.Height=Math.Max(30,Math.Ceiling(26*U.TextScale));container.Width=IsSmall?Math.Min(200,MainWidth*.32):Math.Min(252,MainWidth*.27);
            search.GotKeyboardFocus+=delegate{container.BorderBrush=U.B("Accent");};
            search.LostKeyboardFocus+=delegate{container.BorderBrush=U.B("Line");};
            Action update=()=>{
                bool empty=Model.Query.Length==0;holder.Visibility=empty?Visibility.Visible:Visibility.Hidden;
                key.Visibility=empty && !IsSmall?Visibility.Visible:Visibility.Collapsed;clear.Visibility=empty?Visibility.Collapsed:Visibility.Visible;
            };
            update();
            search.TextChanged+=delegate{Model.Query=search.Text;update();DrawResults(false);};
            container.MouseLeftButtonDown+=delegate{search.Focus();};
            return container;
        }
        Button Choice(string icon,string text,List<KeyValuePair<string,string>> items,string selectedKey,Action<string> action) {
            var label=U.Text(text,12.6,"Body");label.MaxWidth=IsSmall?Math.Min(112,MainWidth*.20):132;
            var control=U.Btn(U.H(icon==""?null:U.Icon(icon,"Muted",15).Space(0,0,6),label,U.Icon("down","Muted",12).Space(6)),null,"","Transparent",6,0,30);
            control.Padding=U.M(8,0,8);AutomationProperties.SetName(control,text);
            control.Click+=delegate{ChoiceMenu(control,items,selectedKey,action);};
            return control;
        }
        void ChoiceMenu(FrameworkElement source,List<KeyValuePair<string,string>> choices,string selectedKey,Action<string> action) {
            CloseTransient();
            var at=source.TranslatePoint(new Point(0,source.ActualHeight+4),root);
            popup=root.Add(U.Grid());Grid.SetRowSpan(popup,2);Panel.SetZIndex(popup,50);
            var background=popup.Add(U.Box(null,"Transparent"));
            background.MouseDown+=(sender,e)=>{CloseTransient();e.Handled=true;};
            var stack=U.V();Button first=null;
            foreach(var pair in choices) {
                string value=pair.Key;bool active=value==selectedKey;
                var row=U.Grid("* a");
                var label=row.Add(U.Text(pair.Value,12.5,active?"Accent":"Body",active));
                if(Skin.Faces.ContainsKey(value))label.FontFamily=U.Face(value);
                if(active)row.Add(U.Icon("tick","Accent",14),1);
                var button=U.Btn(row,()=>{CloseTransient();action(value);},"",active?"Active":"Transparent",6,0,34);
                button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.Padding=U.M(10,0,10);
                stack.Add(button);AutomationProperties.SetName(button,pair.Value);if(first==null || active)first=button;
            }
            double total=Math.Min(high-54,choices.Count*34+12);
            var menu=popup.Add(U.Box(U.Scroll(stack),"Panel",10,"Line",5));
            menu.Width=172;menu.MaxHeight=total;menu.HorizontalAlignment=HorizontalAlignment.Left;menu.VerticalAlignment=VerticalAlignment.Top;
            menu.Margin=U.M(Math.Max(6,Math.Min(wide-182,at.X+source.ActualWidth-172)),Math.Max(36,Math.Min(at.Y,high-total-12)));
            menu.Effect=new System.Windows.Media.Effects.DropShadowEffect{ShadowDepth=3,Opacity=.15,BlurRadius=16,Color=Colors.Black};
            WindowChrome.SetIsHitTestVisibleInChrome(menu,true);
            if(first!=null && !Testing)first.Focus();
        }
        static KeyValuePair<string,string> Pair(string key,string label) {return new KeyValuePair<string,string>(key,label);}
    }
}
