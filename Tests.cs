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
            using(var old=new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<Profile><Dpi>1600</Dpi><Mode>3</Mode><Sens>0.16</Sens><History><Record><Mode>1</Mode></Record></History></Profile>"))){
                var previous=(Profile)new XmlSerializer(typeof(Profile)).Deserialize(old);
                Check(previous.Style.Volume==55 && previous.Style.Fps==240 && previous.History.Count==1,"old profile");
            }
            var grid=new Training(p,5,9);
            for(int j=0;j<90;j++){
                int cell=grid.Cells[j%3];
                grid.Yaw=Training.GX(cell);grid.Pitch=Training.GY(cell);
                grid.Advance((j+1)*.27);grid.Click();
                Check(grid.Hits==j+1 && grid.Cells.Distinct().Count()==3 && !grid.Cells.Contains(cell),"grid replacement");
            }
            var strafe=new Training(p,6,6);
            strafe.Yaw=strafe.X;strafe.Click();strafe.Advance(.4);
            Check(strafe.Waiting && strafe.StoppedHits==1,"strafe gate");
            strafe.RightKey=true;strafe.Advance(.7);Check(!strafe.Waiting && !strafe.Steady && strafe.Strafe>.55,"movement");
            strafe.Yaw=130;strafe.Click();Check(strafe.MovingShots==1 && strafe.ImpactYaw!=strafe.Yaw,"walk penalty");
            strafe.RightKey=false;strafe.Advance(.88);strafe.Yaw=strafe.X;strafe.Click();
            Check(strafe.Steady && strafe.StoppedHits==2 && strafe.Result().Rows[0].MovingShots==1,"braking");
            strafe.Ads(true);strafe.Advance(1.2);Check(strafe.Zoom==1.25,"ADS");
            strafe.Select(3);strafe.Advance(2);strafe.Ads(true);Check(!strafe.Rmb && strafe.Zoom==1,"no knife scope");
            strafe.Look();strafe.Advance(6);Check(strafe.Inspect>=0,"spin");strafe.Look();Check(strafe.Inspect<0,"stop inspect");
            var cross=new Setup();
            Check(Reticle.Import("0;P;c;5;h;0;0l;4;0o;2;0a;1;0f;0;1b;0",cross) && cross.Imported.RGB==65535 && cross.Imported.X==4 && cross.Imported.Outer==0,"standard profile");
            Check(Reticle.Import("0;s;1;P;c;8;u;EEBBAAFF;0g;1;0v;7;A;d;1;z;3;0b;0;1b;0;S;c;4",cross)
                && cross.Imported.RGB==0xeebbaa && cross.Imported.Y==7 && cross.Scoped.Dot==3,"custom ADS profile");
            foreach(string bad in new[]{"","0;P;c;12","text","0;P;c;1;0t","0;P;h;-1"})
                Check(!Reticle.Import(bad,cross)&&cross.Imported.RGB==0xeebbaa,"invalid input");
            for(int j=0;j<10;j++){
                var pcm=Effects.Design(j);Check(pcm.Max()>400 && pcm.Min()<-400 && pcm.Max()<32767,"PCM "+j);
            }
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
            p.Style.Bind(0,68);
            Check(p.Style.Bindings[1]==65,"key swap");
            p.Style.Bind(8,5);p.Style.Rifle=p.Style.Pistol=1;
            p.Style.Imported=cross.Imported;p.Style.Scoped=cross.Scoped;
            var serial=new XmlSerializer(typeof(Profile));using(var stream=new MemoryStream()){
                serial.Serialize(stream,p);stream.Position=0;p=(Profile)serial.Deserialize(stream);
                Check(p.Style.Bindings[8]==5 && p.Style.Bindings[0]==68 && p.Style.Rifle==1 && p.Style.Pistol==1,"saved binds");
                Check(p.Style.Imported.RGB==0xeebbaa && p.Style.Scoped.Dot==3 && p.Style.Target==2 && p.Style.Map==3 && p.Style.Gap==7,"saved setup");p.Style=new Setup();
                Check(p.History.Count==5 && p.History[0].Choice==.175,"profile");
            }
            File.WriteAllText("checks/test.txt","Logic OK");
            if(!rangeOnly)using(var menu=new Menu(true)){
                Snap(menu,"home");menu.page=4;Snap(menu,"about");menu.p.History=p.History;menu.page=3;Snap(menu,"settings");menu.PanelTab=1;Snap(menu,"sight");menu.PanelTab=2;Snap(menu,"graphics");menu.PanelTab=3;Snap(menu,"input");menu.PanelTab=4;Snap(menu,"bindings");menu.page=0;Snap(menu,"menu");menu.page=1;Snap(menu,"drills");
                menu.rec=p.History[0];Snap(menu,"result");menu.rec=null;menu.page=2;Snap(menu,"history");
            }
            using(var form=new Surface()){
                form.ClientSize=new Size(1280,720);
                using(var gl=new Range(form.Handle,1280,720)){
                    for(int i=0;i<7;i++){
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
                    p.Style.Map=2;p.Style.Target=0;
                    t=new Training(p,2,17);t.Advance(.4);
                    for(int i=0;i<7;i++){
                        if(i==0){t.Ads(true);t.Advance(.7);}
                        if(i==1){t.Ads(false);t.Advance(1);t.Pitch=35;t.Yaw=180;}
                        if(i==2){t.Pitch=0;t.Yaw=0;t.Select(3);t.Advance(1.6);}
                        if(i==3){t.Look();t.Advance(1.87);}
                        if(i==4){p.Style.Melee=1;p.Style.Hands=1;t.Inspect=-100;}
                        if(i==5){t.Look();t.Advance(2.58);}
                        if(i==6){t.Select(1);t.Advance(3.2);t.Look();t.Advance(3.9);}
                        gl.Draw(t,true);using(var b=gl.Capture())b.Save("checks/item"+i+".png",ImageFormat.Png);
                    }
                    p.Style.Melee=0;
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
                    for(int i=0;i<12;i++){
                        p.Style.Map=1;p.Style.Target=0;p.Style.Hands=i/6;p.Style.Melee=i%2;
                        p.Style.Pistol=i%2;p.Style.Rifle=i%2;
                        t=new Training(p,i%6<2?5:1,15);t.Slot=1+i%6/2;
                        t.Cells=new[]{0,5,7};
                        if(i%6<2)t.Ads(true);
                        t.Advance(.4);
                        gl.Draw(t,true);using(var b=gl.Capture())b.Save("checks/skin"+i+".png",ImageFormat.Png);
                    }
                    p.Style.Map=2;p.Style.Hands=p.Style.Rifle=0;
                    t=new Training(p,1,1);t.Reload();t.Advance(.4);t.Click();
                    Check(!t.Armed && t.Shots==0,"reload");
                    for(int i=0;i<6;i++){
                        t.Advance(.4+i*.48);gl.Draw(t,true);
                        using(var b=gl.Capture())b.Save("checks/reload"+i+".png",ImageFormat.Png);
                    }
                    Check(t.Armed,"reload ends");
                    t.Look();
                    for(int i=0;i<6;i++){
                        t.Advance(3.2+i*.6);gl.Draw(t,true);
                        using(var b=gl.Capture())b.Save("checks/check"+i+".png",ImageFormat.Png);
                    }
                    var clock=System.Diagnostics.Stopwatch.StartNew();
                    for(int i=0;i<250;i++){t.Advance(i*.01+.5);Game.Render(gl,t,1280,720,true);gl.Flip();}
                    File.WriteAllText("checks/test.txt","PASS, 250 frames in "+clock.ElapsedMilliseconds+"ms");
                }
            }
        }catch(Exception ex){File.WriteAllText("checks/test.txt",ex.ToString());Environment.ExitCode=1;}
    }
}
