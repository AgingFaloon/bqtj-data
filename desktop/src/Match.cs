using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Bqtj {
public class Item {
    public string t,c,w,n;
    public bool manual;
    public string Title;
    public string[] Yes,No;
    public void Init() {
        Title=Bank.Key(t); Yes=Bank.Parts(c); No=Bank.Parts(w);
    }
}
public class Skill { public string n; public string[] e; }
public class Data { public Item[] items; public Skill[] skills; public string ver; }
public enum Mark { None, Maybe, Yes }

public class Reading {
    public string Title="";
    public string[] Rows=new string[]{"","","",""};
    public Reading(){}
    public Reading(string text,params string[] rows){
        Title=text;
        Array.Copy(rows,Rows,Math.Min(4,rows.Length));
    }
}
public class Result {
    public Mark[] Marks=new Mark[4];
    public string[] Labels=new string[]{"","","",""};
    public string Title,Note;
    public bool Enhanced;
    public int Green { get { return Marks.Count(x=>x==Mark.Yes); } }
    public int Amber { get { return Marks.Count(x=>x==Mark.Maybe); } }
    public Result(Reading read){
        Title=read.Title; Note="暂未匹配";
        Array.Copy(read.Rows,Labels,4);
    }
}
public class Bank {
    public Data Data;
    Dictionary<string,Skill> byName;
    string[] tags;
    public Bank(){
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("bank.json"),Encoding.UTF8))
            Data=new JavaScriptSerializer().Deserialize<Data>(r.ReadToEnd());
        foreach(var q in Data.items)q.Init();
        byName=Data.skills.ToDictionary(s=>Key(s.n));
        tags=Data.skills.SelectMany(s=>s.e).Distinct().OrderByDescending(s=>s.Length).ToArray();
    }
    public static string Key(string raw){
        if(String.IsNullOrEmpty(raw))return "";
        string s=raw.Normalize(NormalizationForm.FormKC).ToLowerInvariant().Replace('×','*').Replace('÷','/');
        s=Regex.Replace(s,@"(?<!\d)\.|\.(?!\d)","");
        return Regex.Replace(s,@"[^\p{L}\p{Nd}\.\+\-\*/%=<>π√~]","");
    }
    public static string[] Parts(string field){
        return field.Split(new[]{" / "},StringSplitOptions.RemoveEmptyEntries).Select(Key).Where(s=>s!="").ToArray();
    }
    static int Distance(string s,string t) {
        if(s==t)return 0;
        int[] scores=new int[t.Length+1];
        for(int j=0;j<=t.Length;j++)scores[j]=j;
        for(int i=1;i<=s.Length;i++){
            int prev=scores[0]; scores[0]=i;
            for(int j=1;j<=t.Length;j++){
                int old=scores[j];
                scores[j]=Math.Min(Math.Min(scores[j-1],old)+1,prev+(s[i-1]==t[j-1]?0:1));
                prev=old;
            }
        }
        return scores[t.Length];
    }
    static double Sim(string a,string b){
        if(a==""||b=="")return 0;
        return 1.0-Distance(a,b)/(double)Math.Max(a.Length,b.Length);
    }
    // A missing negation, number or comparison can reverse the question.
    static string Critical(string s){
        return String.Join("|",Regex.Matches(s,@"\d+(?:\.\d+)?|[不无没非未错否最大小高低少多先后<>+*/%=\-]")
            .Cast<Match>().Select(m=>m.Value));
    }
    static string[] Options(Item q){return q.Yes.Concat(q.No).ToArray();}
    static bool Technical(string s){return Regex.IsMatch(s,@"[\d+*/%=<>-]");}
    // A missing level unit or a damaged place name is only repaired if the
    // entire label, including all digits and the location suffix, is in THIS
    // question. Do not use this to choose which question was asked.
    static string RepairOption(string raw,string[] choices){
        string key=Key(raw);
        if(choices.Contains(key)||key=="")return raw;
        string fixedKey=key.Replace("买验室","实验室");
        if(Regex.IsMatch(fixedKey,@"^\d+(?:实验室|实室|天空顶)"))
            fixedKey=Regex.Replace(fixedKey,@"^(\d+)","$1级");
        if(fixedKey.Contains("级实室"))fixedKey=fixedKey.Replace("级实室","级实验室");
        return fixedKey!=key && choices.Contains(fixedKey) && Critical(key)==Critical(fixedKey)?fixedKey:raw;
    }
    public Result Solve(Reading read){
        Result r=new Result(read);
        string title=Key(read.Title);
        var rows=read.Rows.Select(Key).ToArray();
        if(title.Length<3||rows.All(x=>x==""))return r;
        bool skills=title.Contains("技能")||title.Contains("英雄");
        // An explicit effect question can share its options with a recorded
        // question of the opposite polarity. Only use exact manual titles here.
        var effectTags=skills?tags.Where(x=>title.Contains(x)).ToArray():new string[0];
        bool effectQuestion=title.Contains("英雄技能") && effectTags.Length>0;
        if(effectQuestion && (effectTags.Length!=1 ||
            Regex.IsMatch(title,"以外|之外|除了|除去|除开|以下除|并非|并不|不是不|不一定|不可能不|和|以及|同时|或者|或是|也能|均可|都能|且")))
            return new Result(read){Note="复合技能题请核对"};
        bool explicitEffect=effectQuestion && Regex.IsMatch(title,
            @"^(?:以下|下列|下面)?哪(?:一)?(?:个|种|项|些)英雄技能(?:不具有|不具备|具有|具备|没有|拥有|有|能|可以|可|不会|不能|无法|不带|不含)?"+
            Regex.Escape(effectTags[0])+@"(?:的)?(?:效果|能力|作用)?$");
        var pool=new List<Tuple<Item,double,double>>();
        foreach(var q in Data.items){
            if(q.manual && explicitEffect && title!=q.Title)continue;
            if(Math.Min(q.Title.Length,title.Length)<0.68*Math.Max(title.Length,q.Title.Length))continue;
            var sim=Sim(q.Title,title);
            if(sim<0.69)continue;
            int overlap=rows.Where(x=>x!="").Distinct().Count(x=>q.Yes.Contains(x)||q.No.Contains(x));
            if(sim<0.84&&overlap<2)continue;
            if(q.manual&&overlap<2)continue;
            pool.Add(Tuple.Create(q,sim,sim+Math.Min(overlap,3)*0.043));
        }
        var top=pool.OrderByDescending(x=>x.Item3).ToArray();
        if(top.Length>0) {
            var q=top[0].Item1;
            bool strong=(top[0].Item2>=0.84 && Critical(q.Title)==Critical(title)
                &&(top.Length==1||top[0].Item3-top[1].Item3>0.045));
            if(top.Length>1&&top[0].Item3==top[1].Item3)return r;
            if(Critical(q.Title)!=Critical(title))return r;
            r.Title=q.t;
            r.Note="题库  #"+q.n+(strong?"":"  ·  题干待核");
            var choices=Options(q);
            if(strong && title==q.Title && !q.manual)
                for(int i=0;i<4;i++){
                    r.Labels[i]=RepairOption(read.Rows[i],choices);
                    rows[i]=Key(r.Labels[i]);
                }
            for(int i=0;i<4;i++){
                var a=rows[i];
                if(a.Length==0||q.No.Contains(a))continue;
                if(q.Yes.Contains(a)){r.Marks[i]=strong?Mark.Yes:Mark.Maybe;continue;}
                // Never autocorrect a number, a formula, a short label or a negation.
                if(a.Length<3||Technical(a))continue;
                var near=choices.Select(x=>new{S=x,V=Sim(x,a)}).OrderByDescending(x=>x.V).ToArray();
                var best=near.First();
                if(!q.Yes.Contains(best.S)||best.V<0.65||Critical(a)!=Critical(best.S)
                    ||(near.Length>1&&best.V-near[1].V<0.2))continue;
                r.Marks[i]=Mark.Maybe;
                r.Labels[i]=best.S+"  ·  核对原文";
            }
        }
        if(skills&&(top.Length==0||top[0].Item1.manual)){
            string tag=effectTags.FirstOrDefault();
            if(tag!=null && byName.Keys.Intersect(rows).Count()>=1){
                bool neg=Regex.IsMatch(title,"不具有|不具备|没有|不能|不可|不会|无法|不带|不含|不增加|不可以|无此");
                if(!neg&&Regex.IsMatch(title,"不|无|没|非|除|错"))return new Result(read);
                if(top.Length==0)r.Note="技能  ·  "+(neg?"不具有":"")+tag;
                for(int i=0;i<4;i++){
                    Skill skill;
                    if(!byName.TryGetValue(rows[i],out skill))continue;
                    if(top.Length!=0&&Options(top[0].Item1).Contains(rows[i]))continue;
                    if(skill.e.Length==0){
                        if(neg)r.Marks[i]=Mark.Maybe;
                        continue;
                    }
                    if(skill.e.Contains(tag)!=neg)r.Marks[i]=Mark.Yes;
                }
            }
        }
        // Two identical OCR strings on different rows are ambiguous.
        for(int i=0;i<4;i++)if(r.Marks[i]==Mark.Yes&&rows.Count(a=>a==rows[i])>1)r.Marks[i]=Mark.Maybe;
        return r;
    }
    internal string[] Vocabulary(string title,Item exact){
        var names=exact!=null?Options(exact):new string[0];
        if((exact==null||exact.manual)&&(title.Contains("技能")||title.Contains("英雄")))
            names=names.Union(byName.Keys).ToArray();
        return names;
    }
    internal string[] Vocabulary(string raw){
        string title=Key(raw);
        return Vocabulary(title,Data.items.FirstOrDefault(q=>q.Title==title));
    }
    public Result Combine(Reading first, Reading second,Reading context){
        string ta=Key(first.Title),tb=Key(second.Title);
        if(Critical(ta)!=Critical(tb))return new Result(first){Note="题干关键词不一致"};
        var exact=ta==tb?Data.items.FirstOrDefault(q=>q.Title==ta):null;
        var names=Vocabulary(ta,exact);
        first=new Reading(first.Title,first.Rows);
        second=new Reading(second.Title,second.Rows);
        bool[] conflicting=new bool[4];
        bool repaired=false;
        for(int i=0;i<4;i++){
            string[] raw={first.Rows[i],second.Rows[i],context==null?"":context.Rows[i]};
            if(exact!=null&&!exact.manual){
                for(int k=0;k<3;k++){
                    string normalized=RepairOption(raw[k],names);
                    repaired|=normalized!=raw[k];
                    raw[k]=normalized;
                }
            }
            var valid=raw.Where(v=>names.Contains(Key(v))).GroupBy(Key).Select(g=>g.First()).ToArray();
            // Any two distinct verified readings are a conflict, even if the
            // third pass happened to agree with one of them.
            conflicting[i]=valid.Length>1;
            // A contradictory digit or polarity cannot be outvoted by a single
            // dictionary hit. Ignore the optional crop when it returned junk.
            if(valid.Length==1){
                string anchor=Critical(Key(valid[0]));
                if(raw.Take(2).Any(v=>Key(v)!="" && Critical(Key(v))!=anchor))conflicting[i]=true;
                first.Rows[i]=second.Rows[i]=valid[0];
            }else if(valid.Length>1){
                first.Rows[i]=valid[0];second.Rows[i]=valid[1];
            }
        }
        var a=Solve(first);var b=Solve(second);
        if(a.Title!=b.Title&&a.Note!="暂未匹配"&&b.Note!="暂未匹配"&&a.Note!=b.Note)
            return new Result(first){Note="两次识别不一致"};
        if(a.Note=="暂未匹配")return b;
        if(b.Note=="暂未匹配")return a;
        if(repaired)a.Note+="  ·  题库校对";
        for(int i=0;i<4;i++){
            var x=Key(first.Rows[i]);var y=Key(second.Rows[i]);
            if(conflicting[i]){
                a.Marks[i]=a.Marks[i]==Mark.None&&b.Marks[i]==Mark.None?Mark.None:Mark.Maybe;
                a.Labels[i]=x==y?first.Rows[i]+"  ·  核对原文":first.Rows[i]+" / "+second.Rows[i];
                continue;
            }
            // Distinct readings with a single damaged character can agree on a
            // unique long answer. Require two other confirmed options as well.
            if(exact!=null && x!=y && x.Length>=4 && y.Length==x.Length &&
               a.Marks[i]==Mark.Maybe&&b.Marks[i]==Mark.Maybe&&a.Labels[i]==b.Labels[i]){
                var options=Options(exact);
                var correct=exact.Yes.SingleOrDefault(s=>s.Length==x.Length&&Distance(s,x)==1&&Distance(s,y)==1
                    &&options.All(o=>o==s||(Distance(o,x)>=3&&Distance(o,y)>=3)));
                if(correct!=null&&!Technical(correct)
                    &&first.Rows.Select(Key).Intersect(exact.No).Count()>=2
                    &&first.Rows.Concat(second.Rows).All(o=>Key(o)!=correct)){
                    a.Marks[i]=Mark.Yes;a.Labels[i]=correct;a.Note+="  ·  题库校对"; continue;
                }
            }
            if(a.Marks[i]==Mark.Yes&&b.Marks[i]==Mark.None&&KnownConflict(a,x,y))a.Marks[i]=Mark.Maybe;
            else if(b.Marks[i]>a.Marks[i]){
                a.Marks[i]=KnownConflict(b,y,x)?Mark.Maybe:b.Marks[i];
                a.Labels[i]=b.Labels[i];
            }else if(x==""||byName.ContainsKey(y)&&!byName.ContainsKey(x))a.Labels[i]=b.Labels[i];
        }
        for(int i=0;i<4;i++)if(a.Marks[i]==Mark.Yes){
            string label=Key(a.Labels[i]);
            for(int j=0;j<4;j++)if(i!=j&&(label==Key(first.Rows[j])||label==Key(second.Rows[j])||label==Key(a.Labels[j])))
                a.Marks[i]=Mark.Maybe;
        }
        return a;
    }
    bool KnownConflict(Result r,string right,string other){
        if(other==""||right==other)return false;
        var q=Data.items.FirstOrDefault(x=>x.t==r.Title);
        if(q!=null)return q.No.Contains(other);
        return byName.ContainsKey(other);
    }
}
}
