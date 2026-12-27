using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text.RegularExpressions;
using M=System.Windows.Media;
record PhysicalRate(string Label,double? Busy,double? Rate);
record Extras(double? Disk,double? Gpu,long? Vram,double? Active=null,PhysicalRate[] Rates=null);
sealed unsafe class Meters:IDisposable{
 [DllImport("pdh.dll")]static extern uint PdhOpenQueryW(nint source,nint user,out nint query);
 [DllImport("pdh.dll")]static extern uint PdhAddEnglishCounterW(nint query,[MarshalAs(UnmanagedType.LPWStr)] string path,nint user,out nint counter);
 [DllImport("pdh.dll")]static extern uint PdhCollectQueryData(nint query);
 [DllImport("pdh.dll")]static extern uint PdhCloseQuery(nint query);
 [DllImport("pdh.dll")]static extern uint PdhGetFormattedCounterArrayW(nint counter,uint format,ref uint size,out uint count,nint data);
 [DllImport("kernel32.dll")]static extern bool GetProcessIoCounters(nint handle,out IO info);
 struct IO{public ulong a,b,c,read,write,other;}
 [StructLayout(LayoutKind.Sequential)]struct Item{public nint Name;public uint Status;public double Number;}
 nint query,eng,ram,disk,video,local,idle,capacity;
 public bool OverviewOnly {get;}
 public Meters(bool overviewOnly=false){
  OverviewOnly=overviewOnly;
  if(PdhOpenQueryW(0,0,out query)!=0)return;
  PdhAddEnglishCounterW(query,@"\GPU Engine(*)\Utilization Percentage",0,out eng);
  if(overviewOnly)return;
  PdhAddEnglishCounterW(query,@"\GPU Process Memory(*)\Local Usage",0,out local);
  PdhAddEnglishCounterW(query,@"\PhysicalDisk(*)\% Idle Time",0,out idle);
  PdhAddEnglishCounterW(query,@"\GPU Process Memory(*)\Dedicated Usage",0,out ram);
  PdhAddEnglishCounterW(query,@"\GPU Adapter Memory(*)\Dedicated Usage",0,out video);
  PdhAddEnglishCounterW(query,@"\PhysicalDisk(*)\Disk Bytes/sec",0,out disk);
  PdhAddEnglishCounterW(query,@"\LogicalDisk(*)\Free Megabytes",0,out capacity);
 }
 public Volume[] Capacity(Volume[] inventory){
  if(inventory.Length==0)return inventory;
  var free=Values(capacity);
  return inventory.Select(d=>free.TryGetValue(d.Drive,out double mb)&&mb>=0&&mb<=d.Total/1048576d
   ? d with{Free=(long)(mb*1048576d),Live=true}:d with{Live=false}).ToArray();
 }
 public void Dispose(){if(query!=0){PdhCloseQuery(query);query=0;}}
 static Dictionary<string,double> Values(nint handle){
  Dictionary<string,double> result=new();
  if(handle==0)return result;
  uint size=0;
  PdhGetFormattedCounterArrayW(handle,0x200,ref size,out _,0);
  if(size==0||size>32000000)return result;
  var buffer=new byte[size];
  fixed(byte* p=buffer){
   if(PdhGetFormattedCounterArrayW(handle,0x200,ref size,out uint count,(nint)p)!=0)return result;
   for(int i=0;i<count;i++){
    var item=((Item*)p)[i];if(item.Status>1||!double.IsFinite(item.Number))continue;
    var name=Marshal.PtrToStringUni(item.Name);if(name!=null)result[name]=item.Number;
   }
  }
  return result;
 }
 static int Pid(string name)=>int.TryParse(name.Split('_').ElementAtOrDefault(1),out var pid)?pid:-1;
 public Extras Update(List<TaskLoad> tasks){
  if(query==0||PdhCollectQueryData(query)!=0)return new(null,null,null);
  var g=Values(eng);
  double? gpu=g.Count==0?null:Math.Min(100,g.GroupBy(x=>Regex.Replace(x.Key,@"^pid_\d+_","")).Max(z=>z.Sum(y=>y.Value)));
  if(OverviewOnly)return new(null,gpu,null);
  var v=Values(ram);var total=Values(video);var disks=Values(disk);
  var gpid=g.GroupBy(x=>Pid(x.Key)).ToDictionary(x=>x.Key,x=>x.Max(y=>y.Value));
  var vpid=v.GroupBy(x=>Pid(x.Key)).ToDictionary(x=>x.Key,x=>(long)x.Sum(y=>y.Value));
  var loc=Values(local).GroupBy(x=>Pid(x.Key)).ToDictionary(x=>x.Key,x=>(long)x.Sum(y=>y.Value));
  var activity=Values(idle);var free=activity.Where(x=>x.Key!="_Total").Select(x=>x.Value).ToArray();
  long? used=total.Count==0?null:(long)total.Values.Sum();
  foreach(var t in tasks){
   t.Gpu=gpid.TryGetValue(t.Id,out var usage)?usage:null;
   t.Vram=vpid.TryGetValue(t.Id,out var mem)&&mem<=used?mem:null;
   if(t.Vram==null&&loc.TryGetValue(t.Id,out long alt)&&alt<=used){t.Vram=alt;t.Local=true;}
  }
  return new(disks.TryGetValue("_Total",out var d)?d:null,gpu,used,free.Length==0?null:Math.Clamp(100-free.Min(),0,100),
    activity.Keys.Union(disks.Keys).Where(k=>k!="_Total").OrderBy(k=>k).Select(k=>new PhysicalRate(k,activity.TryGetValue(k,out var pc)?Math.Clamp(100-pc,0,100):null,disks.TryGetValue(k,out var b)?b/1048576:null)).ToArray());
 }
 Dictionary<int,(long birth,ulong bytes,double at)> last=new();
 public void Io(Process p,TaskLoad task){
  using var h=SafeTask.Open(p.Id,0x1000);
  if(h.IsInvalid||!GetProcessIoCounters(h.DangerousGetHandle(),out var io))return;
  ulong bytes=io.read+io.write;double at=Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
  if(last.TryGetValue(p.Id,out var old)&&old.birth==task.Birth&&at>old.at&&bytes>=old.bytes)task.Io=(bytes-old.bytes)/(at-old.at);
  if(last.Count>3000)last.Clear();
  last[p.Id]=(task.Birth,bytes,at);
 }
}
static class SafeTask{
 [DllImport("kernel32.dll")]static extern Microsoft.Win32.SafeHandles.SafeProcessHandle OpenProcess(int access,bool inherit,int pid);
 public static Microsoft.Win32.SafeHandles.SafeProcessHandle Open(int pid,int access)=>OpenProcess(access,false,pid);
 [DllImport("kernel32.dll")]static extern bool IsProcessCritical(nint h,out bool critical);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageNameW(nint handle,int flags,System.Text.StringBuilder name,ref int len);
 public static string PathOf(int pid){
  using var h=Open(pid,0x1000);int len=2048;var b=new System.Text.StringBuilder(len);
  return !h.IsInvalid&&QueryFullProcessImageNameW(h.DangerousGetHandle(),0,b,ref len)?b.ToString():"";
 }
 public static Process Check(int id,long birth){
  var p=Process.GetProcessById(id);
  try{
   var h=p.Handle;
   if(id<=4||id==Environment.ProcessId||p.SessionId!=Process.GetCurrentProcess().SessionId||p.StartTime.Ticks!=birth||
      !IsProcessCritical(h,out var important)||important||p.HasExited)throw new IOException();
   var path=PathOf(id);
   if(path.Length==0||path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException();
   return p;
  }catch{p.Dispose();throw new IOException("系统、关键、已退出或无权操作的进程已受保护。");}
 }
 public static void Stop(System.Windows.Window owner,TaskLoad row){
  try{
   using var p=Check(row.Id,row.Birth);
   if(System.Windows.MessageBox.Show(owner,$"结束 {p.ProcessName}（PID {p.Id}）？\n{PathOf(p.Id)}\n未保存的工作可能丢失。","确认结束进程",System.Windows.MessageBoxButton.YesNo,System.Windows.MessageBoxImage.Warning,System.Windows.MessageBoxResult.No)==System.Windows.MessageBoxResult.Yes&&!p.HasExited)p.Kill();
  }catch(Exception ex){System.Windows.MessageBox.Show(owner,ex.Message,"不能结束该进程");}
 }
 static readonly Dictionary<string,M.ImageSource> cache=new(StringComparer.OrdinalIgnoreCase);
 public static M.ImageSource Picture(int id)=>FromPath(PathOf(id));
 public static M.ImageSource FromPath(string path){
  if(cache.TryGetValue(path,out var img))return img;
  try{
   using var icon=path.Length>2&&path[1]==':'&&new DriveInfo(path[..1]).DriveType==DriveType.Fixed?Icon.ExtractAssociatedIcon(path):null;
   img=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon((icon??SystemIcons.Application).Handle,System.Windows.Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromWidthAndHeight(18,18));img.Freeze();
   if(cache.Count>600)cache.Clear();return cache[path]=img;
  }catch{return path==""?null:Picture(0);}
 }
}
