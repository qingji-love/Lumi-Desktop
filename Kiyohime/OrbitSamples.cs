using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using A=System.Windows.Media.Animation;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
sealed partial class Nest {
    static bool Sample(string route)=>route!=null&&route!="home"&&Area(route)>=0;
    static bool OverviewPage(string route)=>route is "aid" or "drivers" or "repair" or "well" or "health" or "guard" or "guard-settings" or "general" or "actions" or "model" or "unlock";
    readonly U.Grid sampleC=new(), sampleD=new(), orbitFog=new(){Opacity=0,IsHitTestVisible=false}, wallpaperPlane=new(){ClipToBounds=true};
    readonly U.Border sampleNav=new(){Visibility=W.Visibility.Collapsed};
    readonly M.ScaleTransform crop=new(1,1);
    static readonly W.Style glassAction=(W.Style)W.Markup.XamlReader.Parse("""
    <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
      <Setter Property="Foreground" Value="#EBF2F7FF"/><Setter Property="Background" Value="Transparent"/><Setter Property="BorderBrush" Value="Transparent"/>
      <Setter Property="FontSize" Value="15"/><Setter Property="Padding" Value="9,6"/><Setter Property="Cursor" Value="Hand"/><Setter Property="VerticalAlignment" Value="Center"/>
      <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
       <Border CornerRadius="17" x:Name="line" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}">
        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
       </Border>
       <ControlTemplate.Triggers>
        <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="line" Property="Background" Value="#248ECBFF"/><Setter TargetName="line" Property="BorderBrush" Value="#73B2DCFF"/></Trigger>
        <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="line" Property="BorderBrush" Value="#B8A4FF"/></Trigger>
        <Trigger Property="IsPressed" Value="True"><Setter TargetName="line" Property="Background" Value="#388ECBFF"/></Trigger>
        <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".58"/></Trigger>
       </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
    </Style>
    """);
    void BuildSamples(){
        sky.RenderTransformOrigin=new(1,1);sky.RenderTransform=crop;
        void Plane(U.Grid layer,bool vertical){
            layer.IsHitTestVisible=false;layer.Opacity=0;
            var mask=new M.LinearGradientBrush{EndPoint=vertical?new(0,1):new(1,0)};
            mask.GradientStops.Add(new(M.Colors.Transparent,vertical?.235:.4));
            mask.GradientStops.Add(new(M.Colors.White,vertical?.315:.46));
            layer.OpacityMask=mask;
            Put(layer,new U.Border{Background=new M.VisualBrush(wallpaperPlane){Stretch=M.Stretch.Fill},
                Effect=new M.Effects.BlurEffect{Radius=vertical?16:14,RenderingBias=M.Effects.RenderingBias.Performance}});
            Put(layer,new U.Border{Background=Brush(vertical?"#610A1020":"#520A1020")});
            // Keep bright wallpaper highlights from washing out the labels over the character.
            var shade=new M.RadialGradientBrush(Brush("#5A061124").Color,M.Colors.Transparent){
                Center=vertical?new(.44,.62):new(.44,.71),GradientOrigin=vertical?new(.44,.62):new(.44,.71),
                RadiusX=vertical?.33:.21,RadiusY=.55};
            Put(layer,new U.Border{Background=shade});
            landing.Children.Insert(1,layer);
        }
        Put(orbitFog,new U.Border{Background=new M.VisualBrush(wallpaperPlane),Effect=new M.Effects.BlurEffect{Radius=8,RenderingBias=M.Effects.RenderingBias.Performance}});
        landing.Children.Insert(1,orbitFog);
        Plane(sampleC,false);Plane(sampleD,true);
        sampleC.Children.Insert(1,workC);sampleD.Children.Insert(1,workD);
        orbitFog.Children.Add(menuArt);PaintTheme();
        desk.Children.Add(sampleNav);
        root.Resources[typeof(U.Button)]=glassAction;
        W.Documents.Typography.SetNumeralAlignment(root,W.FontNumeralAlignment.Tabular);
        M.TextOptions.SetTextFormattingMode(root,M.TextFormattingMode.Display);
        foreach(var view in new U.UserControl[]{aid,processes}){
            view.Resources[typeof(U.Button)]=glassAction;
            view.HorizontalContentAlignment=H.Stretch;view.VerticalContentAlignment=V.Stretch;
            view.Foreground=Brush("#EBF2F7FF");
            view.FontSize=14;

        }
    }
    void Spline(W.UIElement view,W.DependencyProperty property,double start,double end){
        var track=Motion(start,end);
        view.BeginAnimation(property,null);view.SetValue(property,end);
        if(AnimateShell)view.BeginAnimation(property,track);
    }
    static A.DoubleAnimationUsingKeyFrames Motion(double from,double to){
        var track=new A.DoubleAnimationUsingKeyFrames{FillBehavior=A.FillBehavior.Stop};
        track.KeyFrames.Add(new A.LinearDoubleKeyFrame(from,TimeSpan.Zero));
        track.KeyFrames.Add(new A.SplineDoubleKeyFrame(to,TimeSpan.FromMilliseconds(320),new A.KeySpline(.22,1,.36,1)));
        return track;
    }
    void SampleBackground(string route){
        bool c=OverviewPage(route),d=Sample(route)&&!c;
        marineDesk=Sea&&Sample(route)&&ParentPage(route)==null;
        if(marineBase!=null)marineBase.Visibility=marineDesk?W.Visibility.Visible:W.Visibility.Collapsed;
        if(marineFront!=null)marineFront.Visibility=marineDesk?W.Visibility.Visible:W.Visibility.Collapsed;
        void Zoom(W.DependencyProperty prop,double to){
            var from=(double)crop.GetValue(prop);crop.SetValue(prop,to);
            crop.BeginAnimation(prop,AnimateShell&&from!=to?Motion(from,to):null);
        }
        var origin=marineDesk?new W.Point(0,.12):new W.Point(1,c?.12:.645);
        var old=sky.RenderTransformOrigin;
        sky.RenderTransformOrigin=origin;
        sky.BeginAnimation(RenderTransformOriginProperty,AnimateShell&&old!=origin?
            new A.PointAnimation(old,origin,TimeSpan.FromMilliseconds(320)){FillBehavior=A.FillBehavior.Stop,EasingFunction=new A.CubicEase{EasingMode=A.EasingMode.EaseOut}}:null);
        Zoom(M.ScaleTransform.ScaleXProperty,marineDesk?(nightSea?1.86:1.61):c||d?1.34:1);
        Zoom(M.ScaleTransform.ScaleYProperty,marineDesk?(nightSea?1.86:1.61):c||d?1.34:1);
        foreach(var plane in new[]{sampleC,sampleD}){
            double end=marineDesk?0:(plane==sampleC?c:d)?1:0;
            Spline(plane,OpacityProperty,plane.Opacity,end);
        }
        sky.Effect=home||c||d?null:new M.Effects.BlurEffect{Radius=28,RenderingBias=M.Effects.RenderingBias.Performance};
        strip.Background=c||d?Gradient("#7C080F20","#00080F20",true):M.Brushes.Transparent;
        desk.Background=marineDesk?M.Brushes.Transparent:c||d?M.Brushes.Transparent:Brush("#B30A1022");
        workspace.Margin=c||d?new(0):new(12,56,12,32);
        if(!home)sampleNav.Visibility=Sample(route)&&route is not ("hardware" or "journal")?W.Visibility.Visible:W.Visibility.Collapsed;
        links.Clear();
        if(marineDesk){sampleNav.Visibility=W.Visibility.Collapsed;flowScroll.ScrollToHome();MarinePage(route);FitDesk();return;}
        if(c||d){
            var group=new U.StackPanel{Orientation=c?U.Orientation.Vertical:U.Orientation.Horizontal};
            sampleNav.HorizontalAlignment=c?H.Left:H.Center;sampleNav.VerticalAlignment=c?V.Center:V.Top;
            sampleNav.Margin=c?new(20,0,0,0):new(0,64,0,0);
            sampleNav.Background=c?(Sea?Brush("#AF10334C"):M.Brushes.Transparent):Brush(Sea?"#A4143650":"#3E0A1020");
            sampleNav.CornerRadius=new(Sea?13:23);sampleNav.BorderThickness=new(c?0:1);
            sampleNav.BorderBrush=Brush("#42DAEAFF");sampleNav.Padding=new(4);
            sampleNav.Child=group;
            sampleNav.Effect=new M.Effects.DropShadowEffect{ShadowDepth=1,BlurRadius=5,Opacity=.8};
            Spline(sampleNav,OpacityProperty,0,1);
            foreach(string key in modules[Area(route)].Pages){
                bool active=LocalId(route)==key;
                string label=key=="procs"?"进程与资源":LocalLabel(key);
                var item=KeyButton(label,Type(label,13,active?"#EDF8FF":"#CFDFEF",active),()=>{
                    if(key=="alerts")ProtectionInbox.Show();
                    else if(key=="skins")OpenWardrobe();
                    else if(current!=key)Navigate(key);
                },!c&&modules[Area(route)].Pages.Length>4?94:104,33);
                links[key]=item;item.Style=glassAction;item.ToolTip=null;
                if(active&&!c){item.Background=Brush(Sea?"#42FFDF98":"#288ECBFF");item.BorderBrush=Brush(Sea?"#86FFDF98":"#608ECBFF");}
                var row=Line();
                if(c)Put(row,new U.Border{Width=1,Height=23,Background=active?Brush("#8ECBFF"):M.Brushes.Transparent,
                    Effect=new M.Effects.DropShadowEffect{ShadowDepth=0,BlurRadius=7,Color=Brush("#8ECBFF").Color}});
                Put(row,item);Put(group,row,0,c?4:0,0,c?4:0);
            }
        }
        FitDesk();
    }
    void FitDesk(){
        var sz=workspace.RenderSize;
        if(sz.Width<1||sz.Height<1)return;
        var sample=Sample(current);
        if(marineDesk&&sample){
            double ww=desk.ActualWidth,hh=desk.ActualHeight;
            if(ww<1||hh<1)return;
            if(Math.Abs(pad.Width-PanelSpan)>.1)MarinePage(current);
            workspace.Margin=new(ww*282/1600+14,hh*166/900+10,ww*(1318-PanelSpan)/1600+14,hh*165/900+10);
            double sw=ww*PanelSpan/1600-28,sh=hh*569/900-20;
            double factor=Math.Clamp(sw/865,1,2.25);
            root.LayoutTransform=factor==1?M.Transform.Identity:new M.ScaleTransform(factor,factor);
            root.Width=Math.Max(730,Math.Floor(sw/factor)-18);
            root.Height=current=="procs"?Math.Max(360,Math.Floor(sh/factor)-2):double.NaN;
            At<U.Grid>("pageBody").Margin=new(0);
            At<U.Border>("aurora").Visibility=W.Visibility.Collapsed;
            var holder=At<U.ContentControl>("host");
            holder.HorizontalContentAlignment=H.Stretch;
            holder.VerticalContentAlignment=current is "clean" or "popup" or "unlock" or "updates" ? V.Center : V.Stretch;
            double available=sh/factor;
            market.ArrangeList(available);tools.ArrangeList(available);
            At<U.Grid>("settings").Margin=new(6);
            return;
        }
        bool compact=OverviewPage(current)&&current!="aid";
        double targetHeight=current switch{
            "aid" or "procs"=>744, "hardware"=>725,
            "clean" or "categories" or "vault"=>955,
            "tools" or "popup"=>886,
            _=>compact?830:890
        };
        double scale=Math.Min(sz.Width/(compact?1512:1250),sz.Height/targetHeight);
        root.LayoutTransform=new M.ScaleTransform(scale,scale);
        root.Width=sz.Width/scale;root.Height=sz.Height/scale;
        if(!sample)return;
        tools.Width=current=="unlock"?812:double.NaN;
        var body=At<U.Grid>("pageBody");
        bool seaClean=Sea&&current is ("clean" or "guard");
        var panel=At<U.Border>("aurora");
        if(seaClean){
            panel.Visibility=W.Visibility.Visible;
            panel.CornerRadius=new(18);
            panel.Background=Gradient("#C512334C","#AC214963",true);
            panel.BorderBrush=Brush("#7AD5EBFF");
            panel.Margin=new(-20,-14,-20,-14);
        }
        At<U.ContentControl>("host").VerticalContentAlignment=seaClean?V.Stretch:current=="procs"?V.Stretch:V.Center;
        body.Margin=current switch{
            "guard" when seaClean=>new(root.Width*.185,root.Height*.17,root.Width*.205,root.Height*.10),
            "clean" when seaClean=>new(root.Width*.105,Math.Max(132/scale,root.Height*.18),Math.Max(45,Math.Min(root.Width*.211,root.Width*.895-1140)),root.Height*.074),
            "aid"=>new(root.Width*.43,60,root.Width*.018,35),
            "hardware"=>new(28,60,28,44),
            _ when compact=>new(root.Width*.404,70,root.Width*.018,42),
            _=>new(48,root.Height*.30,48,45)
        };
    }
    void SamplePage(string route){
        var body=At<U.Grid>("pageBody");
        At<U.Border>("aurora").Visibility=body.Children[1].Visibility=W.Visibility.Collapsed;
        var host=At<U.ContentControl>("host");
        host.HorizontalContentAlignment=OverviewPage(route)||route=="hardware"?H.Center:H.Stretch;
        host.VerticalContentAlignment=route=="procs"?V.Stretch:V.Center;
        FitDesk();
        var shift=new M.TranslateTransform();
        body.RenderTransform=shift;
        Spline(body,OpacityProperty,0,1);
        if(AnimateShell)shift.BeginAnimation(M.TranslateTransform.YProperty,Motion(12,0));
    }
}
