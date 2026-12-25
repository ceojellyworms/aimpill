using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
public class Reticle {
    public int RGB=0xffffff,Outline=1,Dot,Ox=3,Oy=10,X=6,Y=6,U=2,V=2,Wide=2,Outer=2;
    public double Alpha=.8,OuterAlpha=.35,DotAlpha=1,Edge=.5;
    public bool Move,Fire,OuterMove=true,OuterFire=true;
    static Reticle Parse(Dictionary<string,string> keys){
        Func<string,double,double> n=(key,defaultValue)=>{
            string value;double num;
            if(!keys.TryGetValue(key,out value))return defaultValue;
            if(!double.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out num) || !(num>=0 && num<=100))throw new FormatException();
            return num;
        };
        Func<string,int,int> i=(key,d)=>(int)n(key,d);
        Reticle r=new Reticle();
        int color=i("c",0);
        if(color==8){
            string hex=keys.ContainsKey("u")?keys["u"]:"FFFFFFFF";
            if(hex.Length!=6 && hex.Length!=8)throw new FormatException();
            uint.Parse(hex,NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            r.RGB=int.Parse(hex.Substring(0,6),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
        }else r.RGB=new[]{0xffffff,0x00ff00,0x7fff00,0xdfff00,0xffff00,0x00ffff,0xff00ff,0xff0000}[color];
        r.Outline=i("h",1)==0?0:i("t",1);r.Edge=n("o",.5);
        r.Dot=i("d",0)==1?i("z",2):0;r.DotAlpha=n("a",1);
        r.X=i("0l",6);r.Y=i("0g",0)==1?i("0v",r.X):r.X;
        r.Wide=i("0b",1)==0?0:i("0t",2);r.Ox=i("0o",3);r.Alpha=n("0a",.8);
        r.U=i("1l",2);r.V=i("1g",0)==1?i("1v",r.U):r.U;
        r.Outer=i("1b",1)==0?0:i("1t",2);r.Oy=i("1o",10);r.OuterAlpha=n("1a",.35);
        r.Move=i("0m",0)!=0;r.Fire=i("0f",1)!=0;r.OuterMove=i("1m",1)!=0;r.OuterFire=i("1f",1)!=0;
        if(r.Outline>6||r.Dot>16||r.Wide>16||r.Outer>16||r.Alpha>1||r.Edge>1||r.DotAlpha>1||r.OuterAlpha>1)throw new FormatException();
        return r;
    }
    public static bool Import(string input,Setup style){
        if(string.IsNullOrWhiteSpace(input)||input.Length>2048)return false;
        try{
            var fields=input.Trim().TrimEnd(';').Split(';');
            if(fields[0]!="0")return false;
            var groups=new Dictionary<string,Dictionary<string,string>>();
            var section=new Dictionary<string,string>();
            for(int j=1;j<fields.Length;j++){
                string key=fields[j];
                if(key=="P"||key=="A"||key=="S"){section=new Dictionary<string,string>();groups.Add(key,section);continue;}
                if(j+1>=fields.Length || key.Length>2 || key.Length<1) return false;
                string val=fields[++j];
                if(key!="u" && (!val.Any(char.IsDigit) || !val.All(ch=>char.IsDigit(ch)||ch=='.')))return false;
                section.Add(key,val);
            }
            if(!groups.ContainsKey("P")||!groups["P"].Keys.Any(k=>new[]{"c","h","d","t","o","z","a","u","0b","0t","0l","0o","0a","0f","1b","1t","1o","1l"}.Contains(k)))return false;
            var primary=Parse(groups["P"]);
            var ads=groups.ContainsKey("A")?Parse(groups["A"]):null;
            style.Imported=primary;style.Scoped=ads;
            style.Length=primary.Wide>0?primary.X:0;style.Gap=primary.Ox;style.Width=Math.Max(1,primary.Wide);
            style.Border=primary.Outline>0;style.Dot=primary.Dot>0;style.Color=0;style.Validate();
            return true;
        }catch(Exception){return false;}
    }
}
public partial class Setup {
    public Reticle Imported,Scoped;
    public void DefaultSight(){Imported=Scoped=null;Length=5;Width=2;Gap=3;Color=0;Dot=false;Border=true;}
}
partial class Range {
    static void Lines(int w,int x,int y,int gap,int outline,int c,double opacity){
        if(w<=0 || opacity<=0)return;
        for(int j=0;j<4;j++){
            int len=j%2==0?y:x;
            if(len>0)Rect(-w/2-outline,gap-outline,w+outline*2,len+outline*2,c,0,(int)(255*opacity));
            glRotated(90,0,0,1);
        }
    }
    void Cross(Training t){
        Setup s=t.Style;
        Push(W/2,H/2,0);
        var r=t.Aim>.5 && s.Scoped!=null?s.Scoped:s.Imported;
        int mv=(int)Math.Round(Math.Abs(t.Velocity)*1.7);
        int kick=(int)(7*Math.Max(0,1-(t.Time-t.Shot)/.18));
        for(int b=1;b>=0;b--){
            bool edge=b==1;
            int width=r==null?(s.Border?1:0):r.Outline;
            if(edge && width==0)continue;
            int stroke=edge?width:0;
            int c=edge?0x080811:r!=null?r.RGB:Setup.Ink[s.Color];
            int d=r!=null?r.Dot:s.Dot?s.Width:0;
            double alpha=edge?(r==null?1:r.Edge):r==null?1:r.DotAlpha;
            if(d>0)Rect(-d/2-stroke,-d/2-stroke,d+2*stroke,d+2*stroke,c,0,(int)(255*alpha));
            if(r==null)Lines(s.Width,s.Length,s.Length,s.Gap,stroke,c,1);
            else{
                Lines(r.Wide,r.X,r.Y,r.Ox+(r.Move?mv:0)+(r.Fire?kick:0),stroke,c,edge?r.Edge:r.Alpha);
                Lines(r.Outer,r.U,r.V,r.Oy+(r.OuterMove?mv:0)+(r.OuterFire?kick:0),stroke,c,edge?r.Edge:r.OuterAlpha);
            }
        }
        Pop();
    }
}
