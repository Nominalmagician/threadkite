using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using U=ThreadKite.UI;
namespace ThreadKite
{
    internal sealed partial class Board
    {
        FrameworkElement Appearance() {
            var panel=U.V();
            var top=panel.Add(U.Grid("* a").Space(0,0,0,9));
            top.Add(U.Text("外观",14.8,"Ink",true));
            top.Add(U.Text((Opt.Theme=="system"?"跟随 Windows  ·  ":"当前主题  ·  ")+(Theme.Dark?"深色":"浅色"),12,"Muted"),1);
            var card=U.V();
            var appearance=card.Add(U.Grid("* a").Space(15,12,16,12));
            appearance.Add(U.Text("主题",13.6,"Ink",true));
            var choices=U.H();
            foreach(string mode in Theme.Modes) {
                string value=mode;
                bool active=value==Opt.Theme;
                var choice=choices.Add(U.Btn(U.Text(Theme.Label(value),12.5,active?"Accent":"Body",active),()=>ChangeTheme(value),"",active?"Active":"Transparent",6,0,Math.Max(28,U.Type(25))));
                choice.Padding=U.M(U.Type(12),0,U.Type(12));
                AutomationProperties.SetName(choice,"主题，"+Theme.Label(value));
            }
            appearance.Add(U.Box(choices,"Base",8,"Line",3),1);
            card.Add(U.Line(false,"Rule").Space(15,0,15));
            var palette=card.Add(U.Grid("* a").Space(15,11,16,11));
            palette.Add(U.V(U.Text("调色盘",13.6,"Ink",true),U.Text(Skin.Label(Opt)+"  ·  底色浓度 "+Opt.TintPercent+"%",12.1,"Muted").Space(0,3)).Space(0,0,6));
            var chip=U.Box(null,"Transparent",9);chip.Background=new SolidColorBrush(Skin.Parse(Opt.SkinColor));chip.Width=17;chip.Height=17;
            var open=U.ActionButton("调整外观","palette",OpenAppearance);
            AutomationProperties.SetName(open,"打开调色盘");
            palette.Add(U.H(chip,U.Text(Opt.SkinColor,12.6,"Body").Space(7,0,14),open),1);
            card.Add(U.Line(false,"Rule").Space(15,0,15));
            card.Add(ScaleRow("卡片大小","调整卡片宽度、高度和间距。",Opt.CardPercent,125,ChangeCardSize,"卡片"));
            card.Add(U.Line(false,"Rule").Space(15,0,15));
            card.Add(ScaleRow("界面字号","Ctrl 和 + 或 − 调整，Ctrl+0 还原。",Opt.FontPercent,140,ChangeFont,"字号"));
            card.Add(U.Line(false,"Rule").Space(15,0,15));
            var faces=card.Add(U.Grid("* a").Space(15,11,16,11));
            faces.Add(U.Text("界面字体",13.6,"Ink",true));
            var face=U.Grid("* a").Space(12,0,10);
            face.Add(U.Text(Skin.FaceLabel(Opt.Typeface),12.6,"Body"));
            face.Add(U.Icon("down","Muted",13),1);
            var changeFace=faces.Add(U.Btn(face,null,"更换界面字体","Base",7,Math.Max(190,U.Type(165)),Math.Max(34,U.Type(28))),1);
            changeFace.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            changeFace.Click+=delegate{FaceMenu(changeFace);};
            panel.Add(U.Box(card,"Panel",10,"Line"));
            return panel;
        }
        FrameworkElement ScaleRow(string title,string description,int current,int max,Action<int> apply,string unit) {
            var row=U.Grid("* a").Space(15,11,16,11);
            row.Add(U.V(U.Text(title,13.6,"Ink",true),U.Para(description,12.1,"Muted",0,18).Space(0,3)).Space(0,0,6));
            var stepper=U.H();
            var minus=stepper.Add(U.Tool("min","缩小"+unit,()=>apply(current-5),"Body",false,18,32,30));
            minus.IsEnabled=current>80;
            var percent=stepper.Add(U.Text(current+"%",12.8,"Ink",true));
            percent.Width=Math.Max(57,U.Type(54));percent.TextAlignment=TextAlignment.Center;
            var plus=stepper.Add(U.Tool("plus","放大"+unit,()=>apply(current+5),"Body",false,18,32,30));
            plus.IsEnabled=current<max;
            var reset=U.Btn(U.Text("还原",12.4,"Accent",true),()=>apply(100),"还原默认"+unit,"Active",7,Math.Max(52,U.Type(48)),34);
            reset.IsEnabled=current!=100;
            row.Add(U.H(U.Box(stepper,"Base",8,"Line",2),reset.Space(9)),1);
            return row;
        }
        FrameworkElement SettingRow(string icon,string title,string detail,bool value,Action<bool> change) {
            var grid=U.Grid("a * a");grid.Margin=U.M(15,12,17,12);
            grid.Add(U.Icon(icon,"Muted",18).Space(0,0,13));
            grid.Add(U.V(U.Text(title,13.6,"Ink",true),U.Para(detail,12.1,"Muted",0,18).Space(0,3)).Space(0,0,10),1);
            var knob=U.Box(null,value?"OnPrimary":"Panel",9);
            knob.Width=16;knob.Height=16;knob.HorizontalAlignment=value?HorizontalAlignment.Right:HorizontalAlignment.Left;
            var track=grid.Add(U.Box(knob,value?"Primary":"Thumb",12,null,3).Middle(),2);
            track.Width=40;track.Height=22;
            var button=U.Btn(grid,()=>{change(!value);Save();DrawWindow(true);},"","Panel",8);
            button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            AutomationProperties.SetName(button,title+(value?"，已开启":"，已关闭"));
            return button;
        }
        void DrawSettings() {
            var panel=U.V();panel.Margin=U.M(0,0,8,18);
            panel.Add(Appearance());
            panel.Add(U.Text("窗口与看板",15,"Ink",true).Space(0,22,0,10));
            var list=U.V();
            list.Add(SettingRow("mini","关闭窗口时收进系统托盘","单击托盘图标重新打开。右键菜单可完全退出。",Opt.Tray,b=>Opt.Tray=b));
            list.Add(U.Line(false,"Rule").Space(15,0,15));
            list.Add(SettingRow("pin","迷你窗口置顶","按 Ctrl+M 切换迷你窗口，主窗口不受影响。",Opt.MiniTop,b=>Opt.MiniTop=b));
            list.Add(U.Line(false,"Rule").Space(15,0,15));
            list.Add(SettingRow("check","在总览中隐藏已有结果的会话","可在「全部会话」中查看。新一轮开始时自动回到总览。",Opt.HideCompleted,b=>Opt.HideCompleted=b));
            list.Add(U.Line(false,"Rule").Space(15,0,15));
            list.Add(SettingRow("hidden","隐私模式","用编号替换项目和会话名称，隐藏正文、文件和备注。",Opt.Private,b=>{Opt.Private=b;Model.Query="";Model.Source="";Model.Bind(Model.Data);}));
            panel.Add(U.Box(list,"Panel",10,"Line"));
            panel.Add(U.Text("本机数据",15,"Ink",true).Space(0,22,0,10));
            var detail=U.V();
            string text=Opt.Private?"隐私模式已开启":String.Join("     ",Model.Cards.GroupBy(x=>x.S.Source).OrderByDescending(g=>g.Count()).Select(g=>g.Key+"  "+g.Count()));
            detail.Add(U.Para(J.First(text,"尚无已读取的会话"),13,"Ink").Space(0,0,0,5));
            if(Model.Data.Problem)detail.Add(U.Para("部分数据源读取异常  ·  "+String.Join("、",Model.Data.Warnings),12,"Danger"));
            detail.Add(U.Para(Demo?"演示模式使用内置数据，退出后清除设置。":"只读访问本机会话。窗口显示时约每 12 秒刷新，最小化或收进托盘后约每 60 秒刷新。出现待回复问题时，托盘图标显示红点。设置和备注使用当前 Windows 账户加密保存。",12.2,"Muted",0,20));
            panel.Add(U.Box(detail,"Panel",10,"Line",16));
            var footer=panel.Add(U.Grid("* a").Space(0,18));
            footer.Add(U.H(U.LogoAt(21).Space(0,0,9),U.Text("纸鸢看板  ·  ThreadKite Desktop  "+Program.Version,12,"Muted")));
            footer.Add(U.ActionButton("退出程序","power",ExitApp),1);
            scroll=workspace.Add(U.Scroll(panel).Space(0,0,-8));
        }
        void DrawMini(bool keep) {
            if(root==null || !Mini)return;
            double old=keep && scroll!=null?scroll.VerticalOffset:0;
            if(content!=null)root.Children.Remove(content);
            content=root.Add(U.Grid("","a * a"),0,1);
            var items=Model.Cards.Where(c=>Model.InPage(c,"home")).OrderBy(x=>x.Lane==0?0:x.Star?1:x.Lane==1?2:x.Lane==2?3:4).ThenByDescending(x=>x.S.Activity).ToList();
            var total=View.Totals(items);
            var banner=content.Add(U.Grid().Space(9,8,9,4));banner.Height=Math.Max(49,U.Type(51));
            bool minimal=U.TextScale>1.15 || (wide<350 && U.TextScale>1);
            if(minimal)banner.Add(U.Box(null,"Sky",9));else banner.Add(new Scenery(Theme.Dark,10));
            var stats=banner.Add(U.Grid("* * *").Space(4,0,minimal?4:79,0));stats.VerticalAlignment=VerticalAlignment.Center;
            int k=0;
            foreach(int lane in new[]{1,0,2}) {
                int group=lane;
                var label=U.Text(View.LaneTitle(group),11.5,"#DCEDE7");label.HorizontalAlignment=HorizontalAlignment.Center;
                var count=U.Text(total[group].ToString(),16.5,"#FFFFFF",true);count.HorizontalAlignment=HorizontalAlignment.Center;
                stats.Add(U.Btn(U.V(label,count),()=>{ShowMode(false);Model.Source="";Navigate("home");Model.Filter=group;DrawResults(false);},"展开"+label.Text,"Transparent",8,0,banner.Height-2),k++);
            }
            var tasks=U.V().Space(9,2,5,3);
            foreach(var c in items.Take(50)) {
                var panel=U.Grid("a * a","a a").Space(10,7,10,7);
                panel.Add(U.Icon(Theme.StateIcon(c.State),c.Ink,15.5).Space(0,0,8));
                panel.Add(U.Text(c.Title,13.1,"Ink",true).Space(0,0,5),1);
                if(c.Star)panel.Add(U.Icon("star","Gold",13.5,true),2);
                panel.Add(U.Text(c.Status+"  ·  "+c.Project,11.6,c.Ink).Space(0,5,6),1,1);
                panel.Add(U.Text(Words.Age(c.S.Activity,J.Now),11,"Muted").Space(0,5),2,1);
                var open=tasks.Add(U.Btn(panel,()=>{ShowMode(false);Open(c);},"","Panel",8).Space(0,0,0,5));
                open.HorizontalContentAlignment=HorizontalAlignment.Stretch;open.BorderThickness=new Thickness(1);open.BorderBrush=U.B("Line");
                AutomationProperties.SetName(open,c.Title);
            }
            if(items.Count==0)tasks.Add(U.Para(Model.Data.At==0?"正在读取会话…":"暂无会话，展开看板可查看全部会话。",12,"Muted").Space(12,15));
            scroll=content.Add(U.Scroll(tasks).Space(0,0,3),0,1);scroll.ScrollToVerticalOffset(old);
            var bottom=content.Add(U.Grid("* a").Space(13,3,10,5),0,2);
            dot=U.Dot("Ready",6);sync=U.Text("",11.6,"Muted");bottom.Add(U.H(dot,sync.Space(7)));
            bottom.Add(U.H(U.Tool(Opt.Private?"hidden":"eye","隐私模式",TogglePrivacy,"Muted",Opt.Private,15,29,29),
                U.Tool("refresh","立即刷新",()=>Refresh(true),"Muted",false,15,29,29),
                U.Tool("settings","设置",ShowSettings,"Muted",false,15,29,29)),1);
            UpdateSync();
        }
    }
}
