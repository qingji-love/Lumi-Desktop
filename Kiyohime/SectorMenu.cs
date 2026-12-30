using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using A=System.Windows.Media.Animation;
using System.Windows.Input;
using static System.Math;

sealed partial class Nest {
    sealed record Sector(string Id,string Name,string Label,double Bearing);
    static readonly Sector[] sectors=[
        new("health","电脑体检","HEALTH",310),new("files","文件助手","FILES",270),new("tools","系统工具","TOOLS",230),
        new("guard","安全守护","GUARD",50),new("aid","网络急救","NETWORK",90),new("market","软件商店","STORE",130)
    ];
    const string Signal="#D1D5FF";
    readonly U.Grid sectorLayer=new(){Visibility=W.Visibility.Collapsed,Focusable=true,ClipToBounds=true,UseLayoutRounding=false};
    U.Button sectorLauncher,coreButton;
    readonly List<U.Button> bladeButtons=[];
    bool sectorOpen,sectorReady,committing;
    int sectorIndex=-1,resumeSector=-1;
    W.Point? resumeSectorTarget;
    string currentSectorId=>sectors[sectorIndex].Id;
    static readonly U.ControlTemplate BareButton=(U.ControlTemplate)W.Markup.XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
          <Grid Background="Transparent"><ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Grid>
        </ControlTemplate>
        """);
    readonly U.Image still=new(){Stretch=M.Stretch.UniformToFill,IsHitTestVisible=false};
    readonly U.Grid optics=new(){Width=1200,Height=700,RenderTransformOrigin=new(.5,.5)};
    readonly U.Canvas wheel=new(){Width=1200,Height=700};
    readonly U.Grid display=new();
    readonly SiderealDial dials=new(){Width=1200,Height=700,IsHitTestVisible=false};
    readonly FacetLight facets=new(){Width=1200,Height=700,IsHitTestVisible=false};
    readonly U.Canvas lightField=new(){Width=1280,Height=720};
    readonly StarPulse pulse=new();
    U.Viewbox shimmer;
    double idlePosition;
    bool renderingOrbit;
    TimeSpan lastFrame;
    double glide;
    void StartOrbit(){
        if(renderingOrbit)return;
        renderingOrbit=true;
        M.CompositionTarget.Rendering+=RenderOrbit;
    }
    void StopOrbit(){
        renderingOrbit=false;
        M.CompositionTarget.Rendering-=RenderOrbit;
        Spline(orbitFog,OpacityProperty,orbitFog.Opacity,0);
    }
    void RenderOrbit(object sender,EventArgs e){
        var time=((M.RenderingEventArgs)e).RenderingTime;
        if(time==lastFrame)return;
        lastFrame=time;TickOrbit();
    }
    static readonly M.Effects.BlurEffect[] haze=[null,new(){Radius=.5},new(){Radius=1},new(){Radius=1.5}];
    readonly List<U.Image> glass=[];
    static readonly double[] longitude=[-2.13,PI,2.13,-1.01,0,1.01];

    readonly double[] raised=new double[6];
    M.ImageSource calm,active,poster;
    bool awake,playing;
    int serial,hover=-1;
    double angle,pull,elapsed;
    long lastTick;
    static long MotionTime=>System.Diagnostics.Stopwatch.GetTimestamp();
    void BuildSectorLayer(){
        frame.Children.Add(sectorLayer);
        sectorLayer.Background=Brush("#080D20");
        KeyboardNavigation.SetTabNavigation(sectorLayer,KeyboardNavigationMode.Cycle);
        Put(sectorLayer,still);
        Put(sectorLayer,display);
        display.Background=Gradient("#70101E31","#A5091324",true);
        optics.Children.Add(wheel);
        Put(display,new U.Viewbox{Child=optics,Stretch=M.Stretch.Uniform});
        var caption=Put(display,Line(),32,26);caption.HorizontalAlignment=H.Left;caption.VerticalAlignment=V.Top;
        Put(caption,Ico("LayoutGrid",18));Put(caption,Type("星轨仪表盘",18,White,true),12);Put(caption,Type("S I D E R E A L",11,Ice),16);
        var help=Put(display,Type("滚轮切换     1 – 6  进入     Esc  返回",13,Ice),30,0,0,24);
        help.VerticalAlignment=V.Bottom;help.HorizontalAlignment=H.Left;
        var right=Put(sectorLayer,Line(),0,20,26);right.VerticalAlignment=V.Top;right.HorizontalAlignment=H.Right;
        Put(right,KeyButton("查找功能  Ctrl + K",Type("全部功能",14),()=>OpenFinder(false),94,38));
        Put(right,Symbol("返回  Esc","X",Back));
        shimmer=Put(sectorLayer,new U.Viewbox{Child=lightField,Stretch=M.Stretch.UniformToFill,Visibility=W.Visibility.Collapsed});
        lightField.Children.Add(pulse);
        coreButton=KeyButton("展开仪表盘",new U.Grid(),OpenSectors,156,132);
        coreButton.Template=BareButton;coreButton.ToolTip=null;coreButton.Cursor=System.Windows.Input.Cursors.Hand;
        coreButton.FocusVisualStyle=null;lightField.Children.Add(coreButton);
        sectorLayer.MouseLeftButtonUp+=(_,e)=>{
            if(!sectorOpen||committing||finder.IsVisible||e.Handled)return;
            if(Sea&&FanHit(e.GetPosition(fanCanvas))>=0){SelectSector(FanHit(e.GetPosition(fanCanvas)));CommitSector();}else if(awake){if(playing)OpenSectors();}else CloseSectors();e.Handled=true;
        };
        sectorLayer.MouseRightButtonUp+=(_,e)=>{Back();e.Handled=true;};
        sectorLayer.PreviewMouseWheel+=(_,e)=>{if(!awake)CycleSector(e.Delta<0?1:-1);e.Handled=true;};
        
        Closed+=(_,_)=>{serial++;StopOrbit();};
    }
    void PrepareSectors(){
        if(sectorReady)return;
        sectorReady=true;
        var path=System.IO.Path.Combine(AppContext.BaseDirectory,"Prism.jpg");
        if(File.Exists(path))poster=new M.Imaging.BitmapImage(new Uri(path));
        calm=PrismGlass.Medal(false);active=PrismGlass.Medal(true);
        wheel.Children.Add(dials);
        wheel.Children.Add(new U.Image{Width=1200,Height=700,Source=PrismGlass.Orbit(),IsHitTestVisible=false});
        wheel.Children.Add(facets);
        for(int i=0;i<6;i++){
            int k=i;var item=sectors[i];
            var token=new U.Grid{Width=220,Height=196,RenderTransformOrigin=new(.5,.34)};
            
            var face=Put(token,new U.Image{Width=220,Height=170,VerticalAlignment=V.Top,Source=calm});glass.Add(face);
            var ico=Put(token,Ico(Find(item.Id).Icon,54,White),0,37);ico.VerticalAlignment=V.Top;
            ico.RenderTransform=new M.ScaleTransform(1,.75);ico.RenderTransformOrigin=new(.5,.5);
            var title=Put(token,Type(item.Name,17,White,true),0,122);title.VerticalAlignment=V.Top;title.HorizontalAlignment=H.Center;
            title.Effect=new M.Effects.DropShadowEffect{ShadowDepth=1,BlurRadius=6};
            var b=KeyButton(item.Name,token,Click,220,196);
            b.RenderTransform=new M.MatrixTransform();b.ToolTip=null;b.Template=BareButton;b.RenderTransformOrigin=new(.5,.34);
            b.MouseEnter+=(_,_)=>{if(!committing){hover=k;dials.Restart();if(Abs(glide)<.01)SelectSector(k);}};
            b.MouseLeave+=(_,_)=>{if(hover==k)hover=-1;};
            b.GotKeyboardFocus+=(_,_)=>SelectSector(k);
            wheel.Children.Add(b);bladeButtons.Add(b);
            void Click(){if(!committing){SelectSector(k);CommitSector();}}
        }
    }
    void TickOrbit(){
        var now=MotionTime;
        double dt=Clamp(System.Diagnostics.Stopwatch.GetElapsedTime(lastTick,now).TotalSeconds,0,.1);lastTick=now;
        if(!sectorOpen||finder.IsVisible||WindowState==W.WindowState.Minimized)return;
        if(Sea){TickFan(dt);return;}
        if(awake){if(!playing&&AnimateShell)pulse.Step(dt,coreButton.IsMouseOver||coreButton.IsKeyboardFocused);return;}
        elapsed+=dt;MoveLens(dt);
        if(AnimateShell&&!committing){
            if(Abs(glide)>.0001){
                double step=glide*(1-Exp(-6.32*dt));angle+=step;glide-=step;
            }else if(hover<0&&!bladeButtons.Any(b=>b.IsKeyboardFocused))angle+=dt*(appearance.Theme?.OrbitSpeed??3.3)*PI/180;
        }
        if(AnimateShell){
            facets.Step(elapsed);
            dials.Step(elapsed,sectorIndex,sectors[sectorIndex].Label+" · "+sectors[sectorIndex].Name);
        }
        const double tilt=64*PI/180, lens=900, radius=428;
        double depth=radius*Sin(tilt)/lens;
        for(int i=0;i<6;i++){
            bool focus=i==sectorIndex;
            double a=angle+longitude[i];
            double perspective=1/(1-depth*Sin(a));
            double z=(Sin(a)-depth)*perspective;
            raised[i]+=((focus?1:0)-raised[i])*(AnimateShell?Min(1,dt*10):1);
            double lift=raised[i],outward=focus?pull:0;
            double x=600+radius*Sqrt(1-depth*depth)*Cos(a)*perspective*(1+outward*.081);
            double y=311+radius*Cos(tilt)/(1-depth*depth)*z-12*lift-outward*(23+z*62);
            y=Clamp(y,88,535);
            var b=bladeButtons[i];var size=.955+.195*z+.028*lift+.68*outward;
            double far=Clamp((-z-.38)/.52,0,1);
            b.Opacity=(1-.19*far)*(focus?1-pull:1-.79*pull);b.IsHitTestVisible=!committing;
            int blur=(int)Round(far*3);
            if(glass[i].Effect!=haze[blur])glass[i].Effect=haze[blur];
            ((M.MatrixTransform)b.RenderTransform).Matrix=new M.Matrix(size,0,0,size,x-110,y-66);U.Panel.SetZIndex(b,focus?20:z>0?10:1);
            glass[i].Source=focus?active:calm;
        }
    }
    void BeginOrbit(bool intro){
        PrepareSectors();SeaStart();serial++;awake=intro;retracting=false;
        still.Effect=null;
        if(intro)still.Source=null;
        sectorOpen=true;committing=false;pull=0;hover=-1;
        ShowLayer(sectorLayer,true,intro?200:55);ShowLayer(strip,false,intro?150:0);ShowLayer(hud,false,intro?170:0);
        display.Visibility=intro?W.Visibility.Collapsed:W.Visibility.Visible;
        shimmer.Visibility=W.Visibility.Collapsed;
        sectorLayer.Background=intro?Brush("#080D20"):M.Brushes.Transparent;
        Spline(orbitFog,OpacityProperty,orbitFog.Opacity,intro||Sea?0:1);
        sky.SetActive(!intro);SyncMusic();ticker.Stop();sectorLayer.Focus();
        if(!intro){
            playing=false;still.Source=null;glide=0;lastTick=MotionTime;
            SelectSector(Max(0,sectorIndex));dials.Restart();TickOrbit();if(!Sea)FocusLens();StartOrbit();
        }
    }
    readonly List<(long Offset,int Count)> handFrames=new();
    int handFrame;
    bool retracting;
    async void Retract(){
        if(!AnimateShell||handFrame<1){CloseSectors();return;}
        int id=++serial,top=handFrame;
        retracting=true;playing=false;StopOrbit();
        ShowLayer(shimmer,false,135);
        var clock=System.Diagnostics.Stopwatch.StartNew();
        try{
            using var input=new BinaryReader(File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory,"Prism.cel")));
            double Due(int i){
                double p=(top-i)/(double)top;
                return top*1000d/29*(.86*p+.14*p*p*p*p);
            }
            for(int i=top-1;i>=0&&serial==id;i--){
                if(i>0&&Due(i-1)<clock.Elapsed.TotalMilliseconds)continue;
                var frame=handFrames[i];
                input.BaseStream.Position=frame.Offset;
                var bytes=input.ReadBytes(frame.Count);
                var image=await Task.Run(()=>DecodePrism(bytes));
                if(id!=serial)return;
                still.Source=image;handFrame=i;
                await Task.Delay(Max(1,(int)(Due(i)-clock.Elapsed.TotalMilliseconds)));
            }
        }catch(Exception ex) when(ex is IOException or NotSupportedException or ArgumentException or UnauthorizedAccessException){}
        if(id==serial)CloseSectors();
    }
    async void WakePrism(){
        if(!home||sectorOpen||pure||finder.IsVisible||wardrobe.IsVisible)return;
        if(Sea&&AnimateShell){if(shore==Shore.Near&&!tiding)OpenSectors();else StartTide();return;}
        if(!AnimateShell||!string.IsNullOrEmpty(appearance.Background)){OpenSectors();return;}
        handFrames.Clear();handFrame=-1;BeginOrbit(true);int id=serial;playing=true;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        try{
            using var input=new BinaryReader(File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory,"Prism.cel")));
            int index=0;
            while(id==serial&&input.BaseStream.Position<input.BaseStream.Length){
                int len=input.ReadInt32();if(len<1||len>3000000)break;
                handFrames.Add((input.BaseStream.Position,len));
                var bytes=input.ReadBytes(len);
                if(++index<watch.Elapsed.TotalSeconds*30)continue;
                var img=await Task.Run(()=>DecodePrism(bytes));
                if(id!=serial)return;
                still.Source=img;handFrame=index-1;
                await Task.Delay(Max(1,(int)(index*1000d/30-watch.Elapsed.TotalMilliseconds)));
            }
        }catch(IOException){}catch(NotSupportedException){}catch(ArgumentException){}catch(UnauthorizedAccessException){}
        if(id!=serial)return;
        if(poster==null){OpenSectors();return;}
        still.Source=poster;playing=false;PositionStone(1);
        shimmer.Visibility=W.Visibility.Visible;shimmer.IsHitTestVisible=true;Fade(shimmer);
        lastTick=MotionTime;StartOrbit();
        try{await HoldStar(id);}catch(IOException){}catch(NotSupportedException){}catch(ArgumentException){} 
    }
    void PositionStone(double t){
        idlePosition=t;
        double x=745-15*t,y=358+14*Sin(t*PI*1.21)-2*t;
        U.Canvas.SetLeft(pulse,x-180);U.Canvas.SetTop(pulse,y-170);
        U.Canvas.SetLeft(coreButton,x-78);U.Canvas.SetTop(coreButton,y-66);
    }
    async Task HoldStar(int id){
        using var resource=typeof(Nest).Assembly.GetManifestResourceStream("Lumi.StarIdle");
        if(resource==null)return;
        using var reader=new BinaryReader(resource);
        var frames=new List<byte[]>();
        while(resource.Position<resource.Length)frames.Add(reader.ReadBytes(reader.ReadInt32()));
        if(frames.Count<2)return;
        double phase=0;int previous=-1;
        long last=Environment.TickCount64;
        while(serial==id){
            long now=Environment.TickCount64;
            if(!AnimateShell||finder.IsVisible){
                await Task.Delay(150);last=Environment.TickCount64;continue;
            }
            phase+=Min(80,now-last)*.00081;last=now;
            double t=.5+.5*Cos(phase);
            int index=(int)Round((frames.Count-1)*t);
            if(index!=previous){
                previous=index;
                var bitmap=await Task.Run(()=>DecodePrism(frames[index]));
                if(serial!=id)return;
                still.Source=bitmap;PositionStone(t);
            }
            await Task.Delay(21);
        }
    }
    static M.Imaging.BitmapFrame DecodePrism(byte[] bytes){
        using var stream=new MemoryStream(bytes);
        var image=M.Imaging.BitmapFrame.Create(stream,M.Imaging.BitmapCreateOptions.None,M.Imaging.BitmapCacheOption.OnLoad);
        image.Freeze();return image;
    }
    internal void OpenSectors(){
        if(!home||sectorOpen&&!awake||wardrobe.IsVisible||finder.IsVisible)return;
        if(pure)Pure(false);
        if(Sea){nearHit.Visibility=W.Visibility.Collapsed;shore=Shore.Fan;SetNearZoom(DawnPass?1.485:1);if(HasFilm&&AnimateShell&&bloom==null)StartMenuFilm(true);}
        BeginOrbit(false);
    }
    void CloseSectors(){
        if(!sectorOpen)return;
        bool folding=Sea&&shore==Shore.Fan&&AnimateShell;
        if(folding){foldFrom=Min(.86,FanAge);foldAt=NowSea;}
        serial++;sectorOpen=false;SyncMusic();StopOrbit();retracting=committing=awake=playing=false;
        ShowLayer(sectorLayer,false,folding?520:180);if(!DawnPass&&shore==Shore.Fan&&AnimateShell)FoldToNear();else if(Sea&&shore==Shore.Fan)ReturnSea();else{ShowLayer(hud,true,220);ShowLayer(strip,true,180);}
        sky.SetActive(true);ticker.Start();hud.Focusable=true;hud.Focus();
    }
    void SelectSector(int next,bool opening=false){if(!committing)sectorIndex=next;}
    async void CommitSector(){
        if(!sectorOpen||committing||awake||finder.IsVisible)return;
        committing=true;int id=serial;
        if(AnimateShell){
            var watch=System.Diagnostics.Stopwatch.StartNew();
            while(watch.ElapsedMilliseconds<365){
                if(id!=serial)return;
                pull=Smooth(watch.ElapsedMilliseconds/365d);await Task.Delay(15);
            }
        }
        if(id!=serial)return;
        EnterTool(currentSectorId,Sea?SeaPoint():CenterOf(bladeButtons[sectorIndex]));
    }
    void LeaveSectorForTool(){
        if(!sectorOpen)return;
        serial++;StopOrbit();retracting=committing=awake=playing=false;
        resumeSector=sectorIndex;sectorOpen=false;sectorLayer.IsHitTestVisible=false;
        resumeSectorTarget=sectorIndex>=0?(Sea?SeaPoint():CenterOf(bladeButtons[sectorIndex])):null;
        ShowLayer(strip,true,170);
    }
    void CycleSector(int step){
        if(committing)return;
        if(!Sea&&AnimateShell)glide=Clamp(glide-step*PI/3,-2*PI,2*PI);
        int[] order=[0,3,4,5,2,1];
        SelectSector(order[(Array.IndexOf(order,sectorIndex)+step+6)%6]);
    }
    bool SectorKey(Key key){
        if(key>=Key.D1&&key<=Key.D6){if(awake)OpenSectors();SelectSector(Sea?seaOrder[key-Key.D1]:key-Key.D1);CommitSector();return true;}
        if(awake){if(key is Key.G or Key.Enter or Key.Space)OpenSectors();else return false;return true;}
        switch(key){
            case Key.Left:case Key.Up:CycleSector(-1);break;
            case Key.Right:case Key.Down:CycleSector(1);break;
            case Key.Enter:case Key.Space:
                if(Keyboard.FocusedElement is U.Button b&&!bladeButtons.Contains(b))return false;
                CommitSector();break;
            case Key.G:CloseSectors();break;
            default:return false;
        }
        return true;
    }
}
