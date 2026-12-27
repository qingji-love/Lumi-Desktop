using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using A=System.Windows.Media.Animation;

sealed partial class Nest {
    bool AnimateShell=>IsLoaded && IsVisible && WindowState!=W.WindowState.Minimized && W.SystemParameters.ClientAreaAnimation;

    // Keep the destination as the base value. Reversing an in-flight fade starts
    // at its current opacity, and replacing its clock cancels the old completion.
    void Blend(W.UIElement view,double to,int ms,Action done=null,double? start=null){
        double from=start??view.Opacity;
        view.Opacity=to;
        if(!AnimateShell || Math.Abs(from-to)<.001){
            view.BeginAnimation(OpacityProperty,null);
            done?.Invoke();
            return;
        }
        var fade=new A.DoubleAnimation(from,to,TimeSpan.FromMilliseconds(ms)){
            EasingFunction=new A.SineEase{EasingMode=A.EasingMode.EaseInOut},FillBehavior=A.FillBehavior.Stop
        };
        if(done!=null)fade.Completed+=(_,_)=>done();
        view.BeginAnimation(OpacityProperty,fade);
    }
    void Fade(W.UIElement view)=>Blend(view,1,210,start:0);
    void ShowLayer(W.UIElement view,bool visible,int ms){
        double from=view.Visibility==W.Visibility.Visible?view.Opacity:0;
        view.IsHitTestVisible=visible;
        if(visible)view.Visibility=W.Visibility.Visible;
        Blend(view,visible?1:0,ms,()=>{
            if(!visible && !view.IsHitTestVisible)view.Visibility=W.Visibility.Collapsed;
        },from);
    }
    void Settle(W.UIElement view,double dx,double dy,int ms){
        if(!AnimateShell){view.RenderTransform=M.Transform.Identity;return;}
        var shift=new M.TranslateTransform();
        view.RenderTransform=shift;
        var ease=new A.CubicEase{EasingMode=A.EasingMode.EaseOut};
        void Move(W.DependencyProperty axis,double offset){
            if(offset!=0)shift.BeginAnimation(axis,new A.DoubleAnimation(offset,0,TimeSpan.FromMilliseconds(ms)){
                EasingFunction=ease,FillBehavior=A.FillBehavior.Stop
            });
        }
        Move(M.TranslateTransform.XProperty,dx);
        Move(M.TranslateTransform.YProperty,dy);
    }
}
