using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using A=System.Windows.Media.Animation;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using System.Globalization;
using static System.Math;

sealed partial class Nest{
 U.Button oldGreeting;
 Dialogue homeTalk,fanTalk,workTalk;
 sealed class Dialogue:U.Grid{
  readonly Nest nest;
  readonly U.TextBlock text,mark,where;
  readonly W.Threading.DispatcherTimer clock=new();
  readonly Action more;
  string line="";
  int[] offsets=[];
  int shown;
  public Dialogue(Nest owner,Action next,string tool,Action use){
   nest=owner;more=next;
   Height=137;Width=900;
   var glass=Put(this,new U.Grid{ClipToBounds=true,IsHitTestVisible=false},0,34);
   var sample=new M.VisualBrush{AutoLayoutContent=false,ViewboxUnits=M.BrushMappingMode.Absolute,Stretch=M.Stretch.Fill};
   var frost=Put(glass,new U.Border{Background=sample,Effect=new M.Effects.BlurEffect{Radius=25,RenderingBias=M.Effects.RenderingBias.Performance}},-28,-28,-28,-28);
   void Align(){
    if(!IsVisible||!frost.IsArrangeValid||frost.ActualWidth<=0||frost.ActualHeight<=0||frost.FindCommonVisualAncestor(owner.wallpaperPlane)==null)return;
    var crop=frost.TransformToVisual(owner.wallpaperPlane).TransformBounds(new W.Rect(frost.RenderSize));
    if(!crop.IsEmpty&&crop.Width>0&&crop.Height>0&&sample.Viewbox!=crop)sample.Viewbox=crop;
   }
   IsVisibleChanged+=(_,_)=>{sample.Visual=IsVisible?owner.wallpaperPlane:null;if(IsVisible)Align();};
   LayoutUpdated+=(_,_)=>Align();
   var bg=Gradient("#8020272D","#740A2029");
   var body=Put(this,new U.Border{Background=bg,BorderBrush=Gradient("#C6FFE1A4","#65E5EBDF"),BorderThickness=new(0,1,0,1)},0,34);
   var ink=new U.Grid{ClipToBounds=true};body.Child=ink;
   var plate=Put(this,Line());plate.HorizontalAlignment=H.Left;plate.VerticalAlignment=V.Top;
   plate.Effect=new M.Effects.DropShadowEffect{BlurRadius=8,ShadowDepth=1,Opacity=.95};
   Put(plate,Type("清 姬",22,"#FFE6AE",true));
   Put(plate,Type("K I Y O H I M E",13,"#FFECC8",false,"Georgia"),14,5);
   var field=new U.Grid();
   text=Put(field,Type("",23,"#FFFDF3"),28,9,48,0);
   text.VerticalAlignment=V.Top;text.TextWrapping=W.TextWrapping.Wrap;text.LineHeight=29;
   text.TextTrimming=W.TextTrimming.CharacterEllipsis;text.MaxHeight=59;
   text.Effect=new M.Effects.DropShadowEffect{ShadowDepth=1,BlurRadius=4,Opacity=.68};
   mark=Put(field,Type("▼",14,Sand),0,0,23,9);
   mark.HorizontalAlignment=H.Right;mark.VerticalAlignment=V.Bottom;
   var advance=Put(ink,KeyButton("点击显示整句，再点换一句",field,Advance,double.NaN,68));
   advance.HorizontalContentAlignment=H.Stretch;advance.VerticalAlignment=V.Top;
   var foot=Put(ink,new U.Grid{Height=29,VerticalAlignment=V.Bottom},28,0,16,3);
   where=Put(foot,Type("",16,"#D3E5EE"));where.HorizontalAlignment=H.Left;
   foot.Effect=new M.Effects.DropShadowEffect{BlurRadius=4,ShadowDepth=1,Opacity=.85};
   var commands=Put(foot,Line());commands.HorizontalAlignment=H.Right;
   void Tool(string label,Action action,double w){
    var b=Put(commands,KeyButton(label,Type(label,16,"#E1F0F4"),action,w,27));
    b.ToolTip=null;b.Focusable=false;
   }
   if(tool.StartsWith("HIDE")){
    owner.wave=Put(commands,Line());owner.wave.Width=42;
    for(int i=0;i<7;i++)Put(owner.wave,new U.Border{Width=3,Height=3,VerticalAlignment=V.Center,CornerRadius=new(2),Background=Brush(Sand)},1);
    owner.wave.Visibility=W.Visibility.Hidden;
    owner.levelTimer.Tick+=(_,_)=>owner.ShowLevel();
    var voiceText=Type("",16,"#FFE6AE");
    var toggle=Put(commands,KeyButton("切换清姬语音",voiceText,()=>owner.ToggleSeaVoice(),88,27));
    toggle.Focusable=false;
    owner.voiceStatus=voiceText;owner.ShowVoiceState();
    Put(commands,Rule(12));
    Tool("牵绊",()=>owner.ReadScene(1),72);
    Tool("再临",()=>owner.ReadScene(2),72);
    Tool("闲谈",()=>owner.ReadScene(3),72);
    Tool("生日",()=>owner.ReadScene(4),72);
    Put(commands,Rule(12));
   }
   Tool("NEXT   换一句",Advance,140);Put(commands,Rule(12));Tool(tool,use,142);
   MouseLeftButtonUp+=(_,e)=>e.Handled=true;
   clock.Tick+=(_,_)=>{
    if(!IsVisible||!nest.AnimateShell||shown>=offsets.Length){Finish();return;}
    int end=++shown==offsets.Length?line.Length:offsets[shown];
    text.Text=line[..end];
    if(shown==offsets.Length){Finish();return;}
    clock.Interval=TimeSpan.FromMilliseconds("，、。？！…".Contains(line[end-1])?137:42);
   };
   IsVisibleChanged+=(_,_)=>{if(IsVisible)Begin();else{clock.Stop();mark.BeginAnimation(OpacityProperty,null);}};
  }
  public void Tell(string words,string context="浮光海风"){
   where.Text=context=="浮光海风"?nest.SeaTitle:context;
   if(this==nest.homeTalk)nest.VoiceLine(words);
   if(!words.Contains("主人这个概念"))words=words.Replace("主公","御主").Replace("主人","御主");
   line="「"+words.Trim().Trim('「','」')+"」";
   text.FontSize=line.Length>52?21:23;
   text.ToolTip=line.Length>46?line:null;
   W.Automation.AutomationProperties.SetName(text,line);
   Begin();
  }
  void Begin(){
   clock.Stop();mark.BeginAnimation(OpacityProperty,null);
   if(!IsVisible||!nest.AnimateShell||line.Length==0){text.Text=line;mark.Opacity=1;return;}
   offsets=StringInfo.ParseCombiningCharacters(line);shown=0;text.Text="";mark.Opacity=0;
   clock.Interval=TimeSpan.FromMilliseconds(85);clock.Start();
  }
  void Finish(){
   clock.Stop();text.Text=line;mark.Opacity=1;
   if(nest.AnimateShell&&IsVisible)mark.BeginAnimation(OpacityProperty,new A.DoubleAnimation(1,.34,TimeSpan.FromSeconds(.84)){AutoReverse=true,RepeatBehavior=A.RepeatBehavior.Forever});
  }
  void Advance(){if(clock.IsEnabled)Finish();else more();}
 }
 void SyncDialogue(){
   if(homeTalk==null)return;
   oldGreeting.Visibility=Sea?W.Visibility.Collapsed:W.Visibility.Visible;
   homeTalk.Visibility=Sea?W.Visibility.Visible:W.Visibility.Collapsed;
   if(Sea&&homeTalk.IsVisible)homeTalk.Tell(signatureLine);
 }
 static readonly Lazy<string> defaultSeaLines=new(()=>{
   try{
     using var doc=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(KiyohimeRuntime.Root,"Sea","theme.json")));
     if(doc.RootElement.TryGetProperty("seaScript",out var field)){
       var t=new ThemeStyle{SeaScript=field.GetString()?.Replace("\r\n","\n")};
       if(t.Valid()&&t.SeaScript!="")return t.SeaScript;
     }
   }catch(Exception e)when(e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException){}
   return ThemeStyle.DefaultScript;
 });
 string Quote(int i){
   var script=appearance.Theme?.SeaScript;
   return (string.IsNullOrEmpty(script)?defaultSeaLines.Value:script).Replace("\r\n","\n").Split('\n')[i];
 }
 static readonly int[][] scenes=[[],[6,7,8,9,10,11],[0,1,2,3,4,5],[12,13,14,15,16,17,18],[19]];
 static readonly string[] labels=["浮光海风","牵绊","再临","闲谈","生日"];
 int scene,position;
 void ReadScene(int id){
   if(!Sea)return;
   position=scene==id?(position+1)%scenes[id].Length:0;scene=id;
   var rows=scenes[id];
   nextSignature=DateTime.Now.AddSeconds(45);
   homeTalk.Tell(Quote(rows[position]),labels[id]+(rows.Length>1?$"    {position+1} / {rows.Length}":""));
 }
 void NextHome(){
   if(scene!=0&&position+1<scenes[scene].Length)ReadScene(scene);
   else {scene=0;UpdateGreeting(true);}
 }
 void BuildDialogue(){
   sky.AudioFocusLost+=StopSeaVoice;
   Closed+=(_,_)=>StopSeaVoice();
   homeTalk=new(this,NextHome,"HIDE   看海",()=>Pure(true));
   homeTalk.IsVisibleChanged+=(_,_)=>{if(!homeTalk.IsVisible)StopSeaVoice();};
   fanTalk=new(this,()=>FanLine(true),"ALL   全部功能",()=>OpenFinder(false));
   workTalk=new(this,()=>WorkLine(current,Area(current),true),"BACK   返回",Back){Width=946};
   var box=Put(hud,new U.Viewbox{Child=homeTalk,HorizontalAlignment=H.Right,VerticalAlignment=V.Bottom,Stretch=M.Stretch.Uniform});
   void Size(){
    box.Width=Min(hud.ActualWidth*.51,hud.ActualHeight*1.04);
    box.Margin=new(0,0,hud.ActualWidth*.045,Max(84,hud.ActualHeight*.123));
   }
   Loaded+=(_,_)=>{if(Sea&&homeTalk.IsVisible){Speak(Quote(0));nextSignature=DateTime.Now.AddSeconds(45);}};
   hud.SizeChanged+=(_,_)=>Size();Size();
   fanCanvas.Children.Add(fanTalk);fanTalk.Width=765;
   U.Canvas.SetLeft(fanTalk,774);U.Canvas.SetTop(fanTalk,682);
   SyncDialogue();
 }
 static readonly string[] fanWords=[
  "Master，电脑刚才是不是有些慢？让我瞧瞧它在忙什么吧。",
  "那些舍不得删的东西，先陪我一起整理一下，好吗？",
  "开机时总有小窗来打扰您？交给我看看吧。",
  "有陌生的文件送来吗？先放在这里，我们一起看看。",
  "咦，连不上了？别急，先看看是哪一段断了。",
  "御主想找什么软件？我陪您挑一挑。"
 ];
 static readonly string[] fanMore=[
  "御主，请吩咐吧。身为您的从者，清姬随时待命。",
  "要是有两份一模一样的照片，也要先看清存在哪儿呀。",
  "文件搬不走的话，先查查是哪个程序还在用它。",
  "刚收到的文件，先核对来源再打开，我才放心。",
  "先做个诊断吧，免得修错了地方。",
  "下载之前，别忘了和我一起核对发布者哦。"
 ];
 bool alternateFan,alternateWork;
 void FanLine(bool next=false){
   alternateFan=next&&!alternateFan;
   int i=Clamp(sectorIndex,0,5);
   fanTalk.Tell(alternateFan?Quote(new[]{1,12,4,13,18,15}[i]):fanWords[i],sectors[i].Name);
 }
 void WorkLine(string route,int area,bool next=false){
   if(area<0)return;
   alternateWork=next&&!alternateWork;
   string words=route switch{
    "health"=>"御主，想看看现在是哪个程序最忙吗？去进程管理瞧瞧吧。",
    "well"=>"开机花了多久，硬盘还好吗？我们一项一项看。",
    "procs"=>"先按内存占用排个序吧。要结束程序，记得先保存。",
    "files"=>"先挑个盘吧，我陪您找找，哪些文件占的地方最多。",
    "repeat"=>"两份看起来一样的文件，也可能各有用处哦。",
    "cache"=>"清理缓存之前，先把用到它的程序关掉吧。",
    "wechat"=>"聊天里收到的照片和文档，记得先留一份呀。",
    "move"=>"先选原文件夹，再挑个新位置。搬完记得核对一下。",
    "vault"=>"还惦记着刚才移走的文件？来这里看看能不能恢复。",
    "tools"=>"开机就跟来的程序都在这里。御主想先看哪一个？",
    "popup"=>"下次小窗冒出来，点一下「指向广告小窗」试试。",
    "unlock"=>"把文件拖进来吧，先看看是哪个程序占着它。",
    "guard"=>"Master，今天想先看看接收守护，还是查一查文件？",
    "guard-settings"=>"想让我留意哪些文件夹？在这里选好接收目录吧。",
    "clean"=>"先选好检查范围，等结果出来，我们再决定怎么处理。",
    "netperm"=>"要改哪个程序的联网权限？先看看路径对不对。",
    "inbox"=>"有新的连接请求吗？先核对一下程序和端口吧。",
    "aid"=>"先看看断在哪一段，再决定要不要修复吧。",
    "drivers"=>"没有网络也没关系。您带了装着驱动的 U 盘吗？",
    "market"=>"御主，输入软件名试试。下载前我陪您看看发布者。",
    "updates"=>"这次更新了些什么？先看看新旧版本的差别吧。",
    "uninstall"=>"准备卸载哪一个？重要资料可要先留好。",
    "general"=>"御主喜欢我待在桌边，还是偶尔过来陪您？",
    "actions"=>"今天想看我做些什么？选几个您喜欢的动作吧。",
    "model"=>"填好服务地址和模型名称，再试试能不能连上吧。",
    _=>fanMore[Min(5,area)]
   };
   int reply=route switch{"well"=>1,"updates"=>3,"guard"=>13,"clean"=>16,"inbox"=>18,"market"=>15,"general"=>14,"netperm"=>17,_=>-1};
   workTalk.Tell(alternateWork?(reply<0?modules[area].Note:Quote(reply)):words,modules[area].Title+"   /   "+LocalLabel(LocalId(route)));
 }
 internal async Task CheckTalk(){
   sky.RestorePlayback(true,true);sky.SetActive(true);
   async Task Shot(string name){
    await Task.Delay(2000);frame.UpdateLayout();
    var bitmap=new M.Imaging.RenderTargetBitmap((int)frame.ActualWidth,(int)frame.ActualHeight,96,96,M.PixelFormats.Pbgra32);
    bitmap.Render(frame);var enc=new M.Imaging.PngBitmapEncoder();enc.Frames.Add(M.Imaging.BitmapFrame.Create(bitmap));
    using var stream=File.Create(name+".png");enc.Save(stream);
   }
   Width=1280;Height=752;await Task.Delay(1600);await Shot("Home");
   if(Environment.GetEnvironmentVariable("SEA_TRY_ZIP") is string zip){
     var imported=ReadTheme(zip,Path.Combine(Path.GetTempPath(),"LumiCheck-"+Guid.NewGuid().ToString("N")));
     if(imported.Theme.SeaScript!=defaultSeaLines.Value||!scenes.SelectMany(s=>s).Order().SequenceEqual(Enumerable.Range(0,20)))throw new InvalidDataException("Script mismatch");
     File.WriteAllText("script-check.txt","20/20");
     ClearThemes();
   }
   for(int i=0;i<6;i++)ReadScene(1);
   await Task.Delay(2700);await Shot("Bond");
   ReadScene(4);await Shot("Birthday");
   OpenSectors();SelectSector(0);await Shot("Fan");
   SelectSector(5);await Shot("StoreFan");Navigate("market");await Shot("Work");
   Width=960;Height=582;Navigate("guard");await Shot("Small");
   Back();await Shot("SmallFan");
   CloseSectors();await Task.Delay(1700);await Shot("Return");
 }
}
