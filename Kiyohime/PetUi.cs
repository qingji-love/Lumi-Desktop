using System.Runtime.InteropServices;
sealed partial class Pet {
 Preferences options=Preferences.Read(Preferences.Folder);
 Nest nest;
 readonly NotifyIcon tray=new();
 Icon trayIcon;
 CompanionSkin petSkin=new();
 ImportedPet customPet;
 FramePet framePet;
 [DllImport(U)]static extern bool DestroyIcon(IntPtr h);
 static Icon CompanionIcon(ImportedPet pet){
  using var small=pet.FitSquare(32);
  var icon=small.GetHicon();
  try{return (Icon)Icon.FromHandle(icon).Clone();}finally{DestroyIcon(icon);}
 }
 void ApplyCompanion(CompanionSkin skin){
  if(stopping)return;
  if(trayIcon==null||skin.Avatar!=petSkin.Avatar){
   ImportedPet next=null;FramePet sequence=null;Icon icon=null;
   try{
    var pack=PetArchive.IsPackage(skin.Avatar)?new PetArchive(skin.Avatar):null;
    using var portrait=pack==null?new ImportedPet(skin.Avatar):new ImportedPet(pack.Portrait);
    icon=CompanionIcon(portrait);
    if(skin.IsImage)next=new ImportedPet(skin.Avatar);
    if(pack?.Frames==true)sequence=new FramePet(pack.Files);
    petEntries=pack?.Entries;
    motion.SetPack(pack?.Layout??skin.Layout,pack?.Frames==false?pack.Files:null);
   }
   catch(Exception error){
    System.Diagnostics.Trace.WriteLine(error.Message);
    next?.Dispose();sequence?.Dispose();icon?.Dispose();next=null;sequence=null;
    petEntries=null;skin=new CompanionSkin();motion.SetPack(0);
    using var portrait=new ImportedPet("");
    icon=CompanionIcon(portrait);
    tray.ShowBalloonTip(3000,"角色加载失败","已经切回小龙娘，请在换肤与角色里重新导入。",ToolTipIcon.Warning);
   }
   tray.Icon=icon;trayIcon?.Dispose();trayIcon=icon;
   EndFun();falling=previewing=false;life.Wake();
   customPet?.Dispose();customPet=next;
   caption?.Dismiss();spokenClip=null;wasDragging=caughtPeek=false;lastPress=-10;
   framePet?.Dispose();framePet=sequence;napping=followDelay=0;streak=0;idleFan=false;
   Configure();
   if(Visible&&frame!=null)PaintPet();
  }
  petSkin=skin;
  speech?.ApplyCompanion(skin);
  Text=$"{skin.Brand} · {skin.Name}的小窝 V1.1.0";
  tray.Text=$"{skin.Name}的小窝 · 双击打开{skin.Brand}";
 }
 void Configure(){
  TopMost=options.OnTop;
  life.AutoSleep=customPet==null && options.Sleep!=0&&(framePet==null||framePet.Labels.ContainsKey("sleep")||framePet.Labels.ContainsKey("sleep_loop"));
  life.Delay=life.AutoSleep?options.Sleep:60;
  life.Fun.Trait=options.Trait;
  life.Fun.Character=motion.Character;
  life.Fun.UseLumiCake=framePet==null&&customPet==null&&motion.UsesLumiCake;
  life.Fun.Allowed=customPet==null&&options.Wander?options.Actions&(framePet?.Allowed??510):0;
 }
 void Remember(int y){
  if(!options.Anchor)return;
  options=options with{X=Left,Y=y};
  if(!options.Save(Preferences.Folder))tray.ShowBalloonTip(3000,petSkin.Name+"的小窝","位置未能保存，请检查本地配置文件权限。",ToolTipIcon.Warning);
 }
 void Home(){
  var area=Screen.PrimaryScreen.WorkingArea;
  Location=new(area.Right-Width-24,area.Bottom-Height-3);Fit();
 }
 bool ApplyChanges(Preferences draft){
  var next=draft.Validate() with{Logging=options.Logging};
  int delta=Width-next.Width;
  next=next with{X=next.Anchor?(options.X??Left)+delta/2:null,Y=next.Anchor?(options.Y??Top)+delta:null};
  if(!next.Save(Preferences.Folder))return false;
  if(next.Sleep!=options.Sleep)life.Wake();
  options=next;EndFun();Configure();life.Fun.Stop();
  if(delta!=0)ResizeSprite(next.Width);
  return true;
 }
 void OpenHealth()=>OpenNest("health");
 void OpenAid()=>OpenNest("aid");
 void OpenNest(string target=null){
  if(nest==null){
   nest=new Nest(options,ApplyChanges,enabled=>{var next=options with{Logging=enabled};if(!next.Save(Preferences.Folder))return false;options=next;logState="等待采样";return true;});nest.Closed+=(_,_)=>nest=null;
   nest.SkinApplied+=ApplyCompanion;
   System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(nest);
   nest.Navigate(target??"home");nest.Show();
  }else if(target!=null){nest.Navigate(target);
  }
  if(nest.WindowState==System.Windows.WindowState.Minimized)nest.WindowState=System.Windows.WindowState.Normal;
  nest.Activate();
 }
 Whisper speech;
 public static void Resolve(RiskHit hit){
  try{Receive.Live?.Resolve(hit);}catch{MessageBox.Show("提醒记录未能清除，下次可能再次出现。");}
 }
 void Talk(bool auto=false,bool demo=false){
  if(stopping)return;
  if(alertBox!=null){if(!auto)alertBox.Activate();else resumeSpeech=true;return;}
  if(speech!=null){if(!auto)speech.Activate();return;}
  Receive.Live.Pending.TryPeek(out var hit);if(auto&&hit==null)return;
  if(demo)hit=Whisper.Example();
  var bubble=new Whisper(hit,()=>OpenNest("model"),()=>{
   OpenNest("clean");if(!nest.ShowRisk(hit))MessageBox.Show("请等待当前扫描完成，再查看提醒。");
  },()=>{if(!demo)Resolve(hit);Talk(true);},demo);
  speech=bubble;System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(bubble);
  bubble.Closed+=(_,_)=>speech=null;
  bubble.SizeChanged+=(_,_)=>bubble.Follow(this);
  bubble.Opacity=0;bubble.Show();bubble.Follow(this);bubble.Opacity=1;
  if(away)bubble.Hide();else if(!auto)bubble.Activate();
 }
 void InitNest(){
  Receive.Live=new Guardian();GuardPage.Chat=()=>Talk();GuardPage.Demo=()=>Talk(false,true);
  Receive.Live.Alert=_=>{if(!stopping&&IsHandleCreated)BeginInvoke(new Action(()=>Talk(true)));};
  LocationChanged+=(_,_)=>speech?.Follow(this);
  Configure();ResizeSprite(options.Width);Home();
  if(options.Anchor&&options.X is int x&&options.Y is int y){Location=new(x,y);Fit();}
  ApplyCompanion(SkinBook.Load().Current);
  tray.ContextMenuStrip=menu;
  InitNotices();
  Cooperate.Alert=name=>{
   if(!IsDisposed&&IsHandleCreated)BeginInvoke(new Action(()=>{
    if(!Cooperate.Running)return;
    if(name.Length==0){try{Cooperate.Stop();}catch{}MessageBox.Show("提醒监听中断，请检查专用网络的 Windows 提醒是否已恢复。");return;}
    PostNotice(new(2011,"fw:"+name,name));
   }));
  };
  if(Cooperate.Pending)try{Cooperate.Stop();}catch{MessageBox.Show("上次退出未能恢复 Windows 专用网络提醒，请到网络权限中恢复。");}
  tray.DoubleClick+=(_,_)=>OpenNest();tray.Visible=true;
  menu.Renderer=new ToolStripProfessionalRenderer(new Lilac()){RoundedEdges=true};
  menu.Font=new Font("Microsoft YaHei UI",10);
  var title=menu.Items.Add("打开小龙娘管家",null,(_,_)=>OpenNest());
  var chat=menu.Items.Add("和龙龙聊聊 · 待处理提醒",null,(_,_)=>Talk());
  menu.Items.Add("切回银河余音",null,(_,_)=>KiyohimeRuntime.Return());
  menu.Items.Add("换肤与角色…",null,(_,_)=>{OpenNest();nest.ShowWardrobe();});
  menu.Items.Add("演示头顶安全提醒",null,(_,_)=>DemoNotice());
  var gentle=new ToolStripMenuItem(GentleMode.Label){ToolTipText=GentleMode.Hint,CheckOnClick=false};
  void SyncMode(){gentle.Checked=GentleMode.Active;gentle.Enabled=!GentleMode.Busy;gentle.Text=GentleMode.Label+(gentle.Checked?"   ·   已开启":"   ·   关闭");}
  gentle.Click+=(_,_)=>GentleMode.Toggle();menu.Items.Add(gentle);menu.ShowItemToolTips=true;
  menu.Opening+=(_,_)=>{caption?.Dismiss();SyncMode();};GentleMode.Changed+=SyncMode;FormClosed+=(_,_)=>GentleMode.Changed-=SyncMode;SyncMode();
  menu.Items.Add("系统安全提醒",null,(_,_)=>ProtectionInbox.Show());
  title.ForeColor=Color.FromArgb(102,73,149);
  title.Font=new Font(menu.Font,FontStyle.Bold);
  menu.Items.Add(new ToolStripSeparator());
  var activities=new ToolStripMenuItem("小龙娘的日常冒险");
  List<PetEntry> listed=null;string[] previous=null;
  menu.Items.Add(activities);
  var walkToggle=new ToolStripMenuItem("自由散步");
  var followToggle=new ToolStripMenuItem("黏人跟随鼠标");
  menu.Items.Add(walkToggle);menu.Items.Add(followToggle);
  walkToggle.Click+=(_,_)=>UpdateFollow(false,!walkToggle.Checked);
  followToggle.Click+=(_,_)=>UpdateFollow(!followToggle.Checked,walkToggle.Checked);
  menu.Opening+=(_,_)=>{
   followToggle.Available=framePet?.Labels.ContainsKey("walk")==true;
   walkToggle.Available=framePet?.Routine.Weights.ContainsKey("walk")==true;
   walkToggle.Enabled=followToggle.Enabled=options.Wander;
   followToggle.Checked=options.Follows(petSkin.Avatar);
   walkToggle.Checked=!options.MutedClips(petSkin.Avatar).Contains("walk",StringComparer.OrdinalIgnoreCase);
  };
  menu.Items.Add("摸摸头  ♡",null,(_,_)=>Pat());
  var demo=menu.Items.Add("演示睡着被拎起",null,(_,_)=>{if(!paused)Demo();});
  var nap=menu.Items.Add("哄她睡觉",null,(_,_)=>{if(!paused){EndFun();life.Nap();}});
  var wake=menu.Items.Add("叫醒她",null,(_,_)=>{EndFun();life.Wake();});
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("回到主屏右下角",null,(_,_)=>{EndFun();falling=previewing=false;Home();Remember(Top);PaintPet();});
  var suspend=new ToolStripMenuItem("暂停动作"){CheckOnClick=true};
  suspend.CheckedChanged+=(_,_)=>{paused=suspend.Checked;if(paused)caption?.Dismiss();};menu.Items.Add(suspend);
  var quit=menu.Items.Add("再见啦，龙龙",null,(_,_)=>Close());
  menu.Opening+=(_,_)=>{
   string name=petSkin.Name.Replace("&","&&");
   title.Text="打开"+petSkin.Brand.Replace("&","&&");
   chat.Text="和"+name+"聊聊 · 待处理提醒";
   quit.Text="再见啦，"+name;
   activities.Text=name+(framePet==null?"的日常冒险":"的动作");
   activities.Available=customPet==null;
   demo.Available=customPet==null&&framePet==null;
   nap.Available=wake.Available=customPet==null&&(framePet==null||framePet.Labels.ContainsKey("sleep")||framePet.Labels.ContainsKey("sleep_loop"));
   var titles=petSkin.ActionNames;
   if(previous!=null&&listed==petEntries&&previous.SequenceEqual(titles))return;
   listed=petEntries;previous=titles;
   var items=activities.DropDownItems;
   while(items.Count>0)items[0].Dispose();
   if(petEntries!=null)FillMenu(items,petEntries,PlayEntry);
   else foreach(Act act in Enum.GetValues<Act>())items.Add(titles[(int)act],null,(_,_)=>Play(act));
  };

  foreach(ToolStripItem item in menu.Items)if(item is not ToolStripSeparator)item.Padding=new Padding(3,5,9,5);
  Shown+=(_,_)=>{
   if(Environment.GetCommandLineArgs().Contains("--packages"))BeginInvoke(new Action(()=>{OpenNest("home");nest.ShowWardrobe();}));
   else if(Environment.GetCommandLineArgs().Contains("--layout"))BeginInvoke(new Action(()=>OpenNest("well")));
   else if(Environment.GetCommandLineArgs().Any(x=>x is "--disc" or "--menu"))BeginInvoke(new Action(()=>{OpenNest("home");nest.OpenSectors();}));
   else if(Environment.GetCommandLineArgs().Length==1||Environment.GetCommandLineArgs().Contains("--home"))BeginInvoke(new Action(()=>OpenNest("home")));
   ProtectionInbox.Start(notice=>{
    if(IsDisposed||!IsHandleCreated)return;
    BeginInvoke(new Action(()=>PostNotice(notice)));
   });
   if(Environment.GetCommandLineArgs().Contains("--demo-security"))BeginInvoke(new Action(DemoNotice));
   if(Environment.GetCommandLineArgs().Contains("--handover"))BeginInvoke(new Action(()=>{OpenNest("guard");ProtectionInbox.Review();}));
   if(Environment.GetCommandLineArgs().Contains("--market"))BeginInvoke(new Action(()=>OpenNest("market")));
   if(Environment.GetCommandLineArgs().Contains("--guard"))BeginInvoke(new Action(()=>OpenNest("guard")));
   if(Environment.GetCommandLineArgs().Contains("--clean"))BeginInvoke(new Action(()=>OpenNest("clean")));
   if(Environment.GetCommandLineArgs().Contains("--processes"))BeginInvoke(new Action(()=>OpenNest("procs")));
   if(Environment.GetCommandLineArgs().Contains("--drivers"))BeginInvoke(new Action(()=>OpenNest("drivers")));
   if(Environment.GetCommandLineArgs().Contains("--aid"))BeginInvoke(new Action(OpenAid));
   if(Environment.GetCommandLineArgs().Contains("--repair"))BeginInvoke(new Action(()=>OpenNest("repair")));
   if(Environment.GetCommandLineArgs().Contains("--observe-firewall"))BeginInvoke(new Action(()=>{
    try{Cooperate.BeginProbe();}catch(Exception e){MessageBox.Show("只读测试未启动。"+e.Message);}
    OpenNest("inbox");
   }));
   if(Environment.GetCommandLineArgs().Contains("--files"))BeginInvoke(new Action(()=>OpenNest("files")));
   if(Environment.GetCommandLineArgs().Contains("--well"))BeginInvoke(new Action(()=>OpenNest("well")));
   if(Environment.GetCommandLineArgs().Contains("--health"))BeginInvoke(new Action(OpenHealth));
   if(Environment.GetCommandLineArgs().Contains("--demo-alert"))BeginInvoke(new Action(()=>Talk(false,true)));
   Receive.Live.Start();
   _=Collect();
  };
  if(Environment.GetCommandLineArgs().Contains("--actions"))Shown+=(_,_)=>BeginInvoke(new Action(()=>OpenNest("actions")));
  if(Environment.GetCommandLineArgs().Contains("--settings"))Shown+=(_,_)=>BeginInvoke(new Action(()=>OpenNest("general")));
 }
 sealed class Lilac:ProfessionalColorTable{
  public override Color ToolStripDropDownBackground=>Color.FromArgb(254,251,255);
  public override Color MenuItemSelected=>Color.FromArgb(238,230,255);
  public override Color MenuItemBorder=>MenuItemSelected;
  public override Color MenuBorder=>Color.FromArgb(222,212,238);
  public override Color ImageMarginGradientBegin=>ToolStripDropDownBackground;
  public override Color ImageMarginGradientMiddle=>ToolStripDropDownBackground;
  public override Color ImageMarginGradientEnd=>ToolStripDropDownBackground;
 }
}






