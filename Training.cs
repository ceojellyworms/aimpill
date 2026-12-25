using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Xml.Serialization;

public class Record {
    public DateTime Date;
    public int Mode, Dpi, Seconds, Size;
    public double Start, Choice;
    public string Advice;
    public List<Stats> Rows = new List<Stats>();
}
public class Stats {
    public double Sens, Millis, On, Held, Score;
    public int Trials, Hits, Shots, First, Over, Under;
    public double Accuracy { get {return Trials==0?0:100.0*First/Trials;} }
    public double Mean {get{return Hits==0?0:Millis/Hits;}}
}
public class Setup {
    public int Map=0, Target=0, Paint=0, Color=0, Length=5, Gap=3, Width=2;
    public bool Dot=false, Border=true, Motion=true;
    public static readonly string[] Maps={"Японский город","Бангкок","Уединение в горах","Море и пляж","Лос-Анджелес","Полигон"};
    public static readonly string[] Targets={"Шарики","Персонажи","По очереди"};
    public static readonly string[] Finishes={"Белый и золото","Графит и лёд","Чёрный и розовый"};
    public static readonly string[] Weapons={"","Винтовка","Пистолет","Нож"};
    public static readonly int[] Ink={0x39ffd4,0xffffff,0x95ff32,0xffff44,0xff69c8,0xff4933,0x54aaff,0x10111b};
    public static int Limit(int n,int max,int min=0){return Math.Max(min,Math.Min(max,n));}
    public void Validate(){
        Map=Limit(Map,Maps.Length-1);Target=Limit(Target,2);Paint=Limit(Paint,2);
        Color=Limit(Color,Ink.Length-1);Length=Limit(Length,16);Width=Limit(Width,6,1);Gap=Limit(Gap,12);
        if(Length==0)Dot=true;
    }
}
public class Profile {
    public Setup Style=new Setup();
    public int Dpi=1600, Duration=60, Size=1, Mode=1;
    public double Sens=.16;
    public List<Record> History=new List<Record>();
    static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"sens");
    static string file=Path.Combine(folder,"profile.xml");
    static XmlSerializer xml=new XmlSerializer(typeof(Profile));
    public static bool Failed;
    public static Profile Read(){
        if(File.Exists(file)) try {
            using(var f=File.OpenRead(file)){
                var p=(Profile)xml.Deserialize(f);
                if(p.Style==null)p.Style=new Setup();
                p.Style.Validate();
                if(p.Dpi>=100 && p.Dpi<=64000 && p.Sens>=.02 && p.Sens<=5 && p.Mode>=1 && p.Mode<=4 && p.Size>=0 && p.Size<=2 && new[]{30,60,90}.Contains(p.Duration))return p;
            }
        } catch(Exception){}
        return new Profile();
    }
    public void Save(){
        try{
            Directory.CreateDirectory(folder);
            using(var f=File.Create(file+".tmp"))xml.Serialize(f,this);
            if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
            Failed=false;
        }catch(Exception){Failed=true;}
    }
}
class Trial {
    public double X,Y,Time,Cost;
    public bool Hit;
    public int Shots,Direction;
}
class Round {
    public double Sens;
    public int Set;
    public List<Trial> Data=new List<Trial>();
    public Round(double s,int k){ Sens=s;Set=k; }
}
class Training {
    public static string[] Names={"Подбор сенсы","Микродоводка","Уровень головы","Выход из-за угла","Слежение"};
    public static string[] Tips={"Стреляй по голове. После промаха доводи прицел до попадания.","Наводись короткими движениями и стреляй по голове.","Переноси прицел по горизонтали между головами.","Стреляй в голову, когда цель выходит из укрытия.","Зажми ЛКМ и удерживай прицел на движущейся голове."};
    public static string S(double n){return n.ToString("0.000",CultureInfo.InvariantCulture);}
    public static double Cm(int dpi,double sens){return 914.4/(dpi*sens*.07);}
    public int Mode,Index,Number,Duration,Dpi,Size;
    public Setup Style;
    public int Slot=1;
    public double Shot=-100,Equip=-100,Inspect=-100,SwayX,SwayY;
    public bool Person{get{return Style.Target==1 || (Style.Target==2 && Number%2==0);}}
    public bool Armed{get{return Slot!=3 && Time-Equip>=.38;}}
    public void Select(int slot){
        if(slot<1 || slot>3 || slot==Slot)return;
        Down=false;Slot=slot;Shot=Inspect=-100;Equip=Time;
    }
    public void Look(){if(Time-Equip>=.38)Inspect=Time;}
    public string Hint{get{
        if(Slot==3)return "Нож для осмотра. Вернись к стрельбе клавишей 1 или 2.";
        return Tips[Mode].Replace("голове","цели").Replace("головами","целями").Replace("голову","цель");
    }}
    public double Base,Time,Start,Yaw,Pitch,X,Y,Rad,On,Held,Side;
    public bool Down,Complete;
    public double HitTime=-10,MissTime=-10,HitX,HitY;
    public List<Round> Rounds=new List<Round>();
    public Round Current{get{return Rounds[Index];}}
    public double Sens{get{return Mode==0?Current.Sens:Base;}}
    public double Left{get{return Math.Max(0,Duration-Time);}}
    public int Hits{get{return Current.Data.Count(a=>a.Hit);}}
    public int Shots{get{return Current.Data.Sum(a=>a.Shots)+(target==null?0:target.Shots);}}
    public bool Waiting{get{return target==null;}}
    public bool Inside{get{return Distance(Yaw-X,Pitch-Y)<=Rad;}}
    public static double Distance(double x,double y){return Math.Sqrt(x*x+y*y);}
    public static double Wrap(double angle){return angle-360*Math.Floor((angle+180)/360);}
    Random rng;
    Trial target;
    List<Trial[]> layouts=new List<Trial[]>();
    public Training(Profile p,int mode,int seed){
        Style=p.Style;Mode=mode;Base=p.Sens;Size=mode==0?1:p.Size;Dpi=p.Dpi;Duration=p.Duration;
        rng=new Random(seed);Rad=new[]{1.14,.84,.59}[Size];
        if(Mode==0){
            Base=Math.Round(Base,3);
            for(int j=0;j<4;j++)layouts.Add(Layout(j));
            var values=new[]{-.03,-.015,0,.015,.03}.Select(v=>Math.Round(Base+v*Math.Min(1,Base/.06),3)).OrderBy(v=>rng.Next()).ToArray();
            foreach(double v in values)Rounds.Add(new Round(v,0));
            foreach(double v in values.Reverse())Rounds.Add(new Round(v,1));
        }else Rounds.Add(new Round(Base,0));
        Reset();
    }
    Trial[] Layout(int j){
        // Absolute positions keep the whole sequence within a comfortable wrist arc.
        // Each candidate gets the same mix of five small and five wider moves.
        var steps=new[]{3.5,4,4.5,5,6,9,11,14,16,19}.OrderBy(d=>rng.Next()).ToArray();
        var result=new Trial[10];
        double x=0;
        for(int i=0;i<10;i++){
            int sign=rng.Next(2)==0?1:-1;
            if(Math.Abs(x+sign*steps[i])>19)sign=-sign;
            x+=sign*steps[i];
            result[i]=new Trial{X=x,Y=i%3==1?1.8*rng.NextDouble()-.9:0};
        }
        return result;
    }
    public void Reset(){
        Time=Yaw=Pitch=Start=On=Held=0;Down=false;Complete=false;Number=0;HitTime=MissTime=-10;
        Shot=Equip=Inspect=-100;SwayX=SwayY=0;Slot=1;
        Current.Data.Clear();X=Y=0;Spawn();
    }
    void Spawn(){
        Start=Time;Number++;target=new Trial();
        if(Mode==0){var a=layouts[Current.Set][Number-1];X=a.X*(Index%2==0?1:-1);Y=a.Y;}
        if(Mode==1){
            double angle=rng.NextDouble()*Math.PI*2,dist=2.6+4.8*rng.NextDouble();
            X+=Math.Cos(angle)*dist;Y+=Math.Sin(angle)*dist*.65;
            if(Math.Abs(X)>15)X*=.42;
            if(Math.Abs(Y)>6)Y*=.25;
        }
        if(Mode==2){double a;do{a=rng.NextDouble()*48-24;}while(Math.Abs(a-X)<7);X=a;Y=0;}
        if(Mode==3){Side=rng.Next(2)==0?-1:1;X=Side*18.5;Y=0;}
        target.X=X-Yaw;target.Y=Y-Pitch;
    }
    public void Advance(double t){
        if(Complete)return;
        double dt=Math.Max(0,(Mode==0?t:Math.Min(t,Duration))-Time);
        SwayX*=Math.Exp(-dt*12);SwayY*=Math.Exp(-dt*12);
        if(Mode==4 && Down && Armed){Held+=dt;if(Inside)On+=dt;}
        Time+=dt;
        if(Mode!=0 && Time>=Duration-1e-7){
            if(target!=null && target.Shots>0)Finish(false);
            Complete=true;return;
        }
        if(target==null){if(Time>=Start)Spawn();return;}
        double age=Time-Start;
        if(Mode==3)X=Side*(18.5-Math.Min(16.5,age*15));
        if(Mode==4){X=18*Math.Sin(Time*1.38)+4*Math.Sin(Time*3.1);Y=Person?0:3*Math.Sin(Time*1.9);}
        if((Mode==0 && age>=2.5)||(Mode==3 && age>=1.35))Finish(false);
    }
    public void Move(int dx,int dy){
        SwayX=Math.Max(-1,Math.Min(1,SwayX+dx*Sens*.006));SwayY=Math.Max(-1,Math.Min(1,SwayY+dy*Sens*.006));
        Yaw=Wrap(Yaw+dx*.07*Sens);Pitch=Math.Max(-89,Math.Min(89,Pitch-dy*.07*Sens));
    }
    public void Click(){
        if(!Armed || Complete)return;
        Inspect=-100;Shot=Time;Down=true;
        if(Mode==4 || Complete || Waiting)return;
        target.Shots++;
        if(Inside && (Mode!=3 || Math.Abs(Yaw)<14.3)){
            HitTime=Time;HitX=X;HitY=Y;
            Finish(true);
        }else{
            MissTime=Time;
            if(target.Shots==1){
                double projection=((Yaw-X)*target.X+(Pitch-Y)*target.Y)/Math.Max(.01,Distance(target.X,target.Y));
                target.Direction=projection>.35?1:projection<-.35?-1:0;
            }
        }
    }
    void Finish(bool hit){
        target.Hit=hit;target.Time=(Time-Start)*1000;
        target.Cost=hit?Math.Min(2800,target.Time+180*(target.Shots-1)):2800;
        Current.Data.Add(target);target=null;Start=Time+.17;
        if(Mode==0 && Number==10)Complete=true;
    }
    Stats Aggregate(double value){
        var a=Rounds.Where(r=>r.Sens==value).SelectMany(r=>r.Data).ToList();
        return new Stats{Sens=value,Trials=a.Count,Hits=a.Count(q=>q.Hit),Shots=a.Sum(q=>q.Shots),
            Millis=a.Sum(q=>q.Hit?q.Time:0),First=a.Count(q=>q.Hit&&q.Shots==1),
            Over=a.Count(q=>q.Direction==1),Under=a.Count(q=>q.Direction==-1),
            Score=a.Count==0?0:a.Average(q=>q.Cost),On=On,Held=Held};
    }
    public bool Next(){
        if(Mode!=0)return false;
        if(Index==9){
            var best=Rounds.Select(r=>r.Sens).Distinct().Where(v=>v!=Base).Select(Aggregate).OrderBy(q=>q.Score).First();
            double a=Base,b=best.Sens;
            if(rng.Next(2)==1){a=b;b=Base;}
            Rounds.Add(new Round(a,2));Rounds.Add(new Round(b,2));
            Rounds.Add(new Round(b,3));Rounds.Add(new Round(a,3));
        }
        if(Index==13)return false;
        Index++;Reset();return true;
    }
    public Record Result(){
        var rec=new Record{Date=DateTime.Now,Start=Base,Choice=Base,Mode=Mode,Dpi=Dpi,Seconds=Duration,Size=Size};
        rec.Rows=Rounds.Select(r=>r.Sens).Distinct().OrderBy(v=>v).Select(Aggregate).ToList();
        if(Mode!=0)return rec;
        Stats orig=rec.Rows.First(r=>r.Sens==Base),other=rec.Rows.First(r=>r.Sens!=Base&&r.Trials==40);
        var validation=Rounds.Skip(10).ToArray();
        double gain=100*(orig.Score-other.Score)/Math.Max(1,orig.Score);
        double check=validation.Where(r=>r.Sens==Base).SelectMany(r=>r.Data).Average(q=>q.Cost)-
            validation.Where(r=>r.Sens!=Base).SelectMany(r=>r.Data).Average(q=>q.Cost);
        if(orig.Hits<24 || other.Hits<24)rec.Advice="Мало попаданий. Потренируй доводку и повтори тест.";
        else if(gain>=5 && check>0 && other.First>=orig.First-2){
            rec.Choice=other.Sens;
            rec.Advice="Время со штрафами ниже на "+gain.ToString("0")+"%. Преимущество сохранилось в финале.";
        }else if(gain>=5 && other.First<orig.First-2)rec.Advice="На другой сенсе упала точность первого выстрела. Оставь исходную.";
        else rec.Advice="Устойчивого выигрыша у другой сенсы нет. Оставь исходную.";
        return rec;
    }
}


