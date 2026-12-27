using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.Json;

record Volume(string Drive,long Free,long Total){
 public double Used=>100.0*(Total-Free)/Total;
 public bool Live{get;init;}
}
record TaskLoad(string Name,int Id,long Memory,double? Cpu){
 public bool IsSelf=>Id==Environment.ProcessId;
 public static string ManagerName="小龙娘管家";
 public string DisplayName=>IsSelf?ManagerName+" · "+Name:Name;
 public bool Matches(string term)=>term.Length==0||DisplayName.Contains(term,StringComparison.OrdinalIgnoreCase)||
  (Name+".exe").Contains(term,StringComparison.OrdinalIgnoreCase)||Id.ToString().Contains(term);
 public long Birth;
 public double? Gpu,Io;
 public long? Vram;public bool Local;
 public System.Windows.Media.ImageSource Icon=>SafeTask.Picture(Id);
}
record Reading(DateTimeOffset Time,double? Cpu,long Total,long Free,double? Down,double? Up,Volume[] Drives,TaskLoad[] Tasks){
 public Extras Extra=new(null,null,null);
 public HardwareSnapshot Hardware{get;init;}
 public double? Ram=>Total>0?100.0*(Total-Free)/Total:null;
 public string Advice(){
  var low=Drives.Where(d=>d.Live&&d.Used>=90).Select(d=>d.Drive).ToArray();
  if(low.Length>0)return string.Join("、",low)+" 可用空间不足 10%，建议检查大文件。";
  if(Ram>=90)return "内存占用超过九成，可以看看哪些进程占用较多。";
  if(Cpu>=90)return "这次 CPU 占用较高，看看接下来是否持续吧。";
  if(Ram==null||Cpu==null||Drives.Length==0||Drives.Any(d=>!d.Live))return "部分指标暂时不可用，已显示能读取的数据。";
  return "当前负载平稳，已读取的分区都还有一成以上空间。";
 }
}
sealed class Sampler:IDisposable {
 Meters meters;
 public void Dispose()=>meters?.Dispose();
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx([In,Out] ulong[] data);
 ulong oldIdle,oldTotal;
 Dictionary<string,(long rx,long tx)> links=new();
 Dictionary<int,(long start,double time)> prior=new();
 double netAt,procAt;
 static double Now=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
 public void EndOverview(){
  if(meters?.OverviewOnly==true){meters.Dispose();meters=null;}
 }
 public Reading Poll(bool detail,bool overview=false,bool includeTasks=true){
  double? cpu=null,down=null,up=null;
  if(GetSystemTimes(out var idle,out var k,out var u)){
   var total=k+u;
   if(oldTotal!=0&&total>oldTotal&&idle>=oldIdle)cpu=Math.Clamp(100*(1-(idle-oldIdle)/(double)(total-oldTotal)),0,100);
   oldIdle=idle;oldTotal=total;
  }
  ulong[] m=new ulong[8];m[0]=64;
  if(!GlobalMemoryStatusEx(m))m[1]=m[2]=0;
  double now=Now;
  var next=new Dictionary<string,(long,long)>();
  try{
   foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
    if(nic.OperationalStatus!=OperationalStatus.Up||nic.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
    try{
     var st=nic.GetIPStatistics();long rx=st.BytesReceived,tx=st.BytesSent;
     next[nic.Id]=(rx,tx);
     if(now>netAt&&links.TryGetValue(nic.Id,out var prev)&&rx>=prev.rx&&tx>=prev.tx){
      down=(down??0)+(rx-prev.rx)/(now-netAt);up=(up??0)+(tx-prev.tx)/(now-netAt);
     }
    }catch(NetworkInformationException){}
   }
  }catch(NetworkInformationException){}
  links=next;netAt=now;
  var rows=new List<TaskLoad>();
  if(overview&&!detail){
   prior.Clear();
   if(meters?.OverviewOnly!=true){meters?.Dispose();meters=new(overviewOnly:true);}
   return new(DateTimeOffset.Now,cpu,(long)m[1],(long)m[2],down,up,[],[]){Extra=meters.Update(rows)};
  }
  EndOverview();
  if(detail)meters??=new();
  if(detail&&includeTasks){
   var current=new Dictionary<int,(long,double)>();
   double at=Now;
   foreach(var p in Process.GetProcesses()){
    using(p)try{
     if(p.Id==0)continue;
     var name=p.ProcessName;long memory=p.WorkingSet64;double? pct=null;
     try{
      long start=p.StartTime.Ticks;double t=p.TotalProcessorTime.TotalSeconds;
      current[p.Id]=(start,t);
      if(prior.TryGetValue(p.Id,out var last)&&last.start==start&&at>procAt&&t>=last.time)
       pct=Math.Min(100,100*(t-last.time)/(at-procAt)/Environment.ProcessorCount);
     }catch(Exception e)when(e is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException){}
     var task=new TaskLoad(name,p.Id,memory,pct){Birth=current.GetValueOrDefault(p.Id).Item1};
     rows.Add(task);if(task.Birth!=0)meters.Io(p,task);
    }catch(Exception e)when(e is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException){}
   }
   prior=current;procAt=at;
  }else{
   prior.Clear();
   if(!detail){meters?.Dispose();meters=null;}
  }
  var hardware=detail?DiskLabels.Store.Current.Snapshot:null;
  var extra=meters?.Update(rows)??new(null,null,null);
  var volumes=meters?.Capacity(hardware?.Drives??[])??[];
  return new(DateTimeOffset.Now,cpu,(long)m[1],(long)m[2],down,up,volumes,rows.ToArray()){Extra=extra,Hardware=hardware};
 }
}
sealed class Journal(string dir) {
 public static readonly string Folder=Path.Combine(Preferences.Folder,"Vitals");
 public void Append(Reading r,bool enabled=true){
  if(!enabled)return;
  Directory.CreateDirectory(dir);
  var date=r.Time.LocalDateTime.Date;
  var path=Path.Combine(dir,$"lumi-{date:yyyy-MM-dd}.jsonl");
  foreach(var f in Directory.EnumerateFiles(dir,"lumi-????-??-??.jsonl")){
   var name=Path.GetFileNameWithoutExtension(f);
   if(DateTime.TryParseExact(name[5..],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var day)&&day<date.AddDays(-6))File.Delete(f);
  }
  if(File.Exists(path)&&new FileInfo(path).Length>=2*1024*1024)throw new IOException("limit");
  File.AppendAllText(path,JsonSerializer.Serialize(new{r.Time,r.Cpu,r.Total,r.Free,r.Down,r.Up})+Environment.NewLine);
 }
}


