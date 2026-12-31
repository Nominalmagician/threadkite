using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Markup;
using Microsoft.Win32;
using ShapePath=System.Windows.Shapes.Path;

namespace ThreadKite
{
    internal static class Theme
    {
        public static bool Dark;
        public static Func<bool> SystemDark=ReadWindows;
        static bool ReadWindows() {
            try { return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0; }
            catch (Exception) {return false;}
        }
        public static bool Resolve(string mode) {return mode=="dark" || (mode=="system" && SystemDark());}
        public static string Label(string mode) {return mode=="dark"?"深色":mode=="light"?"浅色":"跟随系统";}
        public static readonly string[] Modes={"system","light","dark"};
        public static string Symbol(string mode) {return mode=="dark"?"moon":mode=="light"?"sun":"monitor";}
        static readonly Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
        public static Color ColorOf(string hex) {return (Color)ColorConverter.ConvertFromString(hex);}
        public static Brush B(string name) {
            Brush value;
            if(brushes.TryGetValue(name,out value))return value;
            var result=new SolidColorBrush(ColorOf(name));result.Freeze();brushes[name]=result;return result;
        }
        // WPF freezes ordinary brushes stored in application resources. A bound
        // color stays live in the templates and in controls created from code.
        sealed class Paint : DependencyObject
        {
            public static readonly DependencyProperty ShadeProperty=DependencyProperty.Register(
                "Shade",typeof(Color),typeof(Paint),new PropertyMetadata(Colors.Transparent));
            public Color Shade {get{return (Color)GetValue(ShadeProperty);}set{SetValue(ShadeProperty,value);}}
        }
        static readonly Dictionary<string,Paint> paints=new Dictionary<string,Paint>();
        static bool liveColors;
        static void Set(string key,Color color) {
            // Normal use and the tray have no mutable brush listeners on the
            // thousands of visual elements in a large board.
            if(!liveColors) {
                Brush existing;
                if(brushes.TryGetValue(key,out existing) && existing.IsFrozen && ((SolidColorBrush)existing).Color==color)return;
                var solid=new SolidColorBrush(color);solid.Freeze();
                brushes[key]=solid;Application.Current.Resources[key]=solid;
                return;
            }
            Paint paint;
            if(paints.TryGetValue(key,out paint)) {
                if(paint.Shade!=color)paint.Shade=color;
                return;
            }
            paint=new Paint{Shade=color};paints.Add(key,paint);
            var brush=new SolidColorBrush(color);
            BindingOperations.SetBinding(brush,SolidColorBrush.ColorProperty,
                new Binding("Shade"){Source=paint,Mode=BindingMode.OneWay});
            brushes[key]=brush;Application.Current.Resources[key]=brush;
        }
        static void Set(string key,string light,string night) {
            Set(key,((SolidColorBrush)B(Dark?night:light)).Color);
        }
        public static void Start() {
            using(Stream resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("Resources.xaml"))
                Application.Current.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(resource));
        }
        public static void ApplySkin(AppearanceOptions options,bool live=false) {
            liveColors=live;
            if(!live)paints.Clear();
            var skin=new Skin(Dark,options);
            Set("Base",skin.Base);Set("Side",skin.Side);Set("Panel",skin.Panel);Set("Rail",skin.Rail);
            Set("Line",skin.Line);Set("Rule",skin.Rule);Set("Thumb",skin.Thumb);
            Set("Accent",skin.Accent);Set("Active",skin.Active);
            Set("Primary",skin.Primary);Set("OnPrimary",skin.OnPrimary);Set("Sky",skin.Sky);
            liveColors=false;
        }
        public static void Apply(bool dark,AppearanceOptions options,bool live=false) {
            Dark=dark;
            ApplySkin(options,live);
            Set("Hover","#0E163D35","#13FFFFFF");
            Set("Ink","#172F30","#ECF3F1");Set("Body","#425958","#CBD5D3");
            Set("Progress","#687675","#A1AFAE");
            Set("CardProgress","#6F7777","#94A29F");
            Set("Muted","#596F6B","#A7B7B5"); Set("Dim","#697D79","#99AAA9");
            Set("Ready","#18725C","#8AD9BD");Set("ReadyBg","#E6F3ED","#2A463E");
            Set("Wait","#AA571E","#E7BE92");Set("WaitBg","#FFF0DE","#463F36");
            Set("Danger","#B4403F","#F1A59F");Set("DangerBg","#FCEDEB","#493634");
            Set("Done","#3664A5","#A1BCE4");Set("DoneBg","#EAF1FE","#343E4D");
            Set("Purple","#7356AB","#C3B1E3");Set("PurpleBg","#F1ECFD","#40394D");
            Set("Gold","#AF7211","#F0C579");Set("GoldBg","#FCF1D6","#484033");
            Set("Grey","#607572","#B6BCC3");Set("GreyBg","#ECF1F0","#3A3D41");
            Set("Pink","#A84F74","#DBAAC3"); Set("PinkBg","#F9EAF1","#4A3941");
        }
        public static string Tone(string state) {
            switch(state) {
                case "running":return "Ready"; case "reply":case "failed":return "Danger";
                case "waiting":case "queued":return "Purple"; case "done":case "answered":return "Done";
                case "soft":case "interrupted":case "quiet":return "Wait";
                default:return "Grey";
            }
        }
        public static string StateIcon(string state) {
            switch(state) {
                case "reply":case "soft":return "chat";case "done":case "answered":return "check";
                case "failed":case "unknown":return "alert";case "history":return "history";
                case "waiting":case "queued":return "clock";case "running":return "run"; default:return "pause";
            }
        }
    }

    internal static class UI
    {
        public static double TextScale=1.0;
        public static double Type(double size) {return Math.Max(10,Math.Round(size*TextScale*2)/2);}
        public static readonly FontFamily DefaultFont=new FontFamily("Segoe UI, Microsoft YaHei UI");
        static readonly FontFamily DefaultTitle=new FontFamily("Segoe UI Variable Display, Microsoft YaHei UI");
        public static FontFamily Font=DefaultFont, TitleFont=DefaultTitle;
        public static FontFamily Face(string key) {
            return key=="system" || key==null || !Skin.Faces.ContainsKey(key)?DefaultFont:new FontFamily(key+", Segoe UI, Microsoft YaHei UI");
        }
        public static void Typography(AppearanceOptions look) {
            TextScale=Options.ValidFont(look.FontPercent)/100.0;
            Font=Face(look.Typeface); TitleFont=Font==DefaultFont?DefaultTitle:Font;
        }
        public static readonly BitmapSource Logo=CreateLogo();
        static BitmapSource CreateLogo() {
            using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("ThreadKite.ico")) {
                var frames=new IconBitmapDecoder(resource,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames;
                BitmapSource best=frames[0];foreach(var f in frames)if(f.PixelWidth>best.PixelWidth)best=f;
                best.Freeze();return best;
            }
        }
        public static Brush B(string key) {return Theme.B(key);}
        public static Thickness M(double l=0,double t=0,double r=0,double b=0){return new Thickness(l,t,r,b);}
        public static Grid Grid(string columns="",string rows="") {
            var p=new Grid();
            foreach(string s in columns.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))p.ColumnDefinitions.Add(new ColumnDefinition{Width=Length(s)});
            foreach(string s in rows.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))p.RowDefinitions.Add(new RowDefinition{Height=Length(s)});
            return p;
        }
        static GridLength Length(string n) {
            if(n=="a")return GridLength.Auto;
            if(n.EndsWith("*"))return new GridLength(n.Length==1?1:double.Parse(n.TrimEnd('*'),System.Globalization.CultureInfo.InvariantCulture),GridUnitType.Star);
            return new GridLength(double.Parse(n,System.Globalization.CultureInfo.InvariantCulture));
        }
        public static T Add<T>(this Panel panel,T child,int col=0,int row=0) where T:FrameworkElement {
            if(col!=0) System.Windows.Controls.Grid.SetColumn(child,col);if(row!=0)System.Windows.Controls.Grid.SetRow(child,row);
            panel.Children.Add(child);return child;
        }
        public static T Space<T>(this T item,double l=0,double t=0,double r=0,double b=0) where T:FrameworkElement {item.Margin=M(l,t,r,b);return item;}
        public static T Tip<T>(this T el,string tip) where T:FrameworkElement {
            if(!String.IsNullOrEmpty(tip)) {el.ToolTip=tip; AutomationProperties.SetName(el,tip); ToolTipService.SetInitialShowDelay(el,400);}
            return el;
        }
        public static T Middle<T>(this T item) where T:FrameworkElement {item.VerticalAlignment=VerticalAlignment.Center;return item;}
        public static Border Box(UIElement child,string color="Transparent",double radius=0,string line=null,double pad=0) {
            return new Border{Child=child,Background=B(color),CornerRadius=new CornerRadius(radius),BorderBrush=line!=null?B(line):null,
                BorderThickness=new Thickness(line!=null?1:0),Padding=new Thickness(pad)};
        }
        public static TextBlock Text(string text,double size=13,string ink="Ink",bool bold=false) {
            return new TextBlock{Text=text??"",FontFamily=Font,FontSize=Type(size),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                Foreground=B(ink),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.NoWrap};
        }
        public static TextBlock Para(string text,double size=13,string ink="Body",int lines=0,double line=21) {
            var block=Text(text,size,ink);
            block.TextWrapping=TextWrapping.Wrap;block.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;block.LineHeight=Math.Ceiling(line*TextScale);
            if(lines>0) block.MaxHeight=block.LineHeight*lines;
            block.VerticalAlignment=VerticalAlignment.Top;return block;
        }
        public static StackPanel H(params FrameworkElement[] items) {
            var p=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            foreach(var item in items)if(item!=null)p.Add(item);
            return p;
        }
        public static StackPanel V(params FrameworkElement[] items) {
            var p=new StackPanel();foreach(var item in items)if(item!=null)p.Add(item);return p;
        }
        public static ScrollViewer Scroll(UIElement child) {
            return new ScrollViewer{Content=child,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,PanningMode=PanningMode.VerticalOnly,Focusable=false,CanContentScroll=false};
        }
        public static Button Btn(FrameworkElement content,Action action,string tip="",string fill="Transparent",double radius=7,double width=0,double height=0) {
            var button=new Button{Content=content,Background=B(fill),Tag=new CornerRadius(radius),
                VerticalContentAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Center};
            if(width>0)button.Width=width;if(height>0)button.Height=height;
            if(action!=null) button.Click+=delegate{action();};
            return button.Tip(tip);
        }
        public static Button ActionButton(string text,string icon,Action click,bool primary=false) {
            string ink=primary?"OnPrimary":"Accent";
            var button=Btn(H(icon!=""?Icon(icon,ink,15).Space(0,0,7):null,Text(text,13,ink,true)),click,"",primary?"Primary":"Active",7,0,Math.Max(32,Math.Ceiling(30*TextScale)));
            button.Padding=M(13,0,13);AutomationProperties.SetName(button,text);return button;
        }
        public static Button Tool(string icon,string tip,Action click,string ink="Muted",bool active=false,double size=17,double width=32,double height=32) {
            return Btn(Icon(icon,active?"Accent":ink,size),click,tip,active?"Active":"Transparent",6,width,height);
        }
        public static Border Line(bool vertical=false,string ink="Line") {
            var b=Box(null,ink);if(vertical)b.Width=1;else b.Height=1;return b;
        }
        public static Border Badge(string label,string ink="Muted",string bg="Rail",double size=11.5) {
            var b=Box(Text(label,size,ink,true),bg,5);b.Padding=M(7,2,7,2);b.VerticalAlignment=VerticalAlignment.Center;return b;
        }
        public static Ellipse Dot(string ink,double r=7) {return new Ellipse{Width=r,Height=r,Fill=B(ink),VerticalAlignment=VerticalAlignment.Center};}
        public static Image LogoAt(double size) {
            var icon=new Image{Source=Logo,Width=size,Height=size};
            RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality); return icon;
        }
        public static Viewbox Icon(string name,string ink="Muted",double size=16,bool solid=false,double stroke=1.8) {
            Geometry g=Icons.Get(name);
            var path=new ShapePath{Data=g,Stroke=B(ink),StrokeThickness=stroke,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
            if(solid)path.Fill=B(ink);
            var host=new Canvas{Width=24,Height=24};host.Children.Add(path);
            return new Viewbox{Child=host,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
        }
    }
}
