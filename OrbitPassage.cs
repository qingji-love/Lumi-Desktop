using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using A=System.Windows.Media.Animation;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;

// A single reversible timeline drives both the travelling icon and the section cut.
// It only runs across the home/workspace boundary. Nothing spins while idle.
sealed partial class Nest {

    readonly U.Canvas flight=new(){IsHitTestVisible=false,Visibility=W.Visibility.Collapsed};
    readonly U.Border seal=Badge(), courier=Badge();
    readonly M.MatrixTransform maskMatrix=new(),badgeMatrix=new();
    readonly M.PathGeometry aperture=M.PathGeometry.CreateFromGeometry(M.Geometry.Parse("M0,0 H2 V1 H-0.136 Z"));
    W.Point? entryPoint,anchor;
    long crossing;
    bool sweeping;
    static readonly W.DependencyProperty PassageProperty=W.DependencyProperty.Register(
        "Passage",typeof(double),typeof(Nest),new W.PropertyMetadata(0d,(obj,e)=>{
            var shell=(Nest)obj;
            if(shell.sweeping)shell.DrawPassage((double)e.NewValue);
        }));
    double Passage {get=>(double)GetValue(PassageProperty);set=>SetValue(PassageProperty,value);}
    static U.Border Badge()=>new(){
        Width=32,Height=32,VerticalAlignment=V.Center,
        Background=Gradient("#D7F2FF","#C4BFFF"),
        CornerRadius=new(16),IsHitTestVisible=false
    };
    void BuildPassage(){
        courier.RenderTransform=badgeMatrix;flight.Children.Add(courier);
        aperture.Transform=maskMatrix;
        frame.SizeChanged+=(_,_)=>{if(sweeping)DrawPassage(Passage);};
    }
    W.Point? CenterOf(W.FrameworkElement source){
        if(source==null||!source.IsVisible||source.ActualWidth<=0||!source.IsDescendantOf(frame))return null;
        return source.TranslatePoint(new(source.ActualWidth*.5,source.ActualHeight*.5),frame);
    }
    void OpenFrom(string id,W.FrameworkElement source)=>EnterTool(id,CenterOf(source));
    void EnterTool(string id,W.Point? point){
        entryPoint=point;
        try{Navigate(id);}finally{entryPoint=null;}
    }
    static double Clamp01(double x)=>Math.Clamp(x,0,1);
    static double Smooth(double x){x=Clamp01(x);return x*x*(3-2*x);}
    void DrawPassage(double p){
        var w=frame.ActualWidth;var h=frame.ActualHeight;
        if(w<=0||h<=0)return;
        // The page travels right to left, the edge exits just before the label resolves.
        double cut=Smooth((p-.10)/.84);
        var m=new M.Matrix(w,0,0,h,w*(1.14-1.19*cut),0);
        maskMatrix.Matrix=m;
        var target=new W.Point(278,27);
        var start=anchor??target;
        double t=Smooth((p-.015)/.78);
        double s=.65+.35*Smooth(p/.29);
        double x=start.X+(target.X-start.X)*t;
        double y=start.Y+(target.Y-start.Y)*t-Math.Min(68,Math.Abs(start.X-target.X)*.16)*4*t*(1-t);
        badgeMatrix.Matrix=new M.Matrix(s,0,0,s,x-16*s,y-16*s);
        courier.Opacity=Smooth(p/(anchor.HasValue ? .16 : .60));
        if(!home){
            double open=Smooth((p-.61)/.39);
            crumb.Opacity=open;
            if(crumb.RenderTransform is M.TranslateTransform reveal&&!reveal.IsFrozen)reveal.X=(open-1)*14;
        }
    }
    void TransitionSurface(bool fromHome,bool changed,string before){
        var page=At<U.Grid>("pageBody");
        if(!home){
            string icon=Entries.FirstOrDefault(e=>e.Id==current)?.Icon??"Folder";
            seal.Background=courier.Background=resumeSector>=0?Brush(Signal):Gradient("#D7F2FF","#C4BFFF");
            seal.Child=Ico(icon,19,"#122245");courier.Child=Ico(icon,19,"#122245");
        }
        if(!home&&Sample(current)){
            crossing++;sweeping=false;
            BeginAnimation(PassageProperty,null);Passage=1;
            flight.Visibility=W.Visibility.Collapsed;
            desk.Clip=null;desk.Opacity=1;desk.IsHitTestVisible=true;desk.Visibility=W.Visibility.Visible;
            landing.IsHitTestVisible=false;landing.Visibility=W.Visibility.Visible;
            seal.Opacity=crumb.Opacity=1;
            if(sectorLayer.IsVisible)ShowLayer(sectorLayer,false,320);
            ShowLayer(hud,false,180);
            return;
        }
        if(fromHome==home&&IsLoaded){
            if(!home&&changed){
                // Navigation stays put. Page hierarchy only affects the direction of entry.
                int direction=goingBack?-1:1;
                bool nested=ParentPage(current)!=null||ParentPage(before)!=null;
                foreach(var pane in new W.UIElement[]{At<U.ContentControl>("host"),At<U.Grid>("settings")}){
                    Blend(pane,1,210,start:.08);
                    Settle(pane,nested?direction*34:0,nested?0:direction*17,295);
                }
                if(!sweeping){
                    Blend(crumb,1,155,start:0);
                    Settle(crumb,10*direction,0,185);
                    Settle(seal,0,5*direction,175);
                }
            }
            return;
        }

        long token=++crossing;
        double start=Passage, end=home?0:1;
        if(!home&&!sweeping)anchor=entryPoint;
        bool retarget=home&&!sweeping;
        landing.IsHitTestVisible=home;desk.IsHitTestVisible=!home;
        landing.Visibility=desk.Visibility=W.Visibility.Visible;
        if(retarget&&goingBack&&resumeSectorTarget is W.Point returnPoint)anchor=returnPoint;
        else if(retarget){
            landing.UpdateLayout();
            anchor=CenterOf(sectorLauncher);
        }
        desk.Opacity=1;
        Blend(page,1,0);page.RenderTransform=M.Transform.Identity;
        Blend(crumb,1,0);crumb.RenderTransform=new M.TranslateTransform();
        seal.RenderTransform=M.Transform.Identity;
        // Leave the wallpaper running until the aperture covers it completely.
        ShowLayer(hud,home,home?220:135);

        void Finish(){
            if(token!=crossing)return;
            sweeping=false;
            flight.Visibility=W.Visibility.Collapsed;
            desk.Clip=null;
            seal.Opacity=crumb.Opacity=1;crumb.RenderTransform=M.Transform.Identity;
            if(home){
                desk.Visibility=W.Visibility.Collapsed;
                At<U.ContentControl>("host").Content=null;
            }else{
                landing.IsHitTestVisible=false;
                sectorLayer.Visibility=W.Visibility.Collapsed;
                sky.SetActive(true);
            }
        }
        sweeping=false;
        BeginAnimation(PassageProperty,null);
        Passage=end;
        if(!AnimateShell||Math.Abs(end-start)<.001){Finish();return;}
        sweeping=true;
        desk.Clip=aperture;flight.Visibility=W.Visibility.Visible;
        seal.Opacity=0;
        DrawPassage(start);
        var duration=TimeSpan.FromMilliseconds(Math.Max(115,(home?320:425)*Math.Abs(end-start)));
        var motion=new A.DoubleAnimation(start,end,duration){FillBehavior=A.FillBehavior.Stop};
        motion.Completed+=(_,_)=>Finish();
        BeginAnimation(PassageProperty,motion);
        int dir=home?-1:1;
        void ShiftBar(W.UIElement bar,double dx){
            var prior=bar.RenderTransform.Value;
            Settle(bar,prior.OffsetX+dx*dir,prior.OffsetY+14*dir,255);
        }
        ShiftBar(stripLeft,23);ShiftBar(stripRight,-12);
        Fade(searchButton);
        if(!home)Fade(prev);
    }
}
