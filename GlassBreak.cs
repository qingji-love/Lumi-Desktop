using W=System.Windows;
using M=System.Windows.Media;
using B=System.Windows.Media.Imaging;
using static System.Math;

// One transient screenshot of the instrument layer. The wallpaper and audio stay live.
sealed class GlassBreak:W.FrameworkElement{
    static readonly W.Point[] edges=[new(0,0),new(340,0),new(827,0),new(1200,0),new(1200,287),
        new(1200,700),new(867,700),new(398,700),new(0,700),new(0,394)];
    static readonly M.Geometry[] panes=Enumerable.Range(0,edges.Length).Select(i=>{
        var g=new M.StreamGeometry();
        using(var c=g.Open()){
            c.BeginFigure(new(574,323),true,true);
            c.LineTo(edges[i],true,false);c.LineTo(edges[(i+1)%edges.Length],true,false);
        }
        g.Freeze();return (M.Geometry)g;
    }).ToArray();
    static readonly W.Rect bounds=new(0,0,1200,700);
    B.RenderTargetBitmap image;
    M.ImageBrush mask;
    double phase;
    internal bool Active=>image!=null;
    internal void Capture(W.UIElement layer){
        image=new(1200,700,96,96,M.PixelFormats.Pbgra32);
        image.Render(layer);image.Freeze();
        mask=new M.ImageBrush(image);mask.Freeze();
        Step(0);
    }
    internal void Clear(){image=null;mask=null;InvalidateVisual();}
    internal void Step(double p){phase=p;InvalidateVisual();}
    protected override void OnRender(M.DrawingContext d){
        if(!Active)return;
        for(int i=0;i<panes.Length;i++){
            var edge=edges[i];
            double power=Pow(Sin(PI*Pow(phase,.71)),2);
            double f=power*(i%3+2);
            d.PushTransform(new M.TranslateTransform((edge.X-574)*f*.009,(edge.Y-323)*f*.011));
            d.PushClip(panes[i]);
            if(i%2==0&&power>.15){
                d.PushTransform(new M.TranslateTransform(i%4==0?1.8:-1.8,0));
                d.PushOpacityMask(mask);
                d.DrawRectangle(SectorArt.Ink(i%4==0?"#757EE9FF":"#79C9AAFF"),null,bounds);
                d.Pop();d.Pop();
            }
            d.PushOpacity(1-power*(.12+.055*(i%4)));
            d.DrawImage(image,bounds);d.Pop();d.Pop();d.Pop();
        }
    }
}
