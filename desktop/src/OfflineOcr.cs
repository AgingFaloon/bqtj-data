using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using Ptr = System.IntPtr;

namespace Bqtj {
// CPU-only bridge to ONNX Runtime's versioned C ABI. Slot numbers correspond
// to offsetof(OrtApi, field)/sizeof(void*) in onnxruntime_c_api.h v1.20.1.
// Only used by the analysis worker, one line at a time.
internal sealed class OrtCtc : IDisposable {
    [DllImport("onnxruntime", ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32 |
        DllImportSearchPath.UseDllDirectoryForDependencies)]
    static extern Ptr OrtGetApiBase();
    delegate Ptr GetApi(uint version);
    delegate Ptr NewEnv(int level, [MarshalAs(UnmanagedType.LPStr)]string name,out Ptr result);
    delegate Ptr NewOptions(out Ptr result);
    delegate Ptr SetThreads(Ptr options,int n);
    delegate Ptr NewSession(Ptr env,Ptr data,UIntPtr length,Ptr options,out Ptr result);
    delegate Ptr NewMemory(int type,int memoryType,out Ptr result);
    delegate Ptr NewTensor(Ptr memory,Ptr data,UIntPtr bytes,[In] long[] dims,UIntPtr rank,int type,out Ptr tensor);
    delegate Ptr RunModel(Ptr session,Ptr options,ref Ptr inputName,ref Ptr input,UIntPtr inputs,
                           ref Ptr outputName,UIntPtr outputs,out Ptr output);
    delegate Ptr Fetch(Ptr data,out Ptr value);
    delegate Ptr ErrorText(Ptr status);
    delegate void Release(Ptr handle);

    readonly string[] chars;
    readonly Ptr api;
    Ptr env,session,memory,inputName,outputName;
    float[] scores=new float[0];
    static T Function<T>(Ptr table,int index) where T:class {
        Ptr address=Marshal.ReadIntPtr(table,index*Ptr.Size);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(address,typeof(T));
    }
    T At<T>(int index) where T:class {return Function<T>(api,index);}
    void Drop(int index,ref Ptr handle){
        if(handle==Ptr.Zero)return;
        At<Release>(index)(handle); handle=Ptr.Zero;
    }
    void Check(Ptr error){
        if(error==Ptr.Zero)return;
        try{throw new InvalidOperationException(Marshal.PtrToStringAnsi(At<ErrorText>(2)(error)));}
        finally{Drop(93,ref error);}
    }
    internal OrtCtc(string directory){
        if(Ptr.Size!=8)throw new PlatformNotSupportedException("需要 64 位系统。");
        chars=new[]{""}.Concat(File.ReadAllLines(Path.Combine(directory,"charset.txt"),Encoding.UTF8))
                        .Concat(new[]{" "}).ToArray();
        if(chars.Length!=6625)throw new InvalidDataException("中文字典不完整。");
        var model=File.ReadAllBytes(Path.Combine(directory,"ch_PP-OCRv4_rec_infer.onnx"));
        api=Function<GetApi>(OrtGetApiBase(),0)(20);
        if(api==Ptr.Zero)throw new InvalidOperationException("识别组件版本不正确。");
        Ptr opt=Ptr.Zero;
        var pinned=GCHandle.Alloc(model,GCHandleType.Pinned);
        try {
            Check(At<NewEnv>(3)(3,"Bqtj",out env));
            Check(At<NewOptions>(10)(out opt));
            Check(At<SetThreads>(24)(opt,Math.Min(2,Environment.ProcessorCount)));
            Check(At<SetThreads>(25)(opt,1));
            Check(At<NewSession>(8)(env,pinned.AddrOfPinnedObject(),(UIntPtr)model.Length,opt,out session));
            Check(At<NewMemory>(69)(1,0,out memory));
            inputName=Marshal.StringToHGlobalAnsi("x");
            outputName=Marshal.StringToHGlobalAnsi("softmax_11.tmp_0");
        }catch{Dispose();throw;}
        finally{pinned.Free();Drop(100,ref opt);}
    }
    public void Dispose(){
        Drop(95,ref session);Drop(94,ref memory);Drop(92,ref env);
        if(inputName!=Ptr.Zero){Marshal.FreeHGlobal(inputName);inputName=Ptr.Zero;}
        if(outputName!=Ptr.Zero){Marshal.FreeHGlobal(outputName);outputName=Ptr.Zero;}
    }
    internal string Read(float[] rgb,int width,out float confidence) {
        Ptr tensor=Ptr.Zero,output=Ptr.Zero,info=Ptr.Zero;
        var pin=GCHandle.Alloc(rgb,GCHandleType.Pinned);
        try {
            Check(At<NewTensor>(49)(memory,pin.AddrOfPinnedObject(),(UIntPtr)(rgb.Length*4),
                new long[]{1,3,48,width},(UIntPtr)4,1,out tensor));
            Check(At<RunModel>(9)(session,Ptr.Zero,ref inputName,ref tensor,(UIntPtr)1,ref outputName,(UIntPtr)1,out output));
            Ptr count,ptr;
            Check(At<Fetch>(65)(output,out info));
            Check(At<Fetch>(64)(info,out count));
            int total=count.ToInt32();
            if(total<=0 || total%chars.Length!=0 || total>chars.Length*1024)
                throw new InvalidDataException("识别模型与字典不匹配。");
            Check(At<Fetch>(51)(output,out ptr));
            if(scores.Length<total)scores=new float[total];
            Marshal.Copy(ptr,scores,0,total);
            // Collapse consecutive CTC symbols, including an explicit blank.
            var s=new StringBuilder(); int last=0; confidence=1;
            for(int k=0;k<total;k+=chars.Length){
                int best=0;
                for(int j=1;j<chars.Length;j++)if(scores[k+j]>scores[k+best])best=j;
                if(best!=0 && best!=last){
                    s.Append(chars[best]);confidence=Math.Min(confidence,scores[k+best]);
                }
                last=best;
            }
            return s.ToString().Trim();
        }finally{
            Drop(99,ref info);Drop(96,ref output);Drop(96,ref tensor);pin.Free();
        }
    }
}

// The game uses different colours for question text, author and choices.
// Locate the visible ink independently for each line, preserving thin strokes.
internal sealed class OfflineOcr : IDisposable {
    readonly OrtCtc model;
    public OfflineOcr(string directory){model=new OrtCtc(directory);}
    public void Dispose(){model.Dispose();}
    string Line(Panel panel,bool title,int centre,int mode,out float confidence) {
        confidence=0;
        int left=title?70:112, right=562;
        int half=mode==2?(title?16:10):(title?13:12),h=half*2;
        int start=-1,end=-1;
        for(int x=left;x<right;x++){
            int ink=0;
            for(int y=centre-half;y<centre+half;y++)if(panel.Ink(x,y,title)>(title?81:66))ink++;
            if(ink<2)continue;
            // A large empty gap usually separates a mouse cursor or a stray icon.
            if(start<0){if(x>left+30)return "";start=x;}
            if(end>=0&&x-end>(title?22:17))break;
            end=x;
        }
        if(end-start<1)return "";
        start=Math.Max(left,start-3);end=Math.Min(right-1,end+3);
        int w=end-start+1,width=Math.Max(16,(int)Math.Round(w*48.0/h,MidpointRounding.AwayFromZero));
        var src=new float[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int v=panel.Ink(start+x,centre-half+y,title);
            float light=title?v/190f:(v-10)/125f;
            src[y*w+x]=(mode==1?-1:1)*(1-2*Math.Min(1f,Math.Max(0f,light)));
        }
        var rgb=new float[3*width*48];
        for(int y=0;y<48;y++){
            double sy=Math.Max(0,(y+.5)*h/48-.5);
            int a=(int)sy*w,b=Math.Min(a+w,(h-1)*w);
            float fy=(float)(sy-(int)sy);
            for(int x=0;x<width;x++){
                double sx=Math.Max(0,(x+.5)*w/width-.5);
                int l=(int)sx,r=Math.Min(l+1,w-1);
                float fx=(float)(sx-l);
                rgb[y*width+x]=((1-fx)*src[a+l]+fx*src[a+r])*(1-fy)
                    +((1-fx)*src[b+l]+fx*src[b+r])*fy;
            }
        }
        Array.Copy(rgb,0,rgb,width*48,width*48);
        Array.Copy(rgb,0,rgb,width*96,width*48);
        return model.Read(rgb,width,out confidence);
    }
    internal Reading Read(Panel p,int mode,out float[] quality){
        var read=new Reading();quality=new float[]{1,0,0,0,0};
        for(int i=0;i<3;i++){
            float c;
            var line=Line(p,true,183+40*i,mode,out c);
            if(line=="")break;
            read.Title+=line;quality[0]=Math.Min(c,quality[0]);
        }
        for(int i=0;i<4;i++)read.Rows[i]=Line(p,false,313+i*46,mode,out quality[i+1]);
        return read;
    }
    internal Result Process(Bank bank,Panel p,bool verbose){
        float[] q1,q2;
        var a=Read(p,0,out q1);
        var b=Read(p,1,out q2);
        if(verbose){
            Console.WriteLine("A "+a.Title+"  "+String.Join(" | ",a.Rows));
            Console.WriteLine("B "+b.Title+"  "+String.Join(" | ",b.Rows));
        }
        if(Bank.Key(a.Title)!=Bank.Key(b.Title)){
            // A third sample may resolve a split reading. Never infer a version
            // number or a missing negation from the expected answer.
            float quality=1;
            string third="";
            for(int i=0;i<3;i++){
                float c;
                var line=Line(p,true,183+40*i,2,out c);
                if(line=="")break;
                third+=line;quality=Math.Min(c,quality);
            }
            if(third!="" && quality>.45f){
                if(Bank.Key(third)==Bank.Key(a.Title))b.Title=a.Title;
                else if(Bank.Key(third)==Bank.Key(b.Title))a.Title=b.Title;
            }
        }
        var extra=new Reading();
        var names=bank.Vocabulary(a.Title);
        for(int i=0;i<4;i++){
            string row=Bank.Key(a.Rows[i]);
            if(row!=Bank.Key(b.Rows[i]) || row=="" || Math.Max(q1[i+1],q2[i+1])<.72f
                || (names.Length>0 && !names.Contains(row))){
                float c;
                extra.Rows[i]=Line(p,false,313+46*i,2,out c);
                if(c<.45f)extra.Rows[i]="";
            }
        }
        var result=bank.Combine(a,b,extra);
        result.Enhanced=true;
        return result;
    }
}
}
