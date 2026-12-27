$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
function Read-LumiEvents($channel,$filter,$limit) {
 $q=[System.Diagnostics.Eventing.Reader.EventLogQuery]::new($channel,[System.Diagnostics.Eventing.Reader.PathType]::LogName,$filter)
 $q.ReverseDirection=$true
 $reader=[System.Diagnostics.Eventing.Reader.EventLogReader]::new($q)
 try{for($i=0;$i -lt $limit;$i++){
  $record=$reader.ReadEvent()
  if($null -eq $record){break}
  try{[pscustomobject]@{Id=$record.Id;TimeCreated=$record.TimeCreated;ProviderName=$record.ProviderName;Xml=$record.ToXml()}}finally{$record.Dispose()}
 }}finally{$reader.Dispose()}
}
function Measure-LumiBoot {
 try {
  foreach($event in (Read-LumiEvents 'Microsoft-Windows-Diagnostics-Performance/Operational' '*[System[EventID=100]]' 5)){
   $map=@{}
   foreach($datum in ([xml]$event.Xml).Event.EventData.Data){$map[$datum.Name]=$datum.'#text'}
   if($map.BootTime){[pscustomobject]@{When=$event.TimeCreated.ToString('yyyy-MM-dd HH:mm');Seconds=[math]::Round([double]$map.BootTime/1000,1);Main=[math]::Round([double]$map.MainPathBootTime/1000,1);After=[math]::Round([double]$map.BootPostBootTime/1000,1);Apps=[int]$map.BootNumStartupApps}}
  }
 }catch{}
}
function Get-LumiDrives {
 $smart=@{};$pnp=@{}
 try{foreach($s in (Get-CimInstance -Namespace root\wmi -ClassName MSStorageDriver_FailurePredictStatus)){$smart[($s.InstanceName -replace '_\d+$','')]=$s.PredictFailure}}catch{}
 try{foreach($d in (Get-CimInstance Win32_DiskDrive)){$pnp[[string]$d.Index]=$d.PNPDeviceID}}catch{}
 foreach($drive in (Get-PhysicalDisk|Sort-Object DeviceId)){
  $counter=$null;$letters='';$predict=$null
  try{$counter=$drive|Get-StorageReliabilityCounter}catch{}
  try{
   $disk=$drive|Get-Disk
   if($null -ne $disk.Number){
    $key=$pnp[[string]$disk.Number];if($key){$predict=$smart[$key]}
    $letters=($disk|Get-Partition|Where-Object {$_.DriveLetter -match '[A-Za-z]'}|ForEach-Object {"$($_.DriveLetter):"}) -join ' '
   }
  }catch{}
  $temp=$null;if($counter.Temperature -gt 0 -and $counter.Temperature -lt 130){$temp=[int]$counter.Temperature}
  [pscustomobject]@{Model=$drive.FriendlyName;Media=[string]$drive.MediaType;Health=[string]$drive.HealthStatus;Letters=$letters;Predict=$predict;Temp=$temp;Hours=$counter.PowerOnHours;Read=$counter.ReadErrorsUncorrected;Write=$counter.WriteErrorsUncorrected}
 }
}
function Get-LumiEvents {
 $events=@();$available=$true
 try{
  $events=@(Read-LumiEvents 'System' '*[System[(EventID=41 or EventID=1001 or EventID=6008) and TimeCreated[timediff(@SystemTime) <= 2592000000]]]' 5000 |Where-Object {
   ($_.Id -eq 41 -and $_.ProviderName -eq 'Microsoft-Windows-Kernel-Power') -or
   ($_.Id -eq 1001 -and $_.ProviderName -eq 'Microsoft-Windows-WER-SystemErrorReporting') -or
   ($_.Id -eq 6008 -and $_.ProviderName -eq 'EventLog')
  }|ForEach-Object {[pscustomobject]@{When=$_.TimeCreated.ToString('yyyy-MM-dd HH:mm');Id=$_.Id}})
 }catch{if($_.FullyQualifiedErrorId -notlike 'NoMatchingEventsFound*'){$available=$false}}
 [pscustomobject]@{Events=$events;Available=$available}
}
$cpu=$null;$gpu=$null
foreach($ns in 'root\LibreHardwareMonitor','root\OpenHardwareMonitor'){
 try{
  $sensors=Get-CimInstance -Namespace $ns -ClassName Sensor -Filter "SensorType='Temperature'"
  $cpu=($sensors|Where-Object {$_.Identifier -match 'cpu' -and $_.Name -match 'Package|Core Max|Tctl|Tdie|Core #'}|Measure-Object Value -Maximum).Maximum
  $gpu=($sensors|Where-Object {$_.Identifier -match 'gpu' -and $_.Name -match 'Core'}|Measure-Object Value -Maximum).Maximum
  if($cpu){break}
 }catch{}
}
try{
 $nv=Join-Path ([Environment]::SystemDirectory) 'nvidia-smi.exe'
 if(Test-Path -LiteralPath $nv){
  $values=@(& $nv --query-gpu=temperature.gpu --format=csv,noheader,nounits 2>$null|Where-Object {$_ -match '^\d+$'}|ForEach-Object {[int]$_})
  if($values.Count){$gpu=($values|Measure-Object -Maximum).Maximum}
 }
}catch{}
$items=@();try{$items=@(Get-LumiDrives)}catch{}
$recent=Get-LumiEvents
[pscustomobject]@{Disks=$items;Boots=@(Measure-LumiBoot);Events=$recent.Events;Available=$recent.Available;Cpu=$cpu;Gpu=$gpu}|ConvertTo-Json -Depth 5 -Compress
