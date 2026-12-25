using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
class ControlsPanel {
    public int Tab;
    public Action Changed;
    public Setup Style;
    public Func<double> GetSens;
    public Action<double> SetSens;
    public bool Finder,Editing;
    string input="",notice="";
    public ControlsPanel(Setup s,Action changed){Style=s;Changed=changed;}
    const int Text=Art.Text,Soft=Art.Soft,Mint=Art.Mint,Inset=0x18181b;
    Art a;
    Action<int,int,int,int,Action> region;
    void Step(int y,string label,string value,Action<int> apply){
        a.T(label,20,y+20,15,Soft,false,0,124);
        a.T(value,250,y+20,16,Text,false,2,122);
        for(int i=0;i<2;i++){
            int side=i==0?-1:1,x=264+40*i;
            a.Box(x,y+2,36,36,Inset,4);
            a.LineTo(x+12,y+20,x+24,y+20,Text,1.5f);
            if(side>0)a.LineTo(x+18,y+14,x+18,y+26,Text,1.5f);
            region(x,y,36,40,delegate{apply(side);Style.Validate();Changed();});
        }
    }
    void Toggle(int y,string label,bool on,Action fn){
        a.T(label,20,y+18,16,Soft);
        a.Box(300,y+6,40,24,on?Mint:0x414148,12);
        a.Box(on?319:303,y+9,18,18,on?Art.Dark:Text,9);
        region(20,y,320,36,delegate{fn();Changed();});
    }
    void Button(int x,int y,int w,string label,Action fn){
        a.Box(x,y,w,42,Inset,4,Art.Line);
        a.T(label,x+w/2,y+20,15,Text,false,1,w-12);region(x,y,w,42,fn);
    }
    public int Capture=-1;
    public static string KeyName(int key){
        if(key>=48 && key<=57)return (key-48).ToString();
        switch(key){
            case 1:return "mouse 1";case 2:return "mouse 2";case 4:return "mouse 3";
            case 5:return "mouse 4";case 6:return "mouse 5";
            default:return ((Keys)key).ToString().ToLowerInvariant();
        }
    }
    public static Keys MouseKey(MouseButtons button){
        switch(button){
            case MouseButtons.Left:return Keys.LButton;case MouseButtons.Right:return Keys.RButton;
            case MouseButtons.Middle:return Keys.MButton;case MouseButtons.XButton1:return Keys.XButton1;
            case MouseButtons.XButton2:return Keys.XButton2;default:return Keys.None;
        }
    }
    public bool Keyboard(Keys key){
        if(Capture>=0){
            if(key!=Keys.None)Style.Bind(Capture,(int)key);
            Capture=-1;Changed();return true;
        }
        if(!Editing)return false;
        int n=(int)key;
        if(key==Keys.Escape){Editing=false;notice="";}
        else if(key==Keys.Enter){
            double value;
            if(double.TryParse(input,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value) && value>=.02 && value<=5){
                Editing=false;notice="";SetSens(Math.Round(value,3));
            }else notice="0.020 – 5.000";
        }else if(key==Keys.Back){if(input.Length>0)input=input.Substring(0,input.Length-1);}
        else if(input.Length<6){
            if(n>=48 && n<=57)input+=(n-48).ToString();
            if(n>=96 && n<=105)input+=(n-96).ToString();
            if((key==Keys.OemPeriod||key==Keys.Oemcomma||key==Keys.Decimal) && !input.Contains("."))input+=".";
        }
        Changed();return true;
    }
    public void Paste(){
        try{
            notice=Reticle.Import(Clipboard.GetText(),Style)?"imported":"invalid code";
        }catch(Exception){notice="clipboard unavailable";}
        Changed();
    }
    void Manual(){Style.Imported=Style.Scoped=null;notice="";}
    public void Paint(Art art,Action<int,int,int,int,Action> hit){
        a=art;region=hit;Setup s=Style;
        a.Box(0,0,360,536,Art.Panel,8);
        int[] tabs={10,68,156,221,282,350};
        for(int i=0;i<5;i++){
            int k=i,x=tabs[i],w=tabs[i+1]-x;
            a.T(new[]{"range","crosshair","video","input","binds"}[i],x+w/2,31,16,i==Tab?Text:Soft,false,1);
            a.Box(x,56,w,1,i==Tab?Mint:Art.Line);
            region(x,8,w,48,delegate{Tab=k;Editing=false;notice="";Changed();});
        }
        if(Tab==0){
            a.T("location",20,90,15,Soft);
            for(int i=0;i<6;i++){
                int k=i,x=20+i%2*164,y=112+i/2*40;
                bool selected=s.Map==i;
                if(selected)a.Box(x,y,156,36,0x29272e,4);
                a.T(Setup.Maps[i],x+8,y+18,15,selected?Mint:Text,false,0,144);
                region(x,y,156,36,delegate{s.Map=k;Changed();});
            }
            Step(252,"targets",Setup.Targets[s.Target],n=>s.Target=(s.Target+3+n)%3);
            Step(304,"rifle",s.Weapon(1),n=>s.Rifle=1-s.Rifle);
            Step(356,"pistol",s.Weapon(2),n=>s.Pistol=1-s.Pistol);
            Step(408,"melee",s.Weapon(3),n=>s.Melee=1-s.Melee);
            Step(460,"hands",s.Hands==0?"Jett":"Clove",n=>s.Hands=1-s.Hands);
        }else if(Tab==1){
            Button(20,76,320,"paste VALORANT code",Paste);
            a.T(notice!=""?notice:s.Imported!=null?"imported":"",20,140,14,Soft,false,0,320);
            for(int i=0;i<Setup.Ink.Length;i++){
                int k=i,x=22+i*40;
                if(i==s.Color && s.Imported==null)a.Box(x,164,32,32,Art.Panel,16,Text);
                a.Box(x+4,168,24,24,Setup.Ink[i],12,Art.Line);
                region(x,164,32,32,delegate{Manual();s.Color=k;Changed();});
            }
            Step(213,"length",s.Length+" px",n=>{Manual();s.Length+=n;});
            Step(261,"width",s.Width+" px",n=>{Manual();s.Width+=n;});
            Step(309,"gap",s.Gap+" px",n=>{Manual();s.Gap+=n;});
            Toggle(360,"dot",s.Dot,delegate{Manual();s.Dot=!s.Dot;if(!s.Dot && s.Length==0)s.Length=5;});
            Toggle(404,"outline",s.Border,delegate{Manual();s.Border=!s.Border;});
            Button(20,470,320,"reset",delegate{s.DefaultSight();notice="";Changed();});
        }else if(Tab==2){
            int[] caps={60,120,165,240,330,500};
            Step(92,"quality",new[]{"low","medium","high"}[s.Graphics],n=>s.Graphics=(s.Graphics+n+3)%3);
            Step(152,"FPS cap",s.Fps.ToString(),n=>s.Fps=caps[(Array.IndexOf(caps,s.Fps)+n+6)%6]);
            Toggle(218,"motion",s.Motion,delegate{s.Motion=!s.Motion;});
            Toggle(270,"effects",s.Effects,delegate{s.Effects=!s.Effects;});
            a.LineTo(20,336,340,336,Art.Line);
            a.T("audio",20,372,20,Text);
            Step(400,"volume",s.Volume+" %",n=>s.Volume+=n*5);
        }else if(Tab==3){
            Step(88,"sensitivity",Editing?input+"|":Training.S(GetSens()),n=>{Editing=false;SetSens(Math.Max(.02,Math.Min(5,Math.Round(GetSens()+n*.005,3))));});
            region(132,88,124,40,delegate{Editing=true;input="";notice="";Changed();});
            a.T(notice,20,156,14,Soft);
            Step(196,"ADS",s.AdsMultiplier.ToString("0.00")+" ×",n=>s.AdsMultiplier=Math.Round(Math.Max(.1,Math.Min(3,s.AdsMultiplier+n*.05)),2));
            if(Finder)a.T("applies next test",20,268,14,Mint,false,0,320);
        }else{
            string[] labels={"left","right","rifle","pistol","melee","inspect","start","pause","shoot","aim","reload"};
            for(int i=0;i<labels.Length;i++){
                int k=i,y=63+i*36;
                a.T(labels[i],22,y+19,17,Soft);
                a.T(Capture==i?"…":KeyName(s.Bindings[i]),338,y+19,17,Text,false,2);
                a.LineTo(20,y+35,340,y+35,Art.Line);
                region(20,y,320,36,delegate{Capture=k;Changed();});
            }
            Button(20,472,320,"reset",delegate{s.Bindings=Setup.Defaults();Changed();});
        }
    }
}
partial class Menu {
    ControlsPanel options;
    int previewSlot=1;
    public int PanelTab{set{options.Tab=value;}}
    void RefreshPreview(){
        using(var temp=new Surface()){
            temp.ClientSize=new Size(1024,576);
            using(var range=new Range(temp.Handle,1024,576)){
                if(hero!=null)hero.Dispose();
                hero=range.Preview(p,previewSlot,false);
            }
        }
        Invalidate();
    }
    void Customize(){
        a.T(Setup.Maps[p.Style.Map],48,140,28,T,true);
        a.T(p.Style.Weapon(previewSlot)+"   /   "+(p.Style.Hands==0?"Jett":"Clove"),728,144,16,S,false,2);
        var st=a.g.Save();
        using(var clip=Art.PathF(48,180,680,384,16)){
            a.g.SetClip(clip,System.Drawing.Drawing2D.CombineMode.Intersect);
            a.g.DrawImage(hero,new Rectangle(48,180,680,384));
        }
        a.g.Restore(st);
        for(int i=0;i<3;i++){
            int slot=i+1,x=48+144*i;
            Btn(p.Style.Weapon(slot),x,592,132,48,delegate{previewSlot=slot;RefreshPreview();},slot==previewSlot,16);
        }
        Btn("train",532,592,196,48,delegate{page=1;previewSlot=1;RefreshPreview();},true);
        st=a.g.Save();a.g.TranslateTransform(752,116);
        options.Paint(a,(x,y,w,h,fn)=>ZoneAt(752+x,116+y,w,h,fn));a.g.Restore(st);
    }
}
partial class Game {
    class RegionAction{public RectangleF Bounds;public Action Run;}
    List<RegionAction> pauseZones=new List<RegionAction>();
    ControlsPanel settings;
    double PanelScale {get{return Math.Min(W/1180.0,H/760.0);}}
    double PanelLeft {get{return 36*PanelScale;}}
    double PanelTop {get{return (H-660*PanelScale)/2;}}
    void Resume(){
        if(settings!=null){settings.Editing=false;settings.Capture=-1;}
        Lock();running=true;paused=false;nextHud=-1;nextFrame=0;
        timer.Start();
    }
    void ExitRange(){DialogResult=DialogResult.Cancel;Close();}
    void Add(int x,int y,int w,int h,Action fn){pauseZones.Add(new RegionAction{Bounds=new RectangleF(x,y,w,h),Run=fn});}
    void PauseMenu(){
        pauseZones.Clear();
        if(settings==null){
            settings=new ControlsPanel(t.Style,PauseMenu);
            settings.Finder=t.Mode==0;
            settings.GetSens=()=>t.Mode==0?t.Owner.Sens:t.Base;
            settings.SetSens=v=>{t.Owner.Sens=v;if(t.Mode!=0)t.Base=v;};
        }
        using(var b=new Bitmap(720,1320)){
            using(var g=Graphics.FromImage(b)){
                g.ScaleTransform(2,2);
                var a=new Art(g);
                settings.Paint(a,Add);
                a.Box(0,552,360,52,Art.Text,4);
                a.T("resume",180,577,18,Art.Dark,true,1);
                Add(0,552,360,52,Resume);
                a.Box(0,616,360,44,Art.Panel,4);
                a.T("menu",180,637,16,Art.Text,true,1);
                Add(0,616,360,44,ExitRange);
            }
            range.Upload(b,3);
        }
        nextFrame=0;
    }
    public void DrawPause(){
        range.Draw(t,true);
        range.Overlay(3,PanelLeft,PanelTop,360*PanelScale,660*PanelScale,false);
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(!paused)return;
        if(ignoreRelease==e.Button){ignoreRelease=MouseButtons.None;return;}
        if(settings.Capture>=0){settings.Keyboard(ControlsPanel.MouseKey(e.Button));return;}
        if(e.Button!=MouseButtons.Left){InputAction(ControlsPanel.MouseKey(e.Button),true);return;}
        var pt=new PointF((float)((e.X-PanelLeft)/PanelScale),(float)((e.Y-PanelTop)/PanelScale));
        var zone=pauseZones.Find(z=>z.Bounds.Contains(pt));
        if(zone!=null)zone.Run();else InputAction(Keys.LButton,true);
    }
}
