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
                    double reflect=Math.Pow(Math.Max(0,.64*nx-.53*ny-.556*nz),10);
                    col=Mix(col,0xffc2e8,.64*rim);
                    col=Mix(col,0xff7198,.55*reflect);
                    if(ny<-.15)col=Mix(col,0x660d68,Math.Min(.46,-ny*.45));
                    if(ny>.35 && ny<.60 && nx>-.42 && nx<-.01 && nz<0)col=Mix(col,0xfff1ee,.40);
                    col=Mix(col,0xffffff,Math.Min(1,spec*1.35));
                }
                C(col);V(x+nx*rx,y+ny*ry,z+nz*rz);
            }glEnd();
        }
    }
    static int Mix(int a,int b,double t){
        return ((int)((a>>16)*(1-t)+(b>>16)*t)<<16)+((int)(((a>>8)&255)*(1-t)+((b>>8)&255)*t)<<8)+(int)((a&255)*(1-t)+(b&255)*t);
    }
    static void Ring(double x,double y,double r,double line,int c){
        glBegin(8);
        for(int i=0;i<=48;i++){
            double s=Math.Sin(i*Math.PI/24),v=Math.Cos(i*Math.PI/24);
            C(Shade(c,.92+.31*v));V(x+s*r,y+v*r,0);V(x+s*(r-line),y+v*(r-line),0);
        }glEnd();
    }
    // Time (s), lateral, vertical, depth, yaw, pitch, roll. Relative to the grip.
    static readonly double[,] RifleDraw={
        {0,.13,-.54,-.05,-10,15,-52},{.15,.048,-.105,.02,-4,40,-24},
        {.29,.018,-.028,.01,-2,31,-16},{.51,.012,-.021,.02,3,28,-19},
        {.70,.017,-.015,.035,3,31,-13},{.85,.003,.012,.01,1,6,-5},
        {1,-.002,-.006,.002,0,-1,1},{1.08,0,0,0,0,0,0}};
    static readonly double[,] RifleReload={
        {0,0,0,0,0,0,0},{.18,.042,.032,.056,8,7,-21},
        {.29,.104,.081,.082,14,9,-35},{.52,.083,.061,.079,10,14,-38},
        {.76,.087,.07,.07,12,16,-32},{1.08,.056,.046,.048,10,20,-28},
        {1.26,.051,.035,.068,8,16,-26},{1.43,.061,.092,.03,3,14,-27},
        {1.63,.023,.084,.056,1,29,-17},{1.81,.008,.036,.03,0,33,3},
        {2.01,-.011,.023,.019,-2,23,10},{2.24,-.009,.017,.024,-2,22,10},
        {2.41,.026,-.047,.015,0,0,-1},{2.65,0,0,0,0,0,0}};
    static readonly double[,] Magazine={
        {0,0,0,0,0,0,0},{.125,0,0,0,0,0,0},{.28,-.255,-.023,-.026,4,0,-21},
        {.45,-.327,-.02,-.07,30,-35,-42},{.67,-.23,-.145,-.057,22,-42,-37},
        {.88,-.274,-.43,-.039,6,-14,-26},{1.05,-.178,-.22,-.035,5,-11,-13},
        {1.18,-.045,-.114,-.013,2,-3,-5},{1.32,0,0,0,0,0,0}};
    static readonly double[,] RifleCheck={
        {0,0,0,0,0,0,0},{.21,-.087,.008,.125,25,4,8},{.45,-.145,.044,.159,53,4,12},
        {1.28,-.143,.053,.155,55,5,14},{1.65,-.13,.061,.16,39,12,30},
        {1.96,-.156,.062,.18,29,17,70},{2.25,-.155,.076,.17,26,18,87},
        {2.89,-.141,.078,.164,27,17,82},{3.17,-.094,-.02,.16,13,9,37},
        {3.37,.015,-.11,.04,0,-13,-10},{3.63,0,.005,0,0,1,1},{3.8,0,0,0,0,0,0}};
    static readonly double[,] SwordDraw={
        {0,.04,-.43,0,0,0,0},{.24,.014,.025,.02,-13,-15,11},
        {.50,.044,.077,.055,-7,-19,17},{.89,.081,.099,.042,1,-17,18},
        {1.22,.103,.119,.024,3,-16,23},{1.42,.09,.133,.012,4,-13,28},
        {1.54,-.022,.052,.075,22,-16,63},{1.68,-.08,.14,.12,-34,54,-38},
        {1.92,-.021,.122,.11,-52,43,-35},{2.1,.008,-.012,0,0,-4,1},{2.24,0,0,0,0,0,0}};
    static readonly double[,] SwordCheck={
        {0,0,0,0,0,0,0},{.31,-.144,.091,.05,12,-27,20},
        {.73,-.081,.146,.094,16,-24,29},{1.47,.038,.159,.05,21,-24,31},
        {1.94,.054,.112,.04,16,-17,26},{2.21,-.036,.025,.1,-38,43,33},
        {2.58,-.18,.162,.13,-35,54,-37},{3,-.069,.043,.09,7,5,-12},{3.31,0,0,0,0,0,0}};
    static double Curve(double[,] keys,double time,int col){
        int n=keys.GetLength(0)-1,j=0;
        while(j<n-1 && time>keys[j+1,0])j++;
        int l=Math.Max(j-1,0),r=Math.Min(j+2,n);
        double dt=keys[j+1,0]-keys[j,0],u=Math.Max(0,Math.Min(1,(time-keys[j,0])/dt));
        double a=keys[j,col],b=keys[j+1,col];
        double m=(b-keys[l,col])*dt/(keys[j+1,0]-keys[l,0]);
        double k=(keys[r,col]-a)*dt/(keys[r,0]-keys[j,0]);
        return a+(b-a)*Ease(u)+u*(1-u)*((1-u)*m-u*k);
    }
    void Weapon(Training t){
        int slot=t.Slot,metal=0xffac65;
        glClear(256);glEnable(2929);
        glMatrixMode(5889);glLoadIdentity();double aspect=(double)W/H;
        glFrustum(-.005625*aspect,.005625*aspect,-.005625,.005625,.01,5);
        glMatrixMode(5888);glLoadIdentity();
        double age=t.Time-t.Shot;
        if(t.Mode==4 && t.Down && t.Armed)age%=slot==1?.105:.21;
        double recoil=t.Style.Motion?Math.Exp(-age*18)*Math.Sin(Math.Min(1,age/.033)*1.57):0;
        bool blade=slot==3,katana=blade && t.Style.Melee==1;
        double aim=Ease(t.Aim),sway=t.Style.Motion?(1-aim):0;
        bool motion=t.Style.Motion;
        double draw=motion?t.Time-t.Equip:100,inspect=t.Time-t.Inspect;
        bool checking=t.Inspect>=0;
        double reload=t.Time-t.ReloadAt;
        bool loading=slot==1 && reload<2.65 && motion;
        double x=blade?.265:slot==2?.187:.202,y=blade?-.144:slot==2?-.146:-.179,z=blade?.535:slot==2?.54:.61;
        if(t.Mode==5 && !blade){y-=.12;x+=.046;}
        if(katana){x=.268;y=-.167;z=.61;}
        double yaw=blade?0:6,pitch=blade?0:4,roll=blade?0:-4;
        if(!blade||katana){
            double[,] keys=katana?(checking?SwordCheck:SwordDraw):(checking?RifleCheck:RifleDraw);
            double frame=(checking?inspect:draw)*(slot==2?(checking?1.65:2.84):1);
            if(loading){keys=RifleReload;frame=reload;}
            x+=Curve(keys,frame,1);y+=Curve(keys,frame,2);z+=Curve(keys,frame,3);
            yaw+=Curve(keys,frame,4);pitch+=Curve(keys,frame,5);roll+=Curve(keys,frame,6);
        }else{
            double e=1-Ease(draw/.59),p=checking?Ease(inspect/.36):0;
            x+=.08*e+p*(-.179+.068*Math.Cos(inspect<3?inspect*2*Math.PI/1.5:(inspect-3)*2*Math.PI/1.85));
            y+=-.39*e+.122*Math.Sin(Math.PI*e)+p*(.048+.036*Math.Sin(inspect*4.3));
            z+=p*.069;roll+=-36*e+16*p*Math.Sin(inspect*4.3);
        }
        glTranslated(x*(1-aim)-sway*.014*t.SwayX,y*(1-aim)-aim*.096+recoil*.024+sway*.013*t.SwayY,-z+recoil*.04+aim*.062);
        glRotated(yaw*(1-aim),0,1,0);
        glRotated(pitch*(1-aim)+recoil*(slot==1?4:9),1,0,0);
        glRotated(roll*(1-aim),0,0,1);
        int hand=t.Style.Hands;
        if(slot==1){
            if(t.Style.Rifle==0)Item(0);
            else{Item(7);Item(9);}
            double magX=loading?Curve(Magazine,reload,1):0,magY=loading?Curve(Magazine,reload,2):0,magZ=loading?Curve(Magazine,reload,3):0;
            Push(magX,magY,magZ);
            if(loading){
                glTranslated(0,-.165,-.16);
                glRotated(Curve(Magazine,reload,4),0,1,0);
                glRotated(Curve(Magazine,reload,5),1,0,0);
                glRotated(Curve(Magazine,reload,6),0,0,1);
                glTranslated(0,.165,.16);
            }
            Item(t.Style.Rifle==0?14:8);
            Pop();
            if(aim>.02)Optic(aim);
            double reach=Ease((draw-.22)/.43);
            if(loading){
                double pick=Ease(reload/.16)*(1-Ease((reload-1.42)/.51));
                double bolt=Ease((reload-1.41)/.28)*(1-Ease((reload-1.86)/.32));
                Push(-.043+pick*magX,-.043+pick*(magY-.122)+.077*bolt,.36+pick*(magZ-.2)-.28*bolt);
            }else Push(-.043-(1-reach)*.102,-.043+(1-reach)*.147,.36-(1-reach)*.25);
            Hand(hand,true);Pop();
            Push(.053,-.094,-.04);Hand(hand,false);Pop();
        }else if(slot==2){
            if(t.Style.Pistol==0){Item(10);Item(11);Item(12);}else Item(13);
            Push(.043,-.081,-.024);Hand(hand,false);Pop();
        }else if(katana){
            glRotated(8,0,1,0);glRotated(22,1,0,0);glRotated(-24,0,0,1);
            Push(0,0,0);glScaled(.061,.061,.061);glTranslated(-3.9,-1.03,.067);Item(2);Pop();
            Push(.032,-.014,-.008);Hand(hand,false);Pop();
            double off=checking?inspect:draw;
            if(off<1.6){
                Push(-.17-.52*Ease(off/1.48),-.033-.4*Ease((off-1.24)/.36),0);Hand(hand,true,true);Pop();
            }
        }else{
            double spin=360*(1-Ease((draw-.055)/.51));
            if(checking){
                // First loop repeats after 90 frames. The second uses a 111-frame wrist roll.
                double f=inspect*60;
                double cycle=f<180?f%90:(f-180)%111;
                double turns=f<180?5*cycle/90:7*cycle/111;
                spin-=360*(turns-.04*Math.Sin(turns*2*Math.PI));
                glRotated(30*Math.Sin(2*Math.PI*cycle/(f<180?90:111)),0,1,0);
            }
            Push(-.003,.036,.023);glRotated(-61+spin,0,0,1);
            if(t.Style.Effects && (checking || draw<.565)){
                double arc=checking?2.75:2.1*Math.Sin(Math.PI*Ease((draw-.055)/.51));
                glBegin(8);
                for(int j=0;j<=42;j++){
                    double progress=j/42.0,a=3.414+arc*progress;
                    double c=Math.Cos(a),s=Math.Sin(a);
                    C(0x9eb7ff,0);V(.214*c,.214*s,.011);
                    C(0xffda86,(int)(155*(1-progress)*(1-progress)));V(.317*c,.317*s,.011);
                }
                glEnd();
            }
            glScaled(.47,-.47,.47);glTranslated(-.263,-.019,.005);Item(1);Pop();
            Push(.029,.002,-.008);Hand(hand,false);Pop();
            Push(-.51,-.092,.1);Hand(hand,true,true);Pop();
        }
        if(slot!=3 && motion && age<.30){
            Push(.07+age*1.35,.04+age*1.58-5.3*age*age,.065-age*.52);
            glRotated(age*1220,1,0,0);glRotated(age*760,0,0,1);
            Rail(0,0,.014,.014,.04,0xd6a056,.57);
            Rail(0,0,.016,.016,.004,0xfada85,.57);Pop();
        }
        if(slot!=3 && age<.041 && t.Style.Effects){
            Push(0,0,slot==1?.801:t.Style.Pistol==0?.497:.316);
            for(int k=0;k<6;k++){
                glRotated(60,0,0,1);
                glBegin(4);C(0xfff5ba,190);V(-.025,0);V(.025,0);C(metal,0);V(.01,.135,.062);glEnd();
            }
            Orb(0,0,.038,.034,.034,.06,0xffef99,8);Pop();
        }
        glDisable(2929);
    }
    static void Optic(double k){
        Push(0,.096,.067);
        glScaled(k,k,k);
        for(int i=0;i<2;i++){
            int d=i==0?-1:1;
            glBegin(8);
            for(int j=0;j<=32;j++){
                double a=(j/32.0-.5)*Math.PI*.82;
                C(0x161225);V(d*.070*Math.Cos(a),.060*Math.Sin(a));
                C(0x776b8d);V(d*.063*Math.Cos(a),.053*Math.Sin(a));
            }
            glEnd();
            Rect(d*.045-.006,-.003,.012,.003,0xe5a6ff,-.001);
            Push(d*.032,-.050,.01);glRotated(d*28,0,0,1);Block(0,-.013,0,.014,.042,.024,0x383242);Pop();
        }
        Pop();
    }
    static double Ease(double k){k=Math.Max(0,Math.Min(1,k));return k*k*(3-2*k);}
    static readonly string[] files={"gun","knife","katana","jettR","jettL","cloveR","cloveL","prelude","mag","blue","ghost","silencer","sight","revolver","reavermag","jettOpen","cloveOpen"};
    static readonly string[] skins={"reaver",null,null,"jett","jett","clove","clove","prelude","mag",null,"ghost","silencer",null,null,"reaver","jett","clove"};
    bool[] compiled=new bool[files.Length];
    void Item(int id){
        if(!compiled[id]){
            int tex=14+Array.IndexOf(skins,skins[id]);
            bool textured=skins[id]!=null;
            if(textured && !compiled[tex-14])Load(skins[id]+".png",tex);
            string file=files[id]+".mesh";
            using(var src=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
            using(var reader=new System.IO.BinaryReader(src)){
                glNewList(20+id,4864);
                if(textured){glEnable(3553);glBindTexture(3553,tex);}
                glBegin(4);
                while(src.Position<src.Length){
                    float x=reader.ReadSingle(),y=reader.ReadSingle(),z=reader.ReadSingle();
                    float nx=reader.ReadSingle(),ny=reader.ReadSingle(),nz=reader.ReadSingle();
                    float u=reader.ReadSingle(),v=reader.ReadSingle();int col=reader.ReadInt32();
                    double key=Math.Max(0,.84*ny-.43*nx-.28*nz);
                    double rim=Math.Pow(Math.Max(0,.64*ny+.77*nx),6);
                    if(textured){C(Shade(0xffffff,.83+key*.36));glTexCoord2f(u,v);}
                    else C(Mix(Shade(col,.58+.49*key+.18*Math.Abs(nz)),0xfff3ef,.54*rim));
                    V(x,y,z);
                }
                glEnd();if(textured)glDisable(3553);glEndList();
            }
            compiled[id]=true;
        }
        glCallList(20+id);
    }
    [DllImport(GL)]static extern void glGetDoublev(int name,[Out] double[] values);
    readonly double[] grip=new double[16];
    void Hand(int skin,bool left,bool relaxed=false){
        // Keep the palm attached to the local grip and the elbow outside the view.
        glGetDoublev(2982,grip);
        double x=grip[12],y=grip[13],z=-grip[14],side=left?-1:1;
        double dx=x-side*.43,dy=y+.52,dz=Math.Max(.22,z-.19);
        glLoadIdentity();Push(x,y,z);
        glRotated(-Math.Atan2(dx,dz)/D,0,1,0);
        glRotated(Math.Atan2(dy,Math.Sqrt(dx*dx+dz*dz))/D,1,0,0);
        glRotated(relaxed?32:left?-8:-10,0,0,1);
        Item(relaxed?15+skin:3+skin*2+(left?1:0));Pop();
    }
}
