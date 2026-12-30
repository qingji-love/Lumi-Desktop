using System.Diagnostics.Eventing.Reader;
using System.Diagnostics;
using W=System.Windows;
using C=System.Windows.Controls;
static class ProtectionInbox{
 const string Defender="Microsoft-Windows-Windows Defender/Operational";
 const string Firewall="Microsoft-Windows-Windows Firewall With Advanced Security/Firewall";
 static readonly (string channel,string filter)[] sources=[
 (Defender,"*[System[(EventID=1116 or EventID=1117 or EventID=1118 or EventID=1119 or EventID=5001 or EventID=5010 or EventID=2001)]]"),
 (Firewall,"*[System[EventID=2011]]"),
 ("Security","*[System[EventID=5031 and Provider[@Name='Microsoft-Windows-Security-Auditing']]]")];
 static readonly List<EventLogWatcher> watchers=[];
 static readonly HashSet<string> errors=[];
 static readonly object gate=new();
 static readonly Dictionary<(int,string),DateTime> last=[];
 public static string Describe(int id)=>id switch{
  1116=>"Defender 发现威胁，请查看保护历史",
  1117=>"Defender 已采取措施，请核对处理结果",
  1118 or 1119=>"威胁处理失败，请立即查看保护历史",
  5001 or 5010=>"Defender 防护已停用，请核对防护状态",
  2001=>"Defender 更新失败，请检查安全情报更新",
  2011=>"防火墙拦截了入站连接，Windows 未能通知",
  5031=>"防火墙拦截了应用入站连接",
  _=>"安全日志监听中断，请查看系统安全提醒"};
 static void Receive(string source,EventRecordWrittenEventArgs e,Action<DragonNotice> notify){
  try{
   using var record=e.EventRecord;
   var notice=DragonNotice.Read(record);int id=notice.Id;var key=(id,notice.Key);
   lock(gate){
    if(id==0)errors.Add(source);
    if(last.Count>=256)last.Clear();
    if(last.TryGetValue(key,out var before)&&DateTime.UtcNow-before<TimeSpan.FromSeconds(10))return;
    last[key]=DateTime.UtcNow;
   }
   bool firewall=id is 2011 or 5031;
   if(firewall&&Cooperate.Running)return;
   notify(notice);
  }catch{lock(gate)errors.Add(source);try{notify(new(0,"broken",""));}catch{}}
 }
 public static void Start(Action<DragonNotice> notify){
  foreach(var s in sources){
   EventLogWatcher w=null;
   try{
    w=new EventLogWatcher(new EventLogQuery(s.channel,PathType.LogName,s.filter));
    w.EventRecordWritten+=(_,e)=>Receive(s.channel,e,notify);w.Enabled=true;watchers.Add(w);
   }catch{w?.Dispose();lock(gate)errors.Add(s.channel);}
  }
 }
 public static void Stop(){foreach(var w in watchers)w.Dispose();watchers.Clear();}
 public static bool Healthy{get{lock(gate)return watchers.Count==sources.Length&&errors.Count==0;}}
 public static string State(){lock(gate)return errors.Count>0?"部分日志监听不可用，请保留系统提醒。":watchers.Count==3?"正在监听 Defender 和防火墙日志，系统未记录的事件无法转达。":"日志监听未启动";}
 static List<string> Recent(){
  var rows=new List<(DateTime when,string message)>();
  foreach(var s in sources)try{
   using var reader=new EventLogReader(new EventLogQuery(s.channel,PathType.LogName,s.filter){ReverseDirection=true});
   for(int i=0;i<25;i++){
    using var ev=reader.ReadEvent();if(ev==null)break;
    rows.Add((ev.TimeCreated??DateTime.MinValue,$"{ev.TimeCreated:MM-dd HH:mm}    {ev.Id}    {Describe(ev.Id)}"));
   }
  }catch{rows.Add((DateTime.Now,"部分日志无法读取，请在 Windows 安全中心核对。"));}
  return rows.OrderByDescending(x=>x.when).Select(x=>x.message).Take(40).ToList();
 }
 public static void Show()=>RecordsWindow().ShowDialog();
 internal static W.Window RecordsWindow(){
  var stack=new C.StackPanel{Margin=new(18)};stack.Children.Add(Easy.Text(State(),14,true));
  var line=Easy.Row();line.Margin=new(0,12,0,12);
  line.Children.Add(Easy.Button("Windows 安全中心",()=>Process.Start(new ProcessStartInfo("windowsdefender:"){UseShellExecute=true})));
  var list=new C.ListBox{Height=342,FontSize=15,Margin=new(0,9,0,0),Background=SectorArt.Ink("#1A3B56"),Foreground=System.Windows.Media.Brushes.White,BorderThickness=new(0)};line.Children.Add(Easy.Button("刷新记录",()=>list.ItemsSource=Recent()));
  stack.Children.Add(line);stack.Children.Add(Easy.Text("最近 40 条记录，历史事件不代表当前状态。",13));stack.Children.Add(list);list.ItemsSource=Recent();
  return new W.Window{Title="系统安全提醒",Content=stack,Width=710,Height=534,Background=SectorArt.Ink("#102E46"),FontSize=15,WindowStartupLocation=W.WindowStartupLocation.CenterScreen};
 }
 public static string Report(){
  string av="未读到",fw="未读到",age="未读到",rt="未读到";
  try{
   dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true));
   dynamic service=locator.ConnectServer(".",@"root\Microsoft\Windows\Defender");
   foreach(dynamic x in service.ExecQuery("SELECT * FROM MSFT_MpComputerStatus")){
    bool Read(string n)=>(bool)x.Properties_.Item(n).Value;
    rt=Read("AMServiceEnabled")&&Read("AntivirusEnabled")&&Read("RealTimeProtectionEnabled")?"开启":"未全部开启";
    age=Convert.ToString(x.Properties_.Item("AntivirusSignatureAge").Value);if(!int.TryParse(age,out int value)||value is <0 or >=65535)age="未读到";
   }
  }catch{}
  try{
   dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true));
   dynamic svc=locator.ConnectServer(".",@"root\SecurityCenter2");
   var names=new List<string>();foreach(dynamic item in svc.ExecQuery("SELECT displayName FROM AntiVirusProduct"))names.Add((string)item.Properties_.Item("displayName").Value);
   av=string.Join("、",names);
  }catch{}
  try{
   dynamic p=Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2",true));
   fw=p.FirewallEnabled[1]&&p.FirewallEnabled[2]&&p.FirewallEnabled[4]?"全部开启":"未全部开启";
  }catch{}
  var ok=rt=="开启"&&fw=="全部开启"&&!av.Contains("腾讯")&&av.Contains("Defender")&&int.TryParse(age,out int days)&&days is >=0 and <=1;
  return (ok?"基本防护状态正常":"交接待核对，请打开 Windows 安全中心查看防护和更新")+$"\n{DateTime.Now:yyyy-MM-dd HH:mm:ss}\nDefender 服务、杀毒及实时防护    {rt}\n病毒库距今（天）    {age}\n防火墙    {fw}\n安全中心登记    {av}\n{State()}";
 }
 public static async void Review(){
  try{
   string report="";
   for(int i=0;i<6;i++){
    report=await Task.Run(Report);
    Directory.CreateDirectory(Preferences.Folder);
    File.WriteAllText(Path.Combine(Preferences.Folder,"交接检查.txt"),report);
    if(report.StartsWith("基本")||i==5)break;
    await Task.Delay(10000);
   }
   W.MessageBox.Show(report,"龙龙 · 登录后防护检查");
  }catch{W.MessageBox.Show("自动检查未完成，请在 Windows 安全中心核对保护状态。");}
 }
 public static void Test(){
  Start(_=>{});try{
   var items=Recent();File.WriteAllText("protection-check.txt",Report()+"\n历史条目 "+items.Count);
   if(!State().StartsWith("正在")||Describe(1118)==Describe(1117))throw new IOException(State());
  }finally{Stop();}
 }
}
