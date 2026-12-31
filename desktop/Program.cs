using System;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

[assembly:AssemblyTitle("纸鸢看板")]
[assembly:AssemblyDescription("ThreadKite Desktop · 本地会话看板")]
[assembly:AssemblyProduct("ThreadKite Desktop")]
[assembly:AssemblyCompany("ThreadKite")]
[assembly:AssemblyVersion("1.2.1.0")]
[assembly:AssemblyFileVersion("1.2.1.0")]
#if PREVIEW
[assembly:AssemblyInformationalVersion("1.2.1-preview")]
#endif
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8",FrameworkDisplayName=".NET Framework 4.8")]
[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace ThreadKite
{
    internal static class Program
    {
#if PREVIEW
        public static readonly bool Preview=true;
#else
        public static readonly bool Preview=false;
#endif
        public static string AppName { get {return Preview?"纸鸢看板 · 预览":"纸鸢看板";} }
        public static string Version { get {return typeof(Program).Assembly.GetName().Version.ToString(3)+(Preview?" 预览版":"");} }
        [STAThread]
        public static int Main(string[] args) {
            bool demo=args.Contains("--demo"),tray=args.Contains("--tray");
            bool created;
            string name=@"Local\ThreadKite.Desktop."+(Preview?"Preview.":"")+(demo?"Demo.":"")+WindowsIdentity.GetCurrent().User.Value;
            using(var once=new Mutex(true,name,out created))
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,name+".show")) {
                if(!created) { if(!tray)signal.Set();return 0; }
                try {
                    var storage=Storage.Open(demo,Preview);
                    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                    Theme.Start();
                    var board=new Board(storage,demo,false);
                    app.MainWindow=board;
                    var watcher=ThreadPool.RegisterWaitForSingleObject(signal,(o,timed)=>{
                        if(!timed && !app.Dispatcher.HasShutdownStarted)app.Dispatcher.BeginInvoke(new Action(board.Restore));
                    },null,Timeout.Infinite,false);
                    app.SessionEnding+=delegate {board.DisposeBoard();};
                    try {
                        board.Start(tray);
                        return app.Run();
                    } finally {watcher.Unregister(null);board.DisposeBoard();}
                } catch(Exception e) {
                    // Never log text, filenames, full exception messages or session data.
                    try {
                        if(!demo) {
                            string folder=Preview?Path.Combine(J.Local,"ThreadKite","DesktopPreview"):Storage.DefaultFolder;
                            Directory.CreateDirectory(folder);
                            string log=DateTime.Now.ToString("s")+" "+e.GetType().Name+" "+e.HResult;
                            var frames=new StackTrace(e,false).GetFrames();
                            if(frames!=null) foreach(var f in frames.Take(14)) {
                                var m=f.GetMethod();if(m!=null && m.DeclaringType!=null)log+="\r\n"+m.DeclaringType.Name+"."+m.Name;
                            }
                            File.WriteAllText(Path.Combine(folder,"startup.log"),log);
                        }
                    } catch(Exception) {}
                    if(!tray)MessageBox.Show("纸鸢看板无法启动。请检查本机 .NET Framework 和数据目录权限。","纸鸢看板",MessageBoxButton.OK,MessageBoxImage.Warning);
                    return 1;
                } finally {once.ReleaseMutex();}
            }
        }
    }

    internal class TrayIcon : IDisposable
    {
        readonly Forms.NotifyIcon icon;
        readonly Drawing.Icon logo;
        Drawing.Icon pendingLogo;
        readonly Board board;
        public TrayIcon(Board parent) {
            board=parent;
            using(var file=Assembly.GetExecutingAssembly().GetManifestResourceStream("ThreadKite.ico"))
                logo=new Drawing.Icon(file,32,32);
            icon=new Forms.NotifyIcon{Icon=logo,Text=Program.AppName+" · ThreadKite"};
            icon.MouseClick+=delegate(object sender,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Left)Post(board.Restore);};
            Menu();icon.Visible=true;
        }
        void Post(Action action) {board.Dispatcher.BeginInvoke(DispatcherPriority.Normal,action);}
        public void Menu() {
            var previous=icon.ContextMenuStrip;
            var menu=new Forms.ContextMenuStrip{ShowImageMargin=false,ShowCheckMargin=true,Font=new Drawing.Font("Microsoft YaHei UI",9.5f)};
            menu.BackColor=Shade("Panel");menu.ForeColor=Shade("Ink");
            menu.Renderer=new TrayRenderer();
            Action<string,Action,bool> item=(text,action,selected)=>{
                var option=new Forms.ToolStripMenuItem(text){Checked=selected,AutoSize=false,Width=192,Height=31,ForeColor=menu.ForeColor,BackColor=menu.BackColor};
                option.Click+=delegate{Post(action);};
                menu.Items.Add(option);
            };
            item("打开纸鸢看板",()=>board.ShowMode(false),false);
            item("迷你窗口",()=>board.ShowMode(true),board.Mini);
            menu.Items.Add(new Forms.ToolStripSeparator());
            foreach(string mode in Theme.Modes) {
                string value=mode;
                item(Theme.Label(mode),()=>board.ChangeTheme(value),board.Opt.Theme==mode);
            }
            menu.Items.Add(new Forms.ToolStripSeparator());
            item("设置",board.ShowSettings,false);
            item("退出纸鸢看板",board.ExitApp,false);
            icon.ContextMenuStrip=menu;
            if(previous!=null) {var font=previous.Font;previous.Dispose();font.Dispose();}
        }
        static Drawing.Color Shade(string name) {
            var c=((System.Windows.Media.SolidColorBrush)Theme.B(name)).Color;
            return Drawing.Color.FromArgb(c.R,c.G,c.B);
        }
        class TrayRenderer: Forms.ToolStripProfessionalRenderer
        {
            public TrayRenderer() {RoundedEdges=false;}
            protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e) {
                using(var pen=new Drawing.Pen(Shade("Line"))) e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
            }
            protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e) {
                using(var b=new Drawing.SolidBrush(Shade(e.Item.Selected?"Active":"Panel"))) e.Graphics.FillRectangle(b,new Drawing.Rectangle(1,0,e.Item.Width-2,e.Item.Height));
            }
            protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e) {
                using(var pen=new Drawing.Pen(Shade("Line")))e.Graphics.DrawLine(pen,4,2,e.Item.Width-5,2);
            }
            protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e) {
                using(var pen=new Drawing.Pen(Shade("Accent"),2f)) {
                    int y=e.Item.Height/2;
                    e.Graphics.SmoothingMode=Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    e.Graphics.DrawLines(pen,new[]{new Drawing.Point(7,y),new Drawing.Point(11,y+4),new Drawing.Point(18,y-5)});
                }
            }
        }
        public void Update(int working,int pending,int attention) {
            string text=Program.AppName+" · 进行中 "+working+"  · 待回复 "+pending+"  · 需跟进 "+attention;
            if(icon.Text!=text)icon.Text=text;
            if(pending>0 && pendingLogo==null)pendingLogo=WithDot(logo);
            var desired=pending>0?pendingLogo:logo;
            if(icon.Icon!=desired)icon.Icon=desired;
        }
        [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
        static Drawing.Icon WithDot(Drawing.Icon source) {
            using(var bmp=new Drawing.Bitmap(32,32)) {
                using(var g=Drawing.Graphics.FromImage(bmp)) {
                    g.DrawIcon(source,new Drawing.Rectangle(0,0,32,32));
                    g.SmoothingMode=Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.FillEllipse(Drawing.Brushes.White,17,0,15,15);
                    using(var b=new Drawing.SolidBrush(Drawing.Color.FromArgb(234,94,60))) g.FillEllipse(b,19,2,11,11);
                }
                IntPtr handle=bmp.GetHicon();
                try {return (Drawing.Icon)Drawing.Icon.FromHandle(handle).Clone();}
                finally {DestroyIcon(handle);}
            }
        }
        public void Dispose() {
            icon.Visible=false;var menu=icon.ContextMenuStrip;
            if(menu!=null){var f=menu.Font;menu.Dispose();f.Dispose();}
            icon.Dispose();logo.Dispose();if(pendingLogo!=null)pendingLogo.Dispose();
        }
    }

    internal static class Native
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
        public static void Caption(Window window) {
            var handle=new WindowInteropHelper(window).Handle;if(handle==IntPtr.Zero)return;
            int dark=Theme.Dark?1:0,corner=2;
            try {DwmSetWindowAttribute(handle,20,ref dark,4);DwmSetWindowAttribute(handle,33,ref corner,4);}catch(ExternalException){}
        }
        public static bool OpenThread(Session s) {
            Guid id;
            if(s.Source!="Codex" || !Guid.TryParseExact(s.Id,"D",out id)) return false;
            try {
                Process.Start(new ProcessStartInfo("codex://threads/"+id.ToString("D")){UseShellExecute=true});return true;
            } catch(Exception){return false;}
        }
        public static bool Reveal(FileRef file) {
            if(!file.Valid())return false;
            try {Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+file.PathName+"\""){UseShellExecute=false});return true;}
            catch(Exception){return false;}
        }
    }
}
