using System;
using System.Windows;
using System.Windows.Media;
namespace ThreadKite
{
    // Fixed-height vector artwork shares the project mark and the paper plane from ThreadKite.
    internal sealed class Scenery : FrameworkElement
    {
        readonly bool night;
        readonly double radius;
        readonly bool overview;
        public Scenery(bool dark,double round=13,bool smallStrip=false) {night=dark;radius=round;overview=smallStrip;IsHitTestVisible=false;ClipToBounds=true;}
        Brush C(string light,string dark) {return Theme.B(night?dark:light);}
        LinearGradientBrush Gradient(string a,string b,string darkA,string darkB) {
            return new LinearGradientBrush(Theme.ColorOf(night?darkA:a),Theme.ColorOf(night?darkB:b),0.0);
        }
        static void Paint(DrawingContext dc,Brush color,string d){dc.DrawGeometry(color,null,Geometry.Parse(d));}
        static readonly Geometry Tree=Geometry.Parse("M0 0L-3.9 12 -1.9 11.6 -6 20.7 -3.2 20.1 -8.2 30.8 -1 29.5 -.9 35 1.3 35 1 29.5 8.3 30.6 3.8 20.1 6.4 21 2 9.5 4.5 13Z");
        static void Grove(DrawingContext dc,Brush fill,double x,double y,double scale) {
            var seed=new Random((int)x);
            for(int i=0;i<7;i++) {
                double t=scale*(.52+seed.NextDouble()*.91);
                dc.PushTransform(new MatrixTransform(t,0,0,t*1.1,x+i*scale*9,y+(1.36*scale-t)*30));
                dc.DrawGeometry(fill,null,Tree);dc.Pop();
            }
        }
        protected override void OnRender(DrawingContext dc) {
            double w=ActualWidth,h=ActualHeight;if(w<=0 || h<=0)return;
            dc.PushClip(new RectangleGeometry(new Rect(0,0,w,h),radius,radius));
            dc.DrawRectangle(C("#123F3B","#32353A"),null,new Rect(0,0,w,h));
            // Leave clear space for the counters and keep the sky at a consistent aspect ratio.
            double a=overview?w:Math.Min(w*(w<430?.57:w<735?.49:.545),h*4.3);
            dc.PushTransform(new MatrixTransform(a/800,0,0,h/200,w-a,0));
            dc.DrawRectangle(Gradient("#123F3B","#76AA8B","#32353A","#5A6275"),null,new Rect(0,0,801,201));
            if(night) {
                var r=new Random(2026);
                for(int i=0;i<51;i++) {
                    double k=r.NextDouble()*1.25+.52;
                    dc.DrawEllipse(Theme.B("#AECED6E4"),null,new Point(147+r.Next(654),r.Next(7,103)),k,k);
                }
                Paint(dc,Theme.B("#EBEFF8"),"M665 26A34 34 0 1 0 707 68A35 35 0 0 1 665 26Z");
                Paint(dc,Theme.B("#FFE2A9"),"M564 21L566 28L572 30L566 32L564 39L562 32L556 30L562 28Z M756 38L757 42L761 43L757 44L756 48L755 44L751 43L755 42Z");
            } else {
                dc.DrawEllipse(new LinearGradientBrush(Theme.ColorOf("#FFE3A8"),Theme.ColorOf("#FFAE6C"),90),null,new Point(631,94),49,49);
                Paint(dc,Theme.B("#66F2F6DA"),"M691 53Q697 50 705 50C711 50 713 44 721 45Q726 46 729 48Q739 44 743 50L762 53Z M547 80Q561 78 566 75Q571 73 579 75Q584 75 587 74Q593 72 598 76L616 80Z");
            }
            Paint(dc,Gradient("#32685D","#ABC6A2","#484E57","#768498"),"M75 202L242 132 288 139 357 118 384 121 431 91 440 93 459 84 491 99 514 96 554 118 574 113 614 121 642 102 655 104 696 80 706 82 757 55 801 63V204Z");
            Paint(dc,C("#8BCAD9BE","#7DA3C1D2"),"M396 116L431 91 440 93 459 84 491 99 472 94 476 100 459 93 441 103 446 96 434 100 431 97Z M688 85L696 80 706 82 757 55 801 63V75L773 67 758 70 749 66 719 81 705 87Z");
            Paint(dc,Gradient("#18514B","#50947E","#40434A","#566175"),"M0 193L232 171 320 135Q355 113 392 117T443 115Q480 107 535 138L585 148Q669 127 709 108L772 89 801 85V201H0Z");
            Paint(dc,C("#8EB5A0","#828D99"),"M0 199L349 170 526 146C601 143 634 143 739 127L801 143V200H0Z");
            Paint(dc,C("#CEF7D3A0","#D292C6CC"),"M581 146H669L631 147H571Z M610 149H663L639 150H604Z M606 152H635L632 153H598Z M584 155H622L623 156H593Z M604 157H664L633 158H611Z M573 161H618L589 162Z");
            Paint(dc,C("#346F61","#454E5A"),"M801 93Q766 89 738 106C697 127 678 120 638 133Q623 139 587 142C666 141 669 147 735 156L801 166Z");
            Paint(dc,C("#265F54","#394049"),"M185 200V125Q267 118 303 123C365 131 419 126 462 144S510 161 567 170Q513 171 442 175L425 200Z");
            Grove(dc,C("#265F54","#394049"),406,111,.75);Grove(dc,C("#265F54","#394049"),447,126,.57);
            Paint(dc,C("#205B51","#373F4A"),"M801 118C732 119 740 152 678 161C660 162 632 165 598 174L463 201H801Z");
            Grove(dc,C("#205B51","#373F4A"),710,119,.72);Grove(dc,C("#205B51","#373F4A"),747,107,.74);
            Paint(dc,C("#123F3B","#292D35"),"M801 149Q762 151 724 171C688 189 611 174 538 198L520 205H801Z");
            Grove(dc,C("#123F3B","#292D35"),738,108,1.6);Grove(dc,C("#123F3B","#292D35"),677,137,1.12);Grove(dc,C("#123F3B","#292D35"),648,158,.7);
            Paint(dc,C("#123F3B","#32353A"),"M0 202L218 138Q316 124 394 166Q411 177 457 182T543 202Z");
            var trace=new Pen(Theme.B("#CFDEEFE2"),1.8){DashStyle=new DashStyle(new[]{3.3,4.2},0),DashCap=PenLineCap.Round};
            if(overview || w>430)
                dc.DrawGeometry(null,trace,Geometry.Parse("M266 129C318 104 305 34 366 42C433 51 407 109 375 84C343 60 428 70 504 43"));
            else dc.DrawGeometry(null,trace,Geometry.Parse("M383 86Q396 61 504 43"));
            dc.PushTransform(new TranslateTransform(485,20));dc.PushTransform(new RotateTransform(-7,45,27));
            Paint(dc,Theme.B("#FFFEF2"),"M0 13L86 0 27 32Z");Paint(dc,Theme.B("#84B4A0"),"M27 32L86 0 37 38 30 58Z");
            Paint(dc,Theme.B("#A5D7BD"),"M30 58L37 38 48 42Z");Paint(dc,Theme.B("#E2F4DF"),"M37 38L86 0 60 58Z");
            Paint(dc,Theme.B("#548D7F"),"M37 38L86 0 27 32Z");dc.Pop();dc.Pop();
            dc.DrawRectangle(Gradient("#123F3B","#00123F3B","#32353A","#0032353A"),null,new Rect(-1,0,w>430?435:486,201));
            dc.Pop();
            if(overview) {
                var surface=((SolidColorBrush)Theme.B("Panel")).Color;
                var clear=surface;clear.A=0;
                var veil=new LinearGradientBrush(surface,clear,0);
                veil.GradientStops.Add(new GradientStop(surface,.05));
                veil.GradientStops.Add(new GradientStop(clear,.64));
                dc.DrawRectangle(veil,null,new Rect(0,0,w+1,h+1));
            }
            dc.Pop();
        }
    }
}
