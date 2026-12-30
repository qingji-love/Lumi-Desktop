using System.Diagnostics.Eventing.Reader;
using System.Xml.Linq;
using W=System.Windows;
using C=System.Windows.Controls;
record ListenHit(string Path,DateTime When,int Id,int Port,int Protocol);
static class Cooperate{
 const string Channel="Microsoft-Windows-Windows Firewall With Advanced Security/Firewall";
 static string Marker=>System.IO.Path.Combine(Preferences.Folder,"private-notice.pending");
 static dynamic Policy()=>Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2",true));
 static EventLogWatcher monitor,audit,probe,extra;
 static int count,failed;
 public static bool Observing=>probe!=null;
 public static string ProbeStatus=>Volatile.Read(ref failed)!=0?"监听中断，请停止后重试":Observing?$"只读测试中  ·  本次收到 {Volatile.Read(ref count)} 条事件，点刷新查看。Windows 提醒不变。":"不改系统设置，仅统计试用期间可读的拦截记录。";
 public static void EndProbe(){probe?.Dispose();extra?.Dispose();probe=extra=null;failed=0;}
 public static void BeginProbe(){
  if(Observing||Running)return;
  count=failed=0;
  try{probe=Watch(false,true);extra=Watch(true,true);}catch{EndProbe();throw;}
 }
 public static bool Running=>monitor!=null;
 public static bool Pending=>File.Exists(Marker);
 public static bool Silent=>(bool)Policy().NotificationsDisabled[2];
 public static Action<string> Alert;
 static readonly HashSet<string> sent=new(StringComparer.OrdinalIgnoreCase);
 static ListenHit Parse(EventRecord e){
  var doc=XDocument.Parse(e.ToXml());var data=doc.Descendants().Where(x=>x.Name.LocalName=="Data");
  string Field(string key)=>data.FirstOrDefault(x=>(string)x.Attribute("Name")==key)?.Value??"";
  int.TryParse(Field("Port"),out int port);int.TryParse(Field("Protocol"),out int proto);
  return new(Field(e.Id==2011?"ApplicationPath":"Application"),e.TimeCreated??DateTime.Now,e.Id,port,proto);
 }
 static EventLogQuery Query(bool security)=>new(security?"Security":Channel,PathType.LogName,security?"*[System[EventID=5031 and Provider[@Name='Microsoft-Windows-Security-Auditing']]]":"*[System[EventID=2011]]");
 public static List<ListenHit> Recent(out string note){
  var result=new List<ListenHit>();note="";
  foreach(bool security in new[]{false,true})try{
   var q=Query(security);q.ReverseDirection=true;using var reader=new EventLogReader(q);
   for(int i=0;i<30;i++){using var ev=reader.ReadEvent();if(ev==null)break;result.Add(Parse(ev));}
  }catch{note+=security?" 安全日志不可读。":" 防火墙日志不可读。";}
  return result.Where(x=>x.Path!="").OrderByDescending(x=>x.When).DistinctBy(x=>(x.Path,x.Port,x.Protocol)).Take(30).ToList();
 }
 static EventLogWatcher Watch(bool security,bool observe=false){
  var watcher=new EventLogWatcher(Query(security));
  watcher.EventRecordWritten+=(_,ev)=>{
   if(observe){
    using var sample=ev.EventRecord;
    if(ev.EventException!=null||sample==null)Interlocked.Exchange(ref failed,1);else Interlocked.Increment(ref count);
    return;
   }
   try{
    if(ev.EventException!=null){Alert?.Invoke("");return;}
    using var record=ev.EventRecord;var hit=Parse(record);
    lock(sent)if(hit.Path!=""&&((int)Policy().CurrentProfileTypes&2)!=0&&sent.Add(hit.Path))Alert?.Invoke(System.IO.Path.GetFileName(hit.Path));
   }catch{Alert?.Invoke("");}
  };
  try{watcher.Enabled=true;return watcher;}catch{watcher.Dispose();throw;}
 }
 internal static void CheckReaders(){
  using var one=Watch(false);using var two=Watch(true);BeginProbe();EndProbe();
  _=Recent(out var note);if(note.Length!=0)throw new IOException(note);
 }
 public static void Start(){
  if(Running||Silent||Pending||Alert==null)throw new IOException("请先核对当前通知状态，或从桌宠入口打开管家。");
  dynamic p=Policy();
  if(!p.FirewallEnabled[2]||((int)p.CurrentProfileTypes&2)==0)throw new IOException("需要连接已启用防火墙的专用网络。");
  EndProbe();lock(sent)sent.Clear();
  try{
   monitor=Watch(false);audit=Watch(true);
   Directory.CreateDirectory(Preferences.Folder);
   using(var file=new FileStream(Marker,FileMode.CreateNew)){file.WriteByte(1);file.Flush(true);}
   p.NotificationsDisabled[2]=true;
   if(!Silent)throw new IOException("系统策略未允许切换。");
  }catch{Stop();throw;}
 }
 public static void Stop(){
  if(Pending){
   dynamic p=Policy();if(Silent)p.NotificationsDisabled[2]=false;
   if(Silent)throw new IOException("通知尚未恢复，请在 Windows 防火墙设置中核对专用网络提醒。");
   File.Delete(Marker);
  }
  monitor?.Dispose();audit?.Dispose();monitor=audit=null;
 }
}
sealed partial class Wall{
 const string Inbound="Lumi private inbound ";
 static bool InRule(dynamic r)=>((string)r.Name).StartsWith(Inbound)&&Guid.TryParseExact(((string)r.Name)[Inbound.Length..],"N",out _)&&r.Grouping=="Lumi"&&r.Direction==1&&r.Action==1&&r.Profiles==2;
 readonly C.StackPanel incoming=new();
 public void Inbox(){
  incoming.Children.Clear();
  var header=Easy.Row();header.Children.Add(Easy.Button("返回应用联网",()=>OpenOutgoing?.Invoke()));
  var state=Easy.Text("读取中…",14,true);Easy.Banner(header,state);state.Width=338;header.Children[0].SetValue(W.FrameworkElement.MarginProperty,new W.Thickness(16,0,0,0));header.Children.Add(state);
  header.Children.Add(Easy.Button("刷新",Inbox));incoming.Children.Add(header);
  var tip=Easy.Text("Windows 负责拦截。龙龙只能提醒系统有记录的事件，可能漏报。历史记录不表示现在还被拦截。",13);
  tip.TextWrapping=W.TextWrapping.Wrap;tip.MaxWidth=788;tip.Margin=new(0,14,0,12);incoming.Children.Add(tip);
  var list=new C.StackPanel();incoming.Children.Add(new C.ScrollViewer{Height=345,Content=list,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto});
  try{
   if(!Cooperate.Running){
    var line=Easy.Row();line.Margin=new(0,0,0,12);line.Children.Add(Easy.Button(Cooperate.Observing?"停止只读测试":"只读测试",()=>{
     if(Cooperate.Observing)Cooperate.EndProbe();else Cooperate.BeginProbe();Inbox();
    }));line.Children.Add(Easy.Text(Cooperate.ProbeStatus,13,true));list.Children.Add(line);
   }
   bool silent=Cooperate.Silent;
   state.Text=Cooperate.Running&&silent?"专用网络 · 龙龙提醒试用中":silent?"专用网络 · Windows 入站提醒已关闭":"专用网络 · Windows 提醒开启";
   if(Cooperate.Pending||!silent)header.Children.Add(Easy.Button(Cooperate.Pending?"恢复系统提醒":"试用龙龙提醒",()=>{
    if(Cooperate.Pending)Cooperate.Stop();
    else if(W.MessageBox.Show("仅暂停专用网络中应用开始监听时的 Windows 提示，影响本机其他用户。公用网络、域、防火墙和病毒警报保持原状。\n\n龙龙仅对能读到的拦截事件提醒，可能漏报。正常退出时恢复，异常退出需重新打开龙龙或在系统中手动恢复。确定试用？","试用提醒协作",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)==W.MessageBoxResult.Yes)Cooperate.Start();
    Inbox();
   }));
   foreach(dynamic r in Policy().Rules)if(InRule(r)){
    string id=r.Name,path=r.ApplicationName;
    var row=Easy.Row();row.Children.Add(Easy.Pair("龙龙的专用网络例外  ·  "+r.LocalPorts,path,491));
    row.Children.Add(Easy.Button("撤销例外",()=>{
     if(W.MessageBox.Show("撤销此例外？\n"+path,"网络权限",W.MessageBoxButton.YesNo)!=W.MessageBoxResult.Yes)return;
     dynamic rules=Policy().Rules;dynamic rule=rules.Item(id);if(InRule(rule)&&rule.ApplicationName==path)rules.Remove(id);Inbox();
    }));list.Children.Add(Easy.Card(row));
   }
   var hits=Cooperate.Recent(out var note);
   list.Children.Add(Easy.Text("最近的入站拦截  ·  不确定时保持阻止即可。只对可信程序开放局域网。"+note,13,true));
   if(hits.Count==0)list.Children.Add(Easy.Text("暂无可读记录，不代表没有拦截。"));
   foreach(var hit in hits){
    var row=Easy.Row();var proto=hit.Protocol==6?"TCP":"UDP";
    bool valid=hit.Port is >0 and <=65535&&hit.Protocol is 6 or 17&&Path.IsPathFullyQualified(hit.Path)&&!hit.Path.StartsWith("\\")&&hit.Path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&!hit.Path.Contains('%');
    row.Children.Add(Easy.Pair($"{Path.GetFileName(hit.Path)}   ·   {hit.When:yyyy-MM-dd HH:mm}   ·   {(valid?proto+" "+hit.Port:"端口未知")}   ·   {hit.Id}",hit.Path,478));
    if(valid)row.Children.Add(Easy.Button("允许局域网…",()=>Allow(hit)));
    list.Children.Add(Easy.Card(row));
   }
  }catch(Exception e){state.Text="读取失败";list.Children.Add(Easy.Text(e.Message));}
 }
 void Allow(ListenHit h){
  if(!SweepEngine.Safe(h.Path)||!File.Exists(h.Path))throw new IOException("程序已移动或路径不可靠。");
  if(W.MessageBox.Show($"允许同一子网内的设备连接此程序？请核对它仍是你信任的版本。\n{h.Path}\n仅专用网络，{(h.Protocol==6?"TCP":"UDP")} 端口 {h.Port}。此例外持续有效，其他阻止策略仍然优先。","添加 Windows 防火墙例外",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
  dynamic rules=Policy().Rules;
  foreach(dynamic r in rules)if(InRule(r)&&string.Equals((string)r.ApplicationName,h.Path,StringComparison.OrdinalIgnoreCase)&&r.Protocol==h.Protocol&&r.LocalPorts==h.Port.ToString())throw new IOException("已有此例外。");
  dynamic rule=Com("FWRule");rule.Name=Inbound+Guid.NewGuid().ToString("N");rule.Grouping="Lumi";rule.ApplicationName=h.Path;rule.Direction=1;rule.Profiles=2;rule.Protocol=h.Protocol;rule.LocalPorts=h.Port.ToString();rule.RemoteAddresses="LocalSubnet";rule.Action=1;rule.Enabled=true;rules.Add(rule);Inbox();
 }
}
