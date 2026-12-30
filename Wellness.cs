using System.Diagnostics;
using System.Text.Json;
using C=System.Windows.Controls;
using W=System.Windows;
record DriveCheck(string Model,string Media,string Health,string Letters,bool? Predict,int? Temp,long? Hours,ulong? Read,ulong? Write);
record BootCheck(string When,double Seconds,double Main,double After,int Apps);
record Failure(string When,int Id);
record MachineCheck(DriveCheck[] Disks,BootCheck[] Boots,Failure[] Events,bool Available,double? Cpu,double? Gpu);
record PerfSample(DateTimeOffset Time,double? Cpu,long Total,long Free);
static class Maintenance{
 static string History=>Path.Combine(Preferences.Folder,"maintenance.txt");
 public static void Log(string action,int count=1){
  if(count<=0)return;
  try{
   Directory.CreateDirectory(Preferences.Folder);
   var entries=Recent().Prepend($"{DateTime.Now:yyyy-MM-dd HH:mm}    {action}    {count} 项").Take(50).ToArray();
   File.WriteAllLines(History+".new",entries);File.Move(History+".new",History,true);
  }catch{}
 }
 public static string[] Recent(){try{return File.ReadLines(History).Take(50).ToArray();}catch{return [];}}
}
sealed class Wellness:C.StackPanel{
 readonly C.StackPanel rows=new();
 readonly C.TextBlock state=Easy.Text("点击刷新读取本机数据",13);
 readonly C.Button cloud;
 readonly Action<string> go;
 internal MachineCheck Snapshot{get;private set;}
 string summary;
 bool busy;
 public Wellness(Action<string> nav){
  go=nav;VerticalAlignment=W.VerticalAlignment.Center;
  var head=Easy.Row();Children.Add(head);var label=Easy.Text("健康体检",24,true);Easy.Banner(head,label,54);label.Width=156;head.Children.Add(label);
  head.Children.Add(Easy.Button("性能监控",()=>go("health")));
  head.Children.Add(Easy.Button("系统日志  ›",()=>go("journal")));
  head.Children.Add(Easy.Button("启动项与恢复",()=>go("startup")));
  head.Children.Add(Easy.Button("刷新",Refresh));
  head.Children.Add(cloud=Easy.Button("请 AI 分析",Ask));cloud.IsEnabled=false;
  state.Margin=new(0,10,0,12);Children.Add(state);
  Children.Add(rows);
 }
 public static async Task<MachineCheck> Read(){
  using var source=typeof(Wellness).Assembly.GetManifestResourceStream("Lumi.Wellness.ps1");
  using var reader=new StreamReader(source);
  var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe")){
   CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=System.Text.Encoding.UTF8,
   ArgumentList={"-NoProfile","-NonInteractive","-EncodedCommand",Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(reader.ReadToEnd()))}
  };
  using var p=Process.Start(psi);using var timeout=new CancellationTokenSource(35000);
  var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();
  try{await p.WaitForExitAsync(timeout.Token);}catch{if(!p.HasExited)p.Kill();throw new IOException("读取超时，请稍后重试。");}
  await error;
  if(p.ExitCode!=0)throw new IOException("系统未能返回健康数据。");
  return JsonSerializer.Deserialize<MachineCheck>(await output);
 }
 static string Temperature(double? n)=>n is >0 and <150?$"{n:0.#} °C":"未读到";
 static string Performance(){
  try{
   var samples=new List<PerfSample>();
   foreach(var f in Directory.EnumerateFiles(Journal.Folder,"lumi-*.jsonl").OrderByDescending(x=>x).Take(2))
    foreach(var line in File.ReadLines(f)){
     try{var s=JsonSerializer.Deserialize<PerfSample>(line);if(s.Time>DateTimeOffset.Now.AddHours(-24)&&s.Time<=DateTimeOffset.Now&&s.Cpu.HasValue&&s.Total>0)samples.Add(s);}catch{}
    }
   if(samples.Count>0){
    int c=samples.Count(x=>x.Cpu>=85),m=samples.Count(x=>100.0*x.Free/x.Total<=10);
    return $"近 24 小时共 {samples.Count} 次采样，CPU 达 85% 有 {c} 次，内存达 90% 有 {m} 次。"+(m>0?"查看内存占用排行。":c>0?"查看 CPU 排行。":"仅代表采样时刻。");
   }
  }catch{}
  return "近 24 小时暂无可用体检记录，可在实时体检页开启本地日志。";
 }
 void Card(string title,string value,string hint){
  var p=new C.StackPanel();var header=Easy.Row();var t=Easy.Text(title,15,true);t.Width=title.Length>12?340:228;t.Margin=new(0,0,18,0);t.ToolTip=title;header.Children.Add(t);header.Children.Add(Easy.Text(value,14,true,"#A8D4FF"));p.Children.Add(header);
  var h=Easy.Text(hint,13,false,"#BCCDE6");h.Margin=new(0,5,0,0);h.TextWrapping=W.TextWrapping.Wrap;p.Children.Add(h);
  var tile=Easy.Card(p);rows.Children.Add(tile);Easy.Reveal(tile,Math.Min(150,rows.Children.Count*30));
 }
 public async void Refresh(){
  if(busy)return;busy=true;
  if(Snapshot==null){
   rows.Children.Clear();
   var cards=new C.Primitives.UniformGrid{Columns=2};rows.Children.Add(cards);foreach(var name in new[]{"开机速度","温度快照","磁盘健康与 SMART","系统事件"}){
    var waiting=Easy.Pair(name,"正在读取 Windows 提供的数据…",double.NaN);
    waiting.Children.Add(new C.ProgressBar{IsIndeterminate=true,Height=3,Margin=new(0,10,0,2),Foreground=SectorArt.Ink("#6476CF")});
    var tile=Easy.Card(waiting);tile.Padding=new(18,22,18,22);cards.Children.Add(tile);Easy.Reveal(tile,cards.Children.Count*35);
   }
  }
  cloud.IsEnabled=false;state.Text="正在读取最近开机、磁盘和系统事件…";
  try{var data=await Read();Render(data);}
  catch(Exception){if(Snapshot==null)rows.Children.Clear();state.Text="本次读取未完成，旧数据可能已过时。请确认 Windows 管理服务可用。";}
  finally{busy=false;}
 }
 public void Render(MachineCheck data){
  Snapshot=data;rows.Children.Clear();var perf=Performance();
  var b=data.Boots.FirstOrDefault();
  string start=b==null?"未读到开机日志":$"最近一次 {b.Seconds:0.#} 秒   ·   启动应用 {b.Apps} 个";
  var avg=data.Boots.Skip(1).Select(x=>x.Seconds).DefaultIfEmpty(0).Average();
  var comparison=avg>0?$"比前 {data.Boots.Length-1} 次平均{(b.Seconds>avg?"慢":"快")} {Math.Abs(b.Seconds-avg):0.#} 秒。":"";
  Card("开机速度",start,b==null?"系统没有提供启动诊断数据。":$"{b.When}    主启动 {b.Main:0.#} 秒，启动后处理 {b.After:0.#} 秒。{comparison}可暂停不用的自启程序。");
  Card("温度快照",$"CPU   {Temperature(data.Cpu)}       显卡   {Temperature(data.Gpu)}",data.Cpu==null?"未检测到可读取的 CPU 温度传感器。支持已运行的 LibreHardwareMonitor 或 OpenHardwareMonitor。":"取可用 CPU 核心或封装最高读数。点击刷新重新测量。");
  var bad=data.Disks.Count(d=>d.Health is "Warning" or "Unhealthy"||d.Predict==true||d.Read>0||d.Write>0);
  Card("磁盘健康与 SMART",bad>0?$"{bad} 块需关注，先备份重要文件":$"读到 {data.Disks.Length} 块磁盘",bad>0?"避免反复全盘扫描。建议备份后使用厂商工具检测。":"以下为系统与设备上报的状态，不包含逐扇区坏道检测。未读到的指标用 — 表示。");
  string Smart(DriveCheck d)=>d.Predict switch{true=>"预测故障",false=>"未报故障",_=>"未提供"};
  string Health(DriveCheck d)=>d.Health switch{"Healthy"=>"正常","Warning"=>"警告","Unhealthy"=>"异常",_=>"未知"};
  foreach(var d in data.Disks){
   Card($"{d.Letters}   {d.Model}",$"{d.Media}   ·   {Health(d)}   ·   {Temperature(d.Temp)}",$"SMART  {Smart(d)}      通电小时  {d.Hours?.ToString()??"—"}      无法纠正的错误    读  {d.Read?.ToString()??"—"}    写  {d.Write?.ToString()??"—"}");
  }
  int blue=data.Events.Count(e=>e.Id==1001),lost=data.Events.Count(e=>e.Id==41),unexpected=data.Events.Count(e=>e.Id==6008);
  string events=data.Available?$"崩溃报告 {blue} 条   ·   异常重启 {lost} 条   ·   意外关机 {unexpected} 条":"未能读取系统日志";
  Card("近 30 天蓝屏与异常关机",events,"同一次故障可能留下多条记录，不能按总数认定故障次数或原因。若反复重启，先备份，再按时间对照可靠性历史记录。");
  Card("性能记录","体检日志采样",perf);
  rows.Children.Add(Easy.Button("查看资源占用排行",()=>go("procs")));
  var recent=Maintenance.Recent();
  Card("本地维护历史",$"最近 {recent.Length} 条","可在启动项中恢复暂停的项目，或到暂存区还原未清空的文件。永久删除无法撤销。");
  rows.Children.Add(Easy.Button("打开清理暂存区",()=>go("vault")));
  state.Text=$"更新于 {DateTime.Now:HH:mm:ss}    ·    {events}    ·    事件可能重复";
  summary=string.Join("\n",new[]{start,comparison,$"CPU {Temperature(data.Cpu)}，显卡 {Temperature(data.Gpu)}",events,perf}.Concat(data.Disks.Select((d,i)=>$"磁盘{i+1} {d.Media} {Health(d)} {Temperature(d.Temp)} SMART {Smart(d)}，不可纠正读写错误 {d.Read?.ToString()??"未知"}/{d.Write?.ToString()??"未知"}")));
  cloud.IsEnabled=true;
 }
 async void Ask(){
  var config=ModelConfig.Read();var evidence=summary;
  if(string.IsNullOrEmpty(config.Model)){W.MessageBox.Show("请先在管家设置的「AI 设置」配置模型。");go("model");return;}
  try{
   var address=config.Endpoint();
   if(W.MessageBox.Show(W.Window.GetWindow(this),$"本次将以下摘要发送到 {address.Host} 的 {config.Model}，可能产生费用。不会自动执行建议。\n\n{evidence}","确认健康分析",W.MessageBoxButton.YesNo,W.MessageBoxImage.Question,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
   cloud.IsEnabled=false;
   string reply=await new DragonApi(config).Reply("请用中文简明分析这些体检数据，区分事实与推测，标明缺失指标，给出可撤销的建议。\n"+evidence,null,[],default);
   var owner=W.Window.GetWindow(this);if(owner!=null)new W.Window{Title="健康建议 · AI 参考",Owner=owner,Width=580,Height=440,WindowStartupLocation=W.WindowStartupLocation.CenterOwner,Content=new C.TextBox{Text=reply,IsReadOnly=true,TextWrapping=W.TextWrapping.Wrap,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto,Padding=new(20),FontSize=16}}.ShowDialog();
  }catch(Exception e){W.MessageBox.Show(e.Message);}finally{cloud.IsEnabled=true;}
 }
}
