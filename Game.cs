using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Surface:Form {
    protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ClassStyle|=32;return cp;}}
    public Surface(){FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;BackColor=Color.Black;}
    protected override void OnPaintBackground(PaintEventArgs e){}
}
partial class Game:Surface {
    [StructLayout(LayoutKind.Sequential)]struct RawDevice{
        public ushort Page,Usage;public uint Flags;public IntPtr Target;
    }
    [StructLayout(LayoutKind.Sequential)]struct Msg{
        public IntPtr h;public uint msg; public IntPtr w,l;public uint time;public int x,y;public uint extra;
    }
    [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(RawDevice[] a,uint count,int size);
    [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr h,uint cmd,IntPtr data,ref uint size,int header);
    [DllImport("user32.dll")]static extern bool PeekMessage(out Msg m,IntPtr h,uint a,uint b,uint remove);
    [DllImport("winmm.dll")]static extern uint timeBeginPeriod(uint n);
    [DllImport("winmm.dll")]static extern uint timeEndPeriod(uint n);
    Training t;
    Range range;
    IntPtr buffer;
    bool running,locked,paused,registered;
    Point prev;
    Stopwatch timer=new Stopwatch(),frames=Stopwatch.StartNew();
    double nextHud=-1,nextFrame;
    int W,H;
    string err;
    public Game(Training run,Rectangle bounds){
        t=run;Bounds=bounds;W=bounds.Width;H=bounds.Height;Text="Тренировка";KeyPreview=true;
    }
    protected override void OnShown(EventArgs e){
        base.OnShown(e);
        try{
            W=ClientSize.Width;H=ClientSize.Height;
            range=new Range(Handle,W,H);buffer=Marshal.AllocHGlobal(256);
            registered=RegisterRawInputDevices(new[]{new RawDevice{Page=1,Usage=2,Target=Handle}},1,Marshal.SizeOf(typeof(RawDevice)));
            if(!registered)throw new Exception("Прямой ввод мыши недоступен.");
            timeBeginPeriod(1);
            Activate();UpdatePanel();Application.Idle+=Loop;
        }catch(Exception ex){Error(ex);}
    }
    void Error(Exception ex){err=ex.Message;DialogResult=DialogResult.Cancel;}
    void Lock(){
        if(locked)return;
        prev=Cursor.Position;locked=true;Cursor.Hide();
        Point pt=PointToScreen(new Point(W/2,H/2));
        Cursor.Position=pt;Cursor.Clip=new Rectangle(pt,new Size(1,1));
    }
    void Unlock(){
        if(!locked)return;
        locked=false;Cursor.Clip=Rectangle.Empty;Cursor.Position=prev;Cursor.Show();
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        Application.Idle-=Loop;Unlock();
        if(registered){
            RegisterRawInputDevices(new[]{new RawDevice{Page=1,Usage=2,Flags=1}},1,Marshal.SizeOf(typeof(RawDevice)));
            timeEndPeriod(1);
        }
        if(buffer!=IntPtr.Zero)Marshal.FreeHGlobal(buffer);
        if(range!=null)range.Dispose();range=null;
        base.OnFormClosed(e);
        if(err!=null)MessageBox.Show(err,"Ошибка тира");
    }
    protected override void OnDeactivate(EventArgs e){space=escape=false;if(running)Pause();base.OnDeactivate(e);}
    void Pause(){
        running=false;timer.Stop();Unlock();paused=true;t.Down=false;PauseMenu();
    }
    bool space,escape;
    protected override void OnKeyUp(KeyEventArgs e){if(e.KeyCode==Keys.Space)space=false;if(e.KeyCode==Keys.Escape)escape=false;}
    protected override void OnKeyDown(KeyEventArgs e){
        if(range==null)return;
        if(e.KeyCode==Keys.Escape){
            if(escape)return;escape=true;
            if(paused)Resume();else Pause();return;
        }
        if(e.KeyCode>=Keys.D1 && e.KeyCode<=Keys.D3){
            t.Select(e.KeyValue-(int)Keys.D0);
            if(!running)t.Equip=-100;
            if(!running&&!paused)UpdatePanel();return;
        }
        if(e.KeyCode==Keys.F && running){t.Look();return;}
        if(e.KeyCode!=Keys.Space||space)return;
        space=true;
        if(running)Pause();else Resume();
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==255&&running&&buffer!=IntPtr.Zero&&m.WParam==IntPtr.Zero){
            uint size=256;int header=8+2*IntPtr.Size;
            uint n=GetRawInputData(m.LParam,0x10000003,buffer,ref size,header);
            if(n<=256 && n>=header+24 && Marshal.ReadInt32(buffer)==0 && (Marshal.ReadInt16(buffer,header)&1)==0){
                t.Advance(timer.Elapsed.TotalSeconds);
                int flags=Marshal.ReadInt16(buffer,header+4);
                t.Move(Marshal.ReadInt32(buffer,header+12),Marshal.ReadInt32(buffer,header+16));
                if((flags&1)!=0)t.Click();if((flags&2)!=0)t.Down=false;
            }
        }
        base.WndProc(ref m);
    }
    void Loop(object sender,EventArgs e){
        try{
            Msg msg;
            while(range!=null&&DialogResult==DialogResult.None&&!PeekMessage(out msg,IntPtr.Zero,0,0,0)){
                double now=frames.Elapsed.TotalSeconds;
                if(now<nextFrame){if(nextFrame-now>.0015)System.Threading.Thread.Sleep(1);else System.Threading.Thread.Yield();continue;}
                nextFrame=now+(running?1.0/330:.033);
                if(running){
                    t.Advance(timer.Elapsed.TotalSeconds);
                    if(t.Complete){
                        running=false;timer.Reset();Unlock();
                        if(!t.Next()){DialogResult=DialogResult.OK;Close();return;}
                        UpdatePanel();continue;
                    }
                    if(t.Time>nextHud){
                        using(var hud=Hud(t))range.Upload(hud,1);
                        nextHud=t.Time+.08;
                    }
                }
                if(paused)DrawPause();else Render(range,t,W,H,running);
                range.Flip();
            }
        }catch(Exception ex){Error(ex);}
    }
    public static void Render(Range r,Training t,int w,int h,bool running){
        r.Draw(t,running);
        double s=Math.Min(w/1280.0,h/800.0);
        if(running)r.Overlay(1,(w-536*s)/2,21*s,536*s,52*s,false);
        else r.Overlay(2,(w-700*s)/2,(h-300*s)/2,700*s,300*s,true);
    }
    void UpdatePanel(){
        using(var b=Panel(t,paused))range.Upload(b,2);
        nextFrame=0;
    }
    public static Bitmap Panel(Training t,bool paused){
        Bitmap b=new Bitmap(1400,600);
        using(var g=Graphics.FromImage(b)){
            g.ScaleTransform(2,2);
            var a=new Art(g);a.Box(2,2,696,296,Art.Panel,22,Art.Line);
            string top=t.Mode==0?(t.Index>=10?"ФИНАЛ":"ПОДБОР СЕНСЫ"):Training.S(t.Sens)+"     /     "+t.Dpi+" DPI";
            a.T(top,350,48,16,Art.Mint,true,1);
            a.T(paused?"Пауза":t.Mode==0?"Раунд "+(t.Index+1)+" из 14":Training.Names[t.Mode],350,103,34,Art.Text,true,1);
            a.T(t.Hint,350,155,18,Art.Soft,false,1,636);
            a.T(t.Mode==0?"10 целей    /    2,5 с на цель    /    ЛКМ — выстрел":t.Duration+" секунд",350,188,16,Art.Soft,false,1);
            a.T("Пробел   Начать      Esc   Меню      1 / 2 / 3   Оружие      F   Осмотр",350,250,19,Art.Mint,true,1);
        }return b;
    }
    public static Bitmap Hud(Training t){
        Bitmap b=new Bitmap(1072,104);
        using(var g=Graphics.FromImage(b)){
            g.ScaleTransform(2,2);
            var a=new Art(g);a.Box(1,1,534,50,0x131e2e,14);
            string left=t.Mode==0?"Раунд  "+(t.Index+1)+" / 14":Math.Ceiling(t.Left)+" с";
            string middle=t.Mode==0?"Цель  "+t.Number+" / 10":t.Mode==4?t.On.ToString("0.0")+" с в цели":"Попадания  "+t.Hits;
            a.T(left,88,25,17,Art.Mint,true,1);a.T(middle,264,25,17,Art.Text,true,1);
            a.T(Setup.Weapons[t.Slot]+"   ·   Esc",442,25,15,Art.Soft,false,1);
            if(t.Mode==0&&!t.Waiting)a.Box(18,47,500*(float)Math.Max(0,1-(t.Time-t.Start)/2.5),3,Art.Mint,1);
        }return b;
    }
}


