using System.Diagnostics;
using System.Drawing.Imaging;
using W=System.Windows;
using U=System.Windows.Controls;
using B=System.Windows.Media.Imaging;
using M=System.Windows.Media;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;

sealed partial class Nest {
    U.Border petStage;
    ActionDemo samplePet;
    void ClosePetStage(){
        if(petStage!=null)wardrobe.Children.Remove(petStage);
        samplePet?.Dispose();samplePet=null;petStage=null;
    }
    void TogglePetStage(){
        if(petStage!=null){ClosePetStage();return;}
        var current=editing.Current;
        try{
            var body=new U.StackPanel();
            petStage=Put(wardrobe,new U.Border{
                Width=400,VerticalAlignment=V.Center,HorizontalAlignment=H.Right,
                Background=Gradient("#FA1C2B4A","#FA10192F",true),BorderThickness=new(1),
                BorderBrush=Brush("#686F87B3"),CornerRadius=new(18),Padding=new(18,13,18,16),Child=body
            },0,0,466);
            var head=Put(body,new U.Grid());
            var name=Put(head,Type(current.Name+"  ·  动作预览",17,White,true));
            name.TextTrimming=W.TextTrimming.CharacterEllipsis;name.Margin=new(3,0,44,0);
            Put(head,Symbol("关闭预览","X",ClosePetStage)).HorizontalAlignment=H.Right;
            var display=Put(body,new U.Image{Width=258,Height=258,Cursor=System.Windows.Input.Cursors.Hand});
            var status=Put(body,Type("待机",13,Ice,true),0,0,0,8);status.HorizontalAlignment=H.Center;
            var actions=new U.Primitives.UniformGrid{Columns=3};
            Put(body,new U.ScrollViewer{Content=actions,MaxHeight=153,VerticalScrollBarVisibility=U.ScrollBarVisibility.Auto});
            samplePet=new ActionDemo(current,display);
            U.Button selected=null;
            void Choice(string label,int mode,string clip=null){
                U.Button button=null;
                void Run(){
                    if(selected!=null)selected.Background=M.Brushes.Transparent;
                    selected=button;selected.Background=Brush("#463E75C9");
                    status.Text=label;samplePet.Play(mode,clip);
                }
                var caption=Type(label,13,Ice);
                caption.TextTrimming=W.TextTrimming.CharacterEllipsis;caption.MaxWidth=93;
                button=Put(actions,KeyButton(label,caption,Run,110,33),0,2);
                button.Tag=mode;
                if(clip==null?mode==0:clip.Equals("idle",StringComparison.OrdinalIgnoreCase))Run();
                if(mode==-1)display.MouseLeftButtonDown+=(_,e)=>{Run();e.Handled=true;};
            }
            if(samplePet.Labels!=null){
                foreach(var (key,label) in samplePet.Labels)Choice(label,0,key);
            }else{
            Choice("待机",0);Choice("摸摸头",-1);Choice("拎起来",-2);
            if(!current.IsImage)Choice("打个盹",-3);
            foreach(Act mode in Enum.GetValues<Act>().Skip(1)){
                int i=(int)mode;
                if((samplePet.Allowed&(1<<i))!=0)Choice(current.ActionNames[i],i);
            }
            }
            samplePet.Start();
        }catch(Exception ex){
            Trace.WriteLine(ex.Message);ClosePetStage();
            W.MessageBox.Show(this,"请检查角色包内的动作图集和图片文件。","无法预览");
        }
    }
    void TestChoice(int mode){
        var buttons=(U.Primitives.UniformGrid)((U.ScrollViewer)((U.StackPanel)petStage.Child).Children[3]).Content;
        buttons.Children.OfType<U.Button>().Single(b=>(int)b.Tag==mode).RaiseEvent(new W.RoutedEventArgs(U.Button.ClickEvent));
    }
}

// Uses a private animation clock, so no preview moves the real pet or updates its preferences.
sealed class ActionDemo:IDisposable{
    const int Size=288;
    readonly U.Image view;
    readonly Bitmap sprite=new(Size,Size,PixelFormat.Format32bppPArgb);
    readonly B.WriteableBitmap surface=new(Size,Size,96,96,M.PixelFormats.Pbgra32,null);
    readonly Motion rig=new();
    readonly FramePet frames;
    readonly ImportedPet still;
    readonly W.Threading.DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(33)};
    readonly Stopwatch clock=new();
    readonly Rectangle bounds=new(0,0,1500,900);
    readonly Point origin=new(560,560),target=new(1100,610);
    public readonly int Allowed;
    Life pose;
    int action;
    Point location;
    public ActionDemo(CompanionSkin person,U.Image view){
        this.view=view;
        try{
            if(person.IsImage)still=new ImportedPet(person.Avatar);
            else if(PetArchive.IsPackage(person.Avatar)){
                var pack=new PetArchive(person.Avatar);
                if(pack.Frames)frames=new FramePet(pack.Files);
                else rig.SetPack(pack.Layout,pack.Files);
            }else rig.SetPack(person.Layout);
            Allowed=still!=null?0:frames?.Allowed??510;
            view.Source=surface;timer.Tick+=Tick;
        }catch{Dispose();throw;}
    }
    public IReadOnlyDictionary<string,string> Labels=>frames?.Labels;
    public void Play(int id,string clip=null){
        if(clip!=null)frames.Play(clip,0,true);
        action=id;location=origin;pose=new();
        pose.Fun.Character=rig.Character;pose.Fun.UseLumiCake=frames==null&&rig.UsesLumiCake;
        switch(id){
            case -1:pose.Pet();break;
            case -2:pose.Grab();break;
            case -3:pose.Nap();break;
            case >0:pose.Fun.Begin((Act)id,bounds,origin,Size,target);break;
        }
        clock.Restart();
    }
    public void Start(){timer.Start();Tick(this,EventArgs.Empty);}
    void Tick(object sender,EventArgs args){
        double dt=Math.Clamp(clock.Elapsed.TotalSeconds,.001,.08);clock.Restart();
        if(!view.IsVisible)return;
        if(action>0&&!pose.Fun.Busy||action==-1&&pose.T>2.3||action==-2&&pose.T>3.6)Play(action);
        if(action==-2&&pose.T>2.2&&pose.dragging)pose.Drop();
        var cursor=System.Windows.Input.Mouse.GetPosition(view);
        while(dt>0){
            double step=Math.Min(dt,1d/60);dt-=step;
            if(pose.Fun.Busy)location=pose.Fun.Step(step,location,Size,bounds,target,false);
            pose.Step(step,pose.dragging?Math.Sin(pose.T*4)*.62:0,Math.Clamp(cursor.X/258-.5,-1,1),false,false,Math.Clamp(cursor.Y/258-.5,-1,1));
        }
        if(still!=null)still.Draw(sprite,pose,view.IsMouseOver);
        else if(frames!=null)frames.Draw(sprite,pose);
        else rig.Draw(sprite,pose);
        var data=sprite.LockBits(new(0,0,Size,Size),ImageLockMode.ReadOnly,sprite.PixelFormat);
        try{surface.WritePixels(new W.Int32Rect(0,0,Size,Size),data.Scan0,data.Stride*Size,data.Stride);}
        finally{sprite.UnlockBits(data);}
    }
    public void Dispose(){
        timer.Stop();timer.Tick-=Tick;view.Source=null;
        sprite.Dispose();rig.Dispose();frames?.Dispose();still?.Dispose();
    }
}
