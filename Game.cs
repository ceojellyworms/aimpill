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
    Effects sound;
    Range range;
    IntPtr buffer;
    bool running,locked,paused,registered;
    Point prev;
    Stopwatch timer=new Stopwatch(),frames=Stopwatch.StartNew();
    double nextHud=-1,nextFrame;
    int W,H;
    string err;
    public Game(Training run,Rectangle bounds){
        t=run;Bounds=bounds;W=bounds.Width;H=bounds.Height;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="aimpill";KeyPreview=true;
    }
    protected override void OnShown(EventArgs e){
        base.OnShown(e);
        try{
            W=ClientSize.Width;H=ClientSize.Height;
            sound=new Effects(t.Style);t.Audio=sound.Play;
            range=new Range(Handle,W,H);buffer=Marshal.AllocHGlobal(256);
            registered=RegisterRawInputDevices(new[]{new RawDevice{Page=1,Usage=2,Target=Handle}},1,Marshal.SizeOf(typeof(RawDevice)));
            if(!registered)throw new Exception("Raw input unavailable");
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
        t.Audio=null;if(sound!=null)sound.Dispose();
        if(range!=null)range.Dispose();range=null;
        base.OnFormClosed(e);
        if(err!=null)MessageBox.Show(err,"aimpill");
    }
    protected override void OnDeactivate(EventArgs e){held.Clear();if(running)Pause();base.OnDeactivate(e);}
    void Pause(){
        running=false;timer.Stop();Unlock();paused=true;t.Release();PauseMenu();
    }
    MouseButtons ignoreRelease;
    readonly System.Collections.Generic.HashSet<Keys> held=new System.Collections.Generic.HashSet<Keys>();
    static readonly Keys[] mouse={Keys.LButton,Keys.RButton,Keys.MButton,Keys.XButton1,Keys.XButton2};
    static readonly MouseButtons[] buttons={MouseButtons.Left,MouseButtons.Right,MouseButtons.Middle,MouseButtons.XButton1,MouseButtons.XButton2};
    protected override void OnKeyUp(KeyEventArgs e){held.Remove(e.KeyCode);InputAction(e.KeyCode,false);}
    protected override void OnKeyDown(KeyEventArgs e){
        if(range==null || !held.Add(e.KeyCode))return;
        if(paused && settings!=null){
            if(settings.Tab==1 && e.Control && e.KeyCode==Keys.V){settings.Paste();return;}
            if(settings.Keyboard(e.KeyCode))return;
        }
        InputAction(e.KeyCode,true);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(!running && !paused)InputAction(ControlsPanel.MouseKey(e.Button),true);
    }
    void InputAction(Keys key,bool down){
        int action=Array.IndexOf(t.Style.Bindings,(int)key);
        if(down && (action==7 || action==6)){
            if(paused || (!running && action==6))Resume();
            else{
                int index=Array.IndexOf(mouse,key);
                if(index>=0)ignoreRelease=buttons[index];
                Pause();
            }
            return;
        }
        if(paused)return;
        if(down && action>=2 && action<=4){
            t.Select(action-1);
            if(!running){t.Equip=-100;UpdatePanel();}
            return;
        }
        if(!running)return;
        if(action==0)t.LeftKey=down;
        if(action==1)t.RightKey=down;
        if(action==5 && down)t.Look();
        if(action==8){if(down)t.Click();else t.Down=false;}
        if(action==9)t.Ads(down);
        if(action==10 && down)t.Reload();
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==255&&running&&buffer!=IntPtr.Zero&&m.WParam==IntPtr.Zero){
            uint size=256;int header=8+2*IntPtr.Size;
            uint n=GetRawInputData(m.LParam,0x10000003,buffer,ref size,header);
            if(n<=256 && n>=header+24 && Marshal.ReadInt32(buffer)==0 && (Marshal.ReadInt16(buffer,header)&1)==0){
                t.Advance(timer.Elapsed.TotalSeconds);
                int flags=Marshal.ReadInt16(buffer,header+4);
                t.Move(Marshal.ReadInt32(buffer,header+12),Marshal.ReadInt32(buffer,header+16));
                for(int i=0;flags!=0 && i<5 && running;i++,flags>>=2){
                    if((flags&1)!=0)InputAction(mouse[i],true);
                    if((flags&2)!=0)InputAction(mouse[i],false);
                }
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
                nextFrame=now+(running?1.0/t.Style.Fps:.033);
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
            var a=new Art(g);
            a.Box(195,68,310,164,Art.Bg,4);
            a.T(Training.Names[t.Mode],350,114,36,Art.Text,false,1);
            a.T(t.Mode==0?(t.Index+1)+" / 14":t.Duration+" s",350,153,18,Art.Soft,false,1);
            a.T(ControlsPanel.KeyName(t.Style.Bindings[6]),350,198,20,Art.Text,false,1);
        }return b;
    }
    public static Bitmap Hud(Training t){
        Bitmap b=new Bitmap(1072,104);
        using(var g=Graphics.FromImage(b)){
            g.ScaleTransform(2,2);
            var a=new Art(g);a.Box(146,5,244,42,Art.Bg,3);
            string left=t.Mode==0?(t.Index+1)+" / 14":Math.Ceiling(t.Left)+" s";
            string middle=t.Mode==0?t.Number+" / 10":t.Mode==4?t.On.ToString("0.0")+" s":t.Hits+" hits";
            a.T(left,209,26,18,Art.Text,false,1);
            a.T(middle,315,26,18,Art.Text,false,1);
            if(t.Mode==6){
                a.Box(397,5,89,42,Art.Bg,3);
                a.T(t.Waiting?"move":t.Steady?"still":"moving",441,26,18,Art.Text,false,1);
            }
            if(t.Mode==0&&!t.Waiting)a.Box(146,46,244*(float)Math.Max(0,1-(t.Time-t.Start)/2.5),2,Art.Text);
        }return b;
    }
}
