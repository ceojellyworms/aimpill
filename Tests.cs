using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Xml.Serialization;
class Tests {
    static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
    static Record Sim(int scenario){
        var t=new Training(new Profile(),0,17);
        do{
            Check(t.Sens>=.13 && t.Sens<=.19,"range");
            while(!t.Complete){
                double tm=t.Sens==.175 && scenario>0?.36:.52;
                if(scenario==3 && t.Index>=10 && t.Sens==.175)tm=.64;
                t.Advance(t.Time+tm);
                if(scenario==2 && t.Sens==.175 && t.Number%2==0){
                    t.Click();t.Advance(t.Time+.02);
                }
                if(scenario==4)t.Advance(t.Time+3);
                else{t.Yaw=t.X;t.Pitch=t.Y;t.Click();}
                if(!t.Complete)t.Advance(t.Time+.171);
            }
        }while(t.Next());
        Record r=t.Result();
        Check(t.Index==13 && r.Rows.Count==5 && r.Rows.Sum(q=>q.Trials)==140,"rounds");
        Check(r.Choice==(scenario==1?.175:.16),"score "+scenario+" "+r.Choice);
        return r;
    }
    static void Snap(Menu m,string name){
        using(Bitmap frame=new Bitmap(1160,740)){
            using(var g=Graphics.FromImage(frame))m.Render(g);
            frame.Save("checks/"+name+".png",ImageFormat.Png);
        }
    }
    public static void Run(bool rangeOnly){
        try{
            Directory.CreateDirectory("checks");
            File.WriteAllText("checks/test.txt","Started");
            var p=new Profile();
            var tracking=new Training(p,4,43);
            tracking.Click();tracking.Select(3);tracking.Advance(.4);tracking.Click();tracking.Advance(.6);
            Check(tracking.On==0 && tracking.Held==0 && tracking.Shots==0,"knife cannot track");
            var gun=new Training(p,2,7);
            gun.Select(3);gun.Advance(.5);gun.Yaw=gun.X;gun.Click();
            Check(gun.Hits==0 && !gun.Down && gun.Shots==0,"knife cannot shoot");
            gun.Select(2);gun.Click();Check(gun.Hits==0,"equip delay");
            gun.Advance(1);gun.Click();Check(gun.Hits==1,"pistol hit");
            gun.Select(3);Check(!gun.Down,"weapon change clears hold");
            var wall=new Training(p,3,111);wall.Yaw=wall.X;wall.Click();Check(wall.Hits==0,"blocked target");
            wall.Advance(.6);wall.Yaw=wall.X;wall.Click();Check(wall.Hits==1,"exposed target");
            var t=new Training(p,1,1);
            t.Move(1000,-100);
            Check(Math.Abs(t.Yaw-11.2)<.00001 && Math.Abs(t.Pitch-1.12)<.00001,"mouse conversion");
            for(int i=0;i<5;i++)Sim(i);
            p.History.Add(Sim(1));
            for(int i=1;i<=4;i++){
                t=new Training(p,i,7);
                for(int j=0;j<=6000;j++){
                    t.Advance(j*.01);
                    t.Yaw=t.X;t.Pitch=t.Y;
                    if(j%50==0)t.Click();
                }
                Check(t.Complete && (i==4?t.On>58:t.Hits>60),"training "+i);
                p.History.Add(t.Result());
            }
            p.Style.Target=2;p.Style.Map=3;p.Style.Gap=7;
            var serial=new XmlSerializer(typeof(Profile));using(var stream=new MemoryStream()){
                serial.Serialize(stream,p);stream.Position=0;p=(Profile)serial.Deserialize(stream);
                Check(p.Style.Target==2 && p.Style.Map==3 && p.Style.Gap==7,"saved setup");p.Style=new Setup();
                Check(p.History.Count==5 && p.History[0].Choice==.175,"profile");
            }
            File.WriteAllText("checks/test.txt","Logic OK");
            if(!rangeOnly)using(var menu=new Menu(true)){
                menu.p.History=p.History;menu.page=3;Snap(menu,"settings");menu.PanelTab=1;Snap(menu,"sight");menu.page=0;Snap(menu,"menu");menu.page=1;Snap(menu,"drills");
                menu.rec=p.History[0];Snap(menu,"result");menu.rec=null;menu.page=2;Snap(menu,"history");
            }
            using(var form=new Surface()){
                form.ClientSize=new Size(1280,720);
                using(var gl=new Range(form.Handle,1280,720)){
                    for(int i=0;i<5;i++){
                        t=new Training(p,i,17);t.Advance(.4);
                        using(var b=Game.Hud(t))gl.Upload(b,1);
                        using(var b=Game.Panel(t,false))gl.Upload(b,2);
                        Game.Render(gl,t,1280,720,i!=2);
                        using(var b=gl.Capture())b.Save("checks/game"+i+".png",ImageFormat.Png);
                    }
                    for(int i=0;i<6;i++){
                        p.Style.Map=i;p.Style.Target=i%2;p.Style.Paint=i%3;
                        t=new Training(p,i==1?3:2,3);t.Advance(.63);
                        t.Slot=i%3+1;
                        if(i==4)t.Look();
                        gl.Draw(t,true);using(var b=gl.Capture())b.Save("checks/map"+i+".png",ImageFormat.Png);
                        if(i==4){t.Advance(1.40);gl.Draw(t,true);using(var b=gl.Capture())b.Save("checks/look.png",ImageFormat.Png);}
                    }
                    p.Style.Map=0;
                    t=new Training(p,2,912);
                    t.Click();t.Advance(.019);gl.Draw(t,true);
                    using(var b=gl.Capture())b.Save("checks/shot.png",ImageFormat.Png);
                    t.Select(3);t.Advance(.31);gl.Draw(t,true);
                    using(var b=gl.Capture())b.Save("checks/draw.png",ImageFormat.Png);
                    t.Advance(.61);t.Look();t.Advance(1.36);gl.Draw(t,true);
                    using(var b=gl.Capture())b.Save("checks/knife.png",ImageFormat.Png);
                    p.Style.Target=1;
                    t=new Training(p,4,13);t.Advance(.25);t.Rad=2.65;
                    gl.Draw(t,true);
                    using(var b=gl.Capture())b.Save("checks/actor.png",ImageFormat.Png);
                    var clock=System.Diagnostics.Stopwatch.StartNew();
                    for(int i=0;i<250;i++){t.Advance(i*.01+.5);Game.Render(gl,t,1280,720,true);gl.Flip();}
                    File.WriteAllText("checks/test.txt","PASS, 250 frames in "+clock.ElapsedMilliseconds+"ms");
                }
            }
        }catch(Exception ex){File.WriteAllText("checks/test.txt",ex.ToString());Environment.ExitCode=1;}
    }
}



