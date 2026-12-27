using System.Security.Cryptography;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.ComponentModel;
sealed class SafeBox(string custom=null){
 public static readonly string Home=Path.Combine(Preferences.Folder,"Security");
 public string Dir=>custom??Home;
 string Location(string id,bool trust){
  if(!Guid.TryParseExact(id,"N",out _)||!SweepEngine.Safe(Dir))throw new IOException("记录目录不可用。");
  return Path.Combine(Dir,id+(trust?".trust":".vault"));
 }
 static byte[] Protect(byte[] data)=>ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser);
 static byte[] Open(byte[] data)=>ProtectedData.Unprotect(data,null,DataProtectionScope.CurrentUser);
 static void Check(RiskHit h){
  SweepEngine.Validate(h.Row);
  if(h.Hash.Length!=64||Shield.Digest(h.File)!=h.Hash)throw new IOException("文件已变化，请重新扫描。");
 }
 string Save(RiskHit h,byte[] payload){
  Directory.CreateDirectory(Dir);var id=Guid.NewGuid().ToString("N");string path=Location(id,payload==null);
  var head=Protect(JsonSerializer.SerializeToUtf8Bytes(h with{Id=id}));
  using var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
  using var w=new BinaryWriter(f);w.Write(head.Length);w.Write(head);
  if(payload!=null)w.Write(Protect(payload));f.Flush(true);return path;
 }
 public List<RiskHit> List(bool trust){
  var rows=new List<RiskHit>();if(!SweepEngine.Safe(Dir))return rows;
  foreach(var path in Directory.EnumerateFiles(Dir,trust?"*.trust":"*.vault")){
   try{
    if(!SweepEngine.Safe(path))continue;
    using var reader=new BinaryReader(File.OpenRead(path));var n=reader.ReadInt32();
    if(n<1||n>1048576)continue;
    var h=JsonSerializer.Deserialize<RiskHit>(Open(reader.ReadBytes(n)));
    if(Location(h.Id,trust)==path)rows.Add(h);
   }catch{}
  }
  return rows;
 }
 public void Trust(RiskHit h){
  if(h.Hash.Length!=64||Shield.Digest(h.File)!=h.Hash)throw new IOException("文件已变化。");
  if(!List(true).Any(x=>x.Hash==h.Hash&&x.File==h.File))Save(h,null);
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct StreamInfo{public long Size;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=296)]public string Name;}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr FindFirstStreamW(string file,int level,out StreamInfo data,int flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool FindNextStreamW(IntPtr handle,out StreamInfo data);
 [DllImport("kernel32.dll")]static extern bool FindClose(IntPtr handle);
 static byte[] Zone(string file){
  var handle=FindFirstStreamW(file,0,out var info,0);
  if(handle==new IntPtr(-1))throw new Win32Exception();
  byte[] zone=null;
  try{
   do{
    if(info.Name=="::$DATA")continue;
    if(!info.Name.Equals(":Zone.Identifier:$DATA",StringComparison.OrdinalIgnoreCase)||info.Size>65536)throw new IOException("含额外数据流，为防止丢失，未处理。");
    zone=File.ReadAllBytes(file+":Zone.Identifier");
   }while(FindNextStreamW(handle,out info));
   if(Marshal.GetLastWin32Error()!=38)throw new Win32Exception();
   return zone;
  }finally{FindClose(handle);}
 }
 static void Write(string path,byte[] bytes,byte[] zone){
  var temp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+".tmp");
  using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes);f.Flush(true);}
  try{
   if(zone!=null)File.WriteAllBytes(temp+":Zone.Identifier",zone);
   File.Move(temp,path);
  }catch{File.Delete(temp);throw;}
 }
 public void Hold(RiskHit h){
  Check(h);
  if(h.Row.Bytes>64*1024*1024)throw new IOException("超过 64 MiB，请通过系统安全软件隔离。");
  var bytes=File.ReadAllBytes(h.File);
  if(Convert.ToHexString(SHA256.HashData(bytes))!=h.Hash)throw new IOException("文件已变化。");
  Save(h with{Zone=Zone(h.File)},bytes);Delete(h);
 }
 public void Delete(RiskHit h){Check(h);File.Delete(h.File);}
 public void Remove(RiskHit h,bool trust){
  var path=Location(h.Id,trust);if(!SweepEngine.Safe(path))throw new IOException();File.Delete(path);
 }
 public void Restore(RiskHit h){
  string path=Location(h.Id,false);
  if(!SweepEngine.Safe(path)||new FileInfo(path).Length>70*1024*1024||!SweepEngine.Safe(Path.GetDirectoryName(h.File)))throw new IOException("原目录或隔离记录不可用。");
  byte[] bytes;
  using(var r=new BinaryReader(File.OpenRead(path))){
   var n=r.ReadInt32();if(n<1||n>1048576||JsonSerializer.Deserialize<RiskHit>(Open(r.ReadBytes(n))) is not RiskHit saved||(saved with{Zone=null})!=(h with{Zone=null})||!(saved.Zone??[]).SequenceEqual(h.Zone??[]))throw new IOException("隔离记录已变化。");
   bytes=Open(r.ReadBytes((int)(r.BaseStream.Length-r.BaseStream.Position)));
  }
  if(Convert.ToHexString(SHA256.HashData(bytes))!=h.Hash)throw new IOException("隔离文件校验失败。");
  Write(h.File,bytes,h.Zone);
  Remove(h,false);
 }
 public async Task Repair(RiskHit h,string source,CancellationToken ct){
  if(!Path.GetFileName(source).Equals(h.Name,StringComparison.OrdinalIgnoreCase)||source.Equals(h.File,StringComparison.OrdinalIgnoreCase))throw new IOException("请选择其他目录中的同名可信备份。");
  var rows=new SweepEngine().Scan(source,ct);
  if(rows.Count!=1||rows[0].Bytes>64*1024*1024||rows[0].Bytes==0)throw new IOException("需要非空且不超过 64 MiB 的备份。");
  using var file=File.OpenRead(source);
  var scan=await Shield.Scan(rows,ct);
  if(scan.Errors>0||scan.Submitted!=1||scan.Hits.Any(x=>x.Rules.Length>0))throw new IOException("备份命中规则或检查不完整，已停止。");
  if(Convert.ToHexString(SHA256.HashData(file))==h.Hash)throw new IOException("备份与原文件相同。");
  var zone=Zone(source);var data=File.ReadAllBytes(source);
  ct.ThrowIfCancellationRequested();Hold(h);
  try{Write(h.File,data,zone);}
  catch{throw new IOException("替换失败，原件已保存到病毒隔离区。");}
 }
}
