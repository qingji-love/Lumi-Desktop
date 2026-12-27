using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using System.Windows.Input;
using Cursors=System.Windows.Input.Cursors;
using MouseEventArgs=System.Windows.Input.MouseEventArgs;

sealed partial class Nest {
    Action refreshHand;
    readonly U.TextBlock greeting=Type("",16),clock=Type("00:00",13,Ice,false,"Consolas");
    readonly U.TextBlock[] readings=new U.TextBlock[3];
    readonly U.Border[] fills=new U.Border[3];
    readonly U.Grid bar=new(){Width=156,Height=32,Background=M.Brushes.Transparent,Cursor=Cursors.Hand};
    readonly U.Border progress=new(){Background=Brush(Ice),Height=2,HorizontalAlignment=H.Left,Width=0};
    readonly W.Shapes.Ellipse playhead=new(){Fill=M.Brushes.White,Width=6,Height=6,HorizontalAlignment=H.Left};
    readonly W.Threading.DispatcherTimer ticker=new(){Interval=TimeSpan.FromMilliseconds(300)};
    readonly W.Threading.DispatcherTimer hideBack=new(){Interval=TimeSpan.FromSeconds(2)};

    readonly U.Grid volumeBar=new(){Width=76,Height=30,Background=M.Brushes.Transparent,Cursor=Cursors.Hand};
    readonly U.Border volumeLevel=new(){Height=2,HorizontalAlignment=H.Left,Background=Brush(Ice)};
    U.Button soundButton,playButton,fullButton,exitPure;
    public bool WantsOverview=>home&&!pure&&!sectorOpen&&IsVisible&&WindowState!=W.WindowState.Minimized;

    void BuildHome(){
        wallpaperPlane.Children.Add(sky);landing.Children.Add(wallpaperPlane);landing.Children.Add(hud);
        var shade=new M.LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(1,0)};
        shade.GradientStops.Add(new(Brush("#ED040A16").Color,0));
        shade.GradientStops.Add(new(Brush("#AE070D1D").Color,.175));
        shade.GradientStops.Add(new(Brush("#18090F1C").Color,.345));
        shade.GradientStops.Add(new(Brush("#00060818").Color,.44));
        hud.Background=shade;
        var fog=Gradient("#82030A19","#D4030914",true);
        fog.GradientStops.Add(new(Brush("#00051122").Color,.15));
        fog.GradientStops.Add(new(Brush("#00051122").Color,.78));
        Put(hud,new U.Border{Background=fog});
        var view=new U.Grid{Width=1220,Height=706};
        Put(hud,new U.Viewbox{Stretch=M.Stretch.Uniform,Child=view,HorizontalAlignment=H.Left});
        var console=Put(view,new U.StackPanel{HorizontalAlignment=H.Left,VerticalAlignment=V.Center,Width=251},54,12);
        var label=Put(console,Line(),4);
        Put(label,new U.Border{Width=30,Height=1,Background=Gradient("#307EB9FF","#E7EEFF")});
        Put(label,new U.Border{Width=5,Height=5,RenderTransform=new M.RotateTransform(45),RenderTransformOrigin=new(.5,.5),Background=M.Brushes.White,
            Effect=new M.Effects.DropShadowEffect{Color=Brush("#BBCCFF").Color,BlurRadius=10,ShadowDepth=0}});
        Put(label,Type("S Y S T E M   O N L I N E",11.5,Ice,true,"Segoe UI"),12);
        Put(console,new U.Viewbox{Width=246,Height=89,Stretch=M.Stretch.Uniform,StretchDirection=U.StretchDirection.DownOnly,HorizontalAlignment=H.Left,Child=coverText},0,5);
        greeting.MaxWidth=246;greeting.TextWrapping=W.TextWrapping.Wrap;greeting.MaxHeight=47;
        greeting.TextTrimming=W.TextTrimming.CharacterEllipsis;
        var greetingButton=Put(console,KeyButton("换一句签名",greeting,()=>UpdateGreeting(true),246,46),4,0);
        greetingButton.HorizontalContentAlignment=H.Left;
        var hand=new U.Canvas{Width=1200,Height=706};
        var glow=SectorArt.Draw(152,118,d=>{
            SectorArt.Glow(d,new(76,64),54,"#AD79BFFF");
            SectorArt.Glow(d,new(76,64),42,"#BBE0FAFF",.08);
            SectorArt.Spark(d,new(76,64),19);
            SectorArt.Spark(d,new(49,53),6);
            SectorArt.Spark(d,new(93,41),8);
            SectorArt.Spark(d,new(104,70),4);
        });
        var star=new U.Image{Source=glow,Width=152,Height=118,IsHitTestVisible=false};
        sectorLauncher=KeyButton("打开星轨仪表盘   G",star,WakePrism,152,118);
        sectorLauncher.Template=(U.ControlTemplate)W.Markup.XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><ContentPresenter/></ControlTemplate>
        """);
        sectorLauncher.Cursor=Cursors.Hand;sectorLauncher.ToolTip=null;sectorLauncher.FocusVisualStyle=null;
        hand.Children.Add(sectorLauncher);U.Canvas.SetLeft(sectorLauncher,811);U.Canvas.SetTop(sectorLauncher,414);
        var guide=Put(hud,new U.Viewbox{Stretch=M.Stretch.Fill,Child=hand});
        refreshHand=RefreshStar;
        void RefreshStar(){
            guide.Visibility=string.IsNullOrEmpty(appearance.Background)?W.Visibility.Visible:W.Visibility.Collapsed;
            star.BeginAnimation(W.UIElement.OpacityProperty,null);
            if(AnimateShell&&guide.IsVisible&&!sectorLauncher.IsMouseOver&&!sectorLauncher.IsKeyboardFocused)
                star.BeginAnimation(W.UIElement.OpacityProperty,new M.Animation.DoubleAnimation(.4,1,TimeSpan.FromSeconds(1.45)){
                    AutoReverse=true,RepeatBehavior=M.Animation.RepeatBehavior.Forever});
        }
        hud.IsVisibleChanged+=(_,_)=>RefreshStar();Loaded+=(_,_)=>RefreshStar();
        sectorLauncher.MouseEnter+=(_,_)=>RefreshStar();sectorLauncher.MouseLeave+=(_,_)=>RefreshStar();
        sectorLauncher.IsKeyboardFocusedChanged+=(_,_)=>RefreshStar();
        greeting.IsVisibleChanged+=(_,_)=>{if(greeting.IsVisible)Speak(signatureLine);else typing.Stop();};
        coverText.IsVisibleChanged+=(_,_)=>{if(coverText.IsVisible)Shimmer();};
        Loaded+=(_,_)=>{Shimmer();Speak(signatureLine);};
        typing.Tick+=(_,_)=>TypeNext();
        Closed+=(_,_)=>typing.Stop();
        var metrics=Line();
        for(int n=0;n<3;n++){
            var col=Put(metrics,new U.StackPanel{Width=65},n==0?0:21);
            var row=Put(col,Line());
            Put(row,Type(new[]{"CPU","RAM","GPU"}[n],11.5,Dim,false,"Consolas"));
            readings[n]=Put(row,Type("—",13,White,false,"Consolas"),6);
            var track=Put(col,new U.Grid{Height=2,Background=Brush("#40556492")},0,6);
            fills[n]=Put(track,new U.Border{Background=Brush(Ice),HorizontalAlignment=H.Left,Width=0});
        }
        Put(console,metrics,5,28);
        BuildPlayer();
        var esc=Type("Esc",13,Ice,false,"Consolas");
        esc.Effect=new M.Effects.DropShadowEffect{BlurRadius=4,ShadowDepth=1,Opacity=.8};
        exitPure=Put(landing,KeyButton("退出纯壁纸  Esc",esc,()=>Pure(false),52,36),0,0,28,22);
        exitPure.HorizontalAlignment=H.Right;exitPure.VerticalAlignment=V.Bottom;
        exitPure.ToolTip=null;exitPure.Visibility=W.Visibility.Collapsed;
        exitPure.Template=(U.ControlTemplate)W.Markup.XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Grid Background="Transparent">
            <ContentPresenter x:Name="hint" HorizontalAlignment="Center" VerticalAlignment="Center" Opacity=".62"/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="hint" Property="Opacity" Value="1"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="hint" Property="Opacity" Value="1"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="hint" Property="Opacity" Value=".45"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
        hideBack.Tick+=(_,_)=>{
            if(exitPure.IsKeyboardFocused||exitPure.IsMouseOver)return;
            hideBack.Stop();
            ShowLayer(exitPure,false,240);
        };
        hud.MouseLeftButtonUp+=(_,e)=>{
            if(!home||pure||sectorOpen||finder.IsVisible||wardrobe.IsVisible)return;
            for(var o=e.OriginalSource as W.DependencyObject;o is M.Visual;o=M.VisualTreeHelper.GetParent(o))
                if(o is U.Button||o==bar||o==volumeBar)return;
            if(e.GetPosition(hud).Y>70&&e.GetPosition(hud).Y<hud.ActualHeight-85)WakePrism();
        };
        landing.MouseMove+=(_,_)=>{if(pure)RevealBack();};
        landing.TouchDown+=(_,_)=>{if(pure)RevealBack();};
        ticker.Tick+=(_,_)=>RefreshControls();
    }
    public void Overview(Reading row){
        double?[] load=[row?.Cpu,row?.Ram,row?.Extra.Gpu];
        for(int i=0;i<3;i++){
            var value=load[i];
            readings[i].Text=value?.ToString("0")+(value.HasValue?"%":"—");
            fills[i].Width=65*Math.Clamp(value??0,0,100)/100;
            fills[i].Background=Brush(value>=90?"#FFBD94":Ice);
        }
    }
    void BuildPlayer(){
        var foot=Put(hud,new U.Grid{VerticalAlignment=V.Bottom},46,0,39,29);
        var song=Put(foot,Line());song.HorizontalAlignment=H.Left;
        Put(song,Ico("Equalizer",19));
        songName.MaxWidth=148;songName.TextTrimming=W.TextTrimming.CharacterEllipsis;
        Put(song,songName,10);
        Put(song,bar,21,0,14);
        Put(bar,new U.Border{Height=2,Background=Brush("#598990AF")});
        bar.Children.Add(progress);bar.Children.Add(playhead);
        void Seek(MouseEventArgs e){sky.Seek(e.GetPosition(bar).X/bar.Width);RefreshControls();}
        bar.MouseLeftButtonDown+=(_,e)=>{bar.CaptureMouse();Seek(e);e.Handled=true;};
        bar.MouseMove+=(_,e)=>{if(bar.IsMouseCaptured)Seek(e);};
        bar.MouseLeftButtonUp+=(_,e)=>{bar.ReleaseMouseCapture();e.Handled=true;};
        Put(song,clock);
        var player=Put(foot,Line());player.HorizontalAlignment=H.Right;
        soundButton=Put(player,Symbol("开启钢琴  M","VolumeX",()=>{sky.ToggleMute();RefreshControls();}));
        Put(player,volumeBar,1,0,8);
        Put(volumeBar,new U.Border{Height=2,Background=Brush("#8093A5CC")});
        Put(volumeBar,volumeLevel);
        void VolumeAt(MouseEventArgs e){
            sky.Volume=Math.Clamp(e.GetPosition(volumeBar).X/volumeBar.Width,0,1);
            volumeBar.ToolTip="背景音量  "+sky.Volume.ToString("P0");
            RefreshControls();
        }
        volumeBar.MouseLeftButtonDown+=(_,e)=>{volumeBar.CaptureMouse();VolumeAt(e);e.Handled=true;};
        volumeBar.MouseMove+=(_,e)=>{if(volumeBar.IsMouseCaptured)VolumeAt(e);};
        volumeBar.MouseLeftButtonUp+=(_,_)=>volumeBar.ReleaseMouseCapture();
        playButton=Put(player,Symbol("暂停  空格","Pause",()=>{sky.TogglePlay();RefreshControls();}));
        Put(player,Rule(),10,0,11);
        Put(player,KeyButton("纯壁纸  H",Caption("EyeOff","纯壁纸",13),()=>Pure(true),88));
        fullButton=Put(player,Symbol("全屏  F","Maximize",FullScreen),5);
    }
    void RefreshControls(){
        SyncMusic();
        UpdateGreeting(false);
        double at=bar.Width*sky.Fraction;
        progress.Width=at;playhead.Margin=new(at-3,0,0,0);
        clock.Text=sky.HasTimeline?sky.ElapsedLabel:"";
        bar.Visibility=playButton.Visibility=sky.HasTimeline?W.Visibility.Visible:W.Visibility.Collapsed;
        soundButton.Visibility=sky.HasSound?W.Visibility.Visible:W.Visibility.Collapsed;
        volumeBar.Visibility=sky.Muted||!sky.HasSound?W.Visibility.Collapsed:W.Visibility.Visible;
        if(sky.SourceError!=""){songName.Text="素材不可用";songName.ToolTip=sky.SourceError;}
        if(wardrobe.IsVisible&&!savingSkin)UpdateSourceState();
        volumeLevel.Width=sky.Volume*volumeBar.Width;
        playButton.IsEnabled=bar.IsEnabled=sky.HasTimeline;
        soundButton.IsEnabled=sky.HasSound;
        Change(playButton,sky.Playing?"Pause":"Play",sky.Playing?"暂停  空格":"播放  空格");
        Change(soundButton,sky.Muted?"VolumeX":"Volume2",sky.Muted?"开启背景音乐  M":"静音  M");
        Change(fullButton,full?"Minimize":"Maximize",full?"退出全屏  F":"全屏  F");
        static void Change(U.Button b,string icon,string tip){
            if((string)b.Tag==icon)return;
            b.Content=Ico(icon,18,White);b.Tag=icon;b.ToolTip=tip;W.Automation.AutomationProperties.SetName(b,tip);
        }
    }
    void RevealBack(){
        if(exitPure.Visibility!=W.Visibility.Visible||!exitPure.IsHitTestVisible)ShowLayer(exitPure,true,155);
        hideBack.Stop();hideBack.Start();
    }
    void Pure(bool on){
        pure=on;
        ShowLayer(hud,!on,220);
        ShowLayer(strip,!on,220);
        if(on)RevealBack();
        else{hideBack.Stop();ShowLayer(exitPure,false,120);}
    }
}
