using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;

namespace Bqtj {
internal static class Win {
    [StructLayout(LayoutKind.Sequential)] public struct Rect {public int L,T,R,B;}
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr w);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w,out Rect r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr w,ref Point p);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr w,int id,uint mod,int key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr w,int id);
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h,uint n);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    public static void Dpi(){
        try{if(SetProcessDpiAwarenessContext(new IntPtr(-4)))return;}catch(EntryPointNotFoundException){}
        SetProcessDPIAware();
    }
    public static string Title(IntPtr w){
        var s=new StringBuilder(512);GetWindowText(w,s,s.Capacity);return s.ToString();
    }
    public static Rectangle Client(IntPtr w){
        Rect r;Point p=new Point();
        if(!GetClientRect(w,out r)||!ClientToScreen(w,ref p))return Rectangle.Empty;
        return new Rectangle(p.X,p.Y,r.R-r.L,r.B-r.T);
    }
    public static bool Game(IntPtr w){
        if(w==IntPtr.Zero||IsIconic(w))return false;
        uint pid;GetWindowThreadProcessId(w,out pid);
        if(pid==Self)return false;
        return Title(w).Contains("爆枪突击");
    }
    static readonly uint Self=(uint)Process.GetCurrentProcess().Id;
}
class Badge : Form {
    public const int PassStyle=0x08000000|0x00080000|0x20|0x80;
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,int flags);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
    public bool IsUp {get{return IsHandleCreated&&IsWindowVisible(Handle);}}
    public void Remove(){
        if(IsUp)SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,0x80|0x10|7);
    }
    Mark mark;
    public Badge(){
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;
        BackColor=Color.FromArgb(9,12,13);TransparencyKey=BackColor;
        DoubleBuffered=true;
    }
    protected override CreateParams CreateParams{
        get {var cp=base.CreateParams;cp.ExStyle|=PassStyle;return cp;}
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override void WndProc(ref Message m){
        if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
        if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
        base.WndProc(ref m);
    }
    public void Put(Point p,Mark m,double zoom){
        if(m==Mark.None){Remove();return;}
        int d=Math.Max(18,(int)Math.Round(32*zoom));
        var bounds=new Rectangle(p.X-d/2,p.Y-d/2,d,d);
        if(!IsUp||Bounds!=bounds||mark!=m){
            mark=m;
            // WinForms Show() can still activate a top-level form on some desktops.
            // The Win32 call sets both z-order and visibility with SWP_NOACTIVATE.
            SetWindowPos(Handle,new IntPtr(-1),bounds.X,bounds.Y,d,d,0x10|0x40);
            Invalidate();Update();
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(Width/32f,Height/32f);
        g.FillEllipse(Brushes.Black,0,0,31,31);
        using(var fill=new SolidBrush(mark==Mark.Yes?Style.Mint:Style.Gold))g.FillEllipse(fill,2,2,27,27);
        using(var pen=new Pen(Style.Ink,3.3f)){
            pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
            if(mark==Mark.Yes)g.DrawLines(pen,new[]{new Point(8,16),new Point(13,21),new Point(23,10)});
            else{
                g.DrawArc(pen,11,8,9,9,188,245);g.DrawLine(pen,16,17,16,18);
                using(var brush=new SolidBrush(Style.Ink))g.FillEllipse(brush,14,21,4,4);
            }
        }
    }
}

class Indicators:IDisposable {
    public Badge[] Forms=new[]{new Badge(),new Badge(),new Badge(),new Badge()};
    public void Show(Result result,Func<int,Point> locate,double z){
        for(int i=0;i<4;i++)Forms[i].Put(locate(i),result.Marks[i],z);
    }
    public void Clear(){foreach(var f in Forms)f.Remove();}
    public void Dispose(){foreach(var f in Forms)f.Dispose();}
}

internal static class Style {
    public static Color Bg=Color.FromArgb(16,22,32),Card=Color.FromArgb(25,34,48),
        Line=Color.FromArgb(47,60,76),Text=Color.FromArgb(238,244,250),
        Muted=Color.FromArgb(158,178,201),Mint=Color.FromArgb(67,233,175),
        Gold=Color.FromArgb(255,195,84),Ink=Color.FromArgb(8,28,32);
    public static void Print(Graphics g,string s,int x,int y,int w,int h,float size,Color color,bool bold=false,bool centered=false){
        using(var font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var br=new SolidBrush(color))
        using(var f=new StringFormat()){
            f.Alignment=centered?StringAlignment.Center:StringAlignment.Near;
            f.LineAlignment=StringAlignment.Center;f.Trimming=StringTrimming.EllipsisCharacter;
            f.FormatFlags=StringFormatFlags.NoWrap;
            g.DrawString(s,font,br,new Rectangle(x,y,w,h),f);
        }
    }
    public static void Box(Graphics g,Color c,int x,int y,int w,int h,int r){
        using(var shape=new GraphicsPath())
        using(var fill=new SolidBrush(c)){
            shape.AddArc(x,y,2*r,2*r,180,90);shape.AddArc(x+w-2*r,y,2*r,2*r,270,90);
            shape.AddArc(x+w-2*r,y+h-2*r,2*r,2*r,0,90);shape.AddArc(x,y+h-2*r,2*r,2*r,90,90);
            shape.CloseFigure();g.FillPath(fill,shape);
        }
    }
    public static void Logo(Graphics g,float x,float y,float z){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(z,z);
        using(var pen=new Pen(Mint,3.8f)){
            pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
            g.DrawArc(pen,4,4,32,32,5,285);
            g.DrawLines(pen,new[]{new Point(12,20),new Point(19,26),new Point(35,8)});
        }
        g.Restore(state);
    }
    public static float Zoom(){
        using(var g=Graphics.FromHwnd(IntPtr.Zero)){
            return Math.Max(.8f,Math.Min(g.DpiX/96f,(Screen.PrimaryScreen.WorkingArea.Height-86)/526f));
        }
    }
    public static Button Button(Form parent,float zoom,string label,int x,int y,int w,int h,bool primary,Action click){
        var b=new Button();
        b.SetBounds((int)(x*zoom),(int)(y*zoom),(int)(w*zoom),(int)(h*zoom));
        b.Text=label;b.FlatStyle=FlatStyle.Flat;b.Cursor=Cursors.Hand;
        b.BackColor=primary?Mint:Card;b.ForeColor=primary?Ink:Text;
        b.FlatAppearance.BorderColor=Line;b.FlatAppearance.BorderSize=primary?0:1;
        b.Font=new Font("Microsoft YaHei UI",14*zoom,FontStyle.Bold,GraphicsUnit.Pixel);
        b.Click+=(s,e)=>click();parent.Controls.Add(b);return b;
    }
}
// The demonstration uses the same transparent windows and matching logic as live mode.
class Preview:Form {
    public readonly float Zoom;
    readonly Bank bank;
    int sample=0;
    public Result Result;
    readonly bool[] ticked=new bool[4];
    public Point RowAnchor(int i){return PointToScreen(new Point((int)(48*Zoom),(int)((144+48*i)*Zoom)));}
    public Preview(Bank b,float zoom){
        Zoom=zoom;bank=b;AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size((int)(442*Zoom),(int)(397*Zoom));
        DoubleBuffered=true;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;MinimizeBox=false;
        BackColor=Style.Bg;Text="标记演示  ·  不操作游戏";StartPosition=FormStartPosition.CenterScreen;
        Style.Button(this,Zoom,"换一题",22,330,190,43,false,()=>{
            sample=(sample+1)%3;LoadSample();});
        Style.Button(this,Zoom,"结束演示",228,330,192,43,true,Close);
        LoadSample();
    }
    void LoadSample(){
        var rows=new[]{
            new Reading("哪个技能升级至第9级后，无需装备也有效果？","滑翔","远视","翻滚","欺凌"),
            new Reading("以下哪个英雄技能具有增加防御力的效果","双持","远视","真空","疫病爆发"),
            new Reading("以下哪个英雄技能不具有增加防御力的效果","双持","尖叫","真空","翻滚")
        };
        Result=bank.Solve(rows[sample]);Array.Clear(ticked,0,4);Invalidate();
    }
    protected override void OnMouseClick(MouseEventArgs e){
        base.OnMouseClick(e);
        int n=(int)Math.Floor((e.Y/Zoom-120)/48.0);
        if(n>=0&&n<4){ticked[n]=!ticked[n];Invalidate();}
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(Zoom,Zoom);
        Style.Print(g,"试着点击标记，下方选项也能响应",18,12,404,34,14,Style.Mint,true);
        Style.Print(g,Result.Title,18,53,408,54,16,Style.Text,true);
        for(int i=0;i<4;i++){
            int y=122+48*i;
            Style.Box(g,ticked[i]?Color.FromArgb(26,67,64):Style.Card,22,y,398,44,7);
            Style.Print(g,ticked[i]?"☑":"☐",78,y,34,44,20,Style.Muted);
            Style.Print(g,Result.Labels[i],116,y,280,44,16,Style.Text,true);
        }
    }
}
}
