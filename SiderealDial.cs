using W=System.Windows;
using M=System.Windows.Media;
using static System.Math;
using static SectorArt;
using System.Globalization;

sealed partial class SiderealDial:W.FrameworkElement{
    // Each track is drawn once in its own plane; the tilt is common to all.
    readonly record struct Track(M.DrawingGroup Art,double Period);
    static readonly M.Typeface mono=new("Consolas");
    static readonly Track[] tracks=[Build(302,84,193,0),Build(285,-59,120,1),Build(263,108,80,2),Build(241,-42,65,3)];
    static M.FormattedText Glyph(string text,double size,string color)=>new(text,CultureInfo.InvariantCulture,
        W.FlowDirection.LeftToRight,mono,size,Ink(color),1);
    static Track Build(double radius,double period,int ticks,int id){
        var group=new M.DrawingGroup();
        using(var d=group.Open()){
            W.Point Point(double a,double r)=>new(r*Cos(a),r*Sin(a));
            var thin=Pen("#7396B6D4",.76);var bold=Pen("#BFDCF7FF",1.15);
            d.DrawEllipse(null,Pen("#349FBFE0",.85),new(0,0),radius,radius);
            for(int i=0;i<ticks;i++){
                double a=i*2*PI/ticks;
                if(id==0&&i%47>23||id==1&&i%30>10||id==2&&i%20>1||id==3&&i%16>2)continue;
                d.DrawLine(i%10==0?bold:thin,Point(a,radius),Point(a,radius+(i%10==0?9:i%5==0?6:3)));
            }
            for(int i=0;i<3;i++){
                double start=(i*120+id*47)*PI/180;
                var arc=new M.StreamGeometry();
                using(var c=arc.Open()){
                    c.BeginFigure(Point(start,radius),false,false);
                    c.ArcTo(Point(start+.34+i*.2,radius),new(radius,radius),0,false,M.SweepDirection.Clockwise,true,false);
                }
                d.DrawGeometry(null,new M.Pen(new M.LinearGradientBrush(Color("#148AC0F9"),Color("#DDE8F8FF"),40),id==3?2:1.2),arc);
                if(i==id%3)Spark(d,Point(start,radius),id==3?8:5);
            }
            if(id==1||id==2){
                for(int j=0;j<4;j++){
                    string strip=id==1?"0x"+(0xAC31+175*j).ToString("X4")+"  /  0110  1001":"LUMI    +    0"+(j+1);
                    for(int k=0;k<strip.Length;k++){
                        d.PushTransform(new M.RotateTransform(24+j*90+k*1.65));
                        d.DrawText(Glyph(strip[k].ToString(),10,"#80E2F1FF"),new(-3,-radius-14));d.Pop();
                    }
                }
            }
        }
        group.Freeze();return new(group,period);
    }
    double seconds;
    int current=-1,stage=-1;
    internal int ActiveIndex=>current;
    internal double Clock=>seconds;
    double changed;
    M.FormattedText caption;
    internal void Restart(){current=-1;}
    internal void Step(double time,int index,string label){
        if(time-seconds<1d/60&&current==index)return;
        seconds=time;
        if(current!=index){current=index;changed=time;stage=-1;}
        int n=(int)Min(10,(seconds-changed)/.030);
        if(stage!=n){
            stage=n;
            string value=$"0{index+1} / {label}";
            int count=value.Length*n/10;
            const string alphabet="0123456789ABCDEF+*";
            caption=Glyph(value[..count]+new string(Enumerable.Range(count,value.Length-count)
                .Select(k=>alphabet[(n*7+k*13)%alphabet.Length]).ToArray()),n==10?12:10,n==10?"#E3F2FF":"#80DEF2FF");
        }
        InvalidateVisual();
    }
    static readonly W.Point[] anchors=[new(337,371),new(800,257),new(446,186),new(713,478),new(324,272),new(797,402),new(540,513),new(635,153)];
    static readonly M.FormattedText[] fragments=Enumerable.Range(0,48).Select(k=>{
        const string letters="01$*+/:4A8B7E%#_<>?";
        var text=new string(Enumerable.Range(0,8+k%5).Select(n=>letters[(k*17+n*13+n*n+k*n)%letters.Length]).ToArray());
        return Glyph(text,10,"#DDF0FF");
    }).ToArray();
    void DrawFragments(M.DrawingContext d){
        for(int i=0;i<4;i++){
            double t=seconds*.53+i*.25;
            int cycle=(int)t;
            double phase=t-cycle;
            if(phase>.86)continue;
            var pos=anchors[(cycle*3+i*2)%anchors.Length];
            double intensity=Clamp(Min(phase*8,(.86-phase)*6),0,1);
            d.PushOpacity(.49*intensity);
            d.DrawText(fragments[((int)(t*16)+11*i)%fragments.Length],new(pos.X+phase*6,pos.Y-phase*3));
            d.Pop();
        }
    }
    protected override void OnRender(M.DrawingContext d){
        DrawSignals(d);
        if(seconds>0)DrawFragments(d);
        d.PushTransform(new M.TranslateTransform(600,337));
        d.PushTransform(new M.ScaleTransform(1,.57));
        foreach(var ring in tracks){
            d.PushTransform(new M.RotateTransform(seconds*360/ring.Period));
            double breath=Sin(seconds*1.15+ring.Period);
            d.PushOpacity(.79+.21*breath);
            d.DrawDrawing(ring.Art);d.Pop();d.Pop();
        }
        d.Pop();d.Pop();
        if(caption==null)return;

        double phase=(seconds-changed)%5.6;
        d.PushOpacity(Clamp((4.6-phase)*1.5,.56,1));
        d.DrawLine(Pen("#83BCDDFF",.7),new(313,337),new(463,337));
        Spark(d,new(316,337),5);
        d.DrawText(caption,new(316,313));
        for(int i=0;i<14;i++)d.DrawEllipse(Ink("#BDDEF5FF"),null,new(332+6*i,347),.7,((i*3+(int)(seconds*12))%5)*.45+.5);
        d.Pop();
    }
}
