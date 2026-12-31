using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace ThreadKite
{
    internal sealed partial class Board : Window
    {
        internal readonly Storage Store;
        internal readonly Options Opt;
        internal readonly View Model;
        readonly Reader reader;
        internal readonly bool Demo, Testing;
        internal bool Mini;
        bool closing,disposed,loading,reloadRequested,started;
        long nextRefresh, nextTheme;
        string selected="",lastRender="";
        double wide,high;
        Rect normal,miniRect;
        bool wasMax;
        Grid root,layer,popup,content,sidebar,workspace;
        FrameworkElement flash;
        ScrollViewer scroll,navScroll,detailScroll;
        TextBox search,note,alias;
        TextBlock sync;
        FrameworkElement dot;
        TrayIcon tray;
        readonly DispatcherTimer pulse,saveTimer,flashTimer,resizeTimer;
        public Board(Storage storage,bool demo,bool testing) {
            Store=storage;Opt=Store.State;Model=new View(Opt); Demo=demo;Testing=testing;
            reader=new Reader(demo,storage);
            UI.Typography(Opt);
            Title=Program.AppName+" · ThreadKite"+(demo?"  演示":""); Icon=UI.Logo;
            FontFamily=UI.Font;FontSize=UI.Type(13);Language=System.Windows.Markup.XmlLanguage.GetLanguage("zh-CN");
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;WindowStartupLocation=WindowStartupLocation.Manual;
            WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=34,UseAeroCaptionButtons=false,GlassFrameThickness=new Thickness(0),ResizeBorderThickness=new Thickness(6),CornerRadius=new CornerRadius(0)});
            UseLayoutRounding=true;SnapsToDevicePixels=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this,TextRenderingMode.ClearType);
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
            Theme.Apply(Theme.Resolve(Opt.Theme),Opt);Background=Theme.B("Base");
            InitBounds();
            pulse=Timer(2000,Tick);
            saveTimer=Timer(420,Save);
            flashTimer=Timer(2800,ClearFlash);
            resizeTimer=Timer(110,Resized);
            StateChanged+=delegate {
                if(WindowState==WindowState.Minimized || Testing || !started)return;
                resizeTimer.Stop();resizeTimer.Start();
            };
            SizeChanged+=delegate {
                if(Testing || !started || WindowState==WindowState.Minimized)return;
                resizeTimer.Stop();resizeTimer.Start();
            };
            SourceInitialized+=delegate {
                var source=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
                if(source!=null)source.AddHook(WindowsMessage);
                Native.Caption(this);
            };
            PreviewKeyDown+=Keys;
            Closing+=ClosingWindow;
            Closed+=delegate{if(!Testing && !disposed){DisposeBoard();Application.Current.Shutdown();}};
        }
        static DispatcherTimer Timer(int millis,Action tick) {
            var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(millis)};
            timer.Tick+=delegate{tick();};return timer;
        }
        internal static Size InitialSize(Rect screen,Options preferences) {
            // Leave room for four rows at 100% without changing a restored window.
            double w=preferences.Width>=760?preferences.Width:Math.Min(1280,screen.Width-24);
            double h=preferences.Height>=500?preferences.Height:Math.Min(832,screen.Height-20);
            return new Size(Math.Min(screen.Width,Math.Max(760,w)),Math.Min(screen.Height,Math.Max(500,h)));
        }
        void InitBounds() {
            Rect screen=SystemParameters.WorkArea;
            Size initial=InitialSize(screen,Opt);
            double w=initial.Width,h=initial.Height;
            double l=screen.Left+(screen.Width-w)/2,t=screen.Top+(screen.Height-h)/2;
            if(Opt.HasPosition) {l=Opt.Left;t=Opt.Top;}
            normal=Constrain(new Rect(l,t,w,h),screen);
            miniRect=Constrain(new Rect(Opt.HasMiniPosition?Opt.MiniLeft:screen.Right-374,Opt.HasMiniPosition?Opt.MiniTopAt:screen.Top+54,350,Math.Min(Math.Max(350,Opt.MiniHeight),screen.Height)),screen);
            wasMax=Opt.Maximized;
            BoundsFor(false);
        }
        static Rect Constrain(Rect desired,Rect area) {
            desired.Width=Math.Min(desired.Width,area.Width);desired.Height=Math.Min(desired.Height,area.Height);
            // Preserve positions on secondary monitors as long as part of the title bar is reachable.
            var screens=System.Windows.Forms.Screen.AllScreens;
            if(screens.Length>1) {
                var primary=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                double scale=primary.Width/Math.Max(1.0,SystemParameters.PrimaryScreenWidth);
                foreach(var screen in screens) {
                    var work=screen.WorkingArea;
                    if(desired.Right*scale>=work.Left+100 && desired.Left*scale<=work.Right-100 &&
                        desired.Top*scale>=work.Top-1 && desired.Top*scale<=work.Bottom-72) return desired;
                }
            }
            if(desired.Right<area.Left+100 || desired.Left>area.Right-100 || desired.Top<area.Top || desired.Top>area.Bottom-80) {
                desired.X=area.X+(area.Width-desired.Width)/2;
                desired.Y=area.Y+(area.Height-desired.Height)/2;
            }
            return desired;
        }
        void BoundsFor(bool mini) {
            var rect=mini?miniRect:normal;
            MinWidth=mini?326:Math.Min(760,SystemParameters.WorkArea.Width); MinHeight=mini?330:Math.Min(500,SystemParameters.WorkArea.Height);
            MaxWidth=mini?510:double.PositiveInfinity;MaxHeight=double.PositiveInfinity;
            Width=rect.Width;Height=rect.Height;Left=rect.Left;Top=rect.Top;
            Topmost=mini && Opt.MiniTop;wide=Width;high=Height;
        }
        void CaptureBounds() {
            if(Testing || !IsVisible || WindowState==WindowState.Minimized)return;
            if(Mini) {
                if(WindowState!=WindowState.Normal)return;
                miniRect=new Rect(Left,Top,ActualWidth,ActualHeight);
                Opt.HasMiniPosition=true; Opt.MiniLeft=Left; Opt.MiniTopAt=Top;Opt.MiniHeight=ActualHeight;
            } else {
                wasMax=WindowState==WindowState.Maximized;Opt.Maximized=wasMax;
                if(wasMax)return;
                normal=new Rect(Left,Top,ActualWidth,ActualHeight);
                Opt.HasPosition=true;Opt.Left=Left;Opt.Top=Top;Opt.Width=ActualWidth;Opt.Height=ActualHeight;
            }
        }
        IntPtr WindowsMessage(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
            if((msg==0x1A || msg==0x31A || msg==0x320) && Opt.Theme=="system" && !disposed)
                Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(CheckTheme));
            if(Mini && msg==0x112 && ((wp.ToInt64()&0xFFF0)==0xF030))handled=true;
            return IntPtr.Zero;
        }
        void Resized() {
            resizeTimer.Stop(); if(disposed || !ForegroundView || ActualWidth<1)return;
            wide=ActualWidth;high=ActualHeight;
            DrawWindow(true);
        }
        public void Start(bool background) {
            new WindowInteropHelper(this).EnsureHandle();
            try {tray=new TrayIcon(this);}catch(Exception) {if(background)throw;Opt.Tray=false;}
            started=true;
            if(!background) {
                DrawWindow(false);
                if(wasMax)WindowState=WindowState.Maximized;
                Show();
            }
            pulse.Start(); Refresh(false);
        }
        bool ForegroundView {get{return Testing || IsVisible && WindowState!=WindowState.Minimized;}}
        void Tick() {
            if(disposed)return;
            long now=J.Now;
            if(now>=nextTheme || now+30000<nextTheme){nextTheme=now+(ForegroundView?4000:12000);CheckTheme();}
            if(now>=nextRefresh || nextRefresh>now+90000) Refresh(false);
        }
        internal void Refresh(bool force) {
            if(disposed)return;
            if(loading){reloadRequested|=force;return;}
            loading=true;UpdateSync();
            Task.Run(()=>reader.Read(force)).ContinueWith(job=>{
                if(Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
                    if(disposed)return;
                    loading=false;
                    if(job.IsFaulted) {
                        GC.KeepAlive(job.Exception);
                        Model.Data.Problem=true;
                        Model.Data.Warnings=new List<string>{"读取失败，已保留上次结果"};
                        UpdateSync();
                    } else Bind(job.Result,force);
                    nextRefresh=J.Now+(ForegroundView?12000L:60000L);
                    if(reloadRequested){reloadRequested=false;Refresh(true);}
                }));
            });
        }
        internal void Bind(Snapshot snapshot,bool force) {
            Model.Bind(snapshot);
            UpdateTray();
            if(!ForegroundView)return;
            string stamp=String.Join(";",snapshot.Tasks.Select(s=>s.Revision+"-"+s.Activity+"-"+s.Unread+"-"+s.Title+"-"+s.Children.Count))+"|"+snapshot.At/60000+"|"+snapshot.Problem;
            if(stamp!=lastRender || force) {
                lastRender=stamp;
                if(root==null)DrawWindow(false);
                else if(Mini)DrawMini(true);
                else if(Model.Page=="settings") {
                    if(!IsTyping)DrawPage(true);
                } else {
                    DrawNavigation();DrawResults(true);
                    if(selected!="" && !IsTyping)DrawDetails(true);
                }
            }
            UpdateSync();
        }
        void UpdateTray() {
            if(tray==null)return;
            var count=View.Totals(Model.Cards.Where(c=>Model.InPage(c,"home")));
            tray.Update(count[1],count[0],count[2]);
        }
        bool IsTyping {get{return (note!=null && note.IsKeyboardFocusWithin) || (alias!=null && alias.IsKeyboardFocusWithin);}}
        void UpdateSync() {
            if(sync==null)return;
            sync.Text=loading?"刷新中":Model.Data.Problem?"读取异常":Model.Data.At==0?"正在读取":J.LocalTime(Model.Data.At).ToString("HH:mm:ss");
            sync.Foreground=Theme.B(Model.Data.Problem?"Danger":"Muted");
            sync.ToolTip=Model.Data.Problem?String.Join("、",Model.Data.Warnings):"最近刷新时间 · "+Model.Data.ReadMs+" 毫秒";
            if(dot!=null) ((System.Windows.Shapes.Ellipse)dot).Fill=Theme.B(Model.Data.Problem?"Danger":loading?"Gold":"Ready");
        }
        internal void CheckTheme() {
            if(disposed || Opt.Theme!="system" || Theme.Dark==Theme.Resolve(Opt.Theme))return;
            ApplyTheme();
        }
        internal void ToggleTheme() { ChangeTheme(Theme.Dark?"light":"dark"); }
        internal void ChangeFont(int percent) {
            if(editor!=null){editor.Zoom(percent);return;}
            int next=Options.ValidFont(percent);
            if(Opt.FontPercent==next)return;
            Opt.FontPercent=next;UI.TextScale=next/100.0;FontSize=UI.Type(13);
            if(ForegroundView)DrawWindow(true);
            Save();
            if(Model.Page!="settings" || Mini)Flash("字号  "+next+"%");
        }
        internal void ChangeTheme(string mode) {
            if(!Theme.Modes.Contains(mode))return;
            Opt.Theme=mode;ApplyTheme();Save();
        }
        void ApplyTheme() {
            Theme.Apply(Theme.Resolve(Opt.Theme),Look,editor!=null);Background=Theme.B("Base");
            if(editor!=null)editor=new PaletteEditor(this,draft);
            if(!Testing) Native.Caption(this);
            if(tray!=null)tray.Menu();
            if(ForegroundView)DrawWindow(true);
        }
        internal void TogglePrivacy() {
            if(editor!=null)EndAppearance(false);
            Opt.Private=!Opt.Private;Model.Query="";Model.Source="";
            CloseDetails(false);Model.Bind(Model.Data);DrawWindow(false);Save();
        }
        internal void Save() {
            saveTimer.Stop();
            if(!Store.Save() && root!=null && ForegroundView)
                Flash(Store.ReadError?"无法解密本机设置，原文件已保留":"设置保存失败，请检查数据目录");
        }
        void SaveSoon() {saveTimer.Stop();saveTimer.Start();}
        void CloseTransient() {
            if(popup!=null && root!=null)root.Children.Remove(popup);
            popup=null;
        }
        void ClearFlash() {
            flashTimer.Stop();if(flash!=null && root!=null)root.Children.Remove(flash);flash=null;
        }
        internal void Flash(string message) {
            if(root==null)return;
            ClearFlash();
            var tip=UI.Box(UI.Text(message,12.5,"OnPrimary",true),"Primary",8);
            tip.Padding=UI.M(16,9,16,9);tip.HorizontalAlignment=HorizontalAlignment.Center;tip.VerticalAlignment=VerticalAlignment.Bottom;
            tip.IsHitTestVisible=false;flash=root.Add(tip.Space(0,0,0,19)); Grid.SetRowSpan(flash,2);Panel.SetZIndex(flash,90);flashTimer.Start();
        }
        public void Restore() {
            if(Testing || disposed)return;
            if(!IsVisible) {DrawWindow(false);Show();}
            if(WindowState==WindowState.Minimized)WindowState=(!Mini && wasMax)?WindowState.Maximized:WindowState.Normal;
            Activate();
            if(Model.Data.At==0 || J.Now-Model.Data.At>4000)Refresh(false);
        }
        internal void ShowMode(bool mini) {
            if(mini!=Mini) {
                if(editor!=null)EndAppearance(false);
                CloseDetails(false);CaptureBounds();
                if(WindowState!=WindowState.Normal)WindowState=WindowState.Normal;
                Mini=mini;BoundsFor(Mini);
                if(!Mini && wasMax && !Testing)WindowState=WindowState.Maximized;
                if(tray!=null)tray.Menu();
                DrawWindow(false);
                Save();
            }
            if(!Testing && !IsVisible)Restore();
            else if(!Testing && WindowState==WindowState.Minimized)Restore();
            else if(!Testing && !IsActive)Activate();
        }
        public void ShowSettings() {
            ShowMode(false);Navigate("settings");
        }
        internal void Minimize() {if(!Testing){CaptureBounds();WindowState=WindowState.Minimized;}}
        internal void Maximize() {if(!Testing && !Mini)WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
        void ClosingWindow(object sender,CancelEventArgs e) {
            if(closing || Testing || disposed)return;
            if(!Opt.Tray || tray==null){DisposeBoard();Application.Current.Shutdown();return;}
            e.Cancel=true;ToTray();
        }
        internal void ToTray() {
            if(Testing || tray==null)return;
            if(editor!=null)EndAppearance(false);
            CaptureBounds();CloseTransient();CloseDetails(false);Save();Hide();
            nextRefresh=J.Now+60000;
            ReleaseVisuals();
        }
        public void ExitApp() {
            if(Testing || disposed)return;
            closing=true;DisposeBoard();Application.Current.Shutdown();
        }
        public void DisposeBoard() {
            if(disposed)return;
            disposed=true;CaptureBounds();
            pulse.Stop();saveTimer.Stop();resizeTimer.Stop();flashTimer.Stop();
            if(tray!=null){tray.Dispose();tray=null;}
            if(!Testing)Store.Save();
        }
        void Keys(object sender,KeyEventArgs e) {
            bool ctrl=(Keyboard.Modifiers & ModifierKeys.Control)!=0;
            if(e.Key==Key.Escape) {
                if(popup!=null)CloseTransient();
                else if(editor!=null)EndAppearance(false);
                else if(selected!="")CloseDetails(true);
                else if(Model.Query!="" && search!=null)search.Clear();
                else if(Model.Page=="settings")Navigate("home");
                else return;
            }
            else if(e.Key==Key.F5)Refresh(true);
            else if(ctrl && (e.Key==Key.K || e.Key==Key.F)) {
                if(editor!=null)EndAppearance(false);
                if(Mini)ShowMode(false);
                if(Model.Page=="settings")Navigate("home");
                if(selected!="")CloseDetails(true);
                if(search!=null){search.Focus();search.SelectAll();}
            }
            else if(ctrl && (e.Key==Key.Add || e.Key==Key.OemPlus))ChangeFont(Look.FontPercent+5);
            else if(ctrl && (e.Key==Key.Subtract || e.Key==Key.OemMinus))ChangeFont(Look.FontPercent-5);
            else if(ctrl && (e.Key==Key.D0 || e.Key==Key.NumPad0))ChangeFont(100);
            else if(ctrl && e.Key==Key.M)ShowMode(!Mini);
            else if(ctrl && e.Key==Key.OemComma)ShowSettings();
            else if(ctrl && e.Key==Key.P)TogglePrivacy();
            else if(ctrl && e.Key==Key.Q)ExitApp();
            else return;
            e.Handled=true;
        }
    }
}
