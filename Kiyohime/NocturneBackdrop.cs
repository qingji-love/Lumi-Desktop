using System.Diagnostics;
using System.IO;
using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using B=System.Windows.Media.Imaging;

// MediaElement has a manual clock. All controls and callbacks belong to the
// window dispatcher, so the WinForms host doesn't need another message loop.
internal sealed class NocturneBackdrop : U.Grid
{
    sealed class Track(Uri source,bool original=false)
    {
        public readonly Uri Source=source;
        public readonly bool Original=original;
        public readonly U.MediaElement Player=new(){
            LoadedBehavior=U.MediaState.Manual,UnloadedBehavior=U.MediaState.Manual,
            Stretch=M.Stretch.Fill,ScrubbingEnabled=true,IsMuted=true,Opacity=0
        };
        public bool Opened,Running,HasAudio=true;
        public double Pending=-1;
    }

    readonly U.Canvas stage=new(){ClipToBounds=true};
    readonly U.Image poster=new(){Stretch=M.Stretch.Fill};
    readonly SparkLayer lights=new();
    W.Window window;
    Track film,music;
    string backgroundPath,musicPath,backgroundError="",musicError="";
    bool foreground;
    internal bool AudioForeground=>foreground;
    internal event Action AudioFocusLost;
    readonly W.Threading.DispatcherTimer focusCheck=new(){Interval=TimeSpan.FromMilliseconds(140)};
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr handle,out uint process);

    bool active=true,requested=true,closed,muted=true;
    double volume=.42;

    // Music and video loop independently. The seek bar follows the selected
    // music, or the film when using its own soundtrack.
    Track Timeline=>music??film;
    public W.FrameworkElement EffectsLayer=>lights;
    public event Action CoverChanged;
    public M.Brush CoverBrush(){
        if(poster.Source==null || (backgroundPath?.Length>0 && film is {Original:false}))
            return new M.LinearGradientBrush(M.Color.FromRgb(20,36,74),M.Color.FromRgb(57,73,114),20);
        var brush=new M.ImageBrush(poster.Source){Stretch=M.Stretch.UniformToFill};
        if(string.IsNullOrEmpty(backgroundPath)||film?.Original==true)
            brush.Viewbox=new W.Rect(.132,.132,.445,.335);
        return brush;
    }
    public bool HasTimeline=>Timeline!=null;
    internal bool VideoReady=>film?.Opened==true;
    public bool HasSound=>Timeline?.HasAudio==true;
    public string SourceError=>backgroundError+musicError;
    public bool Failed=>!HasTimeline && SourceError.Length>0;
    public bool Playing=>Timeline?.Running==true;
    public bool PlaybackRequested=>requested;
    public void RestorePlayback(bool play,bool silent){
        if(closed)return;
        muted=silent;requested=play;Mix();UpdatePlayback();
    }
    public bool Muted=>muted;
    public double Volume {
        get=>volume;
        set{if(!closed && double.IsFinite(value)){volume=Math.Clamp(value,0,1);Mix();}}
    }
    double Length=>Timeline is {Opened:true} t && t.Player.NaturalDuration.HasTimeSpan ? t.Player.NaturalDuration.TimeSpan.TotalSeconds : 0;
    double Seconds=>Timeline is {Opened:true} t ? Math.Max(0,t.Player.Position.TotalSeconds) : 0;
    public double Fraction {get{var duration=Length;return duration>0 ? Math.Clamp(Seconds/duration,0,1) : 0;}}
    public string ElapsedLabel {
        get{var time=TimeSpan.FromSeconds(Seconds);return time.ToString(time.TotalHours>=1?@"h\:mm\:ss":@"mm\:ss");}
    }

    public NocturneBackdrop()
    {
        ClipToBounds=true;
        IsHitTestVisible=false;
        Background=new M.SolidColorBrush(M.Color.FromRgb(8,13,22));
        Children.Add(stage);
        stage.Children.Add(poster);
        stage.SizeChanged+=(_,_)=>ArrangeMedia();
        focusCheck.Tick+=CheckFocus;
        Loaded+=Attached;
        Unloaded+=Detached;
        IsVisibleChanged+=VisibilityChanged;
    }

    void ArrangeMedia()
    {
        void Cover(W.FrameworkElement target,double w,double h,bool original)
        {
            if(w<=0||h<=0)return;
            var scale=Math.Max(stage.ActualWidth/w,stage.ActualHeight/h);
            target.Width=w*scale;target.Height=h*scale;
            U.Canvas.SetLeft(target,(stage.ActualWidth-target.Width)*(original ? .43:.5));
            U.Canvas.SetTop(target,(stage.ActualHeight-target.Height)*(original ? .16:.5));
        }
        if(poster.Source is B.BitmapSource image)Cover(poster,image.PixelWidth,image.PixelHeight,film?.Original==true);
        if(film is {Opened:true} t)Cover(t.Player,t.Player.NaturalVideoWidth,t.Player.NaturalVideoHeight,t.Original);
    }

    void Attached(object sender,W.RoutedEventArgs args)
    {
        if(closed)return;
        Unhook();
        window=W.Window.GetWindow(this);
        if(window!=null){
            foreground=window.IsActive;
            window.Activated+=WindowActivated;window.Deactivated+=WindowDeactivated;
            window.StateChanged+=State;window.Closed+=WindowClosed;
            window.IsVisibleChanged+=VisibilityChanged;
        }
        UpdatePlayback();
    }
    void Unhook()
    {
        if(window==null)return;
        focusCheck.Stop();foreground=false;
        window.Activated-=WindowActivated;window.Deactivated-=WindowDeactivated;
        window.IsVisibleChanged-=VisibilityChanged;
        window.StateChanged-=State; window.Closed-=WindowClosed; window=null;
    }
    void Detached(object sender,W.RoutedEventArgs args)
    {
        Unhook();
        UpdatePlayback();
    }
    void WindowActivated(object sender,EventArgs args){
        focusCheck.Stop();
        SetForeground(true);
    }
    void WindowDeactivated(object sender,EventArgs args){
        // Windows may briefly report no foreground window while switching popups.
        // Keep checking while a sibling window is active: the main window will
        // not receive another Deactivated when the sibling loses focus.
        if(foreground)focusCheck.Start();
    }
    void CheckFocus(object sender,EventArgs args){
        if(window?.IsActive==true){focusCheck.Stop();return;}
        var handle=GetForegroundWindow();
        if(handle!=IntPtr.Zero && GetWindowThreadProcessId(handle,out var pid)!=0 && pid==Environment.ProcessId)return;
        SetForeground(false);
    }
    internal void SetForeground(bool value){
        if(!value)focusCheck.Stop();
        bool lost=foreground&&!value;
        foreground=value;UpdatePlayback();
        if(lost)AudioFocusLost?.Invoke();
    }
    void State(object sender,EventArgs args){
        if(window?.WindowState==W.WindowState.Minimized)SetForeground(false);
        else if(window?.IsActive==true)SetForeground(true);
        else UpdatePlayback();
    }
    void VisibilityChanged(object sender,W.DependencyPropertyChangedEventArgs args)=>UpdatePlayback();
    void WindowClosed(object sender,EventArgs args)=>Close();
    bool OnScreen=>!closed && active && IsLoaded && IsVisible && window!=null && window.WindowState!=W.WindowState.Minimized;

    static Uri LocalFile(string path)
    {
        if(!Path.IsPathFullyQualified(path) || !Uri.TryCreate(path,UriKind.Absolute,out var uri)
            || !uri.IsFile || uri.IsUnc || !File.Exists(path))throw new IOException("文件不可用");
        return uri;
    }
    static B.BitmapImage LoadImage(string path)
    {
        using var stream=File.OpenRead(path);
        var frame=B.BitmapFrame.Create(stream,B.BitmapCreateOptions.DelayCreation,B.BitmapCacheOption.None);
        int w=frame.PixelWidth,h=frame.PixelHeight;
        if(w<=0||h<=0)throw new InvalidDataException();
        stream.Position=0;
        var image=new B.BitmapImage();
        image.BeginInit();image.CacheOption=B.BitmapCacheOption.OnLoad;
        if(Math.Max(w,h)>4096){
            if(w>=h)image.DecodePixelWidth=4096;
            else image.DecodePixelHeight=4096;
        }
        image.StreamSource=stream;image.EndInit();image.Freeze();
        return image;
    }

    public void SetSources(string backgroundPath,string musicPath)
    {
        if(closed)return;
        if(string.IsNullOrWhiteSpace(backgroundPath))backgroundPath="";
        if(string.IsNullOrWhiteSpace(musicPath))musicPath="";
        if(this.backgroundPath!=backgroundPath || backgroundError.Length>0){
            this.backgroundPath=backgroundPath;
            backgroundError="";
            Release(ref film);
            try{
                if(backgroundPath.Length==0)UseOriginal();
                else{
                    var uri=LocalFile(backgroundPath);
                    switch(Path.GetExtension(backgroundPath).ToLowerInvariant()){
                        case ".png":case ".jpg":case ".jpeg":case ".bmp":
                            poster.Source=LoadImage(backgroundPath);break;
                        case ".mp4":case ".wmv":
                            if(backgroundPath==Path.Combine(KiyohimeRuntime.Root,"Sea","cover.mp4")&&File.Exists(Path.Combine(KiyohimeRuntime.Root,"Sea","still.jpg")))poster.Source=LoadImage(Path.Combine(KiyohimeRuntime.Root,"Sea","still.jpg"));
                            if(backgroundPath==Path.Combine(KiyohimeRuntime.Root,"Sea","night.mp4")&&File.Exists(Path.ChangeExtension(backgroundPath,".jpg")))poster.Source=LoadImage(Path.ChangeExtension(backgroundPath,".jpg"));film=CreateTrack(uri);break;
                        default:throw new InvalidDataException();
                    }
                }
            }catch(Exception error){
                Trace.WriteLine(error.Message);
                backgroundError="自选背景无法打开，已恢复内置壁纸。";
                UseOriginal();
            }
            ArrangeMedia();
            CoverChanged?.Invoke();
        }
        if(this.musicPath!=musicPath || musicError.Length>0){
            this.musicPath=musicPath;
            musicError="";
            Release(ref music);
            if(musicPath.Length>0){
                try{
                    if(Path.GetExtension(musicPath).ToLowerInvariant() is not (".mp3" or ".wav" or ".m4a" or ".wma"))
                        throw new InvalidDataException();
                    music=CreateTrack(LocalFile(musicPath));
                }catch(Exception error){
                    Trace.WriteLine(error.Message);
                    musicError="所选音乐无法打开，已停用独立音乐。";
                }
            }
        }
        Mix();
        UpdatePlayback();
    }

    void UseOriginal()
    {
        poster.Source=null;
        try{poster.Source=LoadImage(Path.Combine(AppContext.BaseDirectory,"Nocturne-VI.png"));}
        catch(Exception error){Trace.WriteLine(error.Message);}
        try{film=CreateTrack(LocalFile(Path.Combine(AppContext.BaseDirectory,"Nocturne-VI.mp4")),true);}
        catch(Exception error){Trace.WriteLine(error.Message);OriginalUnavailable();}
    }
    void OriginalUnavailable()
    {
        backgroundError=poster.Source==null?"内置壁纸不可用，请重新选择背景。":"背景视频无法播放，已使用静态封面。";
    }

    // Each load owns its MediaElement. A queued event from a previous file
    // cannot change the current track, even after several rapid replacements.
    Track CreateTrack(Uri source,bool original=false)
    {
        var t=new Track(source,original);
        var p=t.Player;
        p.Width=p.Height=1;
        p.MediaOpened+=Opened;
        p.MediaFailed+=Failure;
        p.MediaEnded+=Ended;
        stage.Children.Add(p);
        return t;
    }
    Track Current(object sender)=>sender==film?.Player?film:sender==music?.Player?music:null;
    void Release(ref Track target)
    {
        if(target==null)return;
        var p=target.Player;
        target=null;
        p.MediaOpened-=Opened;
        p.MediaFailed-=Failure;
        p.MediaEnded-=Ended;
        try{p.Close();}catch(Exception error){Trace.WriteLine(error.Message);}
        stage.Children.Remove(p);
    }
    bool filmEffects;
    U.MediaElement effectOverlay;
    internal bool CoverAudible=>film?.Player.IsMuted==false && film.Player.HasAudio;
    internal void SetEffects(bool enabled,U.MediaElement overlay){
        filmEffects=enabled;effectOverlay=overlay;Mix();
    }
    double speechGain=1;
    internal void Speaking(bool active){
        if(closed)return;
        speechGain=active?.3:1;
        Mix();
    }
    void Mix()
    {
        if(film!=null){
            film.Player.IsMuted=muted || !film.Opened || (filmEffects ? effectOverlay!=null || !foreground : music!=null);
            film.Player.Volume=volume*speechGain;
        }
        if(effectOverlay!=null){
            effectOverlay.IsMuted=!filmEffects || muted || !foreground || !requested || !OnScreen;
            effectOverlay.Volume=volume*speechGain;
        }
        if(music!=null){
            music.Player.IsMuted=muted || !music.Opened;
            music.Player.Volume=volume*speechGain;
        }
    }
    void UpdatePlayback()
    {
        if(closed)return;
        if(!OnScreen)lights.Stop();
        if(backgroundPath==null){
            if(OnScreen)SetSources("","");
            return;
        }
        Sync(film);Sync(music);Mix();
    }
    void Sync(Track t)
    {
        if(t==null)return;
        try{
            // The original soundtrack shares the film clock. Keep only the
            // selected audio source alive when the wallpaper is hidden.
            bool audibleTrack = t == Timeline && !muted && t.HasAudio;
            bool available = audibleTrack
                ? foreground && IsLoaded && window is {IsVisible:true} && window.WindowState!=W.WindowState.Minimized
                : OnScreen;
            bool play = available && requested;
            if(t.Player.Source==null){
                if(!available)return;
                t.Player.Source=t.Source;
                if(Current(t.Player)!=t)return;
                if(!play){t.Player.Pause();return;}
            }
            if(play==t.Running)return;
            t.Running=play;
            if(play)t.Player.Play();
            else t.Player.Pause();
        }catch(Exception error){Fallback(t,error);}
    }
    void Opened(object sender,W.RoutedEventArgs args)
    {
        var t=Current(sender);
        if(t==null || closed)return;
        try{
            t.HasAudio=t.Player.HasAudio;
            if(t==music ? !t.HasAudio : !t.Player.HasVideo)throw new InvalidDataException();
            t.Opened=true;
            Mix();
            if(t==film){
                ArrangeMedia();
                t.Player.Opacity=1;
                // Keep an existing still visible while the new video opens.
                if(!t.Original)poster.Source=null;
            }
            if(t==Timeline && t.Pending>=0)Seek(t.Pending);
            Sync(t);
        }catch(Exception error){Fallback(t,error);}
    }
    void Ended(object sender,W.RoutedEventArgs args)
    {
        var t=Current(sender);
        if(t==null || closed)return;
        try{
            t.Player.Position=TimeSpan.Zero;
            t.Running=false;
            Sync(t);
        }catch(Exception error){Fallback(t,error);}
    }
    void Failure(object sender,W.ExceptionRoutedEventArgs args)=>Fallback(Current(sender),args.ErrorException);
    void Fallback(Track t,Exception error)
    {
        if(t==null || closed || Current(t.Player)!=t)return;
        Trace.WriteLine(error?.Message);
        if(t==music){
            Release(ref music);
            musicError="所选音乐无法播放，已停用独立音乐。";
        }else{
            Release(ref film);
            if(t.Original)OriginalUnavailable();
            else{
                backgroundError="自选视频无法播放，已恢复内置壁纸。";
                UseOriginal();
            }
            ArrangeMedia();
        }
        Mix();
        UpdatePlayback();
    }
    public void SetActive(bool active)
    {
        this.active=active;
        UpdatePlayback();
    }
    public void TogglePlay()
    {
        if(closed||!HasTimeline)return;
        requested=!requested;
        UpdatePlayback();
    }
    public void ToggleMute()
    {
        if(closed||!HasSound)return;
        muted=!muted;
        Mix();UpdatePlayback();
    }
    public void Seek(double fraction)
    {
        var t=Timeline;
        if(closed||t==null||!double.IsFinite(fraction))return;
        t.Pending=Math.Clamp(fraction,0,1);
        var duration=Length;
        if(duration<=0)return;
        try{
            t.Player.Position=TimeSpan.FromSeconds(Math.Min(t.Pending*duration,Math.Max(0,duration-.02)));
            t.Pending=-1;
        }catch(Exception error){Trace.WriteLine(error.Message);}
    }
    public void Close()
    {
        if(closed)return;
        closed=true;
        Unhook();
        Loaded-=Attached;
        Unloaded-=Detached;
        IsVisibleChanged-=VisibilityChanged;
        lights.Stop();
        Release(ref music);
        Release(ref film);
        poster.Source=null;
    }

    // The host places this separate, input-transparent element above its HUD.
    public void Pulse(W.Point localPoint,bool isButton)
    {
        if(OnScreen)lights.Add(localPoint,isButton);
    }

    sealed class SparkLayer : W.FrameworkElement
    {
        readonly record struct Dot(double Angle,double Reach,double Delay,double Size);
        sealed record Flash(W.Point At,long Start,double Duration,double Scale,double Strength,
            double Tilt,bool Sky,bool Warm,bool Quiet,bool Button,Dot[] Dots);
        readonly List<Flash> flashes=new(5);
        long last;
        static readonly M.Brush cool=Halo(false),warm=Halo(true);
        static readonly M.Pen rim=Ring(1.18),mist=Ring(4.5);
        static readonly M.Pen glint=Shine();
        static M.Color Tint(uint argb)=>M.Color.FromArgb((byte)(argb>>24),(byte)(argb>>16),(byte)(argb>>8),(byte)argb);
        static M.Brush Halo(bool amber)
        {
            var b=new M.RadialGradientBrush();
            b.GradientStops.Add(new(Tint(0xfffffaff),0));
            b.GradientStops.Add(new(Tint(amber?0xffffdecf:0xffe6eaff),.09));
            b.GradientStops.Add(new(Tint(amber?0x7fffc0a5u:0x84bccbffu),.33));
            b.GradientStops.Add(new(Tint(0x26a495ff),.68));
            b.GradientStops.Add(new(Tint(0x009795ff),1));
            b.Freeze();return b;
        }
        static M.Pen Ring(double width)
        {
            var b=new M.LinearGradientBrush{StartPoint=new(0,.5),EndPoint=new(1,.5)};
            b.GradientStops.Add(new(Tint(0x35a4bbff),0));
            b.GradientStops.Add(new(Tint(0xbcc5ceff),.33));
            b.GradientStops.Add(new(Tint(0xfff3f5ff),.63));
            b.GradientStops.Add(new(Tint(0x38bdadff),1));
            var pen=new M.Pen(b,width);pen.Freeze();return pen;
        }
        static M.Pen Shine()
        {
            var pen=new M.Pen(M.Brushes.White,1.18);pen.Freeze();return pen;
        }

        public SparkLayer()
        {
            ClipToBounds=true;
            IsHitTestVisible=false;
            Focusable=false;
            Unloaded+=(_,_)=>Stop();
            IsVisibleChanged+=(_,_)=>{if(!IsVisible)Stop();};
        }
        public void Add(W.Point p,bool ui)
        {
            double w=ActualWidth,h=ActualHeight;
            if(!IsLoaded || !IsVisible || w<=0 || h<=0 || !double.IsFinite(p.X) || !double.IsFinite(p.Y))return;
            long now=Stopwatch.GetTimestamp();
            if(last!=0&&Stopwatch.GetElapsedTime(last,now).TotalMilliseconds<58)return;
            last=now;
            var cover=Math.Max(w/16,h/9);
            var x=(p.X-(w-16*cover)*.43)/(16*cover);
            var y=(p.Y-(h-9*cover)*.16)/(9*cover);
            bool sky=!ui && y<.24+.17*(1-Math.Min(1,Math.Abs(x-.69)*3));
            bool face=!ui && Math.Pow((x-.445)/.095,2)+Math.Pow((y-.296)/.162,2)<1;
            bool amber=x>.71&&x<.89&&y>.34&&y<.51;
            bool quiet=!W.SystemParameters.ClientAreaAnimation;
            var scale=Math.Clamp(Math.Min(h/850,w/1120),.79,1.48)*(ui ? .68:face ? .64:1);
            var power=(ui ? .84:face ? .64:1)/(1+flashes.Count*.22);
            var duration=quiet?245:ui?680:sky?1230:1100;
            var rng=System.Random.Shared;
            var angle=-.53+rng.NextDouble()*.15;
            var dots=new Dot[quiet?0:ui?3:sky?7:5];
            for(int i=0;i<dots.Length;i++)dots[i]=new(i*2.4+angle+rng.NextDouble()*.5,
                24+rng.NextDouble()*48,rng.NextDouble()*.18,1+rng.NextDouble()*.75);
            if(flashes.Count==5)flashes.RemoveAt(0);
            if(flashes.Count==0)M.CompositionTarget.Rendering+=Tick;
            flashes.Add(new(p,now,duration,scale,power,angle,sky,amber,quiet,ui,dots));
            InvalidateVisual();
        }
        public void Stop()
        {
            if(flashes.Count==0)return;
            M.CompositionTarget.Rendering-=Tick;
            flashes.Clear();
            InvalidateVisual();
        }
        void Tick(object sender,EventArgs args)
        {
            var stamp=Stopwatch.GetTimestamp();
            for(int i=flashes.Count-1;i>=0;i--)
                if(Stopwatch.GetElapsedTime(flashes[i].Start,stamp).TotalMilliseconds>=flashes[i].Duration)
                    flashes.RemoveAt(i);
            if(flashes.Count==0)M.CompositionTarget.Rendering-=Tick;
            InvalidateVisual();
        }
        static void Glow(M.DrawingContext c,M.Brush brush,W.Point p,double radius,double intensity)
        {
            c.PushOpacity(Math.Clamp(intensity,0,1));
            c.DrawEllipse(brush,null,p,radius,radius);
            c.Pop();
        }
        static void Star(M.DrawingContext c,W.Point p,double span,double intensity,double tilt)
        {
            if(span<.35 || intensity<=0)return;
            var core=Math.Min(1.38,span*.2);
            double a=Math.Cos(tilt),b=Math.Sin(tilt);
            W.Point At(double x,double y)=>new(p.X+x*a-y*b,p.Y+x*b+y*a);
            var star=new M.StreamGeometry();
            using(var g=star.Open()){
                g.BeginFigure(At(span,0),true,true);
                for(int i=0;i<4;i++){
                    g.LineTo(At(2*core,.46*core),true,false);
                    g.QuadraticBezierTo(At(.63*core,.63*core),At(.46*core,2*core),true,false);
                    g.LineTo(At(0,i%2==0?span*.72:span),true,false);
                    (a,b)=(-b,a);
                }
            }
            star.Freeze();
            c.PushOpacity(Math.Clamp(intensity,0,1));c.DrawGeometry(M.Brushes.White,null,star);c.Pop();
        }
        static void Ripple(M.DrawingContext c,double t,double radius,double ratio,double strength)
        {
            if(t<=0||t>=1)return;
            double r=radius*(1-Math.Pow(1-t,3))+2;
            double alpha=strength*Math.Pow(1-t,1.55)*Math.Min(1,t*22);
            c.PushTransform(new M.ScaleTransform(1,ratio));
            c.PushOpacity(alpha*.28);c.DrawEllipse(null,mist,new W.Point(),r,r);c.Pop();
            c.PushOpacity(alpha);c.DrawEllipse(null,rim,new W.Point(),r,r);c.Pop();
            double a=-1.68+t*.7;
            W.Point P(double d)=>new(r*Math.Cos(d),r*Math.Sin(d));
            var crest=new M.StreamGeometry();
            using(var g=crest.Open()){
                g.BeginFigure(P(a),false,false);
                g.ArcTo(P(a+.26),new W.Size(r,r),0,false,M.SweepDirection.Clockwise,true,false);
            }
            crest.Freeze();
            c.PushOpacity(alpha*.8);c.DrawGeometry(null,glint,crest);c.Pop();
            c.Pop();
        }
        protected override void OnRender(M.DrawingContext c)
        {
            var now=Stopwatch.GetTimestamp();
            foreach(var f in flashes){
                double t=Math.Clamp(Stopwatch.GetElapsedTime(f.Start,now).TotalMilliseconds/f.Duration,0,1);
                var brush=f.Warm?warm:cool;
                c.PushTransform(new M.TranslateTransform(f.At.X,f.At.Y));
                c.PushTransform(new M.ScaleTransform(f.Scale,f.Scale));
                c.PushOpacity(f.Strength);
                double peak=f.Quiet?1-t:Math.Exp(-4.1*t)*(.58+.62*Math.Min(1,t*17));
                Glow(c,brush,new(),f.Quiet?24:42+52*t,peak*.85);
                Glow(c,brush,new(),11,peak);
                Star(c,new(),(f.Sky?43:25)*peak,1.5*peak,f.Tilt);
                if(!f.Quiet){
                    Ripple(c,t*1.12,f.Sky?51:81,f.Sky ? .94:.61,f.Sky ? .42:.78);
                    if(!f.Sky&&!f.Button)Ripple(c,(t-.12)*1.24,59,.61,.35);
                    foreach(var d in f.Dots){
                        double u=Math.Clamp((t-d.Delay)/(1-d.Delay),0,1);
                        if(u<=0)continue;
                        var opacity=Math.Pow(Math.Max(0,Math.Sin(Math.PI*u)),.7);
                        var r=d.Reach*(1-Math.Pow(1-u,3));
                        var p=new W.Point(Math.Cos(d.Angle)*(6+r),Math.Sin(d.Angle)*r*(f.Sky ? .85:.52)-14*u);
                        Glow(c,brush,p,5*d.Size,.4*opacity);
                        Star(c,p,d.Size*(f.Sky?4.7:3.5)*opacity,opacity,f.Tilt+u*.15);
                    }
                }
                c.Pop();c.Pop();c.Pop();
            }
        }
    }
}

