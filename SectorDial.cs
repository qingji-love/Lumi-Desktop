using M=System.Windows.Media;
using W=System.Windows;
using static SectorArt;
internal static class SectorDial {
    public static M.ImageSource Draw()=>SectorArt.Draw(900,900,d=>{
        W.Point o=new(450,450);
        Glow(d,o,446,"#AC263C7E");
        foreach(int r in new[]{217,252,278,290,446})d.DrawEllipse(null,Pen(r==278?"#87CBDAFF":"#4CAAADFB"),o,r,r);
        var deep=new M.RadialGradientBrush(Color("#EE223366"),Color("#E4101534"));
        d.DrawEllipse(deep,Pen("#A9C3D6FC",1.4),o,209,209);
        var rand=new System.Random(17);
        for(int k=0;k<200;k++){
            var p=At(rand.Next(360),System.Math.Sqrt(rand.NextDouble())*206);
            double r=rand.NextDouble()*1.1;
            d.DrawEllipse(Ink("#B6BECEFF"),null,p,r,r);
        }
        for(int a=0;a<360;a+=3){
            if(a%30==0)Spark(d,At(a,252),a%90==0?10:5);
            else if(a%15==0)d.DrawLine(Pen("#ADDBE6FF",1.35),At(a,244),At(a,260));
            else d.DrawLine(Pen("#74A8C5F1",1),At(a,249),At(a,255));
        }
        for(int a=0;a<360;a+=60){
            Arc(d,a-23,a+23,213,Pen("#9AB0BCFF",1.2));
            Spark(d,At(a+30,213),6);
        }
        foreach(int a in new[]{0,180}){
            Arc(d,a-26,a+26,360,Pen("#66859FE6"));
            Arc(d,a-18,a+18,368,Pen("#717B91CC"));
            foreach(int k in new[]{-18,-9,9,18})Spark(d,At(a+k,360),k%18==0?4:6);
            Spark(d,At(a,360),17);
            Spark(d,At(a,446),6);
        }
    });
}
