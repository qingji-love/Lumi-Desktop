using W=System.Windows;
using M=System.Windows.Media;
using static System.Math;
using static SectorArt;

// Local coordinates are relative to the tracked centre of the stone.
sealed class StarPulse : W.FrameworkElement {
    double time,near;
    internal double Phase=>time;
    internal bool PreviewHover{get;set;}
    public StarPulse(){ Width=360;Height=340;IsHitTestVisible=false; }
    public void Step(double dt,bool hover){
        time+=dt;
        near+=((hover||PreviewHover?1:0)-near)*(1-Exp(-dt*8));
        InvalidateVisual();
    }
    protected override void OnRender(M.DrawingContext d){
        d.PushTransform(new M.TranslateTransform(180,170));
        double wave=.5-.5*Cos(time*2.52), strength=.42+.36*wave+.22*near;
        d.PushOpacity(strength);
        Glow(d,new(0,3),104+20*wave+17*near,"#9291B8FF");
        Glow(d,new(0,0),46,"#87DEFBFF",.78);
        Glow(d,new(0,119),106,"#8081ADFF",.36);
        Glow(d,new(-57,106),47,"#7CA6D7FF",.43);
        Glow(d,new(68,116),61,"#9372BCFF",.43);
        d.Pop();
        void Glint(double x,double y,double r,double a){
            double power=Pow(.5+.5*Cos(a),5);
            d.PushOpacity(.24+.76*power);
            Spark(d,new(x,y),r*(.35+.76*power+.26*near));
            d.Pop();
        }
        Glint(-29,-10,19,time*3.35);
        Glint(28,-11,15,time*3.35+2.6);
        Glint(0,29,12,time*3.35+4.4);
        for(int i=0;i<2;i++){
            double t=time*.99+i*PI;
            double x=Cos(t)*120,y=Sin(t)*36;
            var s=i==0?1:-1;
            Glint(.86*x-.51*y,s*(.51*x+.86*y),10,t*3.2);
        }
        for(int i=0;i<21;i++){
            double u=(time*(.16+.023*(i%6))+.61803*i)%1;
            double x=Sin(17.3*i)*(.6+.45*u)*102+11*Sin(i+4*u);
            double y=117-u*(170+36*Sin(i));
            d.PushOpacity(Sin(u*PI)*(.48+.28*Sin(i*12+time*3)+near*.22));
            if(i%4==0)Spark(d,new(x,y),3.7);else d.DrawEllipse(M.Brushes.AliceBlue,null,new(x,y),1.4,1.4);
            d.Pop();
        }
        d.Pop();
    }
}
