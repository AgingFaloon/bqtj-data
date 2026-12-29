using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Collections.Generic;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Globalization;

namespace Bqtj {
public class Target {
    // Coordinates in a 600 x 580 panel at the reference window scale.
    public double Scale;
    public Point Origin;
    public Target(int x,int y,double scale){Origin=new Point(x,y);Scale=scale;}
    public Point At(int x,int y){return new Point(Origin.X+(int)Math.Round(Scale*x),Origin.Y+(int)Math.Round(Scale*y));}
    public Rectangle Bounds {get{return new Rectangle(Origin,new Size((int)Math.Round(600*Scale),(int)Math.Round(580*Scale)));}}
    public static Target Estimate(Rectangle client){
        double z=Math.Min(client.Width/1410.0, client.Height/900.0);
        if(Math.Abs(z-1)<.018)z=1;
        return new Target(client.Left+(int)Math.Round(client.Width/2.0-273*z),
            client.Top+(int)Math.Round(client.Height/2.0-450*z),z);
    }
    public static Target FromRows(Point first,Point last){
        double scale=(last.Y-first.Y)/138.0;
        if(scale<.52||scale>3.5||Math.Abs(last.X-first.X)>24*scale)return null;
        return new Target((int)Math.Round((first.X+last.X)/2.0-96*scale),
            (int)Math.Round(first.Y-312*scale),scale);
    }
}
public class Pixels {
    public byte[] B;
    public int W,H;
    public Pixels(int w,int h){W=w;H=h;B=new byte[w*h*4];}
    public Pixels(Bitmap image):this(image.Width,image.Height){
        var data=image.LockBits(new Rectangle(Point.Empty,image.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{Marshal.Copy(data.Scan0,B,0,B.Length);}finally{image.UnlockBits(data);}
    }
    public Bitmap ToImage(){
        Bitmap b=new Bitmap(W,H);
        var data=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        try{Marshal.Copy(B,0,data.Scan0,B.Length);}finally{b.UnlockBits(data);}
        return b;
    }
    public int G(int x,int y){return B[(y*W+x)*4+1];}
    public int R(int x,int y){return B[(y*W+x)*4+2];}
    public int Blue(int x,int y){return B[(y*W+x)*4];}
    public void Gray(int x,int y,int v){
        int k=(y*W+x)*4;
        B[k]=B[k+1]=B[k+2]=(byte)v;B[k+3]=255;
    }
}
public class Panel {
    public Pixels Pixels;
    public Target Area;
    public int X,Y;
    public int Rows;
    public byte[] Fingerprint;
    public Point RowPoint(int row){return Area.At(X+54,Y+312+row*46);}
    public static Panel Capture(Target t, Bitmap source){
        if(t.Scale<.5||t.Scale>3.6)return null;
        Rectangle rect=t.Bounds;
        using(Bitmap raw=new Bitmap(rect.Width,rect.Height)){
            using(var g=Graphics.FromImage(raw)){
                if(source==null)g.CopyFromScreen(rect.Location,Point.Empty,rect.Size);
                else g.DrawImageUnscaled(source,-rect.X,-rect.Y);
            }
            if(rect.Width==600&&rect.Height==580)return Inspect(t,new Pixels(raw));
            using(var normalized=new Bitmap(raw,600,580))return Inspect(t,new Pixels(normalized));
        }
    }
    // Check quiz number, bright title, checkbox edges and question text.
    // All must be present. This also rejects dimmed result dialogs.
    internal static Panel Inspect(Target t,Pixels p){
        int count=0,minx=600,maxx=0,miny=580,maxy=0;
        for(int y=70;y<165;y++)for(int x=212;x<396;x++){
            if(p.R(x,y)<150||p.G(x,y)<73||p.G(x,y)>p.R(x,y)*.84||p.Blue(x,y)>96)continue;
            ++count;minx=Math.Min(x,minx);maxx=Math.Max(x,maxx);
            miny=Math.Min(miny,y);maxy=Math.Max(y,maxy);
        }
        if(count<42||maxx-minx>117||maxy-miny>39)return null;
        int dx=(maxx+minx)/2-305,dy=(maxy+miny)/2-121;
        if(Math.Abs(dx)>42||Math.Abs(dy)>38)return null;
        count=0;
        for(int y=Math.Max(0,dy+17);y<dy+65;y++)for(int x=dx+210;x<dx+344;x++)
            if(p.R(x,y)>135&&p.G(x,y)>99&&p.Blue(x,y)<110)count++;
        if(count<45)return null;
        int best=0,ox=0,oy=0,rows=0;
        for(int yy=dy-6;yy<=dy+6;yy++)for(int xx=dx-10;xx<=dx+10;xx++){
            int score=0,n=0;
            for(int i=0;i<4;i++){
                int cy=yy+312+46*i;
                int l=0,u=0,d=0;
                for(int j=-7;j<=7;j+=2){
                    l+=p.G(85+xx,cy+j);u+=p.G(96+xx+j,cy-11);d+=p.G(96+xx+j,cy+11);
                }
                if(l>460&&(u>370||d>370)){score+=l+u+d;n++;}
            }
            if(score>best){ox=xx;oy=yy;best=score;rows=n;}
        }
        if(rows<2||Math.Abs(ox)>32||Math.Abs(oy)>36)return null;
        var f=new Panel{Pixels=p,Area=t,X=ox,Y=oy,Rows=rows};
        count=0;
        for(int y=160;y<277;y+=2)for(int x=71;x<552;x+=2)if(f.Ink(x,y,true)>86)count++;
        if(count<29)return null;
        f.Fingerprint=f.Signature();
        return f;
    }
    public int Ink(int x,int y,bool title){
        int xx=x+X,yy=y+Y;
        if(xx<0||yy<0||xx>=Pixels.W||yy>=Pixels.H)return 0;
        int g=Pixels.G(xx,yy),r=Pixels.R(xx,yy),b=Pixels.Blue(xx,yy);
        if(title){
            if(Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))<38)return 0;
            return Math.Max(r,Math.Max(g,b));
        }
        return (r+g+b)/3;
    }
    byte[] Signature(){
        // Exclude checkboxes, markers, timer, author and the confirm button.
        byte[] s=new byte[18000]; int k=0;
        for(int y=164;y<477;y+=3){
            if(y>=275&&y<292)continue;
            for(int x=y<275?72:115;x<563;x+=3)
                s[k++]=(byte)(Ink(x,y,y<275)>(y<275?100:78)?1:0);
        }
        return s;
    }
    public bool Same(Panel b){
        if(b==null||Area.Bounds!=b.Area.Bounds||X!=b.X||Y!=b.Y)return false;
        int diff=0;
        for(int i=0;i<Fingerprint.Length;i++)
            if(Fingerprint[i]!=b.Fingerprint[i]&&++diff>8)return false;
        return true;
    }
}

public sealed class Vision : IDisposable {
    OfflineOcr local;
    WindowsOcr system;
    internal string FallbackReason;
    public Vision() : this(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ocr")) {}
    internal Vision(string directory) {
        try {local=new OfflineOcr(directory);}
        catch(Exception ex){FallbackReason=ex.GetBaseException().Message;}
    }
    public void Dispose(){
        if(local!=null)local.Dispose();
        local=null;
    }
    public Reading WithContext(Panel f,int mode){
        if(system==null)system=new WindowsOcr();
        return system.WithContext(f,mode);
    }
    public Result Process(Bank bank,Panel f,bool verbose){
        if(local!=null){
            try{return local.Process(bank,f,verbose);}
            catch(Exception ex){FallbackReason=ex.GetBaseException().Message;Dispose();}
        }
        if(verbose)Console.WriteLine("系统 OCR 回退原因 "+FallbackReason);
        return WindowsRead(bank,f,verbose);
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    Result WindowsRead(Bank bank,Panel f,bool verbose){
        if(system==null)system=new WindowsOcr();
        return system.Process(bank,f,verbose);
    }
}

internal class WindowsOcr {
    OcrEngine engine;
    public WindowsOcr(){
        engine=OcrEngine.TryCreateFromLanguage(new Language("zh-Hans-CN"));
        if(engine==null)throw new InvalidOperationException("请完整解压程序包，或安装简体中文 OCR 组件。");
    }
    // Compose a clean text sheet. Use word positions rather than OCR line order.
    public Reading Read(Panel f,int mode){
        int z=mode==2?2:3;
        var sheet=new Pixels(520,330);
        for(int y=0;y<sheet.H;y++)for(int x=0;x<sheet.W;x++){
            bool title=y<133;
            int v=title?f.Ink(x+63,y+154,true):f.Ink(x+112,y-138+293,false);
            if(y>=133&&y<138||!title&&x>=454)v=0;
            int c=title?255-Math.Min(255,v*2):mode==0?Math.Min(255,Math.Max(0,315-3*v)):
                mode==1?(v>65?0:255):Math.Max(0,255-v*2);
            sheet.Gray(x,y,c);
        }
        using(var raw=sheet.ToImage())
        using(var img=new Bitmap(raw,raw.Width*z,raw.Height*z)){
            var bytes=new Pixels(img).B;
            using(var sb=SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(),BitmapPixelFormat.Bgra8,img.Width,img.Height,BitmapAlphaMode.Ignore)){
                var res=engine.RecognizeAsync(sb).AsTask().GetAwaiter().GetResult();
                var rr=new Reading();
                foreach(var line in res.Lines){
                    foreach(var word in line.Words){
                        double y=(word.BoundingRect.Y+word.BoundingRect.Height*.5)/z;
                        if(y<133){rr.Title+=word.Text;continue;}
                        int n=(int)Math.Round((y-157)/46.0);
                        if(n<0||n>=4||Math.Abs(y-(157+n*46))>22.8)continue;
                        rr.Rows[n]+=word.Text;
                    }
                }
                return rr;
            }
        }
    }
    // Context for isolated letters, single digits and very short Chinese words.
    public Reading WithContext(Panel f,int mode){
        int z=mode==3?2:3;
        var p=new Pixels(524,184);
        for(int y=0;y<184;y++)for(int x=0;x<524;x++){
            int v=x<60?0:f.Ink(x-60+112,y+293,false);
            p.Gray(x,y,mode==0?Math.Min(255,Math.Max(0,315-3*v)):mode==1?(v>52?0:255):Math.Max(0,255-v*2));
        }
        using(var raw=p.ToImage())
        using(var img=new Bitmap(raw,raw.Width*z,raw.Height*z)){
            using(var g=Graphics.FromImage(img))
            using(var ft=new Font("Microsoft YaHei UI",18*z,GraphicsUnit.Pixel)){
                for(int i=0;i<4;i++)
                    g.DrawString("选项",ft,Brushes.Black,12*z,(6+i*46)*z);
            }
            var bytes=new Pixels(img).B;
            using(var sb=SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(),BitmapPixelFormat.Bgra8,img.Width,img.Height,BitmapAlphaMode.Ignore)){
                var res=engine.RecognizeAsync(sb).AsTask().GetAwaiter().GetResult();
                var rr=new Reading();
                foreach(var line in res.Lines)foreach(var word in line.Words){
                    var box=word.BoundingRect;
                    if((box.X+.5*box.Width)/z<58)continue;
                    int i=(int)Math.Round(((box.Y+box.Height*.5)/z-19)/46.0);
                    if(i>=0&&i<4)rr.Rows[i]+=word.Text;
                }
                return rr;
            }
        }
    }
    public Result Process(Bank bank,Panel f,bool verbose){
        var a=Read(f,0);
        if(verbose)Console.WriteLine("A "+a.Title+"  "+String.Join(" | ",a.Rows));
        var b=Read(f,1);
        if(verbose)Console.WriteLine("B "+b.Title+"  "+String.Join(" | ",b.Rows));
        // If a threshold loses part of the stem, retain the better title.
        if(b.Title.Length<a.Title.Length*.75)b.Title=a.Title;
        var extra=WithContext(f,3);
        if(a.Title.Contains("技能")){
            var names=new HashSet<string>(bank.Data.skills.Select(skill=>skill.n));
            var shortText=WithContext(f,1);
            for(int i=0;i<4;i++)
                if(!names.Contains(extra.Rows[i])&&names.Contains(shortText.Rows[i]))extra.Rows[i]=shortText.Rows[i];
        }
        return bank.Combine(a,b,extra);
    }
}
}
