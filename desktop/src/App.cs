using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;

[assembly: System.Reflection.AssemblyVersion("1.1.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.1.0")]

namespace Bqtj {
// Main console for the native assistant.
class Desk : Form {
    readonly Bank bank;
    readonly Indicators badges=new Indicators();
    readonly Timer timer=new Timer{Interval=135};
    readonly float z;
    readonly Button pause,adjust,demo;
    Preview preview;
    Vision vision;
    bool running=true,working;
    string status="等待游戏窗口",detail="打开趣味问答，再点一下游戏窗口。";
    int epoch,calibrating;
    IntPtr bound,active,firstWindow;
    Point first;
    Size boundSize;
    Target manual;
    Panel previous;
    Result current;
    DateTime stopPicking;
    readonly Stopwatch elapsed=new Stopwatch();

    public Desk(Bank data,bool test){
        bank=data;z=Style.Zoom();
        Text="爆枪答题助手  1.1.1";BackColor=Style.Bg;
        AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        ClientSize=new Size((int)(408*z),(int)(526*z));
        var area=Screen.PrimaryScreen.WorkingArea;
        StartPosition=FormStartPosition.Manual;
        Location=new Point(Math.Max(area.Left,area.Right-Width-30),area.Top+Math.Max(0,(area.Height-Height)/2));
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        pause=Style.Button(this,z,"暂停识别",22,418,146,44,true,Toggle);
        adjust=Style.Button(this,z,"手动定位",178,418,100,44,false,Calibrate);
        demo=Style.Button(this,z,"试用标记",288,418,98,44,false,Demo);
        if(!test){
            timer.Tick+=delegate { try{TickNow();}catch(Exception ex){Fail(ex);} };
            Shown+=delegate { WarmUp();timer.Start(); };
        }
    }
    async void WarmUp(){
        working=true;
        try{
            var ready=await Task.Run(()=>new Vision());
            if(IsDisposed){ready.Dispose();return;}
            vision=ready;
            Invalidate();
        }catch(Exception ex){if(!IsDisposed)Fail(ex);}
        finally{working=false;}
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        epoch++;timer.Stop();timer.Dispose();EndPick();
        if(preview!=null&&!preview.IsDisposed)preview.Close();
        badges.Dispose();
        if(!working && vision!=null)vision.Dispose();
        base.OnFormClosed(e);
    }
    void State(string title,string note){
        if(status==title&&detail==note)return;
        status=title;detail=note;Invalidate();
    }
    void Forget(){
        if(previous!=null||current!=null){epoch++;previous=null;current=null;Invalidate();}
        badges.Clear();
    }
    void Fail(Exception ex){
        Forget();running=false;EndPick();pause.Text="重新识别";
        State("识别已停止",ex.GetBaseException().Message);
    }
    void Toggle(){
        EndPick();running=!running;Forget();
        pause.Text=running?"暂停识别":"继续识别";
        if(!running)State("已暂停","识别与悬浮标记均已关闭。");
        else State("等待游戏窗口","打开趣味问答，再点一下游戏窗口。");
    }
    void Demo(){
        EndPick();Forget();
        preview=new Preview(bank,z);
        preview.Icon=Icon;
        preview.FormClosed+=delegate {
            preview=null;badges.Clear();
            State(running?"等待游戏窗口":"已暂停",running?"打开趣味问答，再点一下游戏窗口。":"识别与悬浮标记均已关闭。");
        };
        State("演示中","使用示例题目，暂时停止屏幕识别。");
        preview.ShowDialog(this);
    }
    void EndPick(){
        if(calibrating>0)Win.UnregisterHotKey(Handle,91);
        calibrating=0;adjust.Text=manual==null?"手动定位":"恢复自动";
    }
    void Calibrate(){
        if(calibrating>0){EndPick();return;}
        Forget();
        if(manual!=null){manual=null;bound=IntPtr.Zero;adjust.Text="手动定位";return;}
        var choice=MessageBox.Show(this,
            "仅在自动识别找不到答题框时使用。请先让游戏显示四个选项。\r\n\r\n"+
            "1. 切回游戏，鼠标指向第一行勾选框中心，按 F8。\r\n"+
            "2. 再指向第四行勾选框中心，按 F8。\r\n\r\n"+
            "不用点选答案。60 秒后自动取消，定位结果只在本次运行有效。",
            "用两个位置校准",MessageBoxButtons.OKCancel,MessageBoxIcon.Information);
        if(choice!=DialogResult.OK)return;
        if(!Win.RegisterHotKey(Handle,91,0x4000,(int)Keys.F8)){
            MessageBox.Show(this,"F8 正被其他程序使用，无法开始定位。");return;
        }
        calibrating=1;stopPicking=DateTime.UtcNow.AddSeconds(60);
        adjust.Text="取消定位";State("定位  1 / 2","在游戏内指向第一个勾选框中心，按 F8。");
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&m.WParam.ToInt32()==91&&calibrating>0){
            try{PickPoint();}catch(Exception e){Fail(e);}return;
        }
        base.WndProc(ref m);
    }
    void PickPoint(){
        var win=Win.GetForegroundWindow();var pt=Cursor.Position;
        Rectangle area=Win.Client(win);
        if(win==IntPtr.Zero||win==Handle||!area.Contains(pt)){
            State("请先切回游戏","在游戏窗口内指向勾选框，然后按 F8。");return;
        }
        pt.Offset(-area.X,-area.Y);
        if(calibrating==1){
            firstWindow=win;first=pt;calibrating=2;
            State("定位  2 / 2","指向第四个勾选框中心，按 F8。");return;
        }
        var candidate=Target.FromRows(first,pt);
        if(candidate==null||firstWindow!=win){
            calibrating=1;State("请重新定位","回到同一窗口，先指向第一个勾选框按 F8。");return;
        }
        manual=candidate;bound=win;boundSize=area.Size;
        EndPick();running=true;pause.Text="暂停识别";State("手动定位完成","保持游戏窗口大小不变。");
    }
    Panel Fresh(IntPtr w){
        if(w==IntPtr.Zero||Win.IsIconic(w)||Win.GetForegroundWindow()!=w)return null;
        Rectangle area=Win.Client(w);
        if(area.Width<300||area.Height<305)return null;
        Target t;
        if(manual!=null){
            if(w!=bound||area.Size!=boundSize)return null;
            t=new Target(area.Left+manual.Origin.X,area.Top+manual.Origin.Y,manual.Scale);
        }else t=Target.Estimate(area);
        // Never read the whole desktop or the adjacent search window.
        var crop=t.Bounds;
        var inner=Rectangle.FromLTRB(crop.X+crop.Width/12,crop.Y+crop.Height/23,
            crop.Right-crop.Width/18,crop.Bottom-crop.Height/12);
        if(!area.Contains(inner)||!SystemInformation.VirtualScreen.Contains(inner))return null;
        return Panel.Capture(t,null);
    }
    async void Analyze(Panel frame,IntPtr owner,int sequence){
        working=true;
        try{
            var answer=await Task.Run(()=>{
                if(vision==null)vision=new Vision();
                return vision.Process(bank,frame,false);
            });
            if(IsDisposed||sequence!=epoch||!running||preview!=null)return;
            var now=Fresh(owner);
            if(!frame.Same(now)){Forget();return;}
            current=answer;
            badges.Show(answer,frame.RowPoint,frame.Area.Scale);
            string count=answer.Green+" 项匹配"+(answer.Amber>0?"   ·   "+answer.Amber+" 项待核":"");
            State(answer.Green+answer.Amber>0?count:"没有可靠答案",
                answer.Note+"    /    "+elapsed.ElapsedMilliseconds+" ms");
            Invalidate();
        }catch(Exception ex){if(!IsDisposed&&sequence==epoch)Fail(ex);}
        finally{working=false;if(IsDisposed&&vision!=null)vision.Dispose();}
    }
    public void TickNow(){
        if(preview!=null){
            if(preview.Visible&&Win.GetForegroundWindow()==preview.Handle)
                badges.Show(preview.Result,preview.RowAnchor,preview.Zoom);
            else badges.Clear();
            return;
        }
        if(calibrating>0){
            if(DateTime.UtcNow>stopPicking){EndPick();State("定位已取消","可以重新定位。");}
            return;
        }
        if(!running)return;
        IntPtr game=Win.GetForegroundWindow();
        if(manual!=null&&!Win.IsWindow(bound)){manual=null;bound=IntPtr.Zero;adjust.Text="手动定位";}
        if(manual!=null?game!=bound:!Win.Game(game)){
            Forget();State("等待游戏窗口",manual!=null?"切回已定位的游戏窗口。":"打开趣味问答，再点一下游戏窗口。");return;
        }
        if(active!=game){Forget();active=game;}
        if(manual!=null&&Win.Client(game).Size!=boundSize){
            Forget();State("窗口大小已变化","点击「恢复自动」，必要时再重新定位。");return;
        }
        var frame=Fresh(game);
        if(frame==null){
            Forget();State("等待答题画面","题目已显示却没有提示时，可用手动定位。");return;
        }
        if(!frame.Same(previous)){
            Forget();previous=frame;elapsed.Restart();State("已发现题目","等待画面稳定…");return;
        }
        if(!working&&current==null){
            State("正在比对","正在读取题干和选项…");Analyze(frame,game,epoch);
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.ScaleTransform(z,z);
        Style.Logo(g,20,18,1.0f);
        Style.Print(g,"爆枪答题助手",67,14,212,46,22,Style.Text,true);
        Style.Box(g,Style.Card,300,24,86,25,12);
        bool fallback=vision!=null&&vision.FallbackReason!=null;
        string mode=vision==null?"加载中":fallback?"系统 OCR":"离线增强";
        Style.Print(g,mode,300,24,86,25,12,fallback?Style.Gold:vision==null?Style.Muted:Style.Mint,true,true);
        Style.Box(g,Style.Card,22,78,364,84,13);
        Color live=!running?Style.Muted:current!=null&&current.Green==0?Style.Gold:Style.Mint;
        using(var b=new SolidBrush(live))g.FillEllipse(b,41,100,10,10);
        Style.Print(g,status,60,86,316,37,18,live,true);
        Style.Print(g,detail,38,120,333,30,13,Style.Muted);
        if(current==null){
            Style.Print(g,calibrating!=0?"手动定位":"使用方法",22,174,356,35,15,Style.Text,true);
            string[] steps=calibrating!=0?new[]{"切回游戏，将鼠标移到第一个方框。","按 F8，再把鼠标移到第四个方框。","再次按 F8 完成定位，不需要点击。"}:
                new[]{"进入「趣味问答」，保持游戏在前台。","看左侧的标记，可直接点击游戏选项。","换题自动刷新，离开答题页自动隐藏。"};
            for(int i=0;i<3;i++){
                int y=214+i*47;
                Style.Box(g,Style.Card,23,y+3,30,30,8);
                Style.Print(g,(i+1).ToString(),23,y+3,30,30,14,Style.Mint,true,true);
                Style.Print(g,steps[i],64,y,326,36,14,Style.Text);
            }
        }else{
            Style.Print(g,current.Title,20,169,370,38,15,Style.Text,true);
            for(int i=0;i<4;i++){
                int y=209+37*i;var m=current.Marks[i];
                var color=m==Mark.Yes?Style.Mint:m==Mark.Maybe?Style.Gold:Style.Muted;
                Style.Print(g,(i+1).ToString("00"),23,y,38,34,13,color,true);
                Style.Print(g,String.IsNullOrWhiteSpace(current.Labels[i])?"未读清":current.Labels[i],65,y,249,34,14,color,m!=Mark.None);
                Style.Print(g,m==Mark.Yes?"匹配":m==Mark.Maybe?"待核":"",324,y,60,34,13,color,true,true);
            }
        }
        using(var p=new Pen(Style.Line))g.DrawLine(p,22,362,386,362);
        Style.Print(g,"●  绿色  已匹配",21,367,142,41,13,Style.Mint,true);
        Style.Print(g,"●  黄色  请核对",159,367,152,41,13,Style.Gold,true);
        Style.Print(g,"仅提示",327,367,74,41,13,Style.Muted);
        Style.Print(g,String.Format("{0} 题    /    {1} 个技能    ·    {2}",bank.Data.items.Length,bank.Data.skills.Length,bank.Data.ver.Split(' ')[0]),
            22,474,365,34,13,Style.Muted,false,true);
    }
}
public class App {
    [STAThread] public static int Main(string[] args){
        Win.Dpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{
            bool created;
            using(var mutex=new System.Threading.Mutex(true,"Local\\BqtjOverlayAssistant2026",out created)){
                if(!created){MessageBox.Show("答题助手已经启动，请从任务栏打开。");return 0;}
                using(var form=new Desk(new Bank(),false))Application.Run(form);
            }
            return 0;
        }catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message,"爆枪答题助手");return 1;}
    }
}
}
