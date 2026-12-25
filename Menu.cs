using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Drawing.Imaging;

class Art {
    public const int Bg=0x000000,Panel=0x111113,Line=0x2a292e,Text=0xffffff,Soft=0xaaa8b0,Mint=0xffffff,Dark=0x151219;
    public static Color Col(int c){return Color.FromArgb(255,c>>16,(c>>8)&255,c&255);}
    public static GraphicsPath PathF(float x,float y,float w,float h,float r){
        var p=new GraphicsPath();
        if(r<=0){p.AddRectangle(new RectangleF(x,y,w,h));return p;}
        float d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    public Graphics g;
    public Art(Graphics canvas){
        g=canvas;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    }
    public void Box(float x,float y,float w,float h,int c,float r=0,int stroke=0){
        using(var path=PathF(x,y,w,h,r))using(var b=new SolidBrush(Col(c))){
            g.FillPath(b,path);if(stroke!=0)using(var pen=new Pen(Col(stroke),1.25f))g.DrawPath(pen,path);
        }
    }
    public void LineTo(float x,float y,float x2,float y2,int c,float weight=1){
        using(var p=new Pen(Col(c),weight)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x,y,x2,y2);}
    }
    public void T(string text,float x,float y,float size,int color=Text,bool bold=false,int align=0,float max=0){
        using(var f=new Font("Times New Roman",size,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(Col(color)))using(var sf=(StringFormat)StringFormat.GenericTypographic.Clone()){
            sf.Alignment=align==1?StringAlignment.Center:align==2?StringAlignment.Far:StringAlignment.Near;
            sf.LineAlignment=StringAlignment.Center;sf.FormatFlags|=StringFormatFlags.NoWrap;
            if(max>0&&g.MeasureString(text,f,2000,sf).Width>max&&size>11){T(text,x,y,size-1,color,bold,align,max);return;}
            g.DrawString(text,f,b,new PointF(x,y),sf);
        }
    }
    public void Aim(float x,float y,float r,int c){
        using(var pen=new Pen(Col(c),2.3f)){g.DrawEllipse(pen,x-r,y-r,2*r,2*r);}
        for(int i=0;i<4;i++){float dx=(float)Math.Sin(i*Math.PI/2),dy=(float)Math.Cos(i*Math.PI/2);
            LineTo(x+dx*(r-4),y+dy*(r-4),x+dx*(r+3),y+dy*(r+3),c,2.4f);}
        Box(x-2,y-2,4,4,c,2);
    }
}
partial class Menu : Form {
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [STAThread] static void Main(string[] args){
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{
            if(args.Length>0 && args[0]=="--verify"){Tests.Run(args.Length>1 && args[1]=="--range-only");return;}
            Application.Run(new Menu(false));
        }catch(Exception e){MessageBox.Show(e.Message,"aimpill");}
    }
    public Profile p;
    Bitmap hero;
    bool testing;
    public int page=-1,offset;
    readonly Timer transition=new Timer();
    readonly Stopwatch clock=Stopwatch.StartNew();
    double last;
    float[] glide=new float[3];
    public Record rec;
    int edit,focus=-1;
    string input="",warning="";
    class Zone{public RectangleF rect;public Action fn;}
    List<Zone> zones=new List<Zone>();
    float mx=-1,my=-1;
    const int B=Art.Bg,P=Art.Panel,L=Art.Line,T=Art.Text,M=Art.Mint,S=Art.Soft,K=Art.Dark;
    const int WidthBase=1160,HeightBase=740;
    float scale{get{return Math.Min(ClientSize.Width/1160f,ClientSize.Height/740f);}}
    float ox{get{return (ClientSize.Width-1160*scale)/2;}}
    float oy{get{return (ClientSize.Height-740*scale)/2;}}
    Art a;
    public Menu(bool test){
        testing=test;p=test?new Profile():Profile.Read();
        Text="aimpill";BackColor=Art.Col(B);DoubleBuffered=true;KeyPreview=true;
        StartPosition=FormStartPosition.CenterScreen;
        var work=Screen.PrimaryScreen.WorkingArea;
        double s=Math.Min(1,Math.Min((work.Width-40)/1160.0,(work.Height-65)/740.0));
        ClientSize=new Size((int)(1160*s),(int)(740*s));MinimumSize=new Size(780,530);
        if(File.Exists(System.Reflection.Assembly.GetExecutingAssembly().Location))Icon=Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        if(!testing){transition.Interval=15;transition.Tick+=Animate;transition.Start();}
        options=new ControlsPanel(p.Style,delegate{Save();if(!options.Editing && options.Tab!=4)RefreshPreview();else Invalidate();});
        options.GetSens=()=>p.Sens;options.SetSens=v=>p.Sens=v;
        RefreshPreview();
    }
    protected override void Dispose(bool disposing){
        if(disposing)transition.Dispose();
        if(disposing && hero!=null){hero.Dispose();hero=null;}
        base.Dispose(disposing);
    }
    bool Hot(int x,int y,int w,int h){return mx>=x&&my>=y&&mx<x+w&&my<y+h;}
    void ZoneAt(int x,int y,int w,int h,Action fn){zones.Add(new Zone{rect=new RectangleF(x,y,w,h),fn=fn});}
    protected override void OnMouseMove(MouseEventArgs e){
        focus=-1;mx=(e.X-ox)/scale;my=(e.Y-oy)/scale;
        Cursor=zones.Any(z=>z.rect.Contains(mx,my))?Cursors.Hand:Cursors.Default;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){mx=my=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){
        if(page==3 && options.Capture>=0){options.Keyboard(ControlsPanel.MouseKey(e.Button));return;}
        if(e.Button!=MouseButtons.Left)return;
        var hit=zones.LastOrDefault(z=>z.rect.Contains((e.X-ox)/scale,(e.Y-oy)/scale));
        if(edit>0 && !Commit())return;
        if(hit!=null)hit.fn();Invalidate();
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        if(page==2 && rec==null){offset=Math.Max(0,Math.Min(Math.Max(0,p.History.Count-7),offset-Math.Sign(e.Delta)));Invalidate();}
    }
    protected override void OnKeyPress(KeyPressEventArgs e){
        if(edit==0)return;
        if(e.KeyChar=='\b' && input.Length>0)input=input.Substring(0,input.Length-1);
        if(input.Length<7 && (char.IsDigit(e.KeyChar)||((e.KeyChar=='.'||e.KeyChar==',')&&edit==2&&!input.Contains("."))))input+=e.KeyChar==','?'.':e.KeyChar;
        warning="";Invalidate();
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(page==3 && options.Tab==1 && e.Control && e.KeyCode==Keys.V){options.Paste();e.SuppressKeyPress=true;return;}
        if(page==3 && options.Keyboard(e.KeyCode)){e.SuppressKeyPress=true;return;}
        if(e.KeyCode==Keys.Escape){
            if(edit!=0){edit=0;warning="";}else if(rec!=null)rec=null;else page=-1;
            focus=-1;Invalidate();return;
        }
        if(page==-1 && (e.KeyCode==Keys.Down||e.KeyCode==Keys.Up)){
            focus=focus<0?0:(focus+(e.KeyCode==Keys.Down?1:2))%3;Invalidate();return;
        }
        if(e.KeyCode==Keys.Tab && zones.Count!=0){
            if(edit>0&&!Commit())return;
            focus=focus<0?(e.Shift?zones.Count-1:0):(focus+(e.Shift?-1:1)+zones.Count)%zones.Count;
            e.SuppressKeyPress=true;Invalidate();return;
        }
        if(e.KeyCode==Keys.Enter && focus>=0 && focus<zones.Count && edit==0){
            var action=zones[focus].fn;focus=-1;action();e.SuppressKeyPress=true;Invalidate();return;
        }
        if(e.KeyCode==Keys.Enter){
            if(edit>0)Commit();else if(page==-1)page=1;else if(rec==null&&page<2)Launch();
            e.SuppressKeyPress=true;Invalidate();
        }
    }
    bool Commit(){
        double v;
        if(input.Length==0){edit=0;warning="";return true;}
        if(!double.TryParse(input,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||
            (edit==1?(v<100||v>64000):(v<.02||v>5))){
            warning=edit==1?"100 – 64000 DPI":"0.020 – 5.000";Invalidate();return false;
        }
        if(edit==1)p.Dpi=(int)v;else p.Sens=Math.Round(v,3);
        edit=0;warning="";Save();return true;
    }
    void Save(){if(!testing)p.Save();}
    void Launch(){
        Save();
        var run=new Training(p,page==0?0:p.Mode,Environment.TickCount);
        try{
            using(var game=new Game(run,Screen.FromControl(this).Bounds)){
                if(game.ShowDialog(this)!=DialogResult.OK)return;
                rec=run.Result();
                p.History.Insert(0,rec);offset=0;
                if(p.History.Count>300)p.History.RemoveAt(300);
                Save();
            }
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"aimpill");}
        finally{Save();RefreshPreview();Activate();Invalidate();}
    }
    protected override void OnResize(EventArgs e){base.OnResize(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(Art.Col(B));e.Graphics.TranslateTransform(ox,oy);e.Graphics.ScaleTransform(scale,scale);Render(e.Graphics);
    }
    void Btn(string text,int x,int y,int w,int h,Action fn,bool active=false,int size=17){
        bool over=Hot(x,y,w,h);bool primary=active && w>=190;int color=primary?K:active?M:T;
        if(primary)a.Box(x,y,w,h,over?M:T,4);
        else if(over||active)a.Box(x,y,w,h,active?0x242129:0x171719,4);
        else a.LineTo(x,y+h-1,x+w,y+h-1,L);
        a.T(text,x+w/2,y+h/2-1,size,color,false,1,w-16);ZoneAt(x,y,w,h,fn);
    }
    void Flower(float x,float y,float scale){
        var state=a.g.Save();
        a.g.TranslateTransform(x,y);a.g.ScaleTransform(scale,scale);
        using(var path=new GraphicsPath())
        using(var ink=new Pen(Color.White,1.45f))
        using(var fill=new SolidBrush(Art.Col(B))){
            ink.LineJoin=LineJoin.Round;
            // Each petal masks the hidden edge of its neighbours.
            for(int layer=0;layer<3;layer++){
                for(int i=2;i>=0;i--){
                    for(int side=-1;side<=1;side+=2){
                        if(i==0 && side==1)continue;
                        var saved=a.g.Save();
                        a.g.TranslateTransform(0,layer*4);
                        a.g.RotateTransform(side*i*(39-layer*4));
                        float h=177-layer*48-i*5,w=64-layer*15;
                        path.Reset();
                        path.AddBezier(0f,0f,-w,-h*.23f,-w*.94f,-h*.65f,0f,-h);
                        path.AddBezier(0f,-h,w*.97f,-h*.66f,w,-h*.32f,0f,0f);
                        a.g.FillPath(fill,path);a.g.DrawPath(ink,path);
                        a.g.Restore(saved);
                    }
                }
            }
        }
        a.g.Restore(state);
    }
    void Animate(object sender,EventArgs args){
        double now=clock.Elapsed.TotalSeconds;
        double dt=Math.Min(.05,now-last);last=now;
        if(page!=-1 || !Visible)return;
        bool dirty=false;
        for(int i=0;i<3;i++){
            float goal=(Hot(94,267+i*68,370,66)||focus==i)?1:0;
            if(glide[i]==goal)continue;
            glide[i]+=(goal-glide[i])*(float)(1-Math.Exp(-dt*13));
            if(Math.Abs(goal-glide[i])<.001)glide[i]=goal;
            dirty=true;
        }
        if(dirty)Invalidate();
    }
    void Home(){
        Flower(964,645,.87f);
        a.T("aimpill",580,122,98,T,false,1);
        for(int i=0;i<3;i++){
            int k=i,y=267+i*68;
            float u=glide[i],dx=29*u;
            int value=(int)(211+44*u);
            a.LineTo(100,y+34,125+dx,y+34,(int)(148+107*u)*0x10101,1.45f+u*.6f);
            a.T(new[]{"train","sens finder","settings"}[i],143+dx,y+30,39+3*u,value*0x10101);
            ZoneAt(94,y,370,66,delegate{page=new[]{1,0,3}[k];focus=-1;});
        }
    }
    public void Render(Graphics canvas){
        zones.Clear();a=new Art(canvas);a.Box(0,0,1160,740,B);
        if(page==-1){Home();return;}
        a.T("aimpill",48,44,38,Hot(40,8,152,64)?M:T);
        ZoneAt(40,8,156,64,delegate{page=-1;rec=null;});
        int[] nav={632,724,868,992,1120};
        for(int i=0;i<4;i++){
            int k=new[]{1,0,3,2}[i],x=nav[i],w=nav[i+1]-x;
            a.T(new[]{"train","sens finder","settings","history"}[i],x+w/2,44,19,page==k?M:Hot(x,5,w,75)?T:S,false,1);
            if(page==k)a.Box(x+16,83,w-32,2,M);
            ZoneAt(x,5,w,75,delegate{page=k;rec=null;offset=0;options.Editing=false;options.Capture=-1;});
        }
        a.LineTo(48,86,1112,86,L);
        if(page==4)About();
        else if(rec!=null)Results();
        else if(page==2)History();
        else if(page==3)Customize();
        else{if(page==0)Finder();else Trainer();Settings();}
        if(focus>=0 && focus<zones.Count){
            var f=zones[focus].rect;
            using(var pen=new Pen(Art.Col(M),1.5f))using(var border=Art.PathF(f.X-2,f.Y-2,f.Width+4,f.Height+4,4))a.g.DrawPath(pen,border);
        }
        if(Profile.Failed)a.T("save failed",48,710,15,0xff927d);
    }
    void About(){
        a.T("aimpill   "+ClientVersion.Current,48,184,40);
        Btn("menu",48,550,192,48,delegate{page=-1;},true);
    }
    void Finder(){
        a.T("sens finder",48,152,44);
        a.T("14 rounds   /   140 targets",48,217,20,S);
        for(int i=-2;i<=2;i++){
            int y=385+i*30,w=142+28*i;
            a.LineTo(48,y,48+w,y,i==0?T:L,2);
            a.T(Training.S(Math.Round(p.Sens,3)+i*.015*Math.Min(1,p.Sens/.06)),270,y,18,i==0?T:S);
        }
    }
    void Trainer(){
        a.T("train",48,144,40);
        a.T(Setup.Maps[p.Style.Map]+"  /  "+(p.Mode==5?"orbs":Setup.Targets[p.Style.Target]),704,150,16,S,false,2);
        ZoneAt(388,120,320,56,delegate{page=3;});
        for(int i=0;i<6;i++){
            int k=new[]{5,6,1,2,3,4}[i],y=192+i*56;
            bool selected=p.Mode==k;
            a.LineTo(48,y,704,y,L);
            a.T(selected?"—":(i+1).ToString("00"),52,y+28,16,selected?M:S);
            a.T(Training.Names[k],108,y+28,21,selected?M:Hot(48,y,656,56)?T:S,selected);

            ZoneAt(48,y,656,56,delegate{p.Mode=k;Save();});
        }
        a.LineTo(48,528,704,528,L);
        a.T("time",48,568,15,S);a.T("size",388,568,15,S);
        for(int i=0;i<3;i++){
            int k=i;
            Btn((i*30+30)+" s",48+i*108,596,100,44,delegate{p.Duration=30+k*30;Save();},p.Duration==i*30+30,15);
            Btn(new[]{"large","medium","small"}[i],388+i*108,596,100,44,delegate{p.Size=k;Save();},p.Size==i,15);
        }
    }
    void Field(int id,int y,string caption,string value,Action<int> change){
        a.T(caption,785,y,16,S,true);y+=21;
        a.Box(785,y,298,55,P,4,edit==id?M:L);
        for(int i=-1;i<=1;i+=2){
            int dir=i,x=i==-1?786:1030;
            if(Hot(x,y,52,54))a.Box(x+4,y+4,44,47,0x29272e,8);
            a.LineTo(x+19,y+27,x+33,y+27,M,2);
            if(i==1)a.LineTo(x+26,y+20,x+26,y+34,M,2);
            ZoneAt(x,y,52,54,delegate{change(dir);Save();});
        }
        a.T(edit==id?input+"|":value,934,y+26,25,edit==id?M:T,true,1);
        ZoneAt(839,y,190,55,delegate{edit=id;input="";});
    }
    void Settings(){
        a.LineTo(752,120,752,648,L);
        a.T("input",784,159,24,T,true);
        Field(1,211,"DPI",p.Dpi.ToString(),d=>p.Dpi=Math.Max(100,Math.Min(64000,p.Dpi+100*d)));
        Field(2,324,page==0?"base sens":"sens",Training.S(p.Sens),d=>p.Sens=Math.Max(.02,Math.Min(5,Math.Round(p.Sens+.005*d,3))));
        a.T(warning,785,427,14,warning!=""?0xff997e:S,false,0,296);
        a.LineTo(785,455,1083,455,L);
        a.T("eDPI",785,485,17,S);a.T((p.Dpi*p.Sens).ToString("0.#"),1083,485,18,T,true,2);
        a.T("360°",785,524,17,S);a.T(Training.Cm(p.Dpi,p.Sens).ToString("0.0")+" cm",1083,524,18,T,true,2);
        Btn("start",785,566,298,58,Launch,true,19);
    }

    void History(){
        a.T("history",46,151,35,T,true);

        if(p.History.Count==0){
            a.Aim(580,309,27,M);
            a.T("no sessions",580,385,24,T,true,1);
            Btn("train",465,438,230,54,delegate{page=1;},true);return;
        }
        for(int i=0;i<7 && i+offset<p.History.Count;i++){
            int y=201+58*i;
            Record item=p.History[i+offset];var r=item.Rows[0];
            a.Box(46,y,1068,51,Hot(46,y,1068,51)?0x28272a:P,9);
            a.T(item.Date.ToString("dd.MM.yyyy   HH:mm"),66,y+25,16,S);
            a.T(Training.Names[item.Mode],275,y+25,17,T,true);
            a.T(item.Dpi+" DPI",507,y+25,15,S);
            a.T(Training.S(item.Start),661,y+25,17,T,true);
            a.T(item.Mode==0?"sens   "+Training.S(item.Choice):item.Mode==4?(r.On*100/item.Seconds).ToString("0.0")+"% on target":r.Hits+" hits   /   "+item.Seconds+" s",1028,y+25,17,M,true,2);
            a.T("›",1081,y+23,27,S,true,1);ZoneAt(46,y,1068,51,delegate{rec=item;});
        }
        if(offset>0)Btn("back",46,619,115,41,delegate{offset=Math.Max(0,offset-7);});
        if(offset+7<p.History.Count)Btn("next",999,619,115,41,delegate{offset+=7;});
    }
    void Results(){
        a.T(rec.Mode==0?"sens finder":Training.Names[rec.Mode],46,143,32,T,true);
        a.T(rec.Date.ToString("dd.MM.yyyy   HH:mm")+"     /     "+rec.Dpi+" DPI",1111,145,16,S,false,2);
        if(rec.Mode==0){
            a.Box(46,189,1068,112,0x211e26,16);
            a.T("recommended",75,218,16,M,true);
            a.T(Training.S(rec.Choice),74,261,37,T,true);
            a.T(rec.Advice!=null && rec.Advice.All(c=>c<128)?rec.Advice:"",307,226,19,T,true,0,782);
            a.T("base   "+Training.S(rec.Start)+"     /     "+(rec.Dpi*rec.Choice).ToString("0.#")+" eDPI     /     "+Training.Cm(rec.Dpi,rec.Choice).ToString("0.0")+" cm / 360°",307,264,16,S);
            int[] xs={77,221,380,530,687,829,978};
            string[] headings={"sens","hits","first shot","time","over","under","adjusted"};
            for(int i=0;i<7;i++)a.T(headings[i],xs[i],336,15,S,true);
            for(int i=0;i<rec.Rows.Count;i++){
                var r=rec.Rows[i];int y=357+i*40;bool selected=r.Sens==rec.Choice;
                a.Box(46,y,1068,37,selected?0x292531:P,6);
                string[] cells={Training.S(r.Sens),r.Hits+" / "+r.Trials,r.Accuracy.ToString("0")+"%",r.Hits>0?r.Mean.ToString("0")+" ms":"—",r.Over.ToString(),r.Under.ToString(),r.Score.ToString("0")+" ms"};
                for(int j=0;j<7;j++)a.T(cells[j],xs[j],y+18,16,selected?M:T,selected);
            }

        }else{
            Stats r=rec.Rows[0];bool track=rec.Mode==4;
            a.T("sens  "+Training.S(rec.Start)+"      /      "+rec.Seconds+" s      /      "+new[]{"large","medium","small"}[rec.Size]+"",48,202,18,S);
            string[] names=track?new[]{"on target","tracked","held"}:new[]{"hits","accuracy","time to hit"};
            string[] values=track?new[]{(100*r.On/rec.Seconds).ToString("0.0")+"%",r.On.ToString("0.0")+" s",r.Held.ToString("0.0")+" s"}:
                new[]{r.Hits.ToString(),(r.Shots==0?0:100.0*r.Hits/r.Shots).ToString("0.0")+"%",r.Hits>0?r.Mean.ToString("0")+" ms":"—"};
            for(int i=0;i<3;i++){
                int x=46+i*362;a.Box(x,249,344,154,P,15);
                a.T(names[i],x+24,287,18,S,true);a.T(values[i],x+22,351,42,i==0?M:T,true);
            }
            if(!track){
                a.T("first shot   "+r.First+" / "+r.Trials+"     /     shots   "+r.Shots,48,462,20,T,true);
                if(rec.Mode==6)a.T("moving shots   "+r.MovingShots+"      still hits   "+r.StoppedHits,48,510,18,S);
                else if(rec.Mode!=3 && rec.Mode!=5)a.T("over   "+r.Over+"      under   "+r.Under,48,510,18,S);
            }
        }
        Btn(page==2?"history":"back",46,610,175,50,delegate{rec=null;});
        var result=rec;
        if(page!=2)Btn("retry",648,610,175,50,delegate{rec=null;Launch();});
        Btn("use   "+Training.S(rec.Choice),838,610,276,50,delegate{
            p.Sens=rec.Choice;p.Dpi=result.Dpi;
            if(result.Mode!=0){p.Mode=result.Mode;p.Size=result.Size;p.Duration=result.Seconds;}
            Save();rec=null;page=1;
        },true);
    }
}
