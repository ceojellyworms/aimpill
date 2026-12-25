using System;
using System.Runtime.InteropServices;

partial class Range {
    [DllImport(GL)] static extern void glScaled(double x,double y,double z);
    static int Shade(int color,double k){
        return Math.Min(255,(int)((color>>16)*k))*65536+Math.Min(255,(int)(((color>>8)&255)*k))*256+Math.Min(255,(int)((color&255)*k));
    }
    static void Push(double x,double y,double z){glPushMatrix();glTranslated(x,y,-z);}
    static void Pop(){glPopMatrix();}
    static void Block(double x,double y,double z,double w,double h,double d,int c){
        double x0=x-w/2,y0=y-h/2,z0=z-d/2;
        Rect(x0,y0,w,h,Shade(c,.72),z0);
        Rect(x0,y0,w,h,Shade(c,.88),z0+d);
        Flat(x0,y0,z0,w,d,Shade(c,.43));Flat(x0,y0+h,z0,w,d,Shade(c,1.22));
        Side(x0,y0,z0,d,h,c);Side(x0+w,y0,z0,d,h,Shade(c,.64));
    }
    // A bevelled extrusion along the barrel. The upper facets catch the key light.
    static void Rail(double y,double z,double w,double h,double len,int c,double bevel=.22){
        double[] xx={-1+bevel,1-bevel,1,1,1-bevel,bevel-1,-1,-1};
        double[] yy={1,1,1-bevel,bevel-1,-1,-1,bevel-1,1-bevel};
        double[] light={1.22,1,.65,.53,.42,.64,.91,1.1};
        for(int i=0;i<8;i++){
            int n=(i+1)%8;glBegin(7);C(Shade(c,light[i]));
            for(int j=0;j<4;j++){int k=j==0||j==3?i:n;V(xx[k]*w/2,y+yy[k]*h/2,z+(j>1?len:0));}
            glEnd();
        }
        foreach(double depth in new[]{z,z+len}){
            glBegin(9);C(Shade(c,.66));for(int i=0;i<8;i++)V(xx[i]*w/2,y+yy[i]*h/2,depth);glEnd();
        }
    }
    static void Orb(double x,double y,double z,double rx,double ry,double rz,int color,int steps=16,bool glossy=false){
        for(int i=0;i<steps;i++){
            glBegin(8);
            for(int j=0;j<=2*steps;j++)for(int k=0;k<2;k++){
                double lat=Math.PI*((i+k)/(double)steps-.5),lon=j*Math.PI/steps;
                double nx=Math.Cos(lat)*Math.Sin(lon),ny=Math.Sin(lat),nz=Math.Cos(lat)*Math.Cos(lon);
                double l=Math.Max(0,-nx*.44+ny*.77-nz*.46);
                int col=Shade(color,.44+.72*l);
                if(glossy){
                    double spec=Math.Pow(Math.Max(0,-.23*nx+.43*ny-.872*nz),52);
                    double rim=Math.Pow(1-Math.Abs(nz),3);
                    col=Mix(col,0xffd5da,rim*.68);
                    col=Mix(col,0xffffff,Math.Min(1,spec*1.35));
                }
                C(col);V(x+nx*rx,y+ny*ry,z+nz*rz);
            }glEnd();
        }
    }
    static int Mix(int a,int b,double t){
        return ((int)((a>>16)*(1-t)+(b>>16)*t)<<16)+((int)(((a>>8)&255)*(1-t)+((b>>8)&255)*t)<<8)+(int)((a&255)*(1-t)+(b&255)*t);
    }
    static void Glove(bool support,int metal){
        int skin=0x202335;
        Orb(0,0,0,.053,.058,.081,skin);
        Rail(-.009,-.166,.102,.107,.116,0x151b2a,.45);
        Rail(-.009,-.109,.106,.112,.018,metal,.45);
        Rail(-.009,-.085,.106,.113,.025,0x343b51,.45);
        for(int i=0;i<4;i++){
            double z=.047-i*.027;
            Orb(support?-.026:.027,.022,z,.031,.039,.015,i%2==0?0x36394a:0x303443,9);
            Orb(support?-.043:.043,.027,z,.017,.024,.012,0x51566a,8);
        }
        Orb(support?.041:-.042,.035,-.01,.021,.027,.059,0x393e51,10);
    }
    static void Trim(double x,double y,double z,double height,double length,double slope,int color){
        glBegin(7);C(color);V(x,y,z);V(x,y+height,z);V(x,y+height+slope,z+length);V(x,y+slope,z+length);glEnd();
    }
    static void Gun(bool pistol,int baseCoat,int gold,int gem){
        int dark=0x1e2332,black=0x10131e;
        Rail(0,-.145,.093,.092,pistol?.34:.53,dark);
        Rail(.014,-.121,.102,.075,pistol?.302:.352,baseCoat);
        Rail(.054,-.138,.061,.014,pistol?.312:.59,gold);
        Rail(.065,-.123,.042,.012,pistol?.286:.56,dark);
        Rail(-.041,-.111,.098,.026,.29,black);
        for(int i=0;i<2;i++){
            double x=i==0?-.052:.052;
            Trim(x,.005,-.118,.009,.124,.014,gold);
            Trim(x,.019,.006,.009,.094,-.033,gold);
            Trim(x,-.014,.1,.009,pistol?.075:.125,.018,gold);
            Trim(x*1.01,.022,-.107,.011,.11,.015,gem);
            for(int j=0;j<5;j++)Trim(x*1.01,-.02,-.102+j*.016,.021,.007,.006,dark);
        }
        Rail(.005,-.156,.084,.085,.029,gold,.42);
        Rail(.005,-.16,.068,.07,.009,dark,.42);
        Push(0,.005,-.163);glRotated(45,0,0,1);
        Block(0,0,0,.036,.036,.006,gold);Block(0,0,-.004,.022,.022,.006,gem);Pop();
        for(int i=-1;i<=1;i+=2){
            Block(i*.023,.081,-.099,.016,.029,.03,dark);
            Block(i*.023,.084,-.115,.009,.01,.004,gem);
        }
        Block(0,.082,pistol?.15:.467,.012,.029,.028,dark);
        Block(0,.085,pistol?.135:.452,.007,.012,.004,gem);
        Push(0,-.053,-.052);glRotated(-11,1,0,0);
        Block(0,-.088,0,.061,.19,.085,black);Block(0,-.071,0,.067,.111,.086,gold);
        Push(.008,-.094,.012);glRotated(49,1,0,0);Glove(false,gold);
        Rail(-.012,-.68,.125,.129,.538,0x293144,.44);
        Rail(-.012,-.205,.132,.135,.022,0x414960,.44);Pop();Pop();
        if(pistol){
            Rail(.01,.179,.062,.066,.059,black,.55);Rail(.01,.2,.068,.072,.012,gold,.55);
            return;
        }
        Rail(-.01,-.43,.074,.099,.286,black);
        Rail(.018,-.376,.085,.065,.219,baseCoat);
        Rail(.018,-.233,.088,.07,.02,gold);
        Rail(.012,.242,.088,.083,.301,baseCoat);
        Rail(.012,.231,.094,.091,.022,gold);
        for(int i=0;i<8;i++){
            Block(0,.069,.112+i*.04,.054,.014,.021,dark);
            Trim(-.045,.003,.27+i*.031,.027,.016,.009,black);
        }
        Trim(-.045,-.017,.259,.006,.26,.007,gem);
        Rail(.01,.527,.065,.068,.242,black,.56);
        Rail(.01,.534,.082,.084,.045,gold,.48);
        Rail(.01,.678,.076,.079,.12,dark,.4);
        for(int i=0;i<3;i++)Rail(.01,.704+i*.027,.078,.081,.013,gold,.42);
        Push(0,-.05,.157);glRotated(-18,1,0,0);Block(0,-.084,0,.074,.194,.128,dark);
        Block(0,-.134,0,.079,.046,.131,gold);Pop();
        Push(-.015,-.069,.383);glRotated(-50,0,1,0);glRotated(32,1,0,0);
        Glove(true,gold);Rail(-.015,-.62,.128,.132,.468,0x2d3146,.37);Pop();
    }
    static void Ring(double x,double y,double r,double line,int c){
        glBegin(8);
        for(int i=0;i<=48;i++){
            double s=Math.Sin(i*Math.PI/24),v=Math.Cos(i*Math.PI/24);
            C(Shade(c,.92+.31*v));V(x+s*r,y+v*r,0);V(x+s*(r-line),y+v*(r-line),0);
        }glEnd();
    }
    static void Knife(int coat,int gold,int gem){
        Push(0,-.03,.024);glRotated(-16,0,1,0);glRotated(44,1,0,0);Glove(false,gold);
        Rail(-.014,-.46,.103,.119,.32,0x212737,.38);Pop();
        Block(0,0,0,.044,.194,.032,0x151724);
        Block(0,.063,-.016,.031,.059,.006,coat);
        for(int i=0;i<3;i++)Block(0,.045+i*.014,-.021,.024,.005,.006,gold);
        Ring(0,-.12,.04,.011,gold);
        Block(.005,.102,0,.084,.019,.036,gold);
        // Curved edge, spine, bevel and inset are individual faces.
        double[] xs={-.029,-.05,-.077,-.133,-.212,-.262};
        double[] ys={.106,.155,.202,.24,.255,.249};
        double[] widths={.061,.081,.078,.067,.034,0};
        double[] fac={0,.17,.48,.54,.91,1},depth={0,-.014,-.022,-.022,-.009,0};
        int[] cols={0xfff9df,coat,gem,0x242637,gold};
        for(int side=-1;side<=1;side+=2)for(int j=0;j<5;j++){
            glBegin(8);
            for(int i=0;i<6;i++)for(int k=j;k<=j+1;k++){
                double angle=i*.31;
                C(Shade(cols[j],.82+i*.072));V(xs[i]+Math.Cos(angle)*fac[k]*widths[i],ys[i]+Math.Sin(angle)*fac[k]*widths[i],side*depth[k]*(i==5?0:1));
            }glEnd();
        }
        Disk(.001,.105,.012,0x14182b,-.021);Disk(.001,.105,.006,gem,-.022);
    }
    int built=-1;
    void Weapon(Training t){
        int i=t.Style.Paint,slot=t.Slot;
        int coat=new[]{0xd9dced,0x566785,0x463450}[i],metal=new[]{0xf6bd52,0xa9d2ec,0xef79bb}[i],gem=new[]{0x9664ff,0x48fbff,0xffbcf8}[i];
        if(built!=i*10+slot){
            built=i*10+slot;glNewList(5,4864);
            if(slot==3)Knife(coat,metal,gem);else Gun(slot==2,coat,metal,gem);
            glEndList();
        }
        glClear(256);glEnable(2929);
        glMatrixMode(5889);glLoadIdentity();double aspect=(double)W/H;
        glFrustum(-.005625*aspect,.005625*aspect,-.005625,.005625,.01,5);
        glMatrixMode(5888);glLoadIdentity();
        double age=t.Time-t.Shot;
        if(t.Mode==4 && t.Down && t.Armed)age%=slot==1?.105:.21;
        double recoil=Math.Exp(-age*18)*Math.Sin(Math.Min(1,age/.033)*1.57);
        double equip=Math.Max(0,1-(t.Time-t.Equip)/.38);
        // Ease the draw to rest before firing becomes available.
        equip=equip*equip*(3-2*equip);
        double look=Math.Max(0,1-Math.Abs((t.Time-t.Inspect-.79)/.79));
        look=Math.Sin(Math.Min(1,look*2)*1.57);
        bool blade=slot==3;
        double z=blade?.51:slot==2?.683:.604;
        bool motion=t.Style.Motion;
        if(!motion){equip=0;recoil=0;}
        glTranslated((blade?.284:.218)-look*.125-(motion?.014*t.SwayX:0),
            (blade?-.184:slot==2?-.158:-.207)-equip*.51+recoil*.024+look*.095+(motion?.013*t.SwayY:0),-z+recoil*.04-look*.13);
        glRotated((blade?0:5.5)+look*(blade?21:53),0,1,0);
        glRotated((blade?0:4)+recoil*(slot==1?4:9)+equip*25-look*5,1,0,0);
        glRotated((blade?-17:-4)+look*(blade?-24:16)-equip*(blade?345:46),0,0,1);
        glCallList(5);
        if(slot!=3){
            double slide=motion && age<.095?.062*Math.Sin(age*Math.PI/.095):0;
            Push(0,0,-slide);
            Block(-.054,.001,-.017,.008,.024,.094,0x151722);
            Block(-.059,.001,-.035,.004,.014,.042,metal);
            Pop();
            if(motion && age<.32){
                Push(.07+age*1.35,.04+age*1.58-5.3*age*age,.065-age*.52);
                glRotated(age*1220,1,0,0);glRotated(age*760,0,0,1);
                Rail(0,0,.014,.014,.04,0xd6a056,.57);
                Rail(0,0,.016,.016,.004,0xfada85,.57);Pop();
            }
        }
        if(slot!=3 && age<.045){
            Push(0,.01,slot==1?.804:.243);
            for(int k=0;k<6;k++){
                glRotated(60,0,0,1);
                glBegin(4);C(0xfff5ba,220);V(-.025,0);V(.025,0);C(metal,0);V(.01,.135,.062);glEnd();
            }
            Orb(0,0,.038,.045,.045,.06,0xffef99,8);Pop();
        }
        glDisable(2929);
    }
}

