using W=System.Windows;
using M=System.Windows.Media;
using A=System.Windows.Media.Animation;

sealed partial class Nest{
 void FocusLens(){
    display.Opacity=1;
    lensTime=AnimateShell?0:1;
    optics.RenderTransform=AnimateShell?new M.ScaleTransform(1.18,1.18):M.Transform.Identity;
 }
 double lensTime=1;
 readonly A.KeySpline lensCurve=new(.16,1,.3,1);
 void MoveLens(double dt){
    if(lensTime>=.42)return;
    lensTime=AnimateShell ? lensTime+dt : .42;
    double k=1+.18*(1-lensCurve.GetSplineProgress(Math.Min(1,lensTime/.42)));
    ((M.ScaleTransform)optics.RenderTransform).ScaleX=((M.ScaleTransform)optics.RenderTransform).ScaleY=k;

 }
}