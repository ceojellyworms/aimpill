using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
partial class Range {
    int loaded=-1;
    static readonly int[] paving={0x755050,0x35445c,0x746963,0xb9986c,0x675462,0x344559};
    static readonly int[] accent={0xffad67,0x76dae2,0xffdb9c,0xfff0cc,0xff9982,0x71e6e5};
    void Load(string name,int id){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
            if(stream==null)throw new FileNotFoundException(name);
            using(var bmp=new Bitmap(stream))Upload(bmp,id);
        }
        glTexParameteri(3553,10242,33071);glTexParameteri(3553,10243,33071);
    }
    void InitArt(){
        Load("actors.png",9);
        glNewList(6,4864);Orb(0,0,0,1,1,1,0xff394d,26,true);glEndList();
        glNewList(7,4864);Orb(0,0,0,1,1,1,0x29f8ba,26,true);glEndList();
    }
    void Prepare(int map){
        if(loaded==map)return;
        if(map!=5)Load(map+".png",8);
        loaded=map;
        glNewList(1,4864);
        if(map==5)World();else Deck(map);
        glEndList();
    }
    static void Tex(double u,double v,double x,double y,double z){
        glTexCoord2f((float)u,(float)v);V(x,y,z);
    }
    static void Deck(int m){
        // A cylindrical skybox with mirrored lateral seams. World angles stay fixed as the camera turns.
        glEnable(3553);glBindTexture(3553,8);C(0xffffff);
        double shift=new[]{.14,.16,.182,.21,.10}[m];
        // Tessellate vertically on the coast to preserve the straight water line.
        int slices=m==3?36:1;
        for(int j=0;j<slices;j++){
            glBegin(8);
            for(int i=-180;i<=180;i++){
                double x=Math.Sin(i*D)*75,z=Math.Cos(i*D)*75;
                double u=(i+60)/120.0;if(u<0)u=-u;if(u>1)u=2-u;
                for(int k=j;k<=j+1;k++){
                    double v=k/(double)slices;
                    double y=m==3?(.88-1.10*v)*Math.Cos((u-.5)*120*D):.78+shift-1.56*v;
                    Tex(u,v,x,y*75,z);
                }
            }
            glEnd();
        }
        for(int k=0;k<12;k++){
            double y=.78+shift+k*.2;
            glBegin(8);
            for(int i=-180;i<=180;i+=2){
                double x=Math.Sin(i*D)*75,z=Math.Cos(i*D)*75;
                double u=(i+60)/120.0;if(u<0)u=-u;if(u>1)u=2-u;
                double roof=(m==3?.88*Math.Max(.48,Math.Abs(Math.Cos((u-.5)*120*D)))+k*.20:y);
                Tex(u,.001,x,roof*75,z);Tex(u,.001,x,(roof+.201)*75,z);
            }glEnd();
        }
        glDisable(3553);glEnable(2929);
        int wood=paving[m],edge=accent[m],iron=Shade(wood,.48);
        Flat(-36,-3.04,-36,72,72,iron);
        Random rng=new Random(m);
        double step=m==1||m==4?3:.82;
        for(int i=-5;i<5;i++)for(double j=-30;j<30;j+=step){
            double x=i*7+(Math.Round(j/step)%2)*2;
            int tone=Shade(wood,.89+rng.NextDouble()*.14);
            Flat(x,-3,j,6.982,step-.013,tone);
            if(Math.Abs(j)<20 && Math.Abs(i)<4){
                Flat(x,-2.998,j,6.96,.018,Shade(tone,1.12));
                for(int l=0;l<(step<1?8:2);l++){
                    double xp=x+rng.NextDouble()*4.6;
                    Flat(xp,-2.996,j+.06+rng.NextDouble()*(step-.12),.3+rng.NextDouble()*2,.01+rng.NextDouble()*.02,Shade(tone,.92));
                }
            }
        }
        for(int side=0;side<4;side++){
            glPushMatrix();glRotated(side*90,0,1,0);
            Block(0,-2.62,27,54,.9,.42,iron);
            Block(0,-2.16,27,54,.055,.46,edge);
            Block(0,-1.27,27,54,.116,.22,m==0?0xa03928:iron);
            for(int i=-8;i<=8;i++){
                double x=i*3;
                Block(x,-1.78,27,.14,1.22,.16,iron);
                if(i%3==0)Block(x,-1.12,27,.18,.12,.19,edge);
            }
            for(int d=-1;d<=1;d+=2){
                double x=d*12.7;
                glBegin(7);C(0x19142a,64);
                V(x-.47,-2.968,15.46);V(x+.47,-2.968,15.46);
                V(x-4,-2.968,11);V(x-4.9,-2.968,11);glEnd();
                if(m==0){
                    Block(x,1,15,.53,8,.6,0xa5392b);Block(x,4.28,15,4,.3,.76,0x381e2b);
                    Block(x,3.54,15,3.6,.15,.4,0xb93c29);
                    Block(x,-2.55,15,.74,.98,.78,0x393246);
                    Block(x,-2,15,.63,.1,.76,0xefaf53);
                    double lx=x-d*1.21;Block(lx,3,15,.039,1.5,.04,iron);
                    Orb(lx,2.38,15,.38,.55,.38,0xff8054,16);
                    for(int i=-3;i<=3;i++){
                        double ring=.387*Math.Sqrt(1-i*i*.064);
                        Orb(lx,2.38+i*.14,15,ring,.024,ring,0xa53424,10);
                    }
                    for(int i=-1;i<=1;i+=2)Block(lx,2.38+i*.51,15,.33,.13,.33,iron);
                }else if(m==2||m==3){
                    Block(x,-1.76,16,.55,2.52,.55,wood);Block(x,-.5,16,.61,.09,.61,iron);
                    Block(x,-.17,16,.38,.55,.38,edge);Block(x,.12,16,.52,.11,.52,iron);
                }else{
                    Block(x,-1.6,15,1.2,2.86,1.16,iron);
                    Block(x,-.21,15,1.28,.08,1.2,edge);
                    Block(x,.82,15,.1,2.1,.1,iron);
                    Block(x,1.93,15,1.56,.092,.21,edge);
                }
            }
            Pop();
        }
        for(int i=-1;i<=1;i+=2){
            Flat(i*5.4,-2.985,-25,.034,50,edge);
            Flat(i*5.4+i*.12,-2.986,-25,.022,50,iron);
            for(int k=0;k<25;k++)Flat(i*5.4-i*.2-.08,-2.97,k*2-24,.16,.054,edge);
        }
        glDisable(2929);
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
    static void Target(Training t){
        bool hot=t.Mode==4 && t.Inside && t.Down;
        Push(0,0,0);glRotated(-t.X,0,1,0);glRotated(t.Y,1,0,0);glTranslated(0,0,-20);
        double r=20*Math.Sin(t.Rad*D);
        glScaled(r,r,r);
        if(!t.Person){
            Disk(0,0,1.115,0x240d20,0,215);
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



