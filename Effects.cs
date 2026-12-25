using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// Local PCM clips and generated effects. Each voice has its own persistent waveOut buffer.
sealed class Effects : IDisposable {
    [StructLayout(LayoutKind.Sequential)] struct Format{
        public ushort type,channels;public uint hz,bps;public ushort block,bits,extra;
    }
    [StructLayout(LayoutKind.Sequential)] struct Header{
        public IntPtr data;public uint size,used;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;
    }
    [DllImport("winmm.dll")]static extern int waveOutOpen(out IntPtr h,int device,ref Format format,IntPtr callback,IntPtr instance,int flags);
    [DllImport("winmm.dll")]static extern int waveOutPrepareHeader(IntPtr h,IntPtr hdr,int size);
    [DllImport("winmm.dll")]static extern int waveOutUnprepareHeader(IntPtr h,IntPtr hdr,int size);
    [DllImport("winmm.dll")]static extern int waveOutWrite(IntPtr h,IntPtr hdr,int size);
    [DllImport("winmm.dll")]static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")]static extern int waveOutClose(IntPtr h);
    static readonly int bytes=Marshal.SizeOf(typeof(Header)),offset=(int)Marshal.OffsetOf(typeof(Header),"flags");
    class Voice{
        public IntPtr Device,Block,Data;public bool Busy,Long;
    }
    List<Voice> voices=new List<Voice>();
    short[][] samples=new short[10][];
    short[] buffer=new short[118000];
    Setup style;
    public Effects(Setup s){
        style=s;
        var fmt=new Format{type=1,channels=1,hz=44100,bps=88200,block=2,bits=16};
        for(int i=0;i<samples.Length;i++)samples[i]=Design(i);
        for(int i=0;i<6;i++){
            Voice v=new Voice();
            if(waveOutOpen(out v.Device,-1,ref fmt,IntPtr.Zero,IntPtr.Zero,0)!=0)continue;
            v.Block=Marshal.AllocHGlobal(bytes);v.Data=Marshal.AllocHGlobal(buffer.Length*2);voices.Add(v);
        }
    }
    public static short[] Design(int id){
        if(id>=6){
            string clip=new[]{"equip","inspect","fire","reload"}[id-6]+".pcm";
            using(var s=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(clip))
            using(var r=new System.IO.BinaryReader(s)){
                short[] pcm=new short[s.Length/2];
                for(int j=0;j<pcm.Length;j++)pcm[j]=r.ReadInt16();
                return pcm;
            }
        }
        var rng=new Random(304+id);double slow=0,rough=0;
        var a=new short[(int)(44100*new[]{.44,.27,.25,.35,.17,.14}[id])];
        for(int n=0;n<a.Length;n++){
            double t=n/44100.0,noise=rng.NextDouble()*2-1;
            slow+=.048*(noise-slow);rough+=.51*(noise-rough);
            double sample=0;
            if(id<2){
                double k=id==0?1:1.55;
                sample=.68*Math.Sin(6.283*(69*k*t+2.7*(1-Math.Exp(-75*t))))*Math.Exp(-30*k*t)
                    +rough*Math.Exp(-35*t*k)+slow*1.7*Math.Exp(-9*t*k)+noise*.62*Math.Exp(-145*t);
                if(t>.079)sample+=(noise*.1+slow)*Math.Exp(-43*(t-.079));
            }else if(id==2){
                double local=t<.125?t:t-.125;
                sample=(noise*.31+Math.Sin(local*7600)*.24+slow)*Math.Exp(-64*local);
            }else if(id==3)sample=rough*.4*Math.Exp(-190*(t-.11)*(t-.11))+Math.Sin(7450*t)*.08*Math.Exp(-12*t);
            else if(id==4)sample=(Math.Sin(6.283*1180*t)+.4*Math.Sin(6.283*2368*t))*.38*Math.Exp(-29*t);
            else sample=slow*1.7*Math.Exp(-32*t);
            a[n]=(short)(Math.Tanh(sample)*26500*Math.Min(1,n/32.0)*Math.Min(1,(a.Length-n)/200.0));
        }
        return a;
    }
    public void Play(int id){
        if(id==2 || id==6 || id==9)
            foreach(var voice in voices)if(voice.Long && voice.Busy)waveOutReset(voice.Device);
        if(style.Volume==0)return;
        foreach(var v in voices){
            if(v.Busy){
                if((Marshal.ReadInt32(v.Block,offset)&1)==0)continue;
                if(waveOutUnprepareHeader(v.Device,v.Block,bytes)!=0)continue;
                v.Busy=false;
            }
            short[] src=samples[id];
            for(int j=0;j<src.Length;j++)buffer[j]=(short)(src[j]*style.Volume/100);
            Marshal.Copy(buffer,0,v.Data,src.Length);
            Marshal.StructureToPtr(new Header{data=v.Data,size=(uint)(src.Length*2)},v.Block,false);
            if(waveOutPrepareHeader(v.Device,v.Block,bytes)==0){
                v.Busy=true;v.Long=id==6||id==9;waveOutWrite(v.Device,v.Block,bytes);
            }
            return;
        }
    }
    public void Dispose(){
        foreach(var v in voices){
            waveOutReset(v.Device);if(v.Busy)waveOutUnprepareHeader(v.Device,v.Block,bytes);
            waveOutClose(v.Device);Marshal.FreeHGlobal(v.Data);Marshal.FreeHGlobal(v.Block);
        }
        voices.Clear();
    }
}
