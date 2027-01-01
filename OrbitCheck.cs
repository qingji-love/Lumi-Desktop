using W=System.Windows;
using M=System.Windows.Media;
using C=System.Windows.Controls;
using System.Windows.Media.Imaging;

// Local visual smoke test. Never starts the pet, a guardian or a system scan.
static class OrbitCheck {
    public static void Run(){
        try{
            var app=new W.Application{ShutdownMode=W.ShutdownMode.OnExplicitShutdown};
            app.DispatcherUnhandledException+=(_,e)=>{e.Handled=true;File.WriteAllText("orbit-error.txt",e.Exception.ToString());app.Shutdown(1);};
            var win=new Nest(new(),_=>false){ShowActivated=false,ShowInTaskbar=false,WindowStartupLocation=W.WindowStartupLocation.Manual,Left=-4000,Top=40};
            win.Navigate("home");
            win.ContentRendered+=async (_,_)=>{
                if(win.Tag!=null)return;
                win.Tag="check";
                try{
#if MENU_FILM
                    await win.RecordPassage();
#else
                    await win.CheckWindow();
#endif
                    win.Close();app.Shutdown(0);
                }
                catch(Exception ex){File.WriteAllText("orbit-error.txt",ex.ToString());app.Shutdown(1);}
            };
            Environment.ExitCode=app.Run(win);
            if(Environment.ExitCode==0)File.Delete("orbit-error.txt");
        }catch(Exception e){File.WriteAllText("orbit-error.txt",e.ToString());Environment.ExitCode=1;}
    }
}
sealed partial class Nest {
    internal async Task CheckWindow(){
        HardwareCacheCheck.UseSample(health,hardware);
        var log=new List<string>();
        void Require(bool ok,string note){
            log.Add((ok?"PASS ":"FAIL ")+note);File.WriteAllLines("orbit-check.txt",log);
            if(!ok)throw new InvalidOperationException(note);
        }
        async Task Capture(string file,int delay=490){
            await Task.Delay(delay);
            frame.UpdateLayout();
            var bmp=new RenderTargetBitmap((int)frame.ActualWidth,(int)frame.ActualHeight,96,96,M.PixelFormats.Pbgra32);
            bmp.Render(frame);
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using var output=File.Create("orbit-"+file+".png");enc.Save(output);
        }
        string scope=@"Software\LumiLoginTest_"+Guid.NewGuid().ToString("N");
        using(var sandbox=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(scope,true,Microsoft.Win32.RegistryOptions.Volatile)){
            try{
                LoginLaunch.Update(sandbox,true);
                Require((string)sandbox.GetValue(LoginLaunch.Name)=="\""+Environment.ProcessPath+"\" --login","Quoted login command");
                LoginLaunch.Update(sandbox,false);Require(sandbox.GetValue(LoginLaunch.Name)==null,"Disable login");
                sandbox.SetValue(LoginLaunch.Name,"different installation");LoginLaunch.Update(sandbox,false);
                Require((string)sandbox.GetValue(LoginLaunch.Name)=="different installation","Preserve another copy");
            }finally{Microsoft.Win32.Registry.CurrentUser.DeleteSubKey(scope);}
        }
        var physical=new RepairTarget("1","LAN",true,true,true);
        var calls=new List<RepairKind>();
        Task<RepairResult> Fake(RepairKind kind,string id){calls.Add(kind);return Task.FromResult(new RepairResult(true,"模拟"));}
        int proxyCalls=0;
        var (notes,okRoutine)=await RepairPage.Routine(physical,Fake,()=>proxyCalls++,_=>{});
        Require(okRoutine&&notes.Length==4&&proxyCalls==1&&calls.SequenceEqual(new[]{RepairKind.FlushDns,RepairKind.RenewDhcp,RepairKind.RestartNic}),"Only four routine repairs in sequence");
        calls.Clear();await RepairPage.Routine(physical with{Dhcp=false},Fake,null,_=>{});
        Require(!calls.Contains(RepairKind.RenewDhcp)&&calls.Count==2,"Static IP skips renewal");
        calls.Clear();await RepairPage.Routine(physical with{Physical=false},Fake,null,_=>{});
        Require(calls.SequenceEqual(new[]{RepairKind.FlushDns}),"Virtual adapter left alone");
        var testLink=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".lnk");
        try{
            dynamic shell=Activator.CreateInstance(System.Type.GetTypeFromProgID("WScript.Shell",true));
            dynamic link=shell.CreateShortcut(testLink);
            link.TargetPath=Environment.ProcessPath;link.Arguments="--ignored";link.Save();
            Require(string.Equals(Aid.ResolveVpn(testLink),Environment.ProcessPath,StringComparison.OrdinalIgnoreCase),"Local VPN shortcut resolves to exe only");
        }finally{File.Delete(testLink);}
        new FileAssistant().CheckSelection(Require);
        NetworkRepair.SelfTest();
        Require(true,"Repair guardrails and simulated results");
        void Click(C.Button b)=>b.RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
        using var sampler=new Sampler();
        var sample=await Task.Run(()=>sampler.Poll(false,true));
        await Task.Delay(1200);
        sample=await Task.Run(()=>sampler.Poll(false,true));
        Overview(sample);
        await Capture("home");
        if(AnimateShell){
            Speak("星🌠光，等你。");
            await Task.Delay(260);
            Require(greeting.Text.StartsWith("星")&&greeting.Text.EndsWith("▏"),"Typing begins with a text element");
            Speak("新签名");await Task.Delay(1200);
            Require(greeting.Text=="新签名","Switching cancels unfinished signature");
            Speak(appearance.Signature(0,DateTime.Now.Hour));
        }
        Require(WantsOverview&&sample.Ram.HasValue&&sample.Tasks.Length==0,"Home sensors");
        Require(sky.PlaybackRequested&&!sky.Muted,"Music starts enabled");
        var volumeBeforeCheck=sky.Volume;
        // The off-screen test window never steals desktop focus.
        sky.SetForeground(true);sky.Volume=0;sky.RestorePlayback(true,false);
        await CheckSectors(Require,Capture);
        WindowState=W.WindowState.Minimized;await Task.Delay(180);var position=sky.Fraction;await Task.Delay(450);
        Require(!sky.Playing&&sky.PlaybackRequested&&Math.Abs(sky.Fraction-position)<.001,"Music pauses while minimized");
        WindowState=W.WindowState.Normal;sky.SetForeground(true);await Task.Delay(490);
        Require(sky.Playing&&sky.Fraction>position,"Resume on restore");
        sky.RestorePlayback(true,true);sky.Volume=volumeBeforeCheck;
        OpenFrom("aid",sectorLauncher);
        Require(current=="aid"&&selectedRail=="aid"&&!landing.IsHitTestVisible&&desk.IsHitTestVisible,"Direct network route");
        await Capture("open",169);
        await Capture("network");
        Require(!sweeping&&desk.Clip==null&&!flight.IsVisible&&sky.Playing&&sampleC.Opacity>.99,"Clean handoff with live wallpaper");
        Click(prev);Require(sectorOpen&&sectorIndex==4,"Up from direct diagnostics");Back();await Task.Delay(410);
        Require(home&&!desk.IsVisible&&sky.Playing,"Return from quick link");
        for(int i=0;i<16&&sky.Fraction==0&&!sky.Failed;i++)await Task.Delay(300);
        Require(!sky.Failed&&sky.Playing&&sky.Fraction>0&&sky.Muted,"VI playback "+sky.ElapsedLabel);
        sky.TogglePlay();Require(!sky.Playing,"Pause");sky.Seek(.37);sky.TogglePlay();
        await Task.Delay(550);
        Require(sky.Fraction>.35 && sky.Fraction<.50,"Seek "+sky.ElapsedLabel);
        sky.Pulse(new W.Point(950,275),false);await Capture("spark");
        Pure(true);await Capture("esc");Require(pure&&!WantsOverview&&exitPure.Content is C.TextBlock {Text:"Esc"}&&exitPure.IsVisible,"Wallpaper Esc");
        await Task.Delay(2200);
        Require(!exitPure.IsVisible,"Esc hides when idle");
        RevealBack();await Task.Delay(190);Click(exitPure);Require(!pure&&WantsOverview,"Clickable Esc");
        Pure(true);Back();Require(!pure,"Keyboard return");
        Click(skinButton);await Capture("wardrobe");
        savingSkin=true;
        try{Require(Moving&&CanContinueThemeImport,"Import can continue while close and duplicate imports are blocked");}
        finally{savingSkin=false;}
        Require(wardrobe.IsVisible&&portrait.Source!=null&&editing.People.Count==2&&appearance.Signatures().Length==20,"Built-in companions");
        var originalBrand=appName.Text;
        appName.Text="星轨管家";
        Require(Title.StartsWith(appName.Text)&&brandText.Text==appName.Text&&new TaskLoad("Lumi",Environment.ProcessId,0,null).DisplayName=="星轨管家 · Lumi","Brand follows wardrobe in process list");
        appName.Text=originalBrand;
        Require(!removeRole.IsVisible,"Cannot delete the original");
        ChangeRole(1);Require(appearance.Avatar==PetArchive.Gemini&&portrait.Source!=null&&removeRole.IsVisible,"Gemini available");
        TogglePetStage();await Capture("gemini",460);
        Require(samplePet!=null&&petStage.IsVisible,"Gemini preview");
        TestChoice((int)Act.Read);await Capture("gemini-read",650);
        ChangeRole(1);Require(samplePet==null,"Stop animation on role switch");
        TogglePetStage();await Capture("lumi",420);ClosePetStage();
        headline.Text="ASTRA";appName.Text="星灯管家";signs.Text="第一句\n第二句";
        var previousLine=signatureLine;UpdateGreeting(true);
        Require(coverText.Text=="ASTRA"&&brandText.Text=="星灯管家"&&greeting.Text!=previousLine&&(greeting.Text=="第一句"||greeting.Text=="第二句"),"Live preview");
        signs.Text="甲\n乙\n丙\n甲";
        string last=null;
        for(int round=0;round<3;round++){
            var seen=new HashSet<string>();
            for(int j=0;j<3;j++){
                if(round+j>0)UpdateGreeting(true);
                Require(last!=signatureLine&&seen.Add(signatureLine),"Shuffle without repeats "+round+"."+j);
                last=signatureLine;
            }
        }
        sky.RestorePlayback(false,false);
        Attach(Path.Combine(AppContext.BaseDirectory,"Nocturne-VI.png"),false);
        Require(!sky.HasTimeline&&!sky.HasSound,"Preview still image");
        Back();Require(!wardrobe.IsVisible&&coverText.Text=="LUMI"&&brandText.Text=="小龙娘管家"&&sky.Muted&&sky.PlaybackRequested,"Cancel wardrobe");
        Directory.CreateDirectory(skinFolder);
        string png=Path.Combine(skinFolder,"original.png");
        using(var original=typeof(SkinBook).Assembly.GetManifestResourceStream("Lumi.dragon.png"))
        using(var dest=File.Create(png))original.CopyTo(dest);
        using(var mockPet=new ImportedPet(png)){}
        OpenWardrobe();
        editing.People.Add(CompanionSkin.Imported("样例",png));
        editing.Index=2;LoadFields();await Capture("import");
        Require(removeRole.IsVisible&&portrait.Source!=null&&sky.SourceError=="","Imported character");
        await SaveWardrobe();
        var copy=SkinBook.Load(skinFolder).Current.Avatar;
        Require(copy!=png&&File.Exists(copy)&&appearance.Name=="样例","Saved managed copy");
        OpenWardrobe();ChangeRole(1);
        Require(!removeRole.IsVisible&&appearance.Name=="龙龙","Switch to protected original");
        ChangeRole(-1);editing.Remove(editing.Index);LoadFields();await SaveWardrobe();
        Require(SkinBook.Load(skinFolder).People.Count==2&&File.Exists(png)&&!File.Exists(copy),"Preserve source and delete unused copy");
        var bundle=Path.Combine(skinFolder,"Gemini.zip");
        PetArchive.Export(CompanionSkin.Gemini(),bundle);
        OpenWardrobe();AddRole(await Task.Run(()=>ReadRole(bundle)));
        Require(appearance.Layout==1&&appearance.AvailableActions==510&&previewRole.IsEnabled,"Native import in wardrobe");
        TogglePetStage();TestChoice((int)Act.Fly);await Capture("reimport",520);
        await SaveWardrobe();
        Require(SkinBook.Load(skinFolder).Current.Layout==1&&File.Exists(savedSkins.Current.Avatar),"Stored imported rig");
        OpenWardrobe();editing.Remove(editing.Index);LoadFields();await SaveWardrobe();
        Require(File.Exists(bundle)&&savedSkins.People.Count==2,"Deleting imported rig keeps original");
        File.Delete(bundle);
        var example=Path.Combine(AppContext.BaseDirectory,"Themes","示例.lumiskin");
        if(File.Exists(example)){
            var cache=Path.Combine(skinFolder,"preview");themeCache.Add(cache);
            var full=ReadTheme(example,cache);
            var lookFile=Path.Combine(skinFolder,"appearance.zip");
            WriteLook(full,lookFile);
            var previewPath=Path.Combine(skinFolder,"look-preview");themeCache.Add(previewPath);
            var original=CompanionSkin.Gemini();
            var lookOnly=ReadTheme(lookFile,previewPath,original);
            Require(lookOnly.Avatar==original.Avatar&&lookOnly.Lines==original.Lines&&lookOnly.Brand==full.Brand&&File.Exists(lookOnly.Theme.Detail),"Appearance round trip");
            File.Delete(lookFile);
            OpenWardrobe();AddRole(full);
            Require(menuArt.Background!=null&&workD.Background!=null&&appearance.Theme.OrbitSpeed==1.8,"Theme preview");
            await SaveWardrobe();
            var loaded=SkinBook.Load(skinFolder).Current;
            Require(File.Exists(loaded.Theme.Detail)&&!Directory.Exists(cache)&&loaded.Brand=="星澜管家","Theme saved and reloaded");
            OpenWardrobe();editing.Remove(editing.Index);LoadFields();await SaveWardrobe();
            Require(menuArt.Background==null&&workD.Background==null,"Original theme restored");
        }
        File.Delete(png);File.Delete(Path.Combine(skinFolder,"appearance.json"));
        Directory.Delete(Path.Combine(skinFolder,"Media"));Directory.Delete(skinFolder);
        OpenFinder(false);await Capture("finder");
        Require(tabs.All(t=>matches.Any(m=>m.entry.Id==t)),"All primary routes");
        Require(!tabs.Contains("repair")&&matches.All(m=>ParentPage(m.entry.Id)==null),"Nested pages have no separate menu entries");
        query.Text="重复文件";Require(matches.First().entry.Id=="repeat","Find duplicates");
        RunEntry(matches.First().entry);
        await Capture("transition",125);
        File.AppendAllText("transition-check.txt",$"Motion enabled {AnimateShell}, workspace opacity {desk.Opacity:F2}, video visible {landing.IsVisible}, interactive {landing.IsHitTestVisible}\n");
        await Capture("files");
        Require(!home&&sky.Playing&&At<System.Windows.Controls.ContentControl>("host").Content==files,"Open duplicate files");
        Navigate("health");health.Display(HardwareCacheCheck.Sample(await Task.Run(()=>sampler.Poll(true,false,false))),"");await Capture("health");
        Require(ActiveHealth!=null,"Active monitor");
        health.OpenHardwareForCheck();await Capture("hardware");
        Require(current=="hardware"&&hardware.ShowingHardware&&crumb.Text.Contains("性能监控")&&!tools.IsVisible,"Hardware overview");
        Require(detailLayer.IsVisible&&health.IsVisible&&hardware.IsVisible,"Hardware over live health page");
        var card=hardware.Picture();
        Require(card.PixelWidth==2016&&card.PixelHeight>500,"Full hardware export");
        var share=new PngBitmapEncoder();share.Frames.Add(BitmapFrame.Create(card));
        using(var output=File.Create("hardware-share.png"))share.Save(output);
        Back();Require(current=="health","Hardware back");
        Navigate("unlock");await Capture("toolbox");
        Require(modules[2].Pages.Length==3&&tools.ShowingFiles&&!hardware.IsVisible,"Three tool tabs and correct file page");
        Navigate("procs");
        health.Display(HardwareCacheCheck.Sample(await Task.Run(()=>sampler.Poll(true))),"");
        await Capture("wide");var proc=(C.StackPanel)processes.Content;
        var grid=(C.DataGrid)proc.FindName("grid");
        var field=(C.TextBox)proc.FindName("filter");
        foreach(var term in new[]{"Lumi.exe","小龙娘",Environment.ProcessId.ToString()}){
            field.Text=term;
            Require(processes.ShowsSelf,"Process search "+term);
        }
        field.Text="";
        Click((C.Button)proc.FindName("self"));grid.SelectedIndex=0;
        Require(grid.Items.Count==1&&!((C.Button)proc.FindName("stop")).IsEnabled,"Only main process, protected");
        var endTask=(C.MenuItem)grid.ContextMenu.Items[0];
        Require(!endTask.IsEnabled&&endTask.Header.ToString().Contains("受保护"),"Process context menu protects self");
        await Capture("self");Click((C.Button)proc.FindName("self"));Require(grid.Items.Count>1,"Restore process list");
        grid.SelectedIndex=-1;
        for(int i=0;i<grid.Items.Count&&!endTask.IsEnabled;i++)grid.SelectedIndex=i;
        Require(endTask.IsEnabled&&endTask.Header.ToString().Contains("结束进程"),"Process context action available");
        Navigate("general");await Capture("general");
        var login=At<C.CheckBox>("login");bool old=LoginLaunch.Enabled;
        Require(login.IsVisible&&login.IsChecked==old,"Login switch reflects current user");
        login.IsChecked=!old;await Task.Delay(210);
        Require(LoginLaunch.Enabled==old,"Unsaved toggle never changes login");
        var music=At<C.CheckBox>("musicOnOpen");
        music.IsChecked=false;music.RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
        Click(At<C.Button>("cancel"));
        Require(IsVisible&&home&&music.IsChecked==true&&login.IsChecked==old&&draft.MusicOnOpen,"Cancel discards draft and keeps window");
        Navigate("general");
        Navigate("actions");await Capture("actions");Require(!WantsOverview&&ActiveHealth==null,"Settings routes");
        Click(prev);Require(home&&!sectorOpen,"Up from companion to home");
        Navigate("home");OpenFinder(true);await Capture("alerts");Back();
        Require(home&&sky.Playing&&!finder.IsVisible,"Return home");
        FullScreen();await Task.Delay(200);Require(full&&WindowState==W.WindowState.Maximized,"Enter full screen");
        Back();await Task.Delay(200);Require(!full&&WindowState==W.WindowState.Normal,"Exit full screen");
        await Capture("recent");
        OpenFinder(false);query.Text="硬件";Require(matches[0].entry.Id=="hardware","Hardware deep link");
        RunEntry(matches[0].entry);Require(current=="hardware"&&crumb.Text.Contains("性能监控"),"Search opens overview under health");
        Back();Require(current=="health","Hardware search back");Click(prev);Require(sectorOpen&&sectorIndex==0,"Hardware to health star");Back();
        OpenFinder(false);
        query.Text="聊天 资料";Require(matches.Count==1&&matches[0].entry.Id=="wechat","Multiword search");
        query.Text="网络";Require(matches.Any(x=>x.entry.Id=="netperm"),"Network routes");
        query.Text="DNS";Require(matches[0].entry.Id=="repair","Search for DNS repair");
        RunEntry(matches[0].entry);Require(current=="repair"&&crumb.Text.Contains("网络诊断"),"Search opens repair under aid");
        Back();Require(current=="aid","Repair search back");Click(prev);Require(sectorOpen&&sectorIndex==4,"Repair to network star");Back();
        Navigate("aid");await Task.Delay(80);Navigate("home");await Task.Delay(60);Navigate("aid");
        await Capture("aid");
        Require(desk.IsVisible&&landing.IsVisible&&!landing.IsHitTestVisible&&desk.Opacity>.999&&!sweeping&&desk.Clip==null&&selectedRail=="aid","Rapid transition reversal");
        Click((C.Button)((W.FrameworkElement)aid.Content).FindName("repairLink"));
        await Capture("repair");
        Require(((C.Button)((W.FrameworkElement)repair.Content).FindName("quick")).IsVisible&&((C.Button)((W.FrameworkElement)aid.Content).FindName("associate")).IsVisible,"Quick repair and VPN association controls");
        var repairRoot=(W.FrameworkElement)repair.Content;
        var options=((C.StackPanel)repairRoot.FindName("choices")).Children.OfType<C.Button>().ToArray();
        Require(current=="repair"&&detailLayer.IsVisible&&aid.IsVisible&&crumb.Text.Contains("网络诊断")&&options.Length==6&&((C.Button)repairRoot.FindName("go")).IsEnabled,"Six repairs from diagnostics");
        for(int i=1;i<options.Length;i++){
            Click(options[i]);await Capture("repair-"+i);
            Require(!repair.Working && ((C.TextBlock)repairRoot.FindName("title")).Text.Length>0,"Read-only preview "+i);
        }
        Require(((C.Button)repairRoot.FindName("go")).IsEnabled==NetworkRepair.CanResetTcpIp(),"TCP/IP static address guard");
        Click((C.Button)repairRoot.FindName("diagnose"));
        Require(current=="aid","Return to diagnostics");
        Click(prev);Require(sectorOpen&&sectorIndex==4,"Diagnostics always goes up");Back();
        Navigate("general");Navigate("vault");Navigate("aid");Click(prev);Require(sectorOpen&&sectorIndex==4,"Ignore unrelated history");Back();
        foreach(var route in new[]{"vault","categories","popup","unlock","large","cache","wechat","move","clean","aid","repair","drivers","procs","tools","actions","general","guard-settings"}){
            Navigate(route);await Task.Delay(355);
            Require(!At<C.Grid>("rail").IsVisible&&sampleNav.IsVisible&&
                    (OverviewPage(route)?sampleC:sampleD).Opacity>.98,"Template "+route);
            Require(current==route && workspace.IsVisible,"Route "+route);
            Require(links.Where(i=>i.Value.IsVisible).All(i=>Area(i.Key)==Area(route)),"Local navigation "+route);
            if(route is "guard-settings" or "tools" or "drivers" or "clean" or "large")await Capture(route);

        }
        foreach(var id in new[]{"market","uninstall","guard","model","well"}){
            Navigate(id);await Capture(id,590);
            Require(current==id&&sampleNav.IsVisible&&links[LocalId(id)].IsVisible,"Module "+id);
        }
        foreach(var route in new[]{"netperm","inbox","clean"}){
            Navigate(route);await Capture(route,420);
            Require(current==route,"Secondary route "+route);
        }
        clean.Tab(2);await Capture("quarantine");clean.Tab(3);await Capture("trust");clean.Tab(1);
        Navigate("journal");await Task.Delay(270);
        Require(!At<C.Grid>("rail").IsVisible&&journal.IsVisible&&wellness.IsVisible&&detailLayer.IsVisible,"Fourth-level journal");
        Back();Require(current=="well","Journal returns to checkup");
        Navigate("health");Navigate("well");Navigate("procs");Click(prev);await Task.Delay(340);
        Require(sectorOpen&&sectorIndex==0,"Same-module navigation returns to health star");
        Back();await Task.Delay(330);
        Navigate("home");
        WindowState=W.WindowState.Minimized;await Task.Delay(180);
        Require(!sky.Playing&&!WantsOverview,"Suspend minimized");
        WindowState=W.WindowState.Normal;await Task.Delay(250);
        Require(sky.Playing&&WantsOverview,"Resume restored");
        Width=965;Height=570;await Capture("compact");
        Require(hud.ActualWidth>900 && hud.ActualHeight>500,"Compact layout");
        OpenFrom("aid",sectorLauncher);await Capture("compact-aid");
        Require(!At<C.Grid>("rail").IsVisible&&sampleNav.IsVisible&&sampleC.Opacity>.99,"C slim navigation");
        sky.SetForeground(true);sky.Volume=0;sky.RestorePlayback(true,false);
        var cdTime=sky.Fraction;
        Navigate("procs");await Capture("compact-D");
        Require(sky.Playing&&sky.Fraction>cdTime&&sampleD.Opacity>.99&&sampleC.Opacity<.01,"C to D continuous playback");
        Require(!At<C.Grid>("rail").IsVisible&&sampleNav.IsVisible&&grid.ActualWidth>root.Width*.85,"D wide table");
        var disks=(C.Expander)proc.FindName("physical");
        double normalHeight=grid.ActualHeight;disks.IsExpanded=true;await Task.Delay(180);
        Require(grid.ActualHeight<normalHeight&&grid.ActualHeight>=124,"Disk details leave room for rows");disks.IsExpanded=false;
        Navigate("aid");
        for(int retry=0;retry<40&&(sampleC.Opacity<=.99||sampleD.Opacity>=.01);retry++)await Task.Delay(50);
        Require(sampleC.Opacity>.99&&sampleD.Opacity<.01&&sky.Playing,"D to C");
        sky.RestorePlayback(true,true);sky.Volume=volumeBeforeCheck;
        ToOrbit();await Task.Delay(380);
        Require(sectorOpen&&sectorIndex==4,"Current planet on return");
        SelectSector(1);CommitSector();await Capture("compact-files",960);
        Require(current=="files"&&links["files"].IsVisible&&selectedRail=="files","Rail lands on correct menu item");
        Navigate("home");await Task.Delay(400);
        Click(skinButton);await Capture("compact-skin");
        Require(skinScroll.ScrollableHeight>0,"Compact skin editor can scroll");
        Back();
        await MediaCheck.Run(sky);Require(true,"Custom images, videos and soundtrack");
    }
}

sealed partial class FileAssistant {
 internal void CheckSelection(Action<bool,string> check){
  Show(1);
  matches=[Enumerable.Range(0,103).Select(i=>new SweepItem($"sample-{i}.txt","",3,DateTime.UtcNow.AddSeconds(-i).Ticks,true)).ToList()];
  DrawMatches(0);
  var buttons=((C.StackPanel)content.Children[0]).Children.OfType<C.Button>().ToArray();
  void Click(int i)=>buttons[i].RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  C.CheckBox Box(int i)=>(C.CheckBox)((C.StackPanel)((C.Border)content.Children[i]).Child).Children[0];
  Click(0);
  check(!Box(1).IsEnabled&&Box(1).IsChecked==false&&Box(2).IsChecked==true&&buttons[2].IsEnabled,"Select all locks newest");
  Box(2).IsChecked=false;Box(2).RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  Click(4);check(Box(3).IsChecked==true,"Select all across pages");
  Click(3);check(Box(2).IsChecked==false&&Box(3).IsChecked==true,"Manual exceptions survive paging");
  Click(1);check(!buttons[2].IsEnabled&&Box(3).IsChecked==false,"Clear duplicate selection");
 }
}
