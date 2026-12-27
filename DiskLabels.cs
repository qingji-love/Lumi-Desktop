using System.Diagnostics;
using System.Text;
record DiskLabel(string Model,string Medium);
static class DiskLabels{
 public static readonly HardwareStore Store=new(Path.Combine(Preferences.Folder,"hardware-v1.json"),Read,()=>DateTimeOffset.UtcNow);
 public static async Task<Dictionary<int,DiskLabel>> Query()=>(await Store.Get()).Snapshot?.Labels??new();

 // The two pages previously launched separate copies of PowerShell, each reading every drive.
 static async Task<HardwareSnapshot> Read(){
  var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe")){
   CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8
  };
  psi.ArgumentList.Add("-NoProfile");psi.ArgumentList.Add("-NonInteractive");psi.ArgumentList.Add("-Command");
  psi.ArgumentList.Add("""
   [Console]::OutputEncoding=[Text.Encoding]::UTF8
   $ErrorActionPreference='SilentlyContinue'
   Get-CimInstance Win32_OperatingSystem | ForEach-Object {"系统    $($_.Caption)    $($_.Version)    $($_.OSArchitecture)"}
   Get-CimInstance Win32_BaseBoard | ForEach-Object {"主板    $($_.Manufacturer)    $($_.Product)"}
   Get-CimInstance Win32_BIOS | ForEach-Object {"固件    $($_.SMBIOSBIOSVersion)"}
   Get-CimInstance Win32_Processor | ForEach-Object {"处理器    $($_.Name)    $($_.NumberOfCores) 核 / $($_.NumberOfLogicalProcessors) 线程"}
   Get-CimInstance Win32_PhysicalMemory | ForEach-Object {"内存    $($_.Manufacturer)    $($_.Capacity/1GB) GiB    $($_.ConfiguredClockSpeed) MT/s"}
   Get-CimInstance Win32_VideoController | ForEach-Object {"显卡    $($_.Name)    驱动 $($_.DriverVersion)"}
   $physical=@(Get-PhysicalDisk)
   foreach($p in $physical){"磁盘    $($p.FriendlyName)    $([math]::Round($p.Size/1GB)) GiB    $($p.MediaType)    $($p.HealthStatus)"}
   $drives=@(Get-Disk)
   foreach($d in $drives){
    $m=@($physical | Where-Object { $_.UniqueId -and $_.UniqueId -eq $d.UniqueId })
    if($m.Count -ne 1){ $m=@($physical | Where-Object { $_.DeviceId -eq $d.Number -and $_.FriendlyName -eq $d.FriendlyName }) }
    $type='未知'
    if($m.Count -eq 1 -and $m[0].MediaType -in 'SSD','HDD','SCM'){ $type=$m[0].MediaType }
    "$($d.Number)|$type|$($d.FriendlyName)"
    if(!$physical.Count){"磁盘    $($d.FriendlyName)    $([math]::Round($d.Size/1GB)) GiB"}
   }
   if(!$drives.Count){
    Get-CimInstance Win32_DiskDrive | ForEach-Object {
     "$($_.Index)|未知|$($_.Model)"
     if(!$physical.Count){"磁盘    $($_.Model)    $([math]::Round($_.Size/1GB)) GiB"}
    }
   }
   Get-CimInstance Win32_NetworkAdapter -Filter 'PhysicalAdapter=True' | ForEach-Object {"网卡    $($_.Name)"}
   exit 0
   """);
  using var p=Process.Start(psi);var output=p.StandardOutput.ReadToEndAsync();
  try{await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));}
  catch(TimeoutException){if(!p.HasExited)p.Kill();throw;}
  if(p.ExitCode!=0)throw new IOException();
  var drives=new List<Volume>();
  foreach(var d in DriveInfo.GetDrives()){
   try{
    if(d.DriveType!=DriveType.Fixed||!d.IsReady)continue;
    long total=d.TotalSize,free=d.AvailableFreeSpace;
    if(total>0)drives.Add(new(d.Name[..2],free,total));
   }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){}
  }
  return Parse(await output,drives.ToArray(),DateTimeOffset.UtcNow);
 }
 internal static HardwareSnapshot Parse(string output,Volume[] drives,DateTimeOffset stamp){
  var map=new Dictionary<int,DiskLabel>();var specs=new List<string>();
  foreach(var line in output.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)){
   var parts=line.Split('|',3);
   if(parts.Length==3&&int.TryParse(parts[0],out int number))map[number]=new(parts[2],parts[1]);
   else if(line.Contains("    "))specs.Add(line);
  }
  return new(stamp,map,specs.ToArray(),drives);
 }
 public static int Number(string counter)=>int.TryParse(counter.Split(' ')[0],out int n)?n:int.MaxValue;
 public static DiskLabel For(string counter,HardwareSnapshot snapshot){
  if(snapshot!=null&&snapshot.Labels.TryGetValue(Number(counter),out var label))return label;
  return new(snapshot==null&&Store.Busy?"读取型号中…":"型号未提供","—");
 }
 public static IEnumerable<PhysicalRate> Rows(Reading r){
  var active=r.Extra.Rates??[];
  if(active.Length>0)return active.OrderBy(d=>Number(d.Label));
  return r.Hardware?.Labels.Keys.Order().Select(n=>new PhysicalRate(n.ToString(),null,null))??[];
 }
}
