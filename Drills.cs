using System;
using System.Linq;
partial class Training {
    public Action<int> Audio;
    public void Play(int id){if(Audio!=null)Audio(id);}
    public int[] Cells=new int[3];
    public static double GX(int cell){return (cell%3-1)*12;}
    public static double GY(int cell){return (1-cell/3)*10;}
    public bool LeftKey,RightKey,Rmb,Moved;
    public double Strafe,Velocity,Aim,ImpactYaw,ImpactPitch;
    public double Zoom{get{return 1+Aim*.25;}}
    public bool Steady{get{return Math.Abs(Velocity)<.6;}}
    public int MovingShots,StoppedHits;
    double anchor,lastStop,stepAt;
    void ResetDrill(){
        Aim=Strafe=Velocity=lastStop=stepAt=0;Rmb=LeftKey=RightKey=Moved=false;
        StoppedHits=MovingShots=0;
        if(Mode==5)Cells=Enumerable.Range(0,9).OrderBy(n=>rng.Next()).Take(3).ToArray();
    }
    public void Ads(bool down){
        Rmb=down && Slot==1 && Armed;
        if(Rmb)Inspect=-100;
    }
    public void Release(){Rmb=Down=LeftKey=RightKey=false;}
    void UpdateAngle(){X=Math.Atan2(anchor-Strafe,20)*180/Math.PI;}
    void AdvanceDrill(double dt){
        Aim=Math.Max(0,Math.Min(1,Aim+(Rmb?1:-1)*dt/.16));
        if(Mode!=6)return;
        double goal=((RightKey?1:0)-(LeftKey?1:0))*(Rmb?3.9:5.4);
        while(dt>0){
            double h=Math.Min(.008,dt);dt-=h;
            Velocity+=Math.Sign(goal-Velocity)*Math.Min(Math.Abs(goal-Velocity),h*44);
            Strafe=Math.Min(4.5,Math.Max(-4.5,Strafe+Velocity*h));
            if(Math.Abs(Strafe)>=4.5)Velocity=0;
        }
        if(Math.Abs(Strafe-lastStop)>=.55)Moved=true;
        if(Math.Abs(Velocity)>2 && Time>=stepAt){Play(5);stepAt=Time+.31;}
        UpdateAngle();
    }
    bool ResolveShot(){
        ImpactYaw=Yaw;ImpactPitch=Pitch;
        if(Mode==5){
            for(int i=0;i<3;i++){
                double x=GX(Cells[i]),y=GY(Cells[i]);
                if(Distance(Yaw-x,Pitch-y)>Rad)continue;
                X=x;Y=y;
                int next;do{next=rng.Next(9);}while(Cells.Contains(next));
                Cells[i]=next;return true;
            }
            return false;
        }
        if(Mode==6){
            if(!Steady){
                MovingShots++;double a=rng.NextDouble()*Math.PI*2;
                double spread=Math.Sqrt(rng.NextDouble())*Math.Abs(Velocity)*.92/Zoom;
                ImpactYaw+=spread*Math.Cos(a);ImpactPitch+=spread*Math.Sin(a);
            }
            bool hit=Distance(X-ImpactYaw,Y-ImpactPitch)<=Rad;
            if(hit && Steady)StoppedHits++;
            return hit;
        }
        return Inside;
    }
}
