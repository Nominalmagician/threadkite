using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using U=ThreadKite.UI;
namespace ThreadKite
{
    internal sealed partial class Board
    {
        void Open(Card card) {
            CloseTransient();
            if(Opt.Private){Flash("隐私模式已开启，按 Ctrl+P 显示内容");return;}
            card.P.Seen=card.S.Revision;SaveSoon();
            selected=card.S.Key;
            DrawDetails(false);
        }
        void CloseDetails(bool redraw) {
            if(layer!=null && root!=null)root.Children.Remove(layer);
            selected="";layer=null;note=null;alias=null;detailScroll=null;
            if(redraw) { Save();RedrawCards(); }
        }
        TextBlock Section(string title) {return U.Text(title,13.5,"Ink",true).Space(0,20,0,9);}
        TextBox Field(string raw,string name,bool multiline) {
            var edit=new TextBox{Text=raw??"",MaxLength=multiline?4000:100,FontSize=U.Type(13),FontFamily=U.Font,
                Background=U.B("Base"),BorderThickness=new Thickness(1),Padding=U.M(10,8,10,8),AcceptsReturn=multiline,
                TextWrapping=multiline?TextWrapping.Wrap:TextWrapping.NoWrap,VerticalContentAlignment=multiline?VerticalAlignment.Top:VerticalAlignment.Center,
                Height=multiline?Math.Ceiling(78*U.TextScale):Math.Max(35,Math.Ceiling(22*U.TextScale)+14),VerticalScrollBarVisibility=multiline?ScrollBarVisibility.Auto:ScrollBarVisibility.Hidden};
            AutomationProperties.SetName(edit,name);return edit;
        }
        FrameworkElement PromptPanel(Card c,Prompt p) {
            bool closed=c.P.IsHandled(p);
            var inner=U.V();
            string ink=closed?"Grey":p.Soft?"Wait":"Danger";
            var row=inner.Add(U.Grid("a * a"));
            row.Add(U.Icon(closed?"check":"chat",ink,15));
            row.Add(U.Text(closed?"已处理":p.Soft?"待确认 · 根据文字判断":"待回复",12.8,ink,true).Space(7),1);
            row.Add(U.Text(Words.Date(p.Time),11.5,ink),2);
            if(!closed) {
                foreach(var question in p.Questions)inner.Add(U.Para(question,13.1,"Ink",0,22).Space(0,8));
                if(p.Hint!="")inner.Add(U.Para(p.Hint,12.4,ink,0,19).Space(0,5));
            }
            var actions=inner.Add(U.Grid("* a").Space(0,8));
            actions.Add(U.Para("仅更新看板标记，不会发送回复。",11.5,"Body",0,18).Middle());
            var toggle=actions.Add(U.Btn(U.Text(closed?"撤销标记":"标为已处理",12,ink,true),()=>{
                if(closed)c.P.Handled.Remove(p.Key);
                else if(!c.P.Handled.Contains(p.Key))c.P.Handled.Add(p.Key);
                Save();RedrawCards();
            },"","Panel",6,Math.Ceiling(90*U.TextScale),Math.Max(28,Math.Ceiling(26*U.TextScale))),1);
            AutomationProperties.SetName(toggle,closed?"撤销标记":"标为已处理");
            return U.Box(inner,ink+"Bg",9,null,13).Space(0,10);
        }
        FrameworkElement Timeline(Entry record,bool old,bool last) {
            var row=U.Grid("16 *","a a");
            string color=old?Theme.Tone(record.Kind):record.Kind=="result"?"Done":record.Kind=="notice"?"Purple":"Ready";
            var meta=row.Add(U.Grid("* a").Space(5,0,0,4),1);
            string label=old?Session.StateLabel(record.Kind):record.Kind=="result"?"答复":record.Kind=="notice"?"通知":"进展";
            meta.Add(U.Text(J.First(record.Name,label),12,color,true));meta.Add(U.Text(Words.Date(record.Time),11.5,"Muted"),1);
            if(!last) {
                var track=row.Add(U.Line(true,"Line").Space(0,9,0,-8));Grid.SetRowSpan(track,2);
            }
            var circle=row.Add(U.Dot(color,7));circle.VerticalAlignment=VerticalAlignment.Top;circle.Margin=U.M(0,5);
            row.Add(U.Para(J.First(record.Text,old?Session.StateLabel(record.Kind):"暂无摘要"),12.8,"Body",0,21).Space(5,0,0,last?0:15),1,1);
            return row;
        }
        void Entries(StackPanel panel,string title,List<Entry> entries) {
            if(entries.Count==0)return;
            panel.Add(Section(title));
            var stack=panel.Add(U.V());int shown=0;
            Button more=null; Action expand=null;
            expand=()=>{
                int end=Math.Min(shown+6,entries.Count);
                if(more!=null)stack.Children.Remove(more);
                for(int i=shown;i<end;i++)stack.Add(Timeline(entries[i],title!="本轮进展",i==end-1));
                shown=end;
                if(shown<entries.Count)more=stack.Add(U.ActionButton("展开更早的进展  ·  "+(entries.Count-shown),"down",expand).Space(0,12,0,13));
            };
            expand();
        }
        void DrawDetails(bool keep) {
            var c=Model.Cards.FirstOrDefault(x=>x.S.Key==selected);
            if(c==null || Opt.Private || Mini || Model.Page=="settings"){CloseDetails(false);return;}
            double y=keep && detailScroll!=null?detailScroll.VerticalOffset:0;
            if(layer!=null)root.Children.Remove(layer);
            layer=root.Add(U.Grid(),0,1);Panel.SetZIndex(layer,20);
            var cover=layer.Add(U.Box(null,Theme.Dark?"#8504080D":"#60203535"));
            cover.MouseDown+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;CloseDetails(true);};
            var grid=U.Grid("","54 * a");
            var side=layer.Add(U.Box(grid,"Panel",0,"Line"));
            side.BorderThickness=U.M(1,0);
            side.Width=Math.Min(508,Math.Max(400,wide*.423));side.HorizontalAlignment=HorizontalAlignment.Right;
            var top=grid.Add(U.Grid("a * a a a").Space(20,0,11,0));
            top.Add(U.Text("会话详情",15,"Ink",true));
            top.Add(StarButton(c),2);
            top.Add(U.Tool(c.Collected?"undo":"archive",c.Collected?"恢复到总览":c.CanCollect?"收好本轮，下一轮自动恢复":"结束本轮并处理待回复问题后可收好",()=>{
                if(!c.CanCollect){Flash(c.Question==null?"本轮尚未结束":"请先处理待回复的问题");return;}
                c.P.Collected=!c.Collected;c.P.Turn=c.S.Turn;bool archived=c.P.Collected;CloseDetails(true);Flash(archived?"已收好本轮会话":"已恢复到总览");
            },c.CanCollect?"Muted":"Dim",false,16,30,28).Space(2,0,4),3);
            top.Add(U.Tool("close","关闭详情  Esc",()=>CloseDetails(true),"Muted",false,16,28,28),4);
            var contentStack=U.V().Space(21,1,18,22);
            var context=contentStack.Add(U.Grid("a * a"));
            context.Add(ProjectTag(c,162));
            context.Add(U.Text(c.Source,12,"Muted").Space(10,0,8),1);
            context.Add(StatusMark(c),2);
            var title=contentStack.Add(U.Para(c.Title,18.7,"Ink",0,28).Space(0,11));
            title.FontWeight=FontWeights.SemiBold;
            contentStack.Add(U.Text("更新于 "+Words.Date(c.S.Activity)+(c.S.Until>J.Now?"    预计唤醒 "+Words.Date(c.S.Until):"")+(c.S.Queued>0?"    等待执行 "+c.S.Queued+" 条":""),11.9,"Muted").Space(0,6,0,5));
            foreach(var p in c.S.Pending) contentStack.Add(PromptPanel(c,p));
            if(c.S.Log.Count>0 || c.S.AwaitingUpdate) {
                contentStack.Add(Section(c.S.Log.Count>0 && c.S.Log[0].Kind=="result"?"最新答复":"最新进展"));
                contentStack.Add(U.Para(c.S.Body,13.2,"Ink",0,22));
            }
            if(c.S.Goal!="" && c.S.Goal!=c.Title) {
                contentStack.Add(Section("本轮目标"));contentStack.Add(U.Para(c.S.Goal,13,"Body",0,21));
            }
            if(c.S.Check!="") {
                contentStack.Add(Section("检查事项"));contentStack.Add(U.Para(c.S.Check,13,"Body",0,21));
            }
            var fields=contentStack.Add(U.Grid("* a").Space(0,17,0,8));
            fields.Add(U.Text("个人备注",13.4,"Ink",true));fields.Add(U.Text(Store.ReadError?"无法保存":"仅保存在本机",11.8,"Muted"),1);
            note=contentStack.Add(Field(c.P.Note,"个人备注",true));var noteField=note;
            note.TextChanged+=delegate{c.P.Note=noteField.Text;SaveSoon();};
            var aliasHeader=contentStack.Add(U.Grid("* a").Space(0,13,0,7));
            aliasHeader.Add(U.Text("自定义标题",12.6,"Body",true));aliasHeader.Add(U.Text("留空使用会话标题",11.7,"Muted"),1);
            alias=contentStack.Add(Field(c.P.Alias,"自定义标题",false));var aliasField=alias;
            alias.TextChanged+=delegate{c.P.Alias=aliasField.Text.Trim();title.Text=c.Title;SaveSoon();};
            if(c.S.Files.Count>0) {
                contentStack.Add(Section("相关文件"));
                foreach(var file in c.S.Files) {
                    var local=file;
                    var line=U.Grid("a * a").Space(11,0,11,0);
                    line.Add(U.Icon("folder","Muted",15));
                    line.Add(U.Text(local.Name,12.6,"Body").Space(9,0,9),1);line.Add(U.Icon("external","Muted",14),2);
                    var button=contentStack.Add(U.Btn(line,()=>{if(!Testing && !Native.Reveal(local))Flash("文件不存在或已移出项目目录");},"在文件资源管理器中定位","Base",6,0,34).Space(0,0,0,5));
                    button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                }
            }
            Entries(contentStack,"子任务",c.S.Children);
            Entries(contentStack,"本轮进展",c.S.Log.Skip(c.S.AwaitingUpdate?0:1).ToList());
            Entries(contentStack,"之前的轮次",c.S.Older);
            detailScroll=grid.Add(U.Scroll(contentStack),0,1);
            detailScroll.ScrollToVerticalOffset(y);
            var bottom=grid.Add(U.Grid("* a").Space(19,12,19,14),0,2);
            grid.Add(U.Line().Space(18,0,18),0,2).VerticalAlignment=VerticalAlignment.Top;
            bottom.Add(U.Text("Esc  关闭详情",12,"Muted"));
            Guid guid;
            bool canOpen=!Demo && c.S.Source=="Codex" && Guid.TryParseExact(c.S.Id,"D",out guid);
            if(canOpen)
                bottom.Add(U.ActionButton("在 Codex 中打开","external",()=>{if(!Testing && !Native.OpenThread(c.S))Flash("无法打开 Codex，请检查应用关联");},true),1);
            else bottom.Add(U.ActionButton("完成","check",()=>CloseDetails(true),true),1);
        }
    }
}
