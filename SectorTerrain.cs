using M=System.Windows.Media;
using W=System.Windows;
using static SectorArt;
internal static class SectorTerrain {
    // Each destination has its own planet, orbital inclination and satellites.
    public static M.ImageSource Draw(int index)=>SectorArt.Draw(380,190,d=>{
        string[] colors=["#8BE3FF","#C3A2FF","#99AAFF","#9EF3E5","#84C1FF","#FFBADA"];
        string[] shadows=["#294274","#51387B","#2B3275","#23516B","#26387D","#59396A"];
        W.Point c=new(190,95);
        var tint=Color(colors[index]);
        Glow(d,c,157,"#555C75F1",.60);
        d.PushTransform(new M.RotateTransform(new[]{-18,16,-28,22,-12,10}[index],190,95));
        d.DrawEllipse(null,Pen("#68798DD5"),c,153,54);
        d.DrawEllipse(null,Pen("#B6C0D7FF",1.25),c,136,29);
        var orb=new M.RadialGradientBrush{Center=new(.17,.09),GradientOrigin=new(.19,.08),RadiusX=.92,RadiusY=.92};
        orb.GradientStops.Add(new(Color("#FCFFFF"),0));orb.GradientStops.Add(new(tint,.23));
        orb.GradientStops.Add(new(Color(shadows[index]),.58));orb.GradientStops.Add(new(Color("#111634"),.96));
        d.DrawEllipse(orb,Pen("#D8DEF3FF",1.3),c,66,66);
        d.PushClip(new M.EllipseGeometry(c,66,66));
        var rng=new System.Random(23+index);
        for(int j=0;j<90;j++){
            var p=new W.Point(rng.Next(124,256),rng.Next(29,161));
            double r=rng.NextDouble()*.9;d.DrawEllipse(Ink("#A0DADDFF"),null,p,r,r);
        }
        d.Pop();
        foreach(int r in new[]{27,32,39}){
            var path=new M.StreamGeometry();
            using(var g=path.Open()){g.BeginFigure(new(54,95),false,false);g.ArcTo(new(326,95),new(136,r),0,false,M.SweepDirection.Counterclockwise,true,false);}
            d.DrawGeometry(null,Pen(r==32?"#DDF3FAFF":"#80BFD3FF",r==32?2:1),path);
        }
        d.DrawEllipse(new M.LinearGradientBrush(tint,Color("#413E7C"),55),Pen("#C6D9FF"),new(310,62),10,10);
        Spark(d,new(98,118),11);Spark(d,new(228,41),8);
        d.Pop();
        Spark(d,new(190,88),27);
        Spark(d,new(77,51),6);Spark(d,new(281,136),5);
    });
}
