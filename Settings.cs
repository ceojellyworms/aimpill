using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

class ControlsPanel {
    public int Tab;
    public Action Changed;
    public Setup Style;
    public ControlsPanel(Setup s,Action changed){Style=s;Changed=changed;}
    const int Text=Art.Text,Soft=Art.Soft,Mint=Art.Mint,Inset=0x101419;
    Art a;
    Action<int,int,int,int,Action> region;
    void Step(int y,string label,string value,Action<int> apply){
        a.T(label,24,y+20,16,Soft);
        a.T(value,242,y+20,17,Text,true,2,112);
        for(int i=0;i<2;i++){
            int side=i==0?-1:1,x=256+44*i;
            a.Box(x,y+2,36,36,0x29303a,8);
            a.LineTo(x+12,y+20,x+24,y+20,Text,1.5f);
            if(side>0)a.LineTo(x+18,y+14,x+18,y+26,Text,1.5f);
            region(x,y,36,40,delegate{apply(side);Style.Validate();Changed();});
        }
    }
    void Toggle(int y,string label,bool on,Action fn){
        a.T(label,24,y+18,16,Soft);
        a.Box(292,y+6,44,24,on?Mint:0x414953,12);
        a.Box(on?315:295,y+9,18,18,on?Art.Dark:Text,9);
        region(24,y,312,36,delegate{fn();Changed();});
    }
    void Choose(int y,string[] list,int selected,Action<int> apply){
        for(int i=0;i<list.Length;i++){
            int k=i,x=24+i*108;
            a.Box(x,y,96,44,i==selected?0x293739:Inset,8,i==selected?0x476963:Art.Line);
            a.T(list[i],x+48,y+21,15,i==selected?Mint:Text,true,1,88);
            region(x,y,96,44,delegate{apply(k);Changed();});
        }
    }
    public void Paint(Art art,Action<int,int,int,int,Action> hit){
        a=art;region=hit;Setup s=Style;
        a.Box(0,0,360,536,Art.Panel,16,Art.Line);
        for(int i=0;i<2;i++){
            int k=i,x=24+156*i;
            a.T(i==0?"Тир и оружие":"Прицел",x+78,32,17,i==Tab?Mint:Soft,true,1);
            a.Box(x,60,156,2,i==Tab?Mint:Art.Line);
            region(x,8,156,52,delegate{Tab=k;Changed();});
        }
        if(Tab==0){
            a.T("Локация",24,92,16,Soft);
            for(int i=0;i<6;i++){
                int k=i,x=24+i%2*160,y=112+i/2*48;
                bool selected=s.Map==i;
                a.Box(x,y,152,40,selected?0x293739:Inset,8,selected?0x476963:Art.Line);
                a.T(Setup.Maps[i],x+76,y+20,15,selected?Mint:Text,true,1,139);
                region(x,y,152,40,delegate{s.Map=k;Changed();});
            }
            a.T("Цели",24,280,16,Soft);
            Choose(300,Setup.Targets,s.Target,v=>s.Target=v);
            a.T("Отделка оружия",24,376,16,Soft);
            Choose(396,new[]{"Золото","Лёд","Розовая"},s.Paint,v=>s.Paint=v);
            Toggle(472,"Анимация оружия и шага",s.Motion,delegate{s.Motion=!s.Motion;});
        }else{
            a.T("Цвет",24,92,16,Soft);
            for(int i=0;i<Setup.Ink.Length;i++){
                int k=i,x=24+i*40;
                if(i==s.Color)a.Box(x,114,32,32,Art.Panel,16,Text);
                a.Box(x+4,118,24,24,Setup.Ink[i],12,Art.Line);
                region(x,114,32,32,delegate{s.Color=k;Changed();});
            }
            Step(172,"Длина",s.Length+" px",n=>s.Length+=n);
            Step(224,"Толщина",s.Width+" px",n=>s.Width+=n);
            Step(276,"Зазор",s.Gap+" px",n=>s.Gap+=n);
            Toggle(336,"Точка в центре",s.Dot,delegate{s.Dot=!s.Dot;if(!s.Dot && s.Length==0)s.Length=5;});
            Toggle(388,"Обводка",s.Border,delegate{s.Border=!s.Border;});
            a.Box(24,464,312,44,Inset,8,Art.Line);
            a.T("Сбросить прицел",180,485,16,Text,true,1);
            region(24,464,312,44,delegate{s.Length=5;s.Width=2;s.Gap=3;s.Color=0;s.Dot=false;s.Border=true;Changed();});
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
        a.T(Setup.Finishes[p.Style.Paint],728,144,16,S,false,2);
        var st=a.g.Save();
        using(var clip=Art.PathF(48,180,680,384,16)){
            a.g.SetClip(clip,System.Drawing.Drawing2D.CombineMode.Intersect);
            a.g.DrawImage(hero,new Rectangle(48,180,680,384));
        }
        a.g.Restore(st);
        for(int i=0;i<3;i++){
            int slot=i+1,x=48+144*i;
            Btn(slot+"   "+Setup.Weapons[slot],x,592,132,48,delegate{previewSlot=slot;RefreshPreview();},slot==previewSlot,16);
        }
        Btn("К тренировке",532,592,196,48,delegate{page=1;previewSlot=1;RefreshPreview();},true);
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
        Lock();running=true;paused=false;nextHud=-1;nextFrame=0;
        timer.Start();
    }
    void ExitRange(){DialogResult=DialogResult.Cancel;Close();}
    void Add(int x,int y,int w,int h,Action fn){pauseZones.Add(new RegionAction{Bounds=new RectangleF(x,y,w,h),Run=fn});}
    void PauseMenu(){
        pauseZones.Clear();
        if(settings==null)settings=new ControlsPanel(t.Style,PauseMenu);
        using(var b=new Bitmap(720,1320)){
            using(var g=Graphics.FromImage(b)){
                g.ScaleTransform(2,2);
                var a=new Art(g);
                settings.Paint(a,Add);
                a.Box(0,552,360,52,Art.Mint,10);
                a.T("Продолжить    ·    Esc",180,577,18,Art.Dark,true,1);
                Add(0,552,360,52,Resume);
                a.Box(0,616,360,44,Art.Panel,10);
                a.T("Выйти без сохранения попытки",180,637,16,Art.Text,true,1);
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
        if(!paused || e.Button!=MouseButtons.Left)return;
        var pt=new PointF((float)((e.X-PanelLeft)/PanelScale),(float)((e.Y-PanelTop)/PanelScale));
        var zone=pauseZones.Find(z=>z.Bounds.Contains(pt));
        if(zone!=null)zone.Run();
    }
}
