using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ThreadKite
{
    internal static partial class Checks
    {
        static void CheckAppearanceOptions() {
            var restored=J.Serializer().Deserialize<Options>("{\"Theme\":\"dark\",\"FontPercent\":115}");
            restored.Normalize();
            Assert(restored.CardPercent==100 && restored.FontPercent==115 && restored.TintPercent==45 && restored.SkinColor==AppearanceOptions.DefaultColor,"upgrade from v1.1");
            var bad=new AppearanceOptions{SkinColor="#12345Z",Typeface="not a local family",TintPercent=999,CardPercent=-1,FontPercent=Int32.MaxValue};
            bad.Normalize();
            Assert(bad.CardPercent==80 && bad.FontPercent==140 && bad.TintPercent==100 && bad.Typeface=="system" && bad.SkinColor==AppearanceOptions.DefaultColor,"validate style preferences");
            var storage=new Storage(FileAt("stable"));
            storage.State.SkinColor="#DF6023";storage.State.TintPercent=62;storage.State.CardPercent=115;
            storage.State.FontPercent=110;storage.State.Typeface="DengXian";storage.State.Private=true;
            Assert(storage.Save(),"save appearance");
            string original=Path.Combine(storage.Folder,"state.dpapi");
            byte[] before=File.ReadAllBytes(original);
            var check=new Storage(storage.Folder);check.Load(false);
            Assert(!check.ReadError && check.State.CardPercent==115 && check.State.FontPercent==110 && check.State.TintPercent==62 && check.State.Typeface=="DengXian" && check.State.SkinColor=="#DF6023","persist appearance and face");
            var copy=Storage.OpenPreview(storage.Folder,FileAt("preview"));
            Assert(copy.State.Private && !copy.State.Tray && copy.State.FontPercent==110,"preview starts from local preferences");
            copy.State.SkinColor="#093847";copy.State.FontPercent=85;copy.State.CardPercent=80;
            Assert(copy.Save(),"save preview only");
            var again=Storage.OpenPreview(storage.Folder,copy.Folder);
            Assert(again.State.CardPercent==80 && again.State.FontPercent==85 && again.State.SkinColor=="#093847" && File.ReadAllBytes(original).SequenceEqual(before),"preview isolation");
            string parsed;
            Assert(Skin.TryHex("  25affb  ",out parsed) && parsed=="#25AFFB" && !Skin.TryHex("#00FFFF11",out parsed) && !Skin.TryHex("#12",out parsed),"strict hex");
            foreach(string hex in Skin.Presets.Select(p=>p.Hex).Concat(new[]{"#FF0000","#00FF00","#0000FF","#FFFF00","#000000","#FFFFFF","#EEEEEE"})) {
                var c=Skin.Parse(hex);double h=199,s,v;
                Skin.ToHsv(c,ref h,out s,out v);
                Assert(Skin.Hex(Skin.Hsv(h,s,v))==hex,"HSV roundtrip "+hex);
                foreach(bool night in new[]{true,false}) {
                    foreach(int tint in new[]{0,45,100}) {
                        var skin=new Skin(night,new AppearanceOptions{SkinColor=hex,TintPercent=tint});
                        Assert(Skin.Contrast(skin.OnPrimary,skin.Primary)>=4.5 && Skin.Contrast(skin.Accent,skin.Active)>=4.5 && Skin.Contrast(skin.Accent,skin.Panel)>=4.5,"accent contrast "+hex);
                    }
                }
            }
        }
    }

    internal sealed partial class Board
    {
        PaletteRail Rail(string name) {
            return Children<PaletteRail>(root).Single(r=>AutomationProperties.GetName(r)==name);
        }
        Color Solid(string role) {return ((SolidColorBrush)UI.B(role)).Color;}
        void CheckAppearance(Action<bool> system) {
            var zero=new AppearanceOptions();
            Checks.Assert(Opt.CardPercent==100 && Opt.SkinColor==zero.SkinColor && Opt.Typeface=="system","default appearance");
            Render("review-default",1280,832);
            Checks.Assert(CardHeight==148 && Children<Scenery>(root).Count()==1 && BannerHeight==63,"default sizing and landscape");
            var surface=Solid("Panel");
            Checks.Assert(UI.B("Panel").IsFrozen,"no live brush on the regular board");
            Checks.Assert(surface.G>surface.R+2 && surface.G-surface.R<12,"mild green");
            Click("调色盘与卡片大小");Render("review-palette",1280,820);
            var oldBrush=UI.B("Panel");
            Checks.Assert(draft!=null && editor!=null && Children<PaletteRail>(root).Count()==4,"appearance inspector");
            Checks.Assert(Children<ColorField>(root).Single().ActualWidth>225,"saturation plane measured");
            Checks.Assert(Children<ScrollViewer>(editor.Host).First().ScrollableHeight<1,"complete palette visible");
            Checks.Assert(Children<TextBlock>(editor.Host).Any(t=>t.Text.Contains("一屏")),"card capacity in preview");
            Click("配色，藤紫");
            Checks.Assert(Opt.SkinColor==zero.SkinColor && draft.SkinColor=="#987AE1","color edits are temporary");
            Checks.Assert(oldBrush==UI.B("Panel") && !oldBrush.IsFrozen && Solid("Panel")!=surface,"live color on existing cards");
            var field=Children<ColorField>(root).Single();
            field.Pick(-50,field.ActualHeight+10);
            Checks.Assert(draft.SkinColor=="#000000","picker clamps edges");
            Rail("色相").Value=240;field.Pick(field.ActualWidth,0);
            Checks.Assert(draft.SkinColor=="#0000FF","hue and brightness");
            var hex=Children<TextBox>(root).Single(t=>t.Name=="ColorHex");
            hex.Text="#C9A";
            Checks.Assert(!FindButton("保存外观").IsEnabled,"no invalid color saved");
            hex.Text="708fea";
            Checks.Assert(draft.SkinColor=="#708FEA" && FindButton("保存外观").IsEnabled,"manual hex entry");
            Rail("底色浓度").MoveTo(-100);
            Checks.Assert(draft.TintPercent==0 && Solid("Base")==Skin.Parse("#1D1E20") && draft.SkinColor=="#708FEA","neutral surfaces keep chosen accent");
            Rail("底色浓度").MoveTo(1000);
            Checks.Assert(draft.TintPercent==100,"tint maximum");
            Rail("底色浓度").Value=63;
            Rail("卡片大小").Value=110;
            Checks.Assert(Opt.CardPercent==100 && draft.CardPercent==110 && UI.TextScale==1,"spacing independent of text");
            Rail("界面字号").Value=110;
            Checks.Assert(Opt.FontPercent==100 && UI.TextScale==1.1 && draft.CardPercent==110 && editor.Host.Parent==root,"live font");
            Render("review-custom",1280,820);
            Click("切换到浅色主题");Render(null,1280,820);
            Checks.Assert(!Theme.Dark && draft!=null && draft.SkinColor=="#708FEA" && draft.FontPercent==110,"preserve draft while switching to light");
            Click("切换到深色主题");Render(null,1280,820);
            Checks.Assert(Theme.Dark && draft.TintPercent==63 && draft.CardPercent==110,"preserve draft across theme changes");
            Click("取消外观");Render(null,1280,832);
            Checks.Assert(editor==null && Opt.SkinColor==zero.SkinColor && Solid("Panel")==surface && UI.B("Panel").IsFrozen && UI.TextScale==1 && CardHeight==148,"cancel restores all");
            Click("调色盘与卡片大小");Render(null,1280,820);
            Click("配色，海蓝");Rail("底色浓度").Value=76;
            Rail("卡片大小").Value=95;Rail("界面字号").Value=105;
            Render(null,1280,820);Click("选择界面字体");
            RenderMenuForTest();
            Checks.Assert(popup!=null && FindButton("系统默认")!=null,"font menu");
            var face=Skin.InstalledFaces().FirstOrDefault(k=>k.Key!="system");
            if(face.Key!=null){Click(face.Value);Checks.Assert(draft.Typeface==face.Key,"select installed typeface");}
            else CloseTransient();
            Render(null,1280,820);Click("保存外观");
            Checks.Assert(editor==null && Opt.SkinColor=="#4799E2" && Opt.TintPercent==76 && Opt.CardPercent==95 && Opt.FontPercent==105,"commit all current values");
            Render("review-blue",1280,800);
            ChangeTheme("system");system(false);CheckTheme();Render("review-custom-light",1240,800);
            Checks.Assert(!Theme.Dark && Opt.SkinColor=="#4799E2","theme independent of seed");
            system(true);CheckTheme();Render(null,1240,800);
            Checks.Assert(Theme.Dark && Opt.SkinColor=="#4799E2","follow OS after changing skin");
            Click("调色盘与卡片大小");Render("review-palette-small",760,500);
            Click("恢复默认外观");Render(null);
            Click("保存外观");
            Checks.Assert(Opt.FontPercent==100 && Opt.CardPercent==100 && Opt.Typeface=="system" && Opt.SkinColor==zero.SkinColor && Opt.Theme=="system","restore defaults without changing mode");
            foreach(var wh in new[]{new[]{1280,720},new[]{1200,620},new[]{1186,902}}) {
                Render(null,wh[0],wh[1]);Click("调色盘与卡片大小");Render(null,wh[0],wh[1]);
                Click("卡片适合窗口");
                var chosen=draft.CardPercent;
                Click("保存外观");Render("review-fit-"+wh[0],wh[0],wh[1]);
                Checks.Assert(scroll.ScrollableHeight<1 && Opt.FontPercent==100 && chosen==Opt.CardPercent,"fit window "+wh[0]);
                Console.WriteLine("Fit "+wh[0]+"x"+wh[1]+" cards="+chosen+"% text="+Opt.FontPercent+"%");
            }
            ChangeCardSize(100);
            ChangeTheme("dark");
            ShowSettings();Render("review-settings",1180,810);
            Click("放大卡片");Checks.Assert(Opt.CardPercent==105 && Opt.FontPercent==100,"settings larger cards");
            Render(null);Click("还原默认卡片");Render(null);
            Click("打开调色盘");Render(null);
            Checks.Assert(Model.Page=="home" && draft!=null,"actual cards previewed from settings");
            Click("取消外观");Checks.Assert(Model.Page=="settings" && draft==null,"return to settings");
            Navigate("home");
            foreach(int cardSize in new[]{80,100,125})foreach(int fontSize in new[]{80,100,140}) {
                ChangeCardSize(cardSize);ChangeFont(fontSize);
                Render(null,760,500);
                var samples=Children<TextBlock>(root).Where(x=>x.Name=="CardExcerpt").ToList();
                Checks.Assert(samples.All(t=>t.FontSize==UI.Type(12)),"card text follows font preference "+cardSize+"/"+fontSize);
                var labels=Children<TextBlock>(root).Where(t=>t.Name=="OverviewLabel").ToArray();
                Checks.Assert(labels.Length==4 && labels.All(t=>t.FontWeight==FontWeights.Bold && t.FontSize>=UI.Type(13.5)),"bold compact overview "+cardSize+"/"+fontSize);
                var iconCount=Children<Viewbox>(root).Count(v=>v.Name=="OverviewIcon");
                Checks.Assert(iconCount==(fontSize==140?0:4),"compact overview reserves space for large text "+cardSize+"/"+fontSize);
                Checks.Assert(samples.Count>0 && samples.All(x=>x.MaxHeight>=x.LineHeight*2 && ((Grid)x.Parent).RowDefinitions[2].ActualHeight>=x.LineHeight*2-1),"space for two lines "+cardSize+"/"+fontSize);
            }
            ChangeFont(100);ChangeCardSize(100);
            Render("review-13",1280,890);
            ChangeTheme("light");Render("review-light",1280,890);ChangeTheme("dark");
        }
        void CheckFourRows(Snapshot sample) {
            var standard=InitialSize(new Rect(0,0,1920,1032),new Options());
            Checks.Assert(standard==new Size(1280,832),"default window accommodates four rows");
            var restored=InitialSize(new Rect(0,0,1920,1032),new Options{Width=1254.5,Height=767.5});
            Checks.Assert(restored==new Size(1254.5,767.5),"preserve fractional window dimensions");
            var constrained=InitialSize(new Rect(0,0,1130,680),new Options());
            Checks.Assert(constrained.Width<=1130 && constrained.Height<=680,"respect work area");
            var additions=new List<Session>();
            string[] titles={"导出构建日志","检查空状态文案","复核分页排序"};
            string[] messages={"保留失败步骤的上下文，已验证多语言日志的编码。","搜索无结果时显示清除筛选入口。","已验证升序、降序和跨页选择，列表不会重复显示。"};
            ChangeTheme("light");
            for(int n=13;n<=16;n++) {
                if(n>13) {
                    var s=new Session("Codex","extra-"+n,"","极光工作台",titles[n-14]);
                    s.Group=J.Digest("demo",s.Project);s.Begin("extra",J.Now-3600000,"");s.Say(messages[n-14],J.Now-3200000);s.End("done",J.Now-3000000);
                    additions.Add(s);sample.Tasks.Add(s);Bind(sample,true);
                }
                foreach(var size in new[]{standard,restored,new Size(1200,803),new Size(1259,851),new Size(1280,720)}) {
                    string file=n==13 && size.Width==1259?"release-light-13":n==16 && size==standard?"release-light-16":n==16 && size==restored?"release-restored-16":null;
                    Render(file,size.Width,size.Height,size==standard?1.5:2);
                    AssertGrid(n,size);
                }
            }
            Opt.Layout="list";Render("release-list",1120,670);
            var rows=Children<TextBlock>(root).Where(t=>t.Name=="ListExcerpt").ToList();
            Checks.Assert(rows.Count==16 && rows.All(t=>t.Foreground==UI.B("Progress")),"list summaries");
            Opt.Layout="board";Render(null,1280,832);
            Checks.Assert(Children<TextBlock>(root).Where(t=>t.Name=="CardExcerpt").Count(t=>t.Foreground==UI.B("CardProgress") && t.FontSize==UI.Type(12))==16,"board summaries");
            Opt.Layout="cards";ChangeTheme("dark");Render("release-dark-16",standard.Width,standard.Height);
            AssertGrid(16,standard);
            foreach(var s in additions)sample.Tasks.Remove(s);
            Bind(sample,true);
            Checks.Assert(Opt.CardPercent==100 && Opt.FontPercent==100,"layout never writes user zoom");
        }
        void AssertGrid(int count,Size size) {
            var cards=Children<Grid>(root).Where(g=>g.Name=="SessionCard").ToArray();
            var excerpts=Children<TextBlock>(root).Where(t=>t.Name=="CardExcerpt").ToArray();
            var label=size+" / "+count;
            Checks.Assert(cards.Length==count && CardColumns==4,"four columns "+label);
            var extent=cards.Max(g=>g.TranslatePoint(new Point(0,g.ActualHeight+g.Margin.Bottom),root).Y);
            if(count==16)Console.WriteLine("Full grid "+label+" banner="+BannerHeight+" height="+CardHeight+" bottom="+extent+" scroll="+scroll.ScrollableHeight);
            Checks.Assert(scroll.ScrollableHeight<1 && extent<=size.Height-5,"complete fourth row "+label);
            Checks.Assert(BannerHeight==(size.Height>=850?66:size.Height>=740?63:59),"overview midpoint "+label);
            var labels=Children<TextBlock>(root).Where(t=>t.Name=="OverviewLabel").ToArray();
            var icons=Children<Viewbox>(root).Where(t=>t.Name=="OverviewIcon").ToArray();
            Checks.Assert(labels.Length==4 && labels.All(t=>t.FontSize==UI.Type(16) && t.FontWeight==FontWeights.Bold),"emphasized overview labels "+label);
            Checks.Assert(icons.Length==4 && icons.All(v=>v.Width==UI.Type(21) && v.Height==v.Width && Children<System.Windows.Shapes.Path>(v).Single().StrokeThickness==2.3),"emphasized overview icons "+label);
            Checks.Assert(excerpts.Length==count && excerpts.All(t=>t.Foreground==UI.B("CardProgress") && t.MaxHeight>=2*t.LineHeight && t.FontSize==UI.Type(12)),"all progress lines including prompts "+label);
            var contrast=Skin.Contrast(Solid("CardProgress"),Solid("Panel"));
            Checks.Assert(contrast>=4.5 && contrast<Skin.Contrast(Solid("Progress"),Solid("Panel")),"subdued but readable card text "+label);
            Checks.Assert(cards.All(c=>((Grid)c.Children[1]).Children.OfType<TextBlock>().Any(t=>t.Foreground==UI.B("Ink"))),"titles unchanged "+label);
        }
        void RenderMenuForTest() {
            root.Measure(new Size(wide,high));root.Arrange(new Rect(0,0,wide,high));root.UpdateLayout();
        }
    }
}
