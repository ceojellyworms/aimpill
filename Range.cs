using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Range : IDisposable {
    const string GL="opengl32.dll";
    [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr w);
    [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr w,IntPtr dc);
    [DllImport("gdi32.dll")]static extern int ChoosePixelFormat(IntPtr dc,byte[] pf);
    [DllImport("gdi32.dll")]static extern bool SetPixelFormat(IntPtr dc,int i,byte[] pf);
    [DllImport("gdi32.dll")]static extern bool SwapBuffers(IntPtr dc);
    [DllImport(GL)]static extern IntPtr wglCreateContext(IntPtr dc);
    [DllImport(GL)]static extern bool wglMakeCurrent(IntPtr dc,IntPtr c);
    [DllImport(GL)]static extern bool wglDeleteContext(IntPtr c);
    [DllImport(GL)]static extern IntPtr wglGetProcAddress(string s);
    delegate int SwapInterval(int interval);
    [DllImport(GL)]static extern void glViewport(int x,int y,int w,int h);
    [DllImport(GL)]static extern void glClearColor(float r,float g,float b,float a);
    [DllImport(GL)]static extern void glClear(int mask);
    [DllImport(GL)]static extern void glMatrixMode(int mode);
    [DllImport(GL)]static extern void glLoadIdentity();
    [DllImport(GL)]static extern void glFrustum(double l,double r,double b,double t,double n,double f);
    [DllImport(GL)]static extern void glOrtho(double l,double r,double b,double t,double n,double f);
    [DllImport(GL)]static extern void glRotated(double a,double x,double y,double z);
    [DllImport(GL)]static extern void glTranslated(double x,double y,double z);
    [DllImport(GL)]static extern void glPushMatrix();
    [DllImport(GL)]static extern void glPopMatrix();
    [DllImport(GL)]static extern void glBegin(int mode);
    [DllImport(GL)]static extern void glEnd();
    [DllImport(GL)]static extern void glColor4ub(byte r,byte g,byte b,byte a);
    [DllImport(GL)]static extern void glVertex3d(double x,double y,double z);
    [DllImport(GL)]static extern void glEnable(int cap);
    [DllImport(GL)]static extern void glDisable(int cap);
    [DllImport(GL)]static extern void glBlendFunc(int a,int b);
    [DllImport(GL)]static extern void glBindTexture(int t,int n);
    [DllImport(GL)]static extern void glTexParameteri(int t,int p,int v);
    [DllImport(GL)]static extern void glTexCoord2f(float x,float y);
    [DllImport(GL)]static extern void glTexImage2D(int target,int level,int format,int w,int h,int b,int fmt,int type,IntPtr data);
    [DllImport(GL)]static extern void glReadPixels(int x,int y,int w,int h,int fmt,int type,IntPtr data);
    [DllImport(GL)]static extern void glNewList(int list,int mode);
    [DllImport(GL)]static extern void glEndList();
    [DllImport(GL)]static extern void glCallList(int list);
    IntPtr wnd,dc,rc;
    int W,H;
    const double D=Math.PI/180;
    public Range(IntPtr handle,int w,int h){
        wnd=handle;dc=GetDC(wnd);
        byte[] pf=new byte[40];pf[0]=40;pf[2]=1;pf[4]=37;pf[9]=32;pf[23]=24;
        int idx=ChoosePixelFormat(dc,pf);
        if(idx==0||!SetPixelFormat(dc,idx,pf))throw new Exception("OpenGL pixel format unavailable");
        rc=wglCreateContext(dc);
        if(rc==IntPtr.Zero||!wglMakeCurrent(dc,rc))throw new Exception("OpenGL unavailable");
        IntPtr swap=wglGetProcAddress("wglSwapIntervalEXT");
        if(swap.ToInt64()>3)((SwapInterval)Marshal.GetDelegateForFunctionPointer(swap,typeof(SwapInterval)))(0);
        W=w;H=h;
        glBlendFunc(770,771);glEnable(3042);
        InitArt();
    }
    public void Dispose(){
        wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);
        if(rc!=IntPtr.Zero)wglDeleteContext(rc);
        ReleaseDC(wnd,dc);rc=dc=IntPtr.Zero;
    }
    static void C(int c,int alpha=255){glColor4ub((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)alpha);}
    static void V(double x,double y,double z=0){glVertex3d(x,y,-z);}
    static void Rect(double x,double y,double w,double h,int c,double z=0,int alpha=255){
        glBegin(7);C(c,alpha);V(x,y,z);V(x+w,y,z);V(x+w,y+h,z);V(x,y+h,z);glEnd();
    }
    static void Flat(double x,double y,double z,double w,double d,int c){
        glBegin(7);C(c);V(x,y,z);V(x+w,y,z);V(x+w,y,z+d);V(x,y,z+d);glEnd();
    }
    static void Disk(double x,double y,double r,int c,double z=0,int alpha=255){
        glBegin(6);C(c,alpha);V(x,y,z);
        for(int i=0;i<=48;i++)V(x+r*Math.Cos(i*Math.PI/24),y+r*Math.Sin(i*Math.PI/24),z);glEnd();
    }
    static void Side(double x,double y,double z,double d,double h,int c){
        glBegin(7);C(c);V(x,y,z);V(x,y,z+d);V(x,y+h,z+d);V(x,y+h,z);glEnd();
    }
    static void Wall(int direction){
        glPushMatrix();glRotated(direction*90,0,1,0);
        Rect(-29,-4,58,8,0x263646,28);
        for(int i=-7;i<7;i++){
            int x=i*4;
            Rect(x+.035,-3,3.93,6.6,i%2==0?0x41536A:0x44576D,27.98);
            Rect(x+.035,-3,3.93,1.3,0x334559,27.96);
            Rect(x+.3,3.1,.64,.06,0x70849a,27.96);
            Rect(x+.3,3,.32,.035,0x70849a,27.96);
            for(int j=0;j<4;j++)Rect(x+3.1+.14*j,-1.5,.075,.22,0x2d3f52,27.96);
            Rect(x+.09,-.022,3.82,.044,0x627992,27.95);
        }
        Rect(-28,3.7,56,.09,0x6efaea,27.9);
        Rect(-28,-2.86,56,.08,0x73cdd6,27.93);
        for(int i=-1;i<=1;i+=2){
            glPushMatrix();glTranslated(i*20,0,-22);
            Rect(-3,-3,6,13,0x28374D);Side(-i*3,-3,0,7,13,0x18283D);
            Rect(-2.95,6,5.9,3.5,0x6F8499,-.03);
            Rect(-2.92,-2,5.84,7.8,0x3A4B61,-.03);
            Rect(-2.9,5.65,5.8,.1,0x9EF9EF,-.05);
            Rect(-2.9,-1.9,.18,7.3,0x1C3044,-.05);
            for(int j=0;j<3;j++)Rect(-2.5,6.4+.22*j,2,.11,0x42546B,-.05);
            Rect(-2.5,10,.06,2.4,0x344055);Rect(-2.6,12.4,.26,.12,0xff867b);
            glPopMatrix();
        }
        glPopMatrix();
    }
    static void World(){
        Random r=new Random(87);
        for(int side=0;side<4;side++){
            glPushMatrix();glRotated(side*90,0,1,0);
            glBegin(7);C(0xffc096);V(-100,-5,100);V(100,-5,100);C(0x79a9cd);V(100,58,100);V(-100,58,100);glEnd();
            if(side==0)Disk(31,26,6.3,0xffedbc,99);
            for(int i=0;i<24;i++)Rect(r.Next(-100,95),r.Next(13,42),r.Next(3,22),.2+r.NextDouble(),0xffecd4,97,90);
            for(int k=0;k<3;k++){
                double z=90-k*10;
                glBegin(5);
                for(double x=-z;x<=z+1;x+=2){
                    double peak=(.21-k*.05+.056*Math.Sin(x*.13+k*2)+r.NextDouble()*.046)*z;
                    C(new[]{0xb6878e,0x886f87,0x5c6281}[k]);V(x,peak,z);C(0xf6ad8c);V(x,0,z);
                }glEnd();
            }
            for(int j=0;j<42;j++){
                double x=r.Next(-60,60),h=r.Next(4,14);
                Rect(x,0,2+r.NextDouble()*4,h,0x485773,57);
                if(j%3==0)Rect(x+.4,h,.12,2.2,0x485773,57);
                for(int l=1;l<4;l++)Rect(x+.5,h-l*.87,1.3,.24,l==2?0xf9b995:0x7487a1,56.9);
            }
            glPopMatrix();
        }
        glEnable(2929);
        Flat(-30,-3.04,-30,60,60,0x1e2b3c);
        for(int i=-7;i<7;i++)for(int j=-7;j<7;j++)
            Flat(i*4+.018,-3,j*4+.018,3.964,3.964,(i+j)%2==0?0x344559:0x37495c);
        for(int i=-1;i<=1;i+=2){
            Flat(i*5,-2.985,-28,.075,56,0xf5c584);
            Flat(i*5+i*.22,-2.985,-28,.035,56,0x8192a1);
            for(int k=0;k<25;k++)Flat(i*5-i*.36-.10,-2.97,k*2-24,.2,.08,0x91aaba);
            for(int j=-2;j<3;j++)Flat(i*12,-2.96,j*10-3,.6,6,0x263648);
        }
        for(int k=0;k<4;k++)Wall(k);
        glDisable(2929);
    }
    public void Scene(double yaw,double pitch,Training t){
        glViewport(0,0,W,H);int sky=new[]{0xdeb5d9,0x243b80,0x76a6db,0x2573be,0x944889,0x78a9cc}[loaded];
        glClearColor((sky>>16)/255f,((sky>>8)&255)/255f,(sky&255)/255f,1);glClear(16640);
        if(loaded!=5)Background(t);
        glMatrixMode(5889);glLoadIdentity();
        double v=.1*Math.Tan(51.5*D)*9/16/t.Zoom,u=v*W/H;
        glFrustum(-u,u,-v,v,.1,240);
        glMatrixMode(5888);glLoadIdentity();
        glRotated(-pitch,1,0,0);glRotated(yaw,0,1,0);glTranslated(-t.Strafe,0,0);glCallList(1);glTranslated(t.Strafe,0,0);
    }
    public Bitmap Preview(Profile p,int slot,bool inspect){
        Training t=new Training(p,2,514);
        t.Time=1;t.Slot=slot;t.X=-10;t.Y=0;t.Rad=2.05;
        if(t.Style.Target==2)t.Number=2;
        if(inspect)t.Inspect=.21;
        Draw(t,true);
        return Capture();
    }
    public Bitmap Capture(){
        Bitmap bmp=new Bitmap(W,H,PixelFormat.Format32bppRgb);
        var data=bmp.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,bmp.PixelFormat);
        glReadPixels(0,0,W,H,32993,5121,data.Scan0);
        bmp.UnlockBits(data);bmp.RotateFlip(RotateFlipType.RotateNoneFlipY);return bmp;
    }
    void Screen(){
        glMatrixMode(5889);glLoadIdentity();glOrtho(0,W,H,0,-1,1);glMatrixMode(5888);glLoadIdentity();
    }
    public void Draw(Training t,bool visible){
        Prepare(t.Style.Map,t.Style.Graphics);Scene(t.Yaw,t.Pitch,t);
        if(visible && !t.Waiting && t.Mode!=5)Target(t,t.X,t.Y);
        if(t.Mode==3)Cover(t.Style.Map);
        double age=t.Time-t.HitTime;
        if(t.Style.Effects && age<.17){
            glPushMatrix();glRotated(-t.HitX,0,1,0);glRotated(t.HitY,1,0,0);glTranslated(0,0,-20);
            for(int i=0;i<8;i++){glRotated(45,0,0,1);Rect(.19+age*3,-.022,.15,.044,0x72ffde,0,(int)(255-age*1450));}glPopMatrix();
        }
        if(visible && t.Mode==5 && !t.Waiting)
            foreach(int id in t.Cells)Target(t,Training.GX(id),Training.GY(id));
        Weapon(t);
        Screen();Cross(t);
        if(t.Mode==6 && t.Time-t.MissTime<.21){
            double f=H*.5*t.Zoom/Math.Tan(51.5*D)*16/9;
            Disk(W*.5+Math.Tan((t.ImpactYaw-t.Yaw)*D)*f,H*.5-Math.Tan((t.ImpactPitch-t.Pitch)*D)*f,3,0xffc073);
        }
        if(t.Time-t.MissTime<.11){
            glPushMatrix();glTranslated(W/2,H/2,0);glRotated(45,0,0,1);
            for(int i=0;i<4;i++){Rect(10,-1,5,2,0xff8a82);glRotated(90,0,0,1);}glPopMatrix();
        }
        if(t.Mode!=5 && visible && !t.Waiting && Math.Abs(Training.Wrap(t.X-t.Yaw))>34){
            int dir=Training.Wrap(t.X-t.Yaw)>0?1:-1;
            glPushMatrix();glTranslated(W/2+dir*W*.27,H/2,0);
            glBegin(4);C(0xffdf96);V(dir*13,0);V(0,-8);V(0,8);glEnd();glPopMatrix();
        }
    }
    public void Upload(Bitmap b,int n){
        glBindTexture(3553,n);glTexParameteri(3553,10241,9729);glTexParameteri(3553,10240,9729);
        if(n==8 || n==9 || n>=14){glTexParameteri(3553,33169,1);glTexParameteri(3553,10241,9987);}
        var d=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        glTexImage2D(3553,0,6408,b.Width,b.Height,0,32993,5121,d.Scan0);b.UnlockBits(d);
    }
    public void Overlay(int n,double x,double y,double w,double h,bool dim){
        Screen();if(dim)Rect(0,0,W,H,0x080f1c,0,174);
        glEnable(3553);glBindTexture(3553,n);glBegin(7);C(0xffffff);
        glTexCoord2f(0,0);V(x,y);glTexCoord2f(1,0);V(x+w,y);glTexCoord2f(1,1);V(x+w,y+h);glTexCoord2f(0,1);V(x,y+h);glEnd();glDisable(3553);
    }
    public void Flip(){SwapBuffers(dc);}
}
