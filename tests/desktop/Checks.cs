using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading;

namespace Bqtj {
public static class Checks {
    static int issues=0;
    static void Check(bool ok,string name){
        if(!ok){Console.WriteLine("FAIL: "+name);issues++;}
    }
    static string Marks(Result r){
        return String.Join("",r.Marks.Select(x=>x==Mark.Yes?"Y":x==Mark.Maybe?"?":"-"));
    }
    static void Logic(Bank b){
        int tested=0;
        foreach(var q in b.Data.items) {
            var pool=Bank.Parts(q.c).Concat(Bank.Parts(q.w)).ToArray();
            foreach(var x in pool){
                var opts=new[]{x}.Concat(pool.Where(y=>y!=x)).Take(4).ToArray();
                var r=b.Solve(new Reading(q.t,opts));
                Check((r.Marks[0]==Mark.Yes)==q.Yes.Contains(x),"#"+q.n+" "+x);
                tested++;
            }
        }
        Console.WriteLine("Checked {0} questions, {1} options.",b.Data.items.Length,tested);
        var lab=b.Data.items.Single(x=>x.n=="72");
        var ice=b.Data.items.Single(x=>x.n=="88");
        var wrong=new Reading(ice.t,"99买验室顶层","98买验室中层","98天空顶","96实室入口");
        var fixedText=b.Combine(wrong,wrong,null);
        Check(Marks(fixedText)=="--Y-","level restoration");
        Check(String.Join("|",fixedText.Labels)=="99级实验室顶层|98级实验室中层|98级天空顶|96级实验室入口","all choices");
        Check(wrong.Rows[0]=="99买验室顶层","preserve original readings");
        Check(b.Solve(new Reading(ice.t,"99天空顶","98级实验室中层","96级实验室入口")).Green==0,"wrong level");
        Check(b.Combine(wrong,new Reading(ice.t,"99买验室顶层","98买验室中层","99天空顶","96实室入口"),null).Green==0,"conflicting level");
        Check(b.Combine(wrong,new Reading(ice.t.Replace("30.4","304"),wrong.Rows),null).Green==0,"version decimal");
        Check(b.Solve(new Reading(ice.t.Replace("30.4","4"),wrong.Rows)).Green==0,"version loss");
        var l1=new Reading(lab.t,"买验室入口","买验室中层","买验室底层","买验室顶层");
        var l2=new Reading(lab.t,"实验室入口","实验室中层","实验室顶层","实验室底层");
        Check(Marks(b.Combine(l1,l1,null))=="--Y-","correct suffix");
        Check(Marks(b.Combine(l2,l2,null))=="---Y","shuffled choices");
        Check(b.Combine(l1,l2,l1).Green==0,"contradictory floor");
        Check(b.Combine(l1,l1,l2).Green==0,"third reading disagrees");
        var dup=new Reading(lab.t,"买验室底层","实验室底层","实验室入口","实验室中层");
        Check(Marks(b.Combine(dup,dup,null))=="??--","duplicate resolved label");
        Check(b.Solve(new Reading(lab.t,"实验室低层","买验室中层","实验室顶层","实验室入口")).Green==0,"unknown floor");
        Check(b.Solve(new Reading("任意标题","买验室底层")).Labels[0]=="买验室底层","no global rewrite");
        Check(Marks(b.Solve(new Reading("以下哪个英雄技能不具有回复生命值的效果","群体圣光","吞噬","万毒共鸣","血盾")))=="--Y-","dynamic alternative with manual item");
        Check(Marks(b.Solve(new Reading("以下哪个英雄技能具有召唤的效果","妖魅","真空","群蜂","防毒面具")))=="--Y-","summon");
        Check(Marks(b.Solve(new Reading("以下哪个英雄技能有概率有概率瞬间释放多次","欺凌","怒蜂","定点轰炸","湮灭")))=="--Y-","repeated tag");
        Check(Marks(b.Solve(new Reading("哪个技能升级至第9级后，无需装备也有效果？","滑翔","近视","翻滚","远视")))=="Y-Y-","both");
        Check(Marks(b.Solve(new Reading("以下哪个英雄技能具有增加防御力的效果","翻滚","远视","真空","双持")))=="Y-Y-","dynamic two");
        Check(Marks(b.Solve(new Reading("以下哪个英雄技能不具有增加防御力的效果","翻滚","远视","尖叫","真空")))=="-Y?-","missing label");
        Check(Marks(b.Solve(new Reading("以下哪个英雄技能可增加伤害输出","尖叫","翻滚","精准","群体圣光")))=="--Y-","skill");
        Check(b.Solve(new Reading("不是游戏","真空","双持","精准","反制")).Green==0,"unknown");
        Check(b.Solve(new Reading("进入军队后需要多少贡献才能开启争霸？","100","1100","500","不需要")).Green==0,"digit");
        Check(b.Solve(new Reading("无尽模式首领可能掉落的物品是","腐蚀芯片","远古宝箱")).Green==0,"negation");

        // Reuse of the manual question's options must not invert the effect.
        var heal=new Reading("以下哪个英雄技能具有回复生命值的效果","吞噬","群体圣光","双持","狂暴");
        var negative=new Reading("以下哪个英雄技能不具有回复生命值的效果",heal.Rows);
        Check(Marks(b.Combine(heal,heal,null))=="YY--","positive healing despite #618");
        Check(b.Combine(heal,negative,null).Green==0,"inconsistent effect polarity");
        Check(Marks(b.Solve(new Reading("以下哪个英雄技能具有减少弹药消耗的效果","反制","金刚钻","狂暴","双持")))=="-YY-","positive ammo despite #619");
        Check(b.Solve(new Reading("以下哪个英雄技能具有回复生命值和增加防御力的效果","吞噬","反击","双持","血盾")).Green==0,"multiple tags");
        Check(b.Solve(new Reading("以下哪个英雄技能不具有回复生命值以外的效果","吞噬","反击","双持","血盾")).Green==0,"compound question");
    }
    static void Save(Form window,string path){
        using(Bitmap img=new Bitmap(window.Width,window.Height)){
            window.DrawToBitmap(img,new Rectangle(Point.Empty,window.Size));
            img.Save(path);
        }
    }
    static void TestUi(Bank b,Vision v){
        using(var home=new Desk(b,true)){
            home.Show();home.Refresh();Application.DoEvents();Save(home,"desk.png");home.Close();
        }
        var pt=Screen.PrimaryScreen.WorkingArea.Location;
        pt.Offset(60,70);
        using(var d=new Preview(b,1))
        using(var overlays=new Indicators()){
            d.Location=pt;d.StartPosition=FormStartPosition.Manual;d.Show();
            Application.DoEvents();Thread.Sleep(120);Application.DoEvents();
            var fg=Win.GetForegroundWindow();
            overlays.Show(d.Result,d.RowAnchor,1);
            Application.DoEvents();
            Console.WriteLine("Preview {0} before {1} after {2} badges {3}",d.Handle,fg,Win.GetForegroundWindow(),String.Join(" ",overlays.Forms.Where(f=>f.IsUp).Select(f=>f.Handle)));
            Check(fg==Win.GetForegroundWindow(),"no activation");
            Check(overlays.Forms.Count(x=>x.IsUp)==2,"dual markers");
            Thread.Sleep(120);
            if(Win.GetForegroundWindow()==d.Handle){
                using(var image=new Bitmap(d.ClientSize.Width,d.ClientSize.Height)){
                    using(var g=Graphics.FromImage(image))g.CopyFromScreen(d.PointToScreen(Point.Empty),Point.Empty,image.Size);
                    image.Save("demo.png");
                    var cap=new Pixels(image);
                    int greens=0;
                    for(int y=132;y<=156;y++)for(int x=36;x<60;x++)
                        if(cap.G(x,y)>190&&cap.R(x,y)<135)greens++;
                    Console.WriteLine("Badge pixels: "+greens);
                    Check(greens>100,"green marker displayed");
                }
            }
            foreach(int i in new[]{0,2}){
                var f=overlays.Forms[i];int styles=Win.GetWindowLong(f.Handle,-20);
                Check((styles&Badge.PassStyle)==Badge.PassStyle,"overlay styles");
                var p=d.RowAnchor(i);
                Check(f.Bounds.Contains(p),"marker within row");
                var receiver=Win.GetAncestor(Win.WindowFromPoint(p),2);
                Console.WriteLine("Row {0} target is preview: {1}  style {2:X}",i+1,receiver==d.Handle,styles);
                Check(receiver==d.Handle,"hit test");
            }
            overlays.Clear();
            Check(!overlays.Forms.Any(x=>x.IsUp),"clear on leave");
            d.Close();
        }
        if(!File.Exists("t48.png"))return;
        using(var test=new Form())
        using(var src=new Bitmap("t48.png"))
        using(var patch=src.Clone(new Rectangle(440,360,600,580),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        using(var ink=new Indicators()){
            test.AutoScaleMode=AutoScaleMode.None;test.StartPosition=FormStartPosition.Manual;
            test.FormBorderStyle=FormBorderStyle.None;test.TopMost=true;test.ShowInTaskbar=false;
            test.ClientSize=patch.Size;test.Location=pt;test.BackgroundImage=patch;
            test.Show();test.Refresh();Application.DoEvents();Thread.Sleep(180);
            var loc=test.PointToScreen(Point.Empty);
            var target=new Target(loc.X,loc.Y,1);
            var frame=Panel.Capture(target,null);
            Check(frame!=null,"live screen");
            if(frame!=null){
                var r=v.Process(b,frame,false);
                Check(Marks(r)=="--Y-","live capture recognition");
                var original=Win.GetForegroundWindow();
                ink.Show(r,frame.RowPoint,1);Application.DoEvents();Thread.Sleep(120);
                Console.WriteLine("Live owner {0} before {1} after {2} badge {3}",test.Handle,original,Win.GetForegroundWindow(), ink.Forms[2].Handle);
                Check(original==Win.GetForegroundWindow(),"no activation live");
                Check(frame.Same(Panel.Capture(target,null)),"own overlay excluded");
                Check(Win.GetAncestor(Win.WindowFromPoint(frame.RowPoint(2)),2)==test.Handle,"live passthrough");
                Console.WriteLine("Live frame "+Marks(r));
            }
            ink.Clear();test.Close();
        }
    }
    // a,b = the two gameplay recordings. t = 1.0 regression samples.
    // The replay input is a 600 x 580 BGRA panel, with no desktop/assistant UI.
    static void Replay(string path,Vision vision,Bank bank){
        string id=Path.GetFileNameWithoutExtension(path);
        string[] cases={
            "a2 a55 b40 b42 b47||",
            "a6 a8 a12|--Y-|妖魅,真空,群蜂,防毒面具",
            "a17 a19 a23 a27 a32|---Y|爆石,快感,七步毒,击中溅射",
            "a35 a36 a37|--Y-|创世计划,鬼爵的新宠,地牢曙光,鬼爵驾临",
            "a40 a41 a42|---Y|翻滚,真空,嘲讽,复仇",
            "a46 a47 a49 a52|--Y-|欺凌,怒蜂,定点轰炸,湮灭",
            "b1 b2 b5 b8 b12 b17|--Y-|99级实验室顶层,98级实验室中层,98级天空顶,96级实验室入口",
            "b21 b22 b23|Y---|熔炼,神器宝箱的开启,秘境,稀有宝箱的开启",
            "b26 b28 b32 b34|--Y-|群体圣光,吞噬,万毒共鸣,血盾",
            "b37 b38|-Y--|稀有宝箱,远古宝箱,竞技场兑换,黑市兑换",
            "b43 b44 b45|Y---|猎鹰狙击枪,轰锤火炮,尘暴步枪,7级地震发生器装置",
            "t0 t10|---Y|","t17 t36.8|--Y-|","t44|-Y--|","t48 t64|--Y-|","t81 t84|---Y|"
        };
        var sample=cases.Select(line=>line.Split('|')).Single(row=>row[0].Split(' ').Contains(id));
        var bytes=File.ReadAllBytes(path);
        if(bytes.Length!=600*580*4)throw new InvalidDataException(path);
        var sw=Stopwatch.StartNew();
        var panel=Panel.Inspect(new Target(0,0,1),new Pixels(600,580){B=bytes});
        Check((panel==null)==(sample[1]==""),id+" visibility");
        if(panel==null){Console.WriteLine("{0} hidden",id);return;}
        var result=vision.Process(bank,panel,false);
        string rows=String.Join(",",result.Labels);
        Console.WriteLine("{0} {1} {2} {3} {4}ms",id,Marks(result),result.Title,rows,sw.ElapsedMilliseconds);
        Check(result.Enhanced,id+" enhanced");
        if(id=="b5"){
            using(var recognizer=new OfflineOcr(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ocr"))){
                float[] confidence;
                var original=recognizer.Read(panel,0,out confidence);
                Check(Bank.Key(original.Title)==bank.Data.items.Single(q=>q.n=="88").Title,"raw version + stem");
                Check(String.Join(",",original.Rows)==sample[2],"raw lab labels before matching");
            }
        }
        Check(Marks(result)==sample[1],id+" markers");
        if(sample[2]!="")Check(rows==sample[2],id+" labels");
        if(sample[2].Contains("实验室"))Check(result.Title==bank.Data.items.Single(q=>q.n=="88").t,id+" version");
    }
    public static int Run(string[] args){
        var b=new Bank();
        using(var v=new Vision()){
        if(v.FallbackReason!=null)Console.WriteLine("Offline engine unavailable: "+v.FallbackReason);
        foreach(string path in args.Where(x=>x.EndsWith(".raw")))Replay(path,v,b);
        if(args.Contains("--ui"))TestUi(b,v);
        if(!args.Contains("--fast"))Logic(b);
        foreach(string path in args.Where(x=>x.EndsWith(".png"))){
            using(var src=new Bitmap(path)){
                var sw=Stopwatch.StartNew();
                var t=Target.Estimate(new Rectangle(7,360,1410,900));
                var f=Panel.Capture(t,src);
                string key=Path.GetFileNameWithoutExtension(path);
                Console.WriteLine("{0} {1}",key,f==null?"hidden":String.Format("dx={0} dy={1} boxes={2}",f.X,f.Y,f.Rows));
                string expected=key=="t0"||key=="t10"?"---Y":key=="t17"||key=="t36.8"?"--Y-":key=="t44"?"-Y--":key=="t48"||key=="t64"?"--Y-":key=="t81"||key=="t84"?"---Y":"";
                Check((f==null)==(expected==""),key+" visible");
                if(f==null)continue;
                Result res=v.Process(b,f,true);
                if(args.Contains("--explore"))for(int j=0;j<4;j++)Console.WriteLine("Extra "+j+" "+String.Join("|",v.WithContext(f,j).Rows));
                Console.WriteLine("{0} {1} {2}ms",res.Note,Marks(res),sw.ElapsedMilliseconds);
                Check(Marks(res)==expected,key+" result");
            }
        }
        }
        Console.WriteLine("Failures: "+issues);
        return issues>0?1:0;
    }
#if TEST
    [STAThread] public static int Main(string[] args){
        if(Environment.OSVersion.Platform==PlatformID.Win32NT){Win.Dpi();Application.EnableVisualStyles();}
        return Run(args);
    }
#endif
}
}

