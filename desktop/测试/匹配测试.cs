using System;

using System.Diagnostics;
using System.IO;
using System.Linq;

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
    }
    static void Probe(Bank b,string title,string wanted,params string[] rows){
        Reading read=new Reading(title,rows);
        var r=b.Combine(read,read,null);
        Console.WriteLine("{0} | {1} | {2} / expected {3}",title,r.Note,Marks(r),wanted);
        Check(Marks(r)==wanted,title);
    }
    public static int Main(){
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        Bank b=new Bank();
        Logic(b);
        Probe(b,"以下哪个英雄技能具有回复生命值的效果","YY--","吞噬","群体圣光","双持","狂暴");
        Probe(b,"以下哪个英雄技能具有减少弹药消耗的效果","-YY-","反制","金刚钻","狂暴","双持");
        Probe(b,"以下哪个英雄技能不具有回复生命值的效果","Y---","馈赠","吞噬","群体圣光","反转术");
        Probe(b,"以下哪个英雄技能不具有减少弹药消耗的效果","--YY","金刚钻","狂暴","反制","双持");
        Probe(b,"以下哪个英雄技能不具有增加防御力的效果","-Y?-","翻滚","远视","尖叫","真空");
        Probe(b,"以下哪个英雄技能不具有回复生命值的效果","-Y--","反击","双持","血盾","全域圣光");
        Probe(b,"以下哪个英雄技能具有回复生命值的效果","??--","吞噬","吞噬","狂暴","双持");
        Probe(b,"以下哪个英雄技能具有回复生命值和增加防御力的效果","----","吞噬","反击","双持","血盾");
        Probe(b,"以下哪个英雄技能不具有回复生命值以外的效果","----","吞噬","反击","双持","血盾");
        var yes=new Reading("以下哪个英雄技能具有回复生命值的效果","吞噬","群体圣光","双持","狂暴");
        var no=new Reading("以下哪个英雄技能不具有回复生命值的效果",yes.Rows);
        Check(b.Combine(yes,no,null).Green==0,"conflicting polarity");
        Console.WriteLine("Failed: "+issues);
        return issues>0?1:0;
    }
}
}
