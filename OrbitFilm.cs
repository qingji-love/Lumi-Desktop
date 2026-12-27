#if MENU_FILM
// Build with -p:DefineConstants=MENU_FILM in a separate output directory.
// Use --orbit-check to record a silent navigation demonstration with fixtures.
using W=System.Windows;
using U=System.Windows.Controls;
using B=System.Windows.Media.Imaging;
using M=System.Windows.Media;
using System.Net;
using System.Net.NetworkInformation;
sealed partial class Aid {
    public void SimulateLink(){
        var ip=IPAddress.Parse("192.0.2.1");
        var lan=new LinkInfo("以太网",[IPAddress.Parse("192.0.2.18")],[ip],[ip]);
        var snapshot=new Report([lan],new ProxyState(0,"",false,null)){Devices=[new("以太网",false,true)]};
        ShowReport(snapshot);
        pingOps=new(()=>Task.FromResult(snapshot),(_,_)=>Task.FromResult(new[]{IPAddress.Parse("203.0.113.8")}),
            async (address,token)=>{bool local=address.Equals(ip);await Task.Delay(local?570:990,token);return (IPStatus.Success,local?1L:28L);});
    }
}
sealed partial class Nest {
    public async Task RecordPassage(){
        HardwareCacheCheck.UseSample(health,hardware);
        aid.SimulateLink();
        var mock=new Random(402);
        var tasks=new[]{"Lumi","Explorer","Studio","Browser","Notes","Terminal","Gallery","Editor","Clock","Music","Calendar","Settings"}.Select((n,i)=>new TaskLoad(n,600000+i,(long)(650-i*47)<<20,Math.Round(8d/(i+1),1)){Io=3400000/(i+1),Gpu=5d/(i+1),Vram=(long)(220-i*17)<<20}).ToArray();
        for(int i=0;i<30;i++){
            var r=new Reading(DateTimeOffset.Now.AddSeconds((i-29)*2),mock.Next(3,24),32L<<30,(long)((15+Math.Sin(i*.2))*1073741824),
                mock.Next(1,19)*58000,52000,[],tasks){Extra=new(mock.Next(3,56),mock.Next(4,23),2300000000L+i*15000000L)};
            Overview(r);processes.Update(r);health.Display(HardwareCacheCheck.Sample(r),"预览数据");
        }
        var cursor=Put(frame,new W.Shapes.Path{
            Fill=M.Brushes.White,Stroke=Brush("#0C152B"),StrokeThickness=1.25,
            StrokeLineJoin=M.PenLineJoin.Round,
            Data=M.Geometry.Parse("M1 1 L1 19 L6 14 L10 22 L13 20 L9 13 L16 13 Z"),
            HorizontalAlignment=W.HorizontalAlignment.Left,VerticalAlignment=W.VerticalAlignment.Top,IsHitTestVisible=false
        });
        // Exercise first-use font loading, shaders and WPF templates before capture.
        await Task.Delay(600);
        OpenFrom("aid",sectorLauncher);
        await Task.Delay(550);
        Navigate("health");
        await Task.Delay(350);
        recent.Clear();Navigate("home");await Task.Delay(640);
        PrepareSectors();OpenSectors();await Task.Delay(440);CloseSectors();await Task.Delay(380);
        var offset=new M.TranslateTransform(415,550);cursor.RenderTransform=offset;
        var time=System.Diagnostics.Stopwatch.StartNew();
        int w=(int)frame.ActualWidth,h=(int)frame.ActualHeight;
        File.WriteAllText("resolution.txt",$"{w}x{h}");
        using var raw=File.Create("preview.bgra");
        var buffer=new byte[w*h*4];
        var surface=new B.RenderTargetBitmap(w,h,96,96,M.PixelFormats.Pbgra32);
        int n=0;
        async Task Run(double duration,Action<double> animate=null){
            double start=time.Elapsed.TotalMilliseconds;
            while(true){
                double now=time.Elapsed.TotalMilliseconds;
                if(now-start>duration)break;
                int next=(int)Math.Round(now*.03);
                if(next>=n){
                    animate?.Invoke((now-start)/duration);
                    frame.UpdateLayout();surface.Clear();surface.Render(frame);
                    surface.CopyPixels(buffer,w*4,0);
                    while(n<=next){raw.Write(buffer);n++;}
                }
                await Task.Delay(3);
            }
        }
        async Task PointAndClick(U.Button b,int travel){
            var target=CenterOf(b).Value;
            double x=offset.X,y=offset.Y;
            await Run(travel,t=>{
                double z=Smooth(t);offset.X=x+(target.X-x)*z;offset.Y=y+(target.Y-y)*z-24*z*(1-z);
            });
            offset.X=target.X;offset.Y=target.Y;
            if(b==coreButton){pulse.PreviewHover=true;await Run(850);pulse.PreviewHover=false;}
            await Run(160);
            if(home)sky.Pulse(target,true);
            b.RaiseEvent(new W.RoutedEventArgs(U.Button.ClickEvent));
        }
        void Shot(string name){
            frame.UpdateLayout();surface.Clear();surface.Render(frame);
            var enc=new B.PngBitmapEncoder();enc.Frames.Add(B.BitmapFrame.Create(surface));
            using var output=File.Create(name+".png");enc.Save(output);
        }
        offset.X=16;offset.Y=66;
        OpenSectors();await Run(1600);Shot("orbit");
        await Run(3200);CycleSector(1);await Run(2000);Shot("stream");
        await Run(2400);CycleSector(1);await Run(2100);Shot("turn");
        await Run(2400);
        await PointAndClick(bladeButtons[4],580);await Run(1560);
        await PointAndClick((U.Button)((W.FrameworkElement)aid.Content).FindName("repairLink"),610);
        await Run(1450);Shot("repair");Back();await Run(990);
        File.WriteAllText("trail.txt",$"{n} frames, {time.Elapsed.TotalMilliseconds} ms");
    }
}
#endif
