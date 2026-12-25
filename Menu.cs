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
    public const int Bg=0x101216,Panel=0x1b1f26,Line=0x303641,Text=0xf5f7fc,Soft=0xa3b1c6,Mint=0x60efcf,Dark=0x0b282b;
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
        using(var f=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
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
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{
            if(args.Length>0 && args[0]=="--verify"){Tests.Run(args.Length>1 && args[1]=="--range-only");return;}
            Application.Run(new Menu(false));
        }catch(Exception e){MessageBox.Show(e.Message,"Ошибка запуска");}
    }
    public Profile p;
    Bitmap hero;
    bool testing;
    public int page,offset;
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
        Text="Подбор сенсы и тренировка";BackColor=Art.Col(B);DoubleBuffered=true;KeyPreview=true;
        StartPosition=FormStartPosition.CenterScreen;
        var work=Screen.PrimaryScreen.WorkingArea;
        double s=Math.Min(1,Math.Min((work.Width-40)/1160.0,(work.Height-65)/740.0));
        ClientSize=new Size((int)(1160*s),(int)(740*s));MinimumSize=new Size(780,530);
        if(File.Exists(System.Reflection.Assembly.GetExecutingAssembly().Location))Icon=Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        options=new ControlsPanel(p.Style,delegate{Save();RefreshPreview();});
        RefreshPreview();
    }
    protected override void Dispose(bool disposing){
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
        if(e.KeyCode==Keys.Escape){if(edit!=0){edit=0;warning="";}else rec=null;Invalidate();}
        if(e.KeyCode==Keys.Tab && zones.Count!=0){
            if(edit>0&&!Commit())return;
            focus=focus<0?(e.Shift?zones.Count-1:0):(focus+(e.Shift?-1:1)+zones.Count)%zones.Count;
            e.SuppressKeyPress=true;Invalidate();return;
        }
        if(e.KeyCode==Keys.Enter && focus>=0 && focus<zones.Count && edit==0){
            var action=zones[focus].fn;focus=-1;action();e.SuppressKeyPress=true;Invalidate();return;
        }
        if(e.KeyCode==Keys.Enter){
            if(edit>0)Commit();else if(rec==null&&page<2)Launch();
            e.SuppressKeyPress=true;Invalidate();
        }
    }
    bool Commit(){
        double v;
        if(input.Length==0){edit=0;warning="";return true;}
        if(!double.TryParse(input,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||
            (edit==1?(v<100||v>64000):(v<.02||v>5))){
            warning=edit==1?"DPI от 100 до 64 000   •   Esc для отмены":"Сенса от 0.02 до 5   •   Esc для отмены";Invalidate();return false;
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
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"Не удалось открыть тир");}
        finally{Save();RefreshPreview();Activate();Invalidate();}
    }
    protected override void OnResize(EventArgs e){base.OnResize(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(Art.Col(B));e.Graphics.TranslateTransform(ox,oy);e.Graphics.ScaleTransform(scale,scale);Render(e.Graphics);
    }
    void Btn(string text,int x,int y,int w,int h,Action fn,bool active=false,int size=17){
        bool over=Hot(x,y,w,h);bool primary=active && w>=190;int color=primary?K:active?M:T;
        a.Box(x,y,w,h,primary?(over?0x93ffe4:M):active?0x233434:over?0x333943:0x242931,8,active&&!primary?0x46635e:0);
        a.T(text,x+w/2,y+h/2-1,size,color,true,1,w-16);ZoneAt(x,y,w,h,fn);
    }
    public void Render(Graphics canvas){
        zones.Clear();a=new Art(canvas);a.Box(0,0,1160,740,B);
        a.Aim(63,43,15,M);a.LineTo(104,28,104,58,L);
        int[] nav={132,308,468,600,820};
        for(int i=0;i<4;i++){
            int k=i,x=nav[i],w=nav[i+1]-x;
            a.T(new[]{"Подбор сенсы","Тренировка","История","Тир и прицел"}[i],x+13,42,18,page==i?M:Hot(x,5,w,75)?T:S,true);
            if(page==i)a.Box(x+13,81,w-52,3,M,1);
            ZoneAt(x,5,w,75,delegate{page=k;rec=null;offset=0;});
        }
        a.T("VALORANT",1109,41,15,S,true,2);a.LineTo(46,85,1114,85,L);
        if(rec!=null)Results();
        else if(page==2)History();
        else if(page==3)Customize();
        else{if(page==0)Finder();else Trainer();Settings();}
        if(focus>=0 && focus<zones.Count){
            var f=zones[focus].rect;
            using(var pen=new Pen(Art.Col(M),1.5f))using(var border=Art.PathF(f.X-2,f.Y-2,f.Width+4,f.Height+4,10))a.g.DrawPath(pen,border);
        }
        a.LineTo(46,685,1114,685,L);
        a.T(Profile.Failed?"Не удалось сохранить данные": "Raw Input     /     103° при 16:9     /     Без зума",48,710,14,Profile.Failed?0xff927d:S);
        a.T("1 / 2 / 3    Оружие       F    Осмотр       Пробел    Пауза       Esc    Меню",1112,710,14,S,false,2);
    }
    void Banner(int x,int y,int w,int h,bool small){
        var st=a.g.Save();
        using(var clip=Art.PathF(x,y,w,h,19)){
            a.g.SetClip(clip,CombineMode.Intersect);
            int pw=small?474:534,ph=(int)(pw*620/1080.0);
            a.g.DrawImage(hero,new Rectangle(x+w-pw,y+(h-ph)/2,pw,ph));
            var area=new Rectangle(x-1,y-1,w+2,h+2);
            using(var fade=new LinearGradientBrush(area,Art.Col(0x1e2d42),Color.Transparent,0f)){
                fade.InterpolationColors=new ColorBlend{Positions=new float[]{0,.32f,.75f,1},Colors=new[]{Art.Col(0x1b2029),Art.Col(0x1b2029),Color.FromArgb(16,23,36,55),Color.Transparent}};
                a.g.FillRectangle(fade,area);
            }
        }a.g.Restore(st);
    }
    void Finder(){
        Banner(46,119,681,261,false);
        a.T("Слепой тест",78,164,14,M,true);
        a.T("Подбор сенсы",76,214,41,T,true);
        a.T("Сравни пять значений",78,265,19,0xd4deeb);
        a.T("на одинаковых целях.",78,292,19,0xd4deeb);
        a.T("14 раундов    /    140 целей",78,341,16,T,true);
        a.T("Как проходит тест",47,423,25,T,true);
        string[] title={"Двигай мышь как в игре","Попадай в шарик или голову","Сравни результаты"};
        string[] body={"Начни с привычной сенсы. Порядок значений скрыт.","После промаха доводи прицел. На цель есть 2,5 секунды.","В финале исходная сенса пройдёт проверку с лучшей альтернативой."};
        for(int i=0;i<3;i++){
            int y=464+69*i;
            a.Box(48,y+2,39,39,0x183339,12);a.T((i+1).ToString(),67,y+20,18,M,true,1);
            a.T(title[i],106,y+7,18,T,true);a.T(body[i],106,y+33,16,S,false,0,620);
        }
    }
    void Trainer(){
        Banner(46,119,681,153,true);
        a.T("Тренировка",76,173,36,T,true);
        a.T(Setup.Maps[p.Style.Map]+"   /   "+Setup.Targets[p.Style.Target],78,222,17,0xd4deeb,false,0,292);
        ZoneAt(46,119,681,153,delegate{page=3;});
        for(int i=0;i<4;i++){
            int k=i+1,x=46+(i%2)*349,y=294+(i/2)*139;
            bool on=p.Mode==k;
            a.Box(x,y,332,124,on?0x22302f:Hot(x,y,332,124)?0x282e36:P,12,on?0x476963:L);
            int c=on?M:S;
            if(i==0)a.Aim(x+35,y+32,11,c);
            if(i==1){a.LineTo(x+19,y+32,x+53,y+32,c,2);for(int j=0;j<3;j++)a.Box(x+18+j*14,y+28,8,8,c,4);}
            if(i==2){a.Box(x+20,y+19,13,26,c,2);a.Box(x+38,y+24,12,12,c,6);}
            if(i==3){for(int j=0;j<4;j++)a.Box(x+18+j*9,y+34-j*j*1.3f,4+j*2,4+j*2,c,2+j);}
            a.T(Training.Names[k],x+68,y+31,19,T,true);
            a.T(new[]{"Короткие движения кистью","Переносы по горизонтали","Реакция на движущуюся цель","Удержание с зажатой ЛКМ"}[i],x+20,y+86,16,S);
            ZoneAt(x,y,332,124,delegate{p.Mode=k;Save();});
        }
        a.T("Время",47,582,16,S,true);a.T("Размер цели",397,582,16,S,true);
        for(int i=0;i<3;i++){
            int k=i;
            Btn((i*30+30)+" с",46+i*113,607,104,47,delegate{p.Duration=30+k*30;Save();},p.Duration==i*30+30,15);
            Btn(new[]{"Большая","Средняя","Малая"}[i],395+i*113,607,104,47,delegate{p.Size=k;Save();},p.Size==i,15);
        }
    }
    void Field(int id,int y,string caption,string value,Action<int> change){
        a.T(caption,785,y,16,S,true);y+=21;
        a.Box(785,y,298,55,0x0e1520,10,edit==id?M:L);
        for(int i=-1;i<=1;i+=2){
            int dir=i,x=i==-1?786:1030;
            if(Hot(x,y,52,54))a.Box(x+4,y+4,44,47,0x283548,8);
            a.LineTo(x+19,y+27,x+33,y+27,M,2);
            if(i==1)a.LineTo(x+26,y+20,x+26,y+34,M,2);
            ZoneAt(x,y,52,54,delegate{change(dir);Save();});
        }
        a.T(edit==id?input+"|":value,934,y+26,25,edit==id?M:T,true,1);
        ZoneAt(839,y,190,55,delegate{edit=id;input="";});
    }
    void Settings(){
        a.Box(754,119,360,535,P,18,L);
        a.T("Параметры",784,159,24,T,true);
        Field(1,211,"DPI мыши",p.Dpi.ToString(),d=>p.Dpi=Math.Max(100,Math.Min(64000,p.Dpi+100*d)));
        Field(2,324,page==0?"Исходная сенса":"Сенса",Training.S(p.Sens),d=>p.Sens=Math.Max(.02,Math.Min(5,Math.Round(p.Sens+.005*d,3))));
        a.T(warning!=""?warning:"Нажми на число для ввода",785,427,14,warning!=""?0xff997e:S,false,0,296);
        a.LineTo(785,455,1083,455,L);
        a.T("eDPI",785,485,17,S);a.T((p.Dpi*p.Sens).ToString("0.#"),1083,485,18,T,true,2);
        a.T("Поворот на 360°",785,524,17,S);a.T(Training.Cm(p.Dpi,p.Sens).ToString("0.0")+" см",1083,524,18,T,true,2);
        Btn(page==0?"Начать тест":"Начать тренировку",785,566,298,58,Launch,true,19);
    }

    void History(){
        a.T("История",46,151,35,T,true);
        a.T("Сохранено на этом компьютере",1112,158,16,S,false,2);
        if(p.History.Count==0){
            a.Aim(580,309,27,M);
            a.T("Завершённых сессий пока нет",580,385,24,T,true,1);
            Btn("К тренировке",465,438,230,54,delegate{page=1;},true);return;
        }
        for(int i=0;i<7 && i+offset<p.History.Count;i++){
            int y=201+58*i;
            Record item=p.History[i+offset];var r=item.Rows[0];
            a.Box(46,y,1068,51,Hot(46,y,1068,51)?0x263344:P,9);
            a.T(item.Date.ToString("dd.MM.yyyy   HH:mm"),66,y+25,16,S);
            a.T(Training.Names[item.Mode],275,y+25,17,T,true);
            a.T(item.Dpi+" DPI",507,y+25,15,S);
            a.T(Training.S(item.Start),661,y+25,17,T,true);
            a.T(item.Mode==0?"Итог   "+Training.S(item.Choice):item.Mode==4?(r.On*100/item.Seconds).ToString("0.0")+"% в цели":r.Hits+" попад.   /   "+item.Seconds+" с",1028,y+25,17,M,true,2);
            a.T("›",1081,y+23,27,S,true,1);ZoneAt(46,y,1068,51,delegate{rec=item;});
        }
        if(offset>0)Btn("Назад",46,619,115,41,delegate{offset=Math.Max(0,offset-7);});
        if(offset+7<p.History.Count)Btn("Далее",999,619,115,41,delegate{offset+=7;});
    }
    void Results(){
        a.T(rec.Mode==0?"Результат теста":Training.Names[rec.Mode],46,143,32,T,true);
        a.T(rec.Date.ToString("dd.MM.yyyy   HH:mm")+"     /     "+rec.Dpi+" DPI",1111,145,16,S,false,2);
        if(rec.Mode==0){
            a.Box(46,189,1068,112,0x183339,16);
            a.T("Рекомендация",75,218,16,M,true);
            a.T(Training.S(rec.Choice),74,261,37,T,true);
            a.T(rec.Advice,307,226,19,T,true,0,782);
            a.T("Исходная сенса   "+Training.S(rec.Start)+"     /     "+(rec.Dpi*rec.Choice).ToString("0.#")+" eDPI     /     "+Training.Cm(rec.Dpi,rec.Choice).ToString("0.0")+" см на 360°",307,264,16,S);
            int[] xs={77,221,380,530,687,829,978};
            string[] headings={"Сенса","Попадания","С первой","Время","Перелёт","Недолёт","С учётом штрафа"};
            for(int i=0;i<7;i++)a.T(headings[i],xs[i],336,15,S,true);
            for(int i=0;i<rec.Rows.Count;i++){
                var r=rec.Rows[i];int y=357+i*40;bool selected=r.Sens==rec.Choice;
                a.Box(46,y,1068,37,selected?0x1b3c40:P,6);
                string[] cells={Training.S(r.Sens),r.Hits+" / "+r.Trials,r.Accuracy.ToString("0")+"%",r.Hits>0?r.Mean.ToString("0")+" мс":"—",r.Over.ToString(),r.Under.ToString(),r.Score.ToString("0")+" мс"};
                for(int j=0;j<7;j++)a.T(cells[j],xs[j],y+18,16,selected?M:T,selected);
            }
            a.T("Меньше времени лучше. Штраф за промах +180 мс, предел и тайм-аут 2800 мс. Перелёт и недолёт считаются по первому выстрелу.",47,576,15,S,false,0,1064);
        }else{
            Stats r=rec.Rows[0];bool track=rec.Mode==4;
            a.T("Сенса  "+Training.S(rec.Start)+"      /      "+rec.Seconds+" с      /      "+new[]{"Большая","Средняя","Малая"}[rec.Size]+" цель",48,202,18,S);
            string[] names=track?new[]{"Время в цели","На цели с ЛКМ","ЛКМ зажата"}:new[]{"Попадания","Точность выстрелов","До попадания"};
            string[] values=track?new[]{(100*r.On/rec.Seconds).ToString("0.0")+"%",r.On.ToString("0.0")+" с",r.Held.ToString("0.0")+" с"}:
                new[]{r.Hits.ToString(),(r.Shots==0?0:100.0*r.Hits/r.Shots).ToString("0.0")+"%",r.Hits>0?r.Mean.ToString("0")+" мс":"—"};
            for(int i=0;i<3;i++){
                int x=46+i*362;a.Box(x,249,344,154,P,15);
                a.T(names[i],x+24,287,18,S,true);a.T(values[i],x+22,351,42,i==0?M:T,true);
            }
            if(!track){
                a.T("С первого выстрела   "+r.First+" из "+r.Trials+" целей     /     Всего выстрелов   "+r.Shots,48,462,20,T,true);
                if(rec.Mode!=3)a.T("Первый выстрел мимо цели      Перелёт   "+r.Over+"      Недолёт   "+r.Under,48,510,18,S);
            }else a.T("Засчитывается только время, когда прицел на цели и зажата ЛКМ.",48,462,19,S);
        }
        Btn(page==2?"К истории":"Назад",46,610,175,50,delegate{rec=null;});
        var result=rec;
        if(page!=2)Btn("Повторить",648,610,175,50,delegate{rec=null;Launch();});
        Btn("В тренировку  ·  "+Training.S(rec.Choice),838,610,276,50,delegate{
            p.Sens=rec.Choice;p.Dpi=result.Dpi;
            if(result.Mode!=0){p.Mode=result.Mode;p.Size=result.Size;p.Duration=result.Seconds;}
            Save();rec=null;page=1;
        },true);
    }
}



