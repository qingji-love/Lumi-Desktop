using W=System.Windows;
using M=System.Windows.Media;
using static System.Math;
internal static class SectorArt {
    internal static M.Brush Hairline(){
        var b=new M.LinearGradientBrush(Color("#00DAEAFF"),Color("#00DAEAFF"),0);
        b.GradientStops.Add(new(Color("#2EDAEAFF"),.15));
        b.GradientStops.Add(new(Color("#2EDAEAFF"),.85));b.Freeze();return b;
    }
    internal static M.Brush Header(){
        var sky=Draw(824,80,d=>{
            d.DrawRectangle(M.Brushes.Transparent,null,new(0,0,824,80));
            d.DrawRectangle(Hairline(),null,new(0,78,824,1));
            d.DrawGeometry(Ink("#A4DBFDFF"),null,Star(96,78,2));
        });
        var brush=new M.ImageBrush(sky);brush.Freeze();return brush;
    }
    public static W.Point At(double a,double r)=>new(450+r*Sin(a*PI/180),450-r*Cos(a*PI/180));
    internal static M.Color Color(string hex)=>(M.Color)M.ColorConverter.ConvertFromString(hex);
    internal static M.SolidColorBrush Ink(string hex)=>new(Color(hex));
    internal static M.Pen Pen(string hex,double w=1)=>new(Ink(hex),w);
    internal static M.ImageSource Draw(double w,double h,Action<M.DrawingContext> paint){
        var g=new M.DrawingGroup();
        using(var d=g.Open()){d.DrawRectangle(M.Brushes.Transparent,null,new W.Rect(0,0,w,h));paint(d);}
        var image=new M.DrawingImage(g);image.Freeze();return image;
    }
    internal static M.Geometry Star(double x,double y,double r){
        var g=new M.StreamGeometry();
        using(var c=g.Open()){
            c.BeginFigure(new(x,y-r),true,true);
            c.QuadraticBezierTo(new(x+.08*r,y-.06*r),new(x+r*.82,y),true,false);
            c.QuadraticBezierTo(new(x+.08*r,y+.06*r),new(x,y+r),true,false);
            c.QuadraticBezierTo(new(x-.08*r,y+.06*r),new(x-r*.82,y),true,false);
            c.QuadraticBezierTo(new(x-.08*r,y-.06*r),new(x,y-r),true,false);
        }
        return g;
    }
    internal static void Glow(M.DrawingContext d,W.Point p,double r,string hex,double ratio=1){
        var c=Color(hex);
        d.DrawEllipse(new M.RadialGradientBrush(c,M.Color.FromArgb(0,c.R,c.G,c.B)),null,p,r,r*ratio);
    }
    internal static void Spark(M.DrawingContext d,W.Point p,double size,string tone="#E9F7FF"){
        Glow(d,p,size*2.6,"#6387AFFF");d.DrawGeometry(Ink(tone),null,Star(p.X,p.Y,size));
        d.DrawEllipse(Ink("#FFFFFF"),null,p,size*.13,size*.13);
    }
    internal static void Arc(M.DrawingContext d,double a,double b,double r,M.Pen pen){
        var g=new M.StreamGeometry();
        using(var c=g.Open()){
            c.BeginFigure(At(a,r),false,false);
            c.ArcTo(At(b,r),new(r,r),0,b-a>180,M.SweepDirection.Clockwise,true,false);
        }
        d.DrawGeometry(null,pen,g);
    }
    static M.Geometry Petal(double a,double span,double inner,double outer){
        var g=new M.StreamGeometry();
        using(var c=g.Open()){
            double l=a-span,r=a+span;
            c.BeginFigure(At(l+3,inner),true,true);
            c.ArcTo(At(r-3,inner),new(inner,inner),0,false,M.SweepDirection.Clockwise,true,false);
            c.QuadraticBezierTo(At(r,inner),At(r,inner+25),true,false);
            c.LineTo(At(r,outer-25),true,false);
            c.QuadraticBezierTo(At(r,outer),At(r-4,outer),true,false);
            c.ArcTo(At(l+4,outer),new(outer,outer),0,false,M.SweepDirection.Counterclockwise,true,false);
            c.QuadraticBezierTo(At(l,outer),At(l,outer-25),true,false);
            c.LineTo(At(l,inner+25),true,false);
            c.QuadraticBezierTo(At(l,inner),At(l+3,inner),true,false);
        }
        return g;
    }
    public static M.Geometry Hit(double a)=>Petal(a,19.95,295,447);
    public static M.ImageSource Blade(double a,bool focus)=>Draw(900,900,d=>{
        var g=Petal(a,18.9,303,431);
        var b=new M.LinearGradientBrush(Color(focus?"#ECF7FF":"#B4465681"),Color(focus?"#B9A8F7":"#BA171F42"),65);
        b.GradientStops.Add(new(Color(focus?"#C7D7FF":"#BA273254"),.52));
        d.DrawGeometry(b,Pen(focus?"#FDFBFF":"#859EB7EE",focus?1.8:1),g);
        Arc(d,a-13,a+13,426,Pen(focus?"#FFFFFFFF":"#6FBECEFC",1));
        var p=At(a,426);
        if(focus)Spark(d,p,10);else d.DrawEllipse(Ink("#BCCEF7"),null,p,2,2);
        d.PushClip(g);
        var rand=new Random((int)a);
        for(int i=0;i<42;i++){
            var q=At(a-19+rand.NextDouble()*38,303+rand.NextDouble()*129);
            double r=rand.NextDouble()*1.1;
            d.DrawEllipse(Ink(focus?"#99FFFFFF":"#628FA8EB"),null,q,r,r);
        }
        d.Pop();
    });
    public static M.ImageSource Needle()=>Draw(900,900,d=>{
        var b=new M.LinearGradientBrush();
        b.GradientStops.Add(new(Color("#008BBEFF"),0));b.GradientStops.Add(new(Color("#EEFFFFFF"),.5));b.GradientStops.Add(new(Color("#00C8A5FE"),1));
        Arc(d,-24,24,278,new(b,2.8));
        Glow(d,At(0,278),62,"#7D91B9FF",.38);Spark(d,At(0,278),22);
    });
    public static M.ImageSource Survey()=>Draw(1900,900,d=>{
        d.PushClip(new M.RectangleGeometry(new W.Rect(0,0,1900,900)));
        d.PushTransform(new M.RotateTransform(-19,950,450));
        Glow(d,new(955,445),1050,"#595376AE",.27);
        Glow(d,new(495,430),467,"#4F8E6CC8",.53);
        Glow(d,new(1380,420),405,"#555F93BD",.49);
        var rng=new Random(271);
        for(int i=0;i<1900;i++){
            var p=new W.Point(rng.Next(1900),i%2==0?rng.Next(-300,1200):450+(rng.NextDouble()+rng.NextDouble()-1)*240);
            double s=Pow(rng.NextDouble(),5)*1.28+.32;
            if(i%103==0){
                var size=5+rng.Next(7);
                var screen=new M.RotateTransform(-19,950,450).Transform(p);
                if(screen.Y>85&&screen.Y<815)Spark(d,p,size);
            }
            else d.DrawEllipse(Ink(i%3==0?"#ADDDDFFF":"#7C9CB8F0"),null,p,s,s);
        }
        d.Pop();
        foreach(int side in new[]{-1,1}){
            var rand=new Random(440+side);
            W.Point? last=null;
            for(int k=0;k<8;k++){
                var p=new W.Point(950+side*(504+rand.Next(150)),150+k*83+rand.Next(44));
                if(last.HasValue)d.DrawLine(Pen("#507EA5ED"),last.Value,p);
                Spark(d,p,k%3==0?11:5);last=p;
            }
        }
        d.Pop();
    });
}
