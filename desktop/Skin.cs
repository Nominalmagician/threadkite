using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Media;

namespace ThreadKite
{
    internal sealed class Swatch
    {
        public readonly string Label,Hex;
        public readonly int Tint;
        public Swatch(string label,string hex,int tint) {Label=label;Hex=hex;Tint=tint;}
    }

    // A seed controls the accent. The tint controls only the amount of color in
    // the window surfaces. State and project colors keep their own meanings.
    internal sealed class Skin
    {
        public static readonly Swatch[] Presets={
            new Swatch("雾松",AppearanceOptions.DefaultColor,AppearanceOptions.DefaultTint),
            new Swatch("翠湖","#23BE9B",92),
            new Swatch("海蓝","#4799E2",54),
            new Swatch("藤紫","#987AE1",49),
            new Swatch("蔷薇","#DD799C",46),
            new Swatch("珊瑚","#E98061",48),
            new Swatch("琥珀","#DAA03F",46),
            new Swatch("石墨","#97A3AD",0)
        };
        public static readonly Dictionary<string,string> Faces=new Dictionary<string,string> {
            {"system","系统默认"},{"Microsoft YaHei UI","微软雅黑"},{"DengXian","等线"},
            {"Noto Sans SC","Noto Sans SC"},{"Source Han Sans SC","思源黑体"},
            {"SimSun","宋体"},{"KaiTi","楷体"},{"SimHei","黑体"},
            {"HarmonyOS Sans SC","鸿蒙黑体"},{"MiSans","MiSans"},{"LXGW WenKai","霞鹜文楷"}
        };
        static HashSet<string> available;
        public static IEnumerable<KeyValuePair<string,string>> InstalledFaces() {
            if(available==null) {
                available=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"system"};
                try {
                    foreach(var f in Fonts.SystemFontFamilies) {
                        available.Add(f.Source);
                        foreach(string label in f.FamilyNames.Values)available.Add(label);
                    }
                }catch(Exception){ }
            }
            return Faces.Where(k=>available.Contains(k.Key) || available.Contains(k.Value));
        }
        public static string FaceLabel(string key) {
            string name;return key!=null && Faces.TryGetValue(key,out name)?name:Faces["system"];
        }
        public static string Label(AppearanceOptions options) {
            var match=Presets.FirstOrDefault(p=>p.Hex==options.SkinColor && p.Tint==options.TintPercent);
            return match==null?"自定义":match.Label;
        }
        public static bool TryHex(string input,out string hex) {
            hex="";
            if(String.IsNullOrWhiteSpace(input))return false;
            string value=input.Trim();
            if(value.StartsWith("#",StringComparison.Ordinal)) value=value.Substring(1);
            if(value.Length!=6 || !value.All(Uri.IsHexDigit))return false;
            hex="#"+value.ToUpperInvariant();return true;
        }
        public static string Hex(Color c) {return String.Format(CultureInfo.InvariantCulture,"#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B);}
        public static Color Parse(string hex) {
            int n=Int32.Parse(hex.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            return Color.FromRgb((byte)(n>>16),(byte)((n>>8)&255),(byte)(n&255));
        }
        static byte Byte(double v) {return (byte)Math.Max(0,Math.Min(255,Math.Round(v)));}
        public static Color Mix(Color a,Color b,double f) {
            f=Math.Max(0,Math.Min(1,f));
            return Color.FromRgb(Byte(a.R+(b.R-a.R)*f),Byte(a.G+(b.G-a.G)*f),Byte(a.B+(b.B-a.B)*f));
        }
        public static Color Hsv(double h,double s,double v) {
            h=(h%360+360)%360;
            double c=v*s,x=c*(1-Math.Abs(h/60%2-1)),m=v-c,r=0,g=0,b=0;
            switch((int)(h/60)) {
                case 0:r=c;g=x;break;case 1:r=x;g=c;break;case 2:g=c;b=x;break;
                case 3:g=x;b=c;break;case 4:r=x;b=c;break;default:r=c;b=x;break;
            }
            return Color.FromRgb(Byte((r+m)*255),Byte((g+m)*255),Byte((b+m)*255));
        }
        public static void ToHsv(Color c,ref double hue,out double saturation,out double value) {
            double r=c.R/255.0,g=c.G/255.0,b=c.B/255.0;
            double hi=Math.Max(r,Math.Max(g,b)),lo=Math.Min(r,Math.Min(g,b)),d=hi-lo;
            value=hi;saturation=hi==0?0:d/hi;
            // Preserve the last hue at the white and black edges of the picker.
            if(d==0)return;
            hue=60*(hi==r?(g-b)/d:hi==g?(b-r)/d+2:(r-g)/d+4);
            if(hue<0)hue+=360;
        }
        static double Linear(byte b) {
            double v=b/255.0;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);
        }
        static double Luma(Color c) {return .2126*Linear(c.R)+.7152*Linear(c.G)+.0722*Linear(c.B);}
        public static double Contrast(Color a,Color b) {
            double x=Luma(a)+.05,y=Luma(b)+.05;
            return Math.Max(x,y)/Math.Min(x,y);
        }
        static Color Readable(Color start,Color toward,Color background,double target) {
            if(Contrast(start,background)>=target)return start;
            double lo=0,hi=1;
            for(int i=0;i<10;i++) {
                double mid=(lo+hi)/2;
                if(Contrast(Mix(start,toward,mid),background)>=target)hi=mid;else lo=mid;
            }
            return Mix(start,toward,hi);
        }
        readonly Color hue;
        readonly double amount;
        readonly bool dark;
        public readonly Color Base,Panel,Side,Rail,Line,Rule,Thumb,Accent,Active,Primary,OnPrimary,Sky;
        public Skin(bool night,AppearanceOptions look) {
            dark=night;
            var seed=Parse(look.SkinColor);
            double h=0,s,v;
            ToHsv(seed,ref h,out s,out v);
            hue=Hsv(h,1,1);
            amount=look.TintPercent/100.0*Math.Min(1,s/.56)*Math.Min(1,v/.48);
            Base=Surface("#F5F5F6","#1D1E20",16,35,8);
            Side=Surface("#FCFCFD","#232426",22,42,4);
            Panel=Surface("#FFFFFF","#2B2C2F",29,49,2);
            Rail=Surface("#EDEDEF","#242528",22,42,11);
            Line=Surface("#E2E3E6","#3A3C40",43,68,14);
            Rule=Surface("#EDEEF0","#383A3E",41,64,10);
            Thumb=Surface("#C9CDD1","#515359",65,96,16);
            Active=Mix(Side,seed,night?.235:.17);
            Color foreground=night?Colors.White:Colors.Black;
            Color accent=Mix(seed,foreground,night?.32:.31);
            Accent=Readable(accent,foreground,Active,4.75);
            Accent=Readable(Accent,foreground,Panel,4.75);
            OnPrimary=night?Parse("#112622"):Colors.White;
            Primary=Readable(Mix(seed,foreground,night?.26:.25),foreground,OnPrimary,5.2);
            Sky=Surface("#354045","#303439",16,64,41);
        }
        Color Surface(string day,string night,int lo,int hi,int lightTint) {
            var source=Parse(dark?night:day);
            double span=dark?hi-lo:lightTint;
            double low=dark?lo:Math.Min(255,source.G+2)-lightTint;
            return Mix(source,Color.FromRgb(Byte(low+span*hue.R/255),Byte(low+span*hue.G/255),Byte(low+span*hue.B/255)),amount);
        }
    }
}
