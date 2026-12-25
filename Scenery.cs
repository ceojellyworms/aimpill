using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
partial class Range {
    double ratio;
    int loaded=-1,detail=-1;
    static readonly int[] paving={0x755050,0x35445c,0x746963,0xb9986c,0x675462,0x344559};
    static readonly int[] accent={0xffad67,0x76dae2,0xffdb9c,0xfff0cc,0xff9982,0x71e6e5};
    void Load(string name,int id){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
            if(stream==null)throw new FileNotFoundException(name);
            using(var bmp=new Bitmap(stream)){if(id==8)ratio=(double)bmp.Width/bmp.Height;Upload(bmp,id);}
        }
        glTexParameteri(3553,10242,33071);glTexParameteri(3553,10243,33071);
    }
    void InitArt(){
        Load("actors.png",9);
        glNewList(6,4864);Orb(0,0,0,1,1,1,0xff4357,32,true);glEndList();
        glNewList(7,4864);Orb(0,0,0,1,1,1,0x29f8ba,26,true);glEndList();
    }
    void Prepare(int map,int quality){
        if(loaded==map && detail==quality)return;
        if(map!=5 && loaded!=map)Load(map+".png",8);
        if(map!=5){
            glBindTexture(3553,8);
            glTexParameteri(3553,10240,quality==0?9728:9729);
            glTexParameteri(3553,10241,quality==0?9728:quality==1?9729:9987);
        }
        detail=quality;
        loaded=map;
        glNewList(1,4864);
        if(map==5)World();
        glEndList();
    }
    static void Tex(double u,double v,double x,double y,double z){
        glTexCoord2f((float)u,(float)v);V(x,y,z);
    }
    void Background(Training t){
        double w=Math.Max(W,H*ratio)*1.045*t.Zoom,h=w/ratio;
        double pan=.88*Math.Sin(t.Yaw*D)-.02*(-t.Strafe);
        Overlay(8,(W-w)*(.5+.5*pan),(H-h)*(.5-.48*Math.Sin(t.Pitch*D)),w,h,false);
    }
    static void Cover(int map){
        glEnable(2929);
        int paint=paving[map],edge=accent[map];
        for(int d=-1;d<=1;d+=2){
            double x=d*(3+4.33);
            Block(x,-.46,17.4,6,5.08,.8,Shade(paint,.52));
            Block(x,-.46,16.98,5.84,4.92,.08,Shade(paint,.85));
            Block(x,1.77,16.91,5.94,.054,.09,edge);
            Block(x-d*2.83,-.42,16.91,.042,4.18,.08,edge);
            for(int i=-3;i<=3;i++)Block(x+i*.65,-.45,16.90,.024,4.3,.07,Shade(paint,.55));
            for(int j=0;j<8;j++)Block(x+d*(2.5-j*.23),-2.51,16.81,.12,.25,.06,edge);
        }glDisable(2929);
    }
    static void Target(Training t,double x,double y){
        bool hot=t.Mode==4 && t.Inside && t.Down;
        Push(0,0,0);glRotated(-x,0,1,0);glRotated(y,1,0,0);glTranslated(0,0,-20);
        double r=20*Math.Sin(t.Rad*D);
        glScaled(r,r,r);
        if(!t.Person){
            Disk(0,0,1.075,0x170d28,0,210);
            Disk(0,0,1.028,0xffddd7);
            glEnable(2929);glCallList(hot?7:6);glDisable(2929);
        }else Actor(t,hot);
        Pop();
    }
    static void Actor(Training t,bool hot){
        int actor=(t.Style.Target==2?t.Number/2:t.Number)%2;
        double u=actor*.5,mid=u+.25;
        glTranslated(actor==0?-.134:.152,0,0);
        double phase=(t.Time-t.Start)*13;
        bool moving=t.Style.Motion && ((t.Mode==3 && t.Time-t.Start<1.10)||t.Mode==4);
        double stride=moving?Math.Sin(phase)*.49:0;
        double direction=t.Mode==3?-t.Side:Math.Sign(24.84*Math.Cos(t.Time*1.38)+12.4*Math.Cos(t.Time*3.1));
        double bottom=-11.0;
        Push(0,bottom+.10,0);glScaled(1,.19,1);Disk(0,0,2.04,0x110e21,0,125);Pop();
        glEnable(3553);glBindTexture(3553,9);
        C(0xffffff);
        double top=1.19,half=3.12,hip=top-6.24;
        glBegin(7);
        Tex(u,0,-half,top,0);Tex(u+.5,0,half,top,0);Tex(u+.5,.50,half,hip,0);Tex(u,.50,-half,hip,0);
        for(int j=-1;j<=1;j+=2){
            double v=mid+j*.25,edge=j*half,dx=j*stride*direction;
            double lift=moving?Math.Max(0,j*Math.Cos(phase))*.57:0;
            double knee=top-9.11+lift*.62,bend=dx*.49+direction*lift*.52;
            Tex(mid,.50,0,hip,0);Tex(v,.50,edge,hip,0);
            Tex(v,.73,edge+bend,knee,0);Tex(mid,.73,bend,knee,0);
            Tex(mid,.73,bend,knee,0);Tex(v,.73,edge+bend,knee,0);
            Tex(v,1,edge+dx,top-12.48+lift,0);Tex(mid,1,dx,top-12.48+lift,0);
        }
        glEnd();glDisable(3553);
        glTranslated(actor==0?.134:-.152,0,0);
        Ring(0,0,1.14,.21,0x261423);Ring(0,0,1.09,.135,hot?0x50ffd0:0xff5353);
    }
}
