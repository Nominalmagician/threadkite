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
        AppearanceOptions draft;
        AppearanceOptions Look {get{return draft??Opt;}}
        PaletteEditor editor;
        bool returnSettings;
        double settingScrollBefore;
        internal void ChangeCardSize(int value) {
            int valueToStore=Options.ValidCard(value);
            if(Opt.CardPercent==valueToStore)return;
            Opt.CardPercent=valueToStore;
            if(ForegroundView)DrawWindow(true);
            Save();
        }
        void ApplyTypography() {
            U.Typography(Look);FontFamily=U.Font;FontSize=U.Type(13);
        }
        void OpenAppearance() {
            if(Mini || root==null || draft!=null)return;
            CloseTransient();CloseDetails(false);ClearFlash();
            returnSettings=Model.Page=="settings";
            settingScrollBefore=scroll!=null?scroll.VerticalOffset:0;
            if(returnSettings)Navigate("home");
            draft=new AppearanceOptions();draft.CopyFrom(Opt);
            Theme.ApplySkin(draft,true);Background=Theme.B("Base");
            editor=new PaletteEditor(this,draft);
            DrawWindow(true);
            if(!Testing)editor.First.Focus();
        }
        void AttachEditor() {
            if(editor==null || root==null || Mini)return;
            var host=editor.Host;
            var parent=host.Parent as Panel;
            if(parent!=null)parent.Children.Remove(host);
            root.Add(host,0,1);Panel.SetZIndex(host,45);
            editor.Place(wide,high,BannerHeight);
        }
        void EndAppearance(bool apply) {
            if(draft==null)return;
            CloseTransient();
            if(apply)Opt.CopyFrom(draft);
            if(editor!=null && root!=null)root.Children.Remove(editor.Host);
            draft=null;editor=null;
            ApplyTypography();Theme.ApplySkin(Opt);Background=Theme.B("Base");
            if(tray!=null)tray.Menu();
            bool settings=returnSettings;
            returnSettings=false;
            if(settings)Model.Select("settings");
            if(ForegroundView) {
                DrawWindow(!settings);
                if(settings && scroll!=null)scroll.ScrollToVerticalOffset(settingScrollBefore);
            }
            if(apply)Save();
        }
        void PreviewText() {
            if(editor==null || root==null)return;
            ApplyTypography();
            double pos=scroll!=null?scroll.VerticalOffset:0;
            double nav=navScroll!=null?navScroll.VerticalOffset:0;
            // Leave the inspector attached. Replacing the root during a slider
            // gesture would release capture and discard the in-progress hex value.
            var old=sidebar.Parent as Grid;
            if(old!=null)root.Children.Remove(old);
            if(root.Children.Count>0 && root.Children[0]!=editor.Host)root.Children.RemoveAt(0);
            var bar=Bar();root.Children.Insert(0,bar);
            DrawMainBody();
            if(scroll!=null)scroll.ScrollToVerticalOffset(pos);
            if(navScroll!=null)navScroll.ScrollToVerticalOffset(nav);
            UpdateSync();
        }
        void PreviewCards() { if(editor!=null)DrawResults(true); }
        int BestCardSize() {
            if(scroll==null)return 100;
            double room=scroll.ViewportHeight;
            if(room<1)room=CardViewportHeight;
            return FitCards(Model.Sorted(Model.Scope()).Count,room);
        }
        void FaceMenu(FrameworkElement anchor) {
            var choices=Skin.InstalledFaces().ToList();
            ChoiceMenu(anchor,choices,Look.Typeface,value=>{
                if(draft==null){Opt.Typeface=value;ApplyTypography();DrawWindow(true);Save();}
                else {draft.Typeface=value;editor.Sync();PreviewText();}
            });
        }

        // The editor uses stable control metrics, so handles do not move under the
        // pointer as text scales. Only the real board behind it is previewed.
        sealed class PaletteEditor
        {
            readonly Board board;
            readonly AppearanceOptions state;
            public readonly Grid Host=U.Grid();
            public readonly Button First;
            readonly Border surface,chip;
            readonly TextBlock presetName,tintLabel,cardLabel,fontLabel,faceLabel,capacity;
            readonly TextBox hex;
            readonly Button save;
            readonly ColorField field;
            readonly PaletteRail hue,tint,cards,fonts;
            readonly List<Border> rings=new List<Border>();
            readonly List<FrameworkElement> ticks=new List<FrameworkElement>();
            double h,s,v;
            bool syncing;
            static TextBlock T(string text,double size=13,string ink="Ink",bool bold=false) {
                var block=U.Text(text,size,ink,bold);block.FontFamily=U.DefaultFont;block.FontSize=size;return block;
            }
            static Button Action(string label,Action click,bool primary=false) {
                var button=U.Btn(T(label,13,primary?"OnPrimary":"Body",true),click,"",primary?"Primary":"Base",7,70,33);
                AutomationProperties.SetName(button,label+"外观");return button;
            }
            static PaletteRail Rail(string name,int min,int max,int step,bool rainbow=false) {
                var rail=new PaletteRail(min,max,step,rainbow);
                AutomationProperties.SetName(rail,name);
                return rail;
            }
            static Grid Adjustment(string label,PaletteRail rail,TextBlock number) {
                var row=U.Grid("66 26 * 26 47");row.Height=38;
                row.Add(T(label,12.8,"Body"));
                var less=row.Add(U.Tool("min","减小"+label,()=>rail.Value-=rail.SmallChange,"Body",false,15,25,26),1);
                row.Add(rail.Middle().Space(3,0,3),2);
                var more=row.Add(U.Tool("plus","增加"+label,()=>rail.Value+=rail.SmallChange,"Body",false,15,25,26),3);
                row.Add(number,4);number.TextAlignment=TextAlignment.Right;
                Action limits=()=>{less.IsEnabled=rail.Value>rail.Minimum;more.IsEnabled=rail.Value<rail.Maximum;};
                limits();rail.ValueChanged+=delegate{limits();};
                return row;
            }
            public PaletteEditor(Board owner,AppearanceOptions style) {
                board=owner;state=style;
                Host.Name="AppearanceEditor";Host.Background=Brushes.Transparent;
                KeyboardNavigation.SetTabNavigation(Host,KeyboardNavigationMode.Cycle);
                var outside=Host.Add(U.Box(null,"Transparent"));
                outside.MouseDown+=(sender,e)=>{e.Handled=true;board.EndAppearance(false);};
                outside.MouseWheel+=(sender,e)=>{
                    if(board.scroll==null)return;
                    board.scroll.ScrollToVerticalOffset(board.scroll.VerticalOffset-e.Delta*.65);
                    e.Handled=true;
                };
                var layout=U.Grid("","49 * 60");
                surface=Host.Add(U.Box(layout,"Panel",14,"Line"));
                surface.HorizontalAlignment=HorizontalAlignment.Right;surface.VerticalAlignment=VerticalAlignment.Top;
                surface.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=24,ShadowDepth=4,Opacity=.25,Color=Colors.Black};
                var title=layout.Add(U.Grid("a * a").Space(18,0,11,0));
                title.Add(U.Icon("palette","Accent",19));
                title.Add(T("外观",16,"Ink",true).Space(8),1);
                title.Add(U.Tool("close","关闭外观面板并取消修改",()=>board.EndAppearance(false),"Muted",false,16,29,29),2);
                var body=U.V().Space(17,0,17,4);
                var scroller=layout.Add(U.Scroll(body),0,1);
                scroller.VerticalContentAlignment=VerticalAlignment.Top;
                body.Add(U.Line(false,"Line").Space(0,0,0,10));
                var info=body.Add(U.Grid("a * a"));info.Height=33;
                info.Add(T("主题色",13.7,"Ink",true));
                presetName=info.Add(T("",12,"Muted").Space(9),1);
                var hexLine=U.Grid("a *");
                chip=hexLine.Add(U.Box(null,"Base",4));chip.Width=16;chip.Height=16;
                hex=hexLine.Add(new TextBox{FontSize=13.5,FontFamily=new FontFamily("Consolas, Segoe UI"),MaxLength=8,Name="ColorHex",VerticalContentAlignment=VerticalAlignment.Center},1);
                hex.Margin=U.M(8,0,0,0);AutomationProperties.SetName(hex,"十六进制主题色");
                var hexBox=info.Add(U.Box(hexLine,"Base",7,"Line"),2);
                hexBox.Width=107;hexBox.Height=31;hexBox.Padding=U.M(9,0,5,0);
                hexBox.Tip("支持 #RRGGBB 或六位十六进制颜色");
                var swatches=body.Add(U.Grid("* * * * * * * *").Space(-5,7,-5,8));
                for(int i=0;i<Skin.Presets.Length;i++) {
                    var preset=Skin.Presets[i];
                    var tick=U.Icon("tick",Skin.Contrast(Skin.Parse(preset.Hex),Colors.White)>3.1?"#FFFFFF":"#142E27",16);
                    var dot=U.Box(tick,preset.Hex,13);dot.Width=25;dot.Height=25;
                    var outer=U.Box(dot,"Transparent",17,"Transparent");
                    outer.Width=33;outer.Height=33;outer.BorderThickness=new Thickness(1.5);
                    var choose=swatches.Add(U.Btn(outer,()=>{state.SkinColor=preset.Hex;state.TintPercent=preset.Tint;Sync();PreviewColor();},preset.Label,"Transparent",18,36,36),i);
                    AutomationProperties.SetName(choose,"配色，"+preset.Label);
                    if(i==0)First=choose;
                    rings.Add(outer);ticks.Add(tick);
                }
                field=body.Add(new ColorField{ Name="ColorField" }.Space(1,3,1,4));
                AutomationProperties.SetName(field,"饱和度与明度，左右调整饱和度，上下调整明度");
                hue=body.Add(Rail("色相",0,360,1,true).Space(-1,1,-1,0));
                tint=Rail("底色浓度",0,100,1);tintLabel=T("",12.6,"Ink",true);
                body.Add(Adjustment("底色浓度",tint,tintLabel));
                body.Add(U.Line(false,"Rule").Space(0,6,0,8));
                var scaleHead=body.Add(U.Grid("a * a"));scaleHead.Height=31;
                scaleHead.Add(T("卡片与文字",13.7,"Ink",true));
                capacity=scaleHead.Add(T("",11.7,"Muted").Space(11,1,3),1);
                var fit=scaleHead.Add(U.Btn(U.H(U.Icon("fit","Accent",15),T("适合窗口",12.4,"Accent",true).Space(5)),()=>{
                    board.root.UpdateLayout();
                    cards.Value=board.BestCardSize();
                },"按当前会话数选择能完整显示的最大尺寸。若 80% 仍放不下，可滚动查看。","Transparent",6,86,27),2);
                AutomationProperties.SetName(fit,"卡片适合窗口");fit.IsEnabled=board.Model.Data.At!=0 && board.Model.Sorted(board.Model.Scope()).Count>0;
                cards=Rail("卡片大小",80,125,5);cardLabel=T("",12.6,"Ink",true);
                fonts=Rail("界面字号",80,140,5);fontLabel=T("",12.6,"Ink",true);
                body.Add(Adjustment("卡片大小",cards,cardLabel));
                body.Add(Adjustment("界面字号",fonts,fontLabel));
                var face=body.Add(U.Grid("88 *").Space(0,4,0,3));
                face.Add(T("界面字体",12.8,"Body"));
                var choice=U.Grid("* a").Space(10,0,9);
                faceLabel=choice.Add(T("",12.6));
                choice.Add(U.Icon("down","Muted",13),1);
                var fontButton=face.Add(U.Btn(choice,null,"选择界面字体","Base",7,0,32),1);
                fontButton.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                fontButton.BorderThickness=new Thickness(1);fontButton.BorderBrush=U.B("Line");
                fontButton.Click+=delegate{board.FaceMenu(fontButton);};
                var bottom=layout.Add(U.Grid("* a a").Space(14,0,17),0,2);
                var reset=bottom.Add(U.Btn(T("恢复默认",12.7,"Muted"),()=>{state.CopyFrom(new AppearanceOptions());Sync();PreviewColor();board.PreviewText();},"恢复默认外观","Transparent",6,72,32));
                reset.HorizontalAlignment=HorizontalAlignment.Left;
                bottom.Add(Action("取消",()=>board.EndAppearance(false)).Space(0,0,8),1);
                save=bottom.Add(Action("保存",()=>board.EndAppearance(true),true),2);
                field.Picked=(sat,val)=>{s=sat;v=val;ColorFromField();};
                hue.ValueChanged+=delegate{if(!syncing){h=hue.Value;ColorFromField();}};
                tint.ValueChanged+=delegate{
                    if(syncing)return;
                    state.TintPercent=(int)tint.Value;UpdateChips();PreviewColor();
                };
                hex.TextChanged+=delegate{
                    if(syncing)return;
                    string parsed;
                    if(!Skin.TryHex(hex.Text,out parsed)) {
                        save.IsEnabled=false;presetName.Text="需要六位色值";presetName.Foreground=U.B("Danger");
                        hexBox.BorderBrush=U.B("Danger");return;
                    }
                    save.IsEnabled=true;state.SkinColor=parsed;
                    ReadColor();UpdateChips();PreviewColor();
                };
                hex.KeyDown+=(sender,e)=>{
                    if(e.Key==Key.Enter && save.IsEnabled){Sync();field.Focus();e.Handled=true;}
                };
                hex.GotKeyboardFocus+=delegate{hex.SelectAll();};
                save.IsEnabledChanged+=delegate{hexBox.BorderBrush=U.B(save.IsEnabled?"Line":"Danger");};
                cards.ValueChanged+=delegate{
                    if(syncing)return;
                    state.CardPercent=(int)cards.Value;cardLabel.Text=state.CardPercent+"%";board.PreviewCards();
                };
                fonts.ValueChanged+=delegate{
                    if(syncing)return;
                    state.FontPercent=(int)fonts.Value;fontLabel.Text=state.FontPercent+"%";board.PreviewText();
                };
                Sync();
            }
            public void Place(double width,double height,double banner) {
                surface.Width=Math.Min(356,width-32);
                double available=height-36-30;
                double preferred=568;
                field.Height=Math.Max(76,Math.Min(125,125+available-preferred));
                surface.Height=Math.Max(220,Math.Min(preferred,available));
                double top=Math.Min(banner+54,Math.Max(10,height-36-surface.Height-17));
                surface.Margin=U.M(0,top,width<920?12:18,0);
            }
            public void Capacity(int count,double available) {
                if(available<=0 || count==0) {capacity.Text="";return;}
                int cols=board.CardColumns;
                double gap=board.CardGap(state.CardPercent);
                int fittingRows=Math.Max(0,(int)((available+gap-CardBottomPadding)/(board.CardHeight+gap)));
                int visible=cols*fittingRows;
                capacity.Text=visible>=count?cols+" 列 · 一屏可见":cols+" 列 · 一屏 "+visible+" 张";
            }
            void ReadColor() {
                Skin.ToHsv(Skin.Parse(state.SkinColor),ref h,out s,out v);
                syncing=true;hue.Value=Math.Round(h);syncing=false;
                field.Set(h,s,v);
            }
            void UpdateChips() {
                if(save.IsEnabled) {
                    presetName.Text=Skin.Label(state);
                    presetName.Foreground=U.B("Muted");
                }
                chip.Background=new SolidColorBrush(Skin.Parse(state.SkinColor));
                tintLabel.Text=state.TintPercent+"%";
                for(int i=0;i<rings.Count;i++) {
                    bool current=state.SkinColor==Skin.Presets[i].Hex;
                    rings[i].BorderBrush=current?U.B("Accent"):Brushes.Transparent;
                    ticks[i].Visibility=current?Visibility.Visible:Visibility.Hidden;
                }
            }
            void PreviewColor() {
                Theme.ApplySkin(state,true);
                foreach(var r in new[]{hue,tint,cards,fonts})r.InvalidateVisual();
            }
            void ColorFromField() {
                state.SkinColor=Skin.Hex(Skin.Hsv(h,s,v));
                syncing=true;hex.Text=state.SkinColor;syncing=false;save.IsEnabled=true;
                field.Set(h,s,v);UpdateChips();PreviewColor();
            }
            public void Sync() {
                ReadColor();syncing=true;
                hex.Text=state.SkinColor;save.IsEnabled=true;
                tint.Value=state.TintPercent;cards.Value=state.CardPercent;fonts.Value=state.FontPercent;
                cardLabel.Text=state.CardPercent+"%";fontLabel.Text=state.FontPercent+"%";
                faceLabel.Text=Skin.FaceLabel(state.Typeface);faceLabel.FontFamily=U.Face(state.Typeface);
                syncing=false;UpdateChips();
            }
            public void Zoom(int value) {fonts.Value=Options.ValidFont(value);}
        }
    }
}
