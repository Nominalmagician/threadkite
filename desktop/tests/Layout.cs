using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ThreadKite
{
    internal static partial class Checks
    {
        static partial void RunTests(string[] args) {
            if(args.Contains("ui")) {
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                Theme.Start(); bool dark=false;
                var read=Theme.SystemDark;
                Theme.SystemDark=()=>dark;
                var store=new Storage("");
                var w=new Board(store,true,true);
                w.Bind(Reader.Sample(J.Now),true);
                w.TestVisuals(v=>dark=v);
                Theme.SystemDark=read;
                w.DisposeBoard();
            }
            More(args);
        }
        static partial void More(string[] args);
    }
    internal sealed partial class Board
    {
        void Render(string file,double width=1152,double height=750,double scale=1.0) {
            wide=width;high=height;
            DrawWindow(false);
            var visual=root;
            Content=null;
            visual.Width=width;visual.Height=height;visual.UseLayoutRounding=true;visual.SnapsToDevicePixels=true;
            TextOptions.SetTextFormattingMode(visual,TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(visual,TextRenderingMode.ClearType);
            visual.Measure(new Size(width,height));visual.Arrange(new Rect(0,0,width,height));visual.UpdateLayout();
            if(file!=null) {
                var target=new RenderTargetBitmap((int)(width*scale),(int)(height*scale),96*scale,96*scale,PixelFormats.Pbgra32);
                target.Render(visual);
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(target));
                using(var stream=File.Create(Path.Combine("qa",file+".png")))encoder.Save(stream);
            }
            Checks.Assert(visual.ActualWidth>0,"layout");
        }
        static IEnumerable<T> Children<T>(DependencyObject p) where T:DependencyObject {
            if(p is T) yield return (T)p;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++)
                foreach(var c in Children<T>(VisualTreeHelper.GetChild(p,i)))yield return c;
        }
        Button FindButton(string text) {
            return Children<Button>(root).FirstOrDefault(x=>AutomationProperties.GetName(x)==text);
        }
        void Click(string text) {
            var b=FindButton(text); Checks.Assert(b!=null,"button "+text);
            b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        }
        void CheckDensity(Action<bool> system) {
            var fixture=Reader.Sample(J.Now);Bind(fixture,true);
            var descriptions=new[]{
                new[]{"Codex","数据分析","整理月度指标口径","已核对 12 项指标，正在合并同名字段。"},
                new[]{"Claude Code","接口服务","检查 API 错误处理","完成登录模块检查，开始验证重试逻辑。"},
                new[]{"Codex","移动客户端","适配高分辨率屏幕","正在比较不同缩放级别下的列表间距。"},
                new[]{"OpenCode","云杉设计系统","调整浮层定位","已覆盖多显示器位置变化和边界处理。"}
            };
            for(int i=0;i<descriptions.Length;i++) {
                var d=descriptions[i];
                var s=new Session(d[0],"density"+i,"",d[1],d[2]);
                s.Group=J.Digest("demo",s.Project);
                s.Begin("density",J.Now-600000,"");s.Say(d[3],J.Now-20000*(i+1));
                fixture.Tasks.Add(s);
            }
            Model.Select("home");Model.Source="";Bind(fixture,true);ChangeTheme("dark");
            foreach(var c in Model.Cards){c.P.Alias="";c.P.Note="";c.P.Seen="";}
            Checks.Assert(Model.Scope().Count==13,"thirteen active sessions");
            ChangeFont(100);
            CheckAppearance(system);
            CheckFourRows(fixture);
            ChangeCardSize(80);
            foreach(var size in new[]{new[]{1280,720},new[]{1200,620},new[]{1186,902}}) {
                Render("fit-"+size[0],size[0],size[1]);
                var cards=Children<Grid>(root).Where(g=>g.Name=="SessionCard").ToList();
                double bottom=cards.Max(g=>g.TranslatePoint(new Point(0,g.ActualHeight+2),root).Y);
                Console.WriteLine("Density "+size[0]+"x"+size[1]+" columns="+CardColumns+", cards="+cards.Count+", bottom="+bottom);
                Checks.Assert(cards.Count==13 && bottom<=size[1],"13 complete cards "+size[0]);
                Checks.Assert(scroll.ScrollableHeight<1,"no scrolling needed "+size[0]);
                Checks.Assert(Children<Grid>(root).Single(g=>g.Name=="OverviewStrip").ActualHeight<=66,"slim overview");
                Checks.Assert(Children<Button>(root).Count(b=>b.Name=="ThemeToggle")==1 && FindButton("切换到浅色主题")!=null && FindButton("切换到深色主题")==null,"only sun");
            }
            ChangeCardSize(100);
            Click("切换到浅色主题");Render("day-13",1186,740);
            Checks.Assert(FindButton("切换到深色主题")!=null && FindButton("切换到浅色主题")==null,"only moon");
            ShowSettings();Render(null);
            Click("放大字号");Checks.Assert(Opt.FontPercent==105,"increase");Render(null);
            Click("缩小字号");Checks.Assert(Opt.FontPercent==100,"decrease");
            ChangeFont(300);Checks.Assert(Opt.FontPercent==140,"upper bound");
            Render("text-settings",760,510);Render("font-control",1120,780);
            Render(null);Click("还原默认字号");Checks.Assert(Opt.FontPercent==100,"reset");
            system(true);Render(null);Click("主题，跟随系统");Checks.Assert(Theme.Dark,"back to auto");
            Navigate("home");Render("compact-dark",1160,718);Render("desktop-dark",1200,728,1.5);ChangeTheme("light");Render("desktop-light",1200,728,1.5);ChangeTheme("dark");
            ChangeFont(140);Render("large",760,510);
            Render("large-dark",1240,800);
            Open(Model.Cards[0]);Render("large-detail",810,600);CloseDetails(true);
            Navigate("review");Render("large-review",760,530);
            Navigate("home");ShowMode(true);Render("large-mini",326,402);ShowMode(false);
            ChangeFont(30);Checks.Assert(Opt.FontPercent==80,"lower bound");
            Render("compact-small",1110,690);Render("smallest",760,500);
            ChangeFont(100);
        }
        public void TestVisuals(Action<bool> system) {
            Render("light");
            Click("添加星标");Checks.Assert(Model.Cards.Count(x=>x.Star)==2,"star action");
            Model.Cards.First(x=>x.P.Star).P.Star=false;
            Render(null);
            Checks.Assert(!Theme.Dark,"system-light");
            system(true);CheckTheme();Checks.Assert(Theme.Dark,"follow system");
            Render("dark");
            Click("切换到浅色主题");Checks.Assert(!Theme.Dark && Opt.Theme=="light","light");
            CheckTheme();Checks.Assert(!Theme.Dark,"explicit theme");
            Render(null);
            Click("切换到深色主题");Checks.Assert(Theme.Dark,"dark");
            system(false);CheckTheme();Checks.Assert(Theme.Dark,"stay dark");
            Render(null);
            ShowSettings();Render(null);Click("主题，跟随系统");Checks.Assert(!Theme.Dark,"system");
            ShowSettings();Render("settings");
            ChangeTheme("dark");Render("settings-night",832,596);
            Navigate("home");
            var inactive=Model.Cards.First(x=>x.S.Status=="done");
            Open(inactive);Render(null);
            Click("收好本轮，下一轮自动恢复");Checks.Assert(inactive.Collected && Model.Scope().Count==8,"collect");
            Navigate("saved");Open(inactive);Render(null);
            Click("恢复到总览");Checks.Assert(!inactive.Collected && Model.Scope().Count==0,"restore");
            Navigate("home");
            Open(Model.Cards[0]);Render("detail");
            Click("标为已处理");Checks.Assert(Model.Cards[0].Question==null,"handle question");
            Render(null);Click("撤销标记");Checks.Assert(Model.Cards[0].Question!=null,"undo question");
            Render(null);Click("结束本轮并处理待回复问题后可收好");Checks.Assert(!Model.Cards[0].Collected,"block active collect");
            Checks.Assert(note!=null && alias!=null,"note fields");
            note.Text="两次检查";alias.Text="报表格式";
            CloseDetails(true);
            Checks.Assert(Model.Cards[0].P.Note=="两次检查" && Model.Cards[0].Title=="报表格式","note and title");
            Opt.Layout="board";Render("board",1180,739);
            ChangeTheme("light");Render("small",780,520);
            Opt.Layout="list";Render("list",940,658);
            TogglePrivacy();Render("private",940,640);
            Checks.Assert(!Children<TextBlock>(root).Any(t=>t.Text.Contains("极光") || t.Text.Contains("报表格式")),"privacy");
            TogglePrivacy();
            ShowMode(true);Render("mini",350,500);
            ChangeTheme("dark");Render("mini-night",350,500);
            ShowMode(false);Navigate("review");Render("review",920,640);
            Navigate("project",Model.Cards[0].S.Group);
            Render(null,760,500);
            Checks.Assert(Model.Scope().Count==2,"project");
            Navigate("all");search.Text="分页";Checks.Assert(Model.Scope().Count==1,"search");
            Render("search",880,550);
            Model.Select("home");Model.Filter=0;
            Checks.Assert(Model.Sorted(Model.Scope()).Count==1,"pending count");
            Opt.Layout="cards";Model.Filter=-1;
            Render("dpi",1120,720,1.5);
            Render("overview-night",1200,804);
            ChangeTheme("light");Render("overview-day",1200,804);
            Navigate("settings");Render("appearance",1080,846);
            CheckDensity(system);
            Model.Data.Tasks.Clear();Bind(Model.Data,true);
            Navigate("home");Render("empty",802,535);Checks.Assert(Model.Cards.Count==0,"empty state");
        }
    }
}
