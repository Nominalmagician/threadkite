using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ThreadKite
{
    internal sealed class ColorField : FrameworkElement
    {
        double hue,saturation,brightness;
        public Action<double,double> Picked;
        public ColorField() {
            Focusable=true;Cursor=Cursors.Cross;Height=125;SnapsToDevicePixels=false;
        }
        public void Set(double h,double s,double v) {
            hue=h;saturation=s;brightness=v;InvalidateVisual();
        }
        internal void Pick(double x,double y) {
            if(ActualWidth<=0 || ActualHeight<=0)return;
            PickValues(x/ActualWidth,1-y/ActualHeight);
        }
        void PickValues(double s,double v) {
            saturation=Math.Min(1,Math.Max(0,s));brightness=Math.Min(1,Math.Max(0,v));
            InvalidateVisual();if(Picked!=null)Picked(saturation,brightness);
        }
        protected override void OnRender(DrawingContext dc) {
            double w=ActualWidth,h=ActualHeight;if(w<1 || h<1)return;
            var rect=new Rect(0,0,w,h);
            dc.DrawRoundedRectangle(new LinearGradientBrush(Colors.White,Skin.Hsv(hue,1,1),0),null,rect,8,8);
            dc.DrawRoundedRectangle(new LinearGradientBrush(Color.FromArgb(0,0,0,0),Colors.Black,90),null,rect,8,8);
            dc.DrawRoundedRectangle(null,new Pen(IsKeyboardFocused?UI.B("Accent"):UI.B("#28171F1F"),IsKeyboardFocused?2:1),rect,8,8);
            var p=new Point(w*saturation,h*(1-brightness));
            dc.DrawEllipse(null,new Pen(UI.B("#99000000"),4),p,6,6);
            dc.DrawEllipse(null,new Pen(Brushes.White,2.2),p,6,6);
        }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) {
            Focus();CaptureMouse();var p=e.GetPosition(this);Pick(p.X,p.Y);e.Handled=true;
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            if(!IsMouseCaptured)return;
            var p=e.GetPosition(this);Pick(p.X,p.Y);e.Handled=true;
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) {
            if(IsMouseCaptured){ReleaseMouseCapture();e.Handled=true;}
        }
        protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e) {base.OnIsKeyboardFocusedChanged(e);InvalidateVisual();}
        protected override void OnKeyDown(KeyEventArgs e) {
            double step=(Keyboard.Modifiers&ModifierKeys.Shift)!=0?.1:.01;
            switch(e.Key) {
                case Key.Left:PickValues(saturation-step,brightness);break;
                case Key.Right:PickValues(saturation+step,brightness);break;
                case Key.Up:PickValues(saturation,brightness+step);break;
                case Key.Down:PickValues(saturation,brightness-step);break;
                default:base.OnKeyDown(e);return;
            }
            e.Handled=true;
        }
    }

    internal sealed class PaletteRail : RangeBase
    {
        readonly bool spectrum;
        readonly LinearGradientBrush rainbow;
        public PaletteRail(int min,int max,int step,bool hues=false) {
            Minimum=min;Maximum=max;SmallChange=step;LargeChange=Math.Max(step*2,10);
            Height=26;Focusable=true;Cursor=Cursors.Hand;SnapsToDevicePixels=false;
            spectrum=hues;
            if(spectrum) {
                rainbow=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
                for(int i=0;i<=6;i++)rainbow.GradientStops.Add(new GradientStop(Skin.Hsv(i*60,1,1),i/6.0));
                rainbow.Freeze();
            }
        }
        protected override AutomationPeer OnCreateAutomationPeer() {return new RangeBaseAutomationPeer(this);}
        protected override void OnValueChanged(double oldValue,double newValue) {base.OnValueChanged(oldValue,newValue);InvalidateVisual();}
        protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e) {base.OnIsKeyboardFocusedChanged(e);InvalidateVisual();}
        protected override void OnRender(DrawingContext dc) {
            double w=ActualWidth,y=ActualHeight/2;
            if(w<18 || y<1 || Maximum<=Minimum)return;
            double length=w-18, x=9+length*(Value-Minimum)/(Maximum-Minimum);
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,ActualHeight));
            if(spectrum) {
                dc.DrawRoundedRectangle(rainbow,null,new Rect(3,y-5,w-6,10),5,5);
            }else {
                dc.DrawRoundedRectangle(UI.B("Line"),null,new Rect(7,y-2.5,w-14,5),2.5,2.5);
                dc.DrawRoundedRectangle(UI.B("Primary"),null,new Rect(7,y-2.5,x-5,5),2.5,2.5);
                if(Minimum<100 && Maximum>100) {
                    double normal=9+length*(100-Minimum)/(Maximum-Minimum);
                    dc.DrawEllipse(UI.B("Muted"),null,new Point(normal,y),1.5,1.5);
                }
            }
            var p=new Point(x,y);
            if(IsKeyboardFocused)dc.DrawEllipse(null,new Pen(UI.B("Accent"),1),p,10,10);
            dc.DrawEllipse(UI.B("#30000000"),null,new Point(x,y+.7),8.5,8.5);
            dc.DrawEllipse(spectrum?(Brush)new SolidColorBrush(Skin.Hsv(Value,1,1)):UI.B("Primary"),new Pen(Brushes.White,2),p,6.6,6.6);
        }
        internal void MoveTo(double x) {
            if(ActualWidth<=18)return;
            double ratio=Math.Min(1,Math.Max(0,(x-9)/(ActualWidth-18)));
            Value=Minimum+Math.Round(ratio*(Maximum-Minimum)/SmallChange)*SmallChange;
        }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) {
            Focus();CaptureMouse();MoveTo(e.GetPosition(this).X);e.Handled=true;
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            if(!IsMouseCaptured)return;
            MoveTo(e.GetPosition(this).X);e.Handled=true;
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) {
            if(IsMouseCaptured){ReleaseMouseCapture();e.Handled=true;}
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            switch(e.Key) {
                case Key.Left:case Key.Down:Value-=SmallChange;break;
                case Key.Right:case Key.Up:Value+=SmallChange;break;
                case Key.PageUp:Value+=LargeChange;break;
                case Key.PageDown:Value-=LargeChange;break;
                case Key.Home:Value=Minimum;break;case Key.End:Value=Maximum;break;
                default:base.OnKeyDown(e);return;
            }
            e.Handled=true;
        }
    }
}
