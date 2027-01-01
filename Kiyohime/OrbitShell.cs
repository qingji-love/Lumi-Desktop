using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using System.Windows.Input;
using KeyEventArgs=System.Windows.Input.KeyEventArgs;
using System.Windows.Shell;

sealed partial class Nest {
    const string Ice="#D3DAFF", White="#FAFBFF", Dim="#AEB9DC";
    static readonly string[] ToolIds=["startup","popup","unlock"];
    static string ParentPage(string id)=>id switch{"hardware"=>"health","journal"=>"well","repair"=>"aid",_=>null};
    static readonly string[] FileIds=["large","repeat","cache","wechat","move"];
    readonly U.Grid frame=new(){Background=M.Brushes.Transparent,ClipToBounds=true};
    readonly U.Grid desk=new(){Background=Brush("#B30A1022")};
    readonly U.ScrollViewer flowScroll=new(){VerticalScrollBarVisibility=U.ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=U.ScrollBarVisibility.Auto};
    readonly U.Grid workspace=new(){Margin=new(12,56,12,32)};
    readonly U.Grid landing=new(){Background=M.Brushes.Transparent};
    readonly U.Grid hud=new(), strip=new(){Height=54,VerticalAlignment=V.Top};
    readonly NocturneBackdrop sky=new();
    readonly U.TextBlock mood=Type("",12,Dim), crumb=Type("",15,White,true);
    readonly List<string> recent=[];

    bool goingBack, pure, full, home, lights=true;
    string current;
    W.WindowState oldState;
    U.Button prev,brand,maxButton,searchButton;
    U.StackPanel stripRight;
    U.StackPanel stripLeft;
    readonly WindowChrome chrome=new(){CaptionHeight=0,ResizeBorderThickness=new(5),CornerRadius=new(0),GlassFrameThickness=new(0),UseAeroCaptionButtons=false};
    static U.TextBlock Type(string text,double size,string color=White,bool semi=false,string family=null){
        var l=new U.TextBlock{Text=text,FontSize=size,Foreground=Brush(color),FontWeight=semi?W.FontWeights.SemiBold:W.FontWeights.Normal,VerticalAlignment=V.Center};
        if(family!=null)l.FontFamily=new M.FontFamily(family);
        return l;
    }
    static U.StackPanel Line()=>new(){Orientation=U.Orientation.Horizontal,VerticalAlignment=V.Center};
    static T Put<T>(U.Panel parent,T kid,double left=0,double top=0,double right=0,double bottom=0)where T:W.FrameworkElement{
        kid.Margin=new(left,top,right,bottom);parent.Children.Add(kid);return kid;
    }
    static W.FrameworkElement Ico(string icon,double size=18,string color=Ice)=>OrbitIcons.Make(icon,size,Brush(color));
    static U.Border Rule(double h=16)=>new(){Width=1,Height=h,Background=Brush("#45CAD4FF"),VerticalAlignment=V.Center};
    static readonly W.Style QuietButton=(W.Style)W.Markup.XamlReader.Parse("""
    <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
      <Setter Property="Background" Value="Transparent"/><Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Foreground" Value="#F9FAFF"/><Setter Property="Template"><Setter.Value>
      <ControlTemplate TargetType="Button">
        <Grid Background="Transparent">
          <Border CornerRadius="7" Background="{TemplateBinding Background}"/>
          <Border x:Name="glow" CornerRadius="7" BorderThickness="1"/>
          <ContentPresenter VerticalAlignment="Center" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" Margin="{TemplateBinding Padding}"/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="glow" Property="Background" Value="#20CCD6FF"/></Trigger>
          <Trigger Property="IsPressed" Value="True"><Setter TargetName="glow" Property="Background" Value="#40CCDEFF"/></Trigger>
          <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="glow" Property="BorderBrush" Value="#A8C3FF"/></Trigger>
          <Trigger Property="IsEnabled" Value="False"><Setter TargetName="glow" Property="Opacity" Value="0"/><Setter Property="Opacity" Value=".48"/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>
    """);
    static U.Button KeyButton(string tip,W.FrameworkElement content,Action action,double width=36,double height=34){
        var b=new U.Button{Content=content,Width=width,Height=height,ToolTip=tip,HorizontalContentAlignment=H.Center,Style=QuietButton,Padding=new(0)};
        W.Automation.AutomationProperties.SetName(b,tip);
        U.ToolTipService.SetInitialShowDelay(b,470);
        if(action!=null)b.Click+=(_,_)=>action();
        return b;
    }
    static U.Button Symbol(string text,string icon,Action action,double width=36)=>KeyButton(text,Ico(icon,18,White),action,width);
    static U.StackPanel Caption(string img,string caption,double font=14,string color=White){
        var p=Line();Put(p,Ico(img,font+3),0,0,11);Put(p,Type(caption,font,color));return p;
    }
    static U.Button LabelButton(string icon,string text,Action fn,double width,double height=36)=>
        KeyButton(text,Caption(icon,text),fn,width,height);
    static M.LinearGradientBrush Gradient(string a,string b,bool down=false)=>
        new(Brush(a).Color,Brush(b).Color,down?90:0);
    void SetupShell(){
        Title="小龙娘管家 · 银河余音  1.1.1";
        using(var logo=typeof(Nest).Assembly.GetManifestResourceStream("Lumi.dragon.png")){
            var icon=new M.Imaging.BitmapImage();
            icon.BeginInit();icon.StreamSource=logo;icon.CacheOption=M.Imaging.BitmapCacheOption.OnLoad;
            icon.DecodePixelWidth=64;icon.EndInit();icon.Freeze();Icon=icon;
        }
        WindowStartupLocation=W.WindowStartupLocation.CenterScreen;
        WindowStyle=W.WindowStyle.None; ResizeMode=W.ResizeMode.CanResize;
        WindowChrome.SetWindowChrome(this,chrome);
        Background=Brush("#0E1425");UseLayoutRounding=true;
        var area=W.SystemParameters.WorkArea;
        Width=Math.Min(1280,area.Width*.94);
        Height=Math.Min(752,area.Height*.94);
        MinWidth=Math.Min(940,Width);MinHeight=Math.Min(565,Height);
        Content=frame;
        frame.Children.Add(landing);
        BuildHome();
        BuildSectorLayer();
        flowScroll.Resources[typeof(U.Primitives.ScrollBar)]=root.Resources[typeof(U.Primitives.ScrollBar)];
        flowScroll.Content=root;workspace.Children.Add(flowScroll);desk.Children.Add(workspace);frame.Children.Add(desk);
        workspace.SizeChanged+=(_,_)=>FitDesk();

        BuildPassage();
        frame.Children.Add(strip);
        BuildStrip();
        frame.Children.Add(flight);
        frame.Children.Add(sky.EffectsLayer);
        musicPill=KeyButton("背景音乐  M",new U.Grid(),ToggleMusic,116,30);
        musicPill.HorizontalAlignment=H.Right;musicPill.VerticalAlignment=V.Bottom;
        musicPill.Background=Brush("#9E17243E");
        Put(frame,musicPill,0,0,24,9);
        BuildFinder();
        BuildWardrobe();BuildSea();
        frame.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(!home||sectorOpen||!lights||finder.IsVisible||wardrobe.IsVisible||e.OriginalSource is not W.DependencyObject o)return;
            bool button=false;
            for(;o is M.Visual;o=M.VisualTreeHelper.GetParent(o)){
                if(o==bar||o==volumeBar)return;
                if(o is U.Button){button=true;break;}
            }
            if(!Sea)sky.Pulse(e.GetPosition(sky.EffectsLayer),button);
        };
        StateChanged+=(_,_)=>SyncChrome();
        Loaded+=(_,_)=>{RefreshControls();SyncChrome();};
        Closed+=(_,_)=>{ticker.Stop();hideBack.Stop();sky.Close();};
    }
    U.Button musicPill;
    bool? musicMuted;
    void ToggleMusic(){sky.ToggleMute();RefreshControls();}
    void SyncMusic(){
        if(musicPill==null)return;
        musicPill.Visibility=sky.HasSound&&(!home||sectorOpen&&!awake)?W.Visibility.Visible:W.Visibility.Collapsed;
        if(musicMuted==sky.Muted)return;
        musicMuted=sky.Muted;
        musicPill.Content=Caption(sky.Muted?"VolumeX":"Volume2",sky.Muted?"已静音   M":"音乐开   M",12);
        W.Automation.AutomationProperties.SetName(musicPill,sky.Muted?"开启背景音乐":"静音");
    }
    void BuildStrip(){
        strip.MouseLeftButtonDown+=(_,e)=>{
            if(e.Handled||full)return;
            if(e.ClickCount==2){MaxRestore();return;}
            if(e.LeftButton==MouseButtonState.Pressed)DragMove();
        };
        stripLeft=Put(strip,Line());stripLeft.HorizontalAlignment=H.Left;
        var logo=Line();
        var mark=(W.FrameworkElement)W.Markup.XamlReader.Parse("""
        <Viewbox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Width="34" Height="34">
        <Grid Width="44" Height="44"><Ellipse Width="32" Height="32" Stroke="#DFE6FF" StrokeThickness="1.3"/>
        <Ellipse Width="48" Height="14" Stroke="#DFE6FF" StrokeThickness="1.2" RenderTransformOrigin=".5,.5"><Ellipse.RenderTransform><RotateTransform Angle="-40"/></Ellipse.RenderTransform></Ellipse>
        <Path Fill="White" Data="M22,7 Q23,21 34,22 Q23,23 22,37 Q21,23 10,22 Q21,21 22,7"/>
        </Grid></Viewbox>
        """);
        brandMark=Put(logo,mark,0,0,10);
        brandText.MaxWidth=154;brandText.TextTrimming=W.TextTrimming.CharacterEllipsis;
        Put(logo,new U.Viewbox{MaxWidth=105,Stretch=M.Stretch.Uniform,StretchDirection=U.StretchDirection.DownOnly,Child=brandText});
        brand=Put(stripLeft,KeyButton("返回首页",logo,()=>Navigate("home"),149,40));
        prev=Put(stripLeft,Symbol("返回上一级  Alt + ←","ArrowUp",Back),54);
        Put(stripLeft,seal,6,0,10);
        crumb.MaxWidth=224;
        crumb.TextTrimming=W.TextTrimming.CharacterEllipsis;
        Put(stripLeft,crumb);
        var right=stripRight=Put(strip,Line(),0,0,12);right.HorizontalAlignment=H.Right;
        var quick=Line();Put(quick,Ico("Search",15,White));Put(quick,Type("查找功能",13),8);
        Put(quick,Type("Ctrl K",12,Ice,false,"Consolas"),16);
        searchButton=KeyButton("查找功能  Ctrl + K",quick,()=>OpenFinder(false),146,32);
        searchButton.Background=Brush("#30485B82");
        chatButton=Put(right,Symbol("和龙龙聊聊","MessageCircle",Chat));
        Put(right,Symbol("消息与提醒","Bell",()=>OpenFinder(true)));
        skinButton=Put(right,Symbol("换肤与角色","Wardrobe",OpenWardrobe));
        var settingsIcon=Ico("Settings",18,White);
        Put(right,KeyButton("管家设置",settingsIcon,()=>{if(Sea)RequestDress(false);else OpenFrom("general",settingsIcon);}));
        Put(right,Rule(),10,0,10);
        Put(right,Symbol("最小化","Minus",()=>WindowState=W.WindowState.Minimized));
        maxButton=Put(right,Symbol("最大化 / 还原","Square",MaxRestore));
        Put(right,Symbol("关闭窗口，保留桌宠","X",Close));
        strip.Effect=new M.Effects.DropShadowEffect{Opacity=.42,ShadowDepth=1,BlurRadius=6};
    }
    void MaxRestore(){
        if(full){FullScreen();return;}
        WindowState=WindowState==W.WindowState.Maximized?W.WindowState.Normal:W.WindowState.Maximized;
    }
    void SyncChrome(){
        maxButton.Content=Ico(full||WindowState==W.WindowState.Maximized?"Restore":"Square",16,White);
        frame.Margin=!full&&WindowState==W.WindowState.Maximized?new W.Thickness(W.SystemParameters.WindowResizeBorderThickness.Left+4):new W.Thickness(0);
    }
    void FullScreen(){
        if(!full){
            oldState=WindowState;full=true;
            WindowState=W.WindowState.Normal;WindowChrome.SetWindowChrome(this,null);
            ResizeMode=W.ResizeMode.NoResize;WindowState=W.WindowState.Maximized;
        }else{
            full=false;WindowState=W.WindowState.Normal;
            ResizeMode=W.ResizeMode.CanResize;WindowChrome.SetWindowChrome(this,chrome);WindowState=oldState;
        }
        SyncChrome();RefreshControls();
    }
    void Chat(){
        CloseFinder();
        if(full)FullScreen();
        GuardPage.Chat?.Invoke();
    }
    void ShowSurface(string next){
        if(tiding||shore!=Shore.Cover)ResetShore();CloseFinder();
        if(next!="home")LeaveSectorForTool();
        else{
            resumeSector=-1;
            CloseSectors();
        }
        if(pure)Pure(false);
        bool fromHome=home,changed=next!=current;
        var before=current;
        var parent=ParentPage(next);
        current=next;
        home=next=="home";SyncMusic();
        if(!home){
            prev.ToolTip="返回上一级 · "+(parent!=null?LocalLabel(parent):Area(next) is >=0 and <6?(nightSea?"花火扇语":Sea?"晨海扇语":"星轨仪表盘"):(Sea?SeaTitle:"银河首页"))+"   Alt + ←";
            if(full)FullScreen();
            if(IsLoaded&&Entries.Any(t=>t.Id==next)){
                string entry=parent??next;
                if(entry=="categories")entry="files";
                recent.Remove(entry);recent.Insert(0,entry);
                if(recent.Count>3)recent.RemoveAt(3);
            }
        }
        strip.Background=M.Brushes.Transparent;
        strip.Margin=home?new W.Thickness(0,14,12,0):new W.Thickness(0);
        stripLeft.Margin=new(home?40:17,0,0,0);
        var side=home?stripLeft:stripRight;
        if(searchButton.Parent!=side){
            (searchButton.Parent as U.Panel)?.Children.Remove(searchButton);
            searchButton.Margin=new(home?28:0,0,home?0:12,0);
            if(home)side.Children.Add(searchButton);else side.Children.Insert(0,searchButton);
        }
        prev.Visibility=seal.Visibility=crumb.Visibility=home?W.Visibility.Collapsed:W.Visibility.Visible;
        crumb.Text=home?"":Entries.FirstOrDefault(t=>t.Id==next)?.Name??"文件分类";
        if(Area(next)>=0)crumb.Text=modules[Area(next)].Title+"   ›   "+(next=="categories"?"分类整理":LocalLabel(LocalId(next)));
        if(next=="procs")crumb.Text="电脑体检   ›   进程与资源";
        if(parent!=null)crumb.Text=LocalLabel(parent)+"   ›   "+Find(next).Name;
        SampleBackground(next);
        sky.SetActive(true);
        if(home){ticker.Start();RefreshControls();}
        else ticker.Stop();
        TransitionSurface(fromHome,changed,before);
        if(home)resumeSectorTarget=null;
    }
    void Back(){
        if(wardrobe.IsVisible){if(inMarine)SettingsBack();else CancelWardrobe();return;}
        if(finder.Visibility==W.Visibility.Visible){CloseFinder();return;}
        if(sectorOpen){if(awake&&!retracting)Retract();else CloseSectors();return;}
        if(pure){Pure(false);return;}
        if(full){FullScreen();return;}
        if(home)return;
        goingBack=true;
        try{
            if(ParentPage(current) is string parent)Navigate(parent);
            else if(Area(current) is >=0 and <6)ToOrbit();
            else Navigate("home");
        }
        finally{goingBack=false;}
    }
    void ShellKeys(object sender,KeyEventArgs e){
        var key=e.Key==Key.System?e.SystemKey:e.Key;
        if(wardrobe.IsVisible){
            if(key==Key.Escape){if(petStage!=null)ClosePetStage();else if(inMarine)SettingsBack();else CancelWardrobe();e.Handled=true;}
            return;
        }
        if(tiding){if(key==Key.Escape&&!e.IsRepeat)ReturnSea();e.Handled=true;return;}
        if(shore==Shore.Near){
            if(key==Key.Escape&&!e.IsRepeat)ReturnSea();
            else if(!e.IsRepeat&&key is Key.G or Key.Space or Key.Enter)OpenSectors();
            e.Handled=true;return;
        }
        if(key==Key.Escape){
            if(!e.IsRepeat){if(finder.IsVisible||sectorOpen||pure||full||!home)Back();else Close();}
        }else if(marineDesk&&key==Key.H&&Keyboard.Modifiers==ModifierKeys.None&&!finder.IsVisible&&Keyboard.FocusedElement is not (U.Primitives.TextBoxBase or U.PasswordBox or U.ComboBox)){Navigate("home");Pure(true);}
        else if(key==Key.K&&Keyboard.Modifiers==ModifierKeys.Control)OpenFinder(false);
        else if(finder.IsVisible){FinderKeys(e);return;}
        else if(key==Key.Left&&Keyboard.Modifiers==ModifierKeys.Alt)Back();
        else if(key==Key.M&&Keyboard.Modifiers==ModifierKeys.None&&!e.IsRepeat&&
                Keyboard.FocusedElement is not (U.Primitives.TextBoxBase or U.PasswordBox or U.ComboBox)){
            ToggleMusic();
        }
        else if(sectorOpen){
            if(e.IsRepeat&&key is Key.Enter or Key.Space or Key.G){e.Handled=true;return;}
            e.Handled=SectorKey(key);return;
        }
        else if(home&&Keyboard.Modifiers==ModifierKeys.None&&!e.IsRepeat){
            if((key==Key.G||Sea&&key==Key.Space&&Keyboard.FocusedElement is not U.Button)&&!pure)WakePrism();
            else if(key==Key.Enter&&!pure)WakePrism();
            else if(key==Key.H)Pure(!pure);

            else if(key==Key.Space && Keyboard.FocusedElement is not U.Button){sky.TogglePlay();RefreshControls();}
            else if(key==Key.F||key==Key.F11)FullScreen();
            else return;
        }else return;
        e.Handled=true;
    }
}
