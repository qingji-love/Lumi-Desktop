using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
record MovePlan(string Source,string Target,string Backup,string Id);
static class Relocate{
 const FileAttributes Risk=FileAttributes.System|FileAttributes.ReparsePoint|FileAttributes.Encrypted|FileAttributes.Offline|FileAttributes.SparseFile;
 static string Ledger=>Path.Combine(Preferences.Folder,"Moves");
 static string Record(MovePlan plan)=>Path.Combine(Ledger,plan.Id+".json");
 static bool Below(string path,string root)=>root.Length>0&&(path.Equals(root,StringComparison.OrdinalIgnoreCase)||path.StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase));
 static bool Exists(string p)=>Directory.Exists(p)||File.Exists(p)||new DirectoryInfo(p).LinkTarget!=null;
 static void Need(bool ok,string message){if(!ok)throw new IOException(message);}
 static void Check(string p,bool source){
  var root=Path.GetPathRoot(p);
  Need(SweepEngine.Safe(p)&&Directory.Exists(p)&&new DriveInfo(root).DriveFormat=="NTFS","仅支持本机固定 NTFS 磁盘上的普通目录，不能经过链接。");
  Need(!p.Contains('~')&&!p.Contains(".LumiBackup-",StringComparison.OrdinalIgnoreCase)&&!p.Contains(".LumiQuarantine",StringComparison.OrdinalIgnoreCase)&&!p.Contains("$Recycle.Bin",StringComparison.OrdinalIgnoreCase),"请避开短路径、备份和暂存区。");
  if(!source&&p==root)return;
  Need(p!=root&&(File.GetAttributes(p)&Risk)==0,"不能搬整个盘、系统目录、云端占位或加密目录。");
  foreach(var dir in new[]{Environment.SpecialFolder.Windows,Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.CommonApplicationData,Environment.SpecialFolder.UserProfile,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.ApplicationData,Environment.SpecialFolder.LocalApplicationData}.Select(Environment.GetFolderPath).Concat(new[]{AppContext.BaseDirectory.TrimEnd('\\'),Preferences.Folder,Environment.GetEnvironmentVariable("OneDrive")??""})){
   if(dir.Length==0)continue;
   bool personal=new[]{Environment.SpecialFolder.UserProfile,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.ApplicationData,Environment.SpecialFolder.LocalApplicationData}.Select(Environment.GetFolderPath).Contains(dir,StringComparer.OrdinalIgnoreCase);
   Need(!(source&&Below(dir,p))&&(personal||!Below(p,dir)),"请只选个人数据子目录，避开系统、安装、同步和管家目录。");
  }
 }
 public static MovePlan Plan(string source,string parent){
  string a=Path.TrimEndingDirectorySeparator(Path.GetFullPath(source)),b=Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent));
  Check(a,true);Check(b,false);
  foreach(var m in History())Need(!Below(a,m.Target)&&!Below(m.Target,a)&&!Below(b,m.Target),"该位置与已搬家目录重叠，不能重复搬家。");
  var target=Path.Combine(b,Path.GetFileName(a));var id=Guid.NewGuid().ToString("N");
  Need(!Below(target,a)&&!Below(a,target)&&!Exists(target),"目标重名或目录互相包含，请另外选一个空位置。");
  return new(a,target,a+".LumiBackup-"+id,id);
 }
 public static List<MovePlan> History(){
  var all=new List<MovePlan>();if(!Directory.Exists(Ledger))return all;
  foreach(var file in Directory.GetFiles(Ledger,"*.json").OrderByDescending(File.GetLastWriteTimeUtc)){
   try{var m=JsonSerializer.Deserialize<MovePlan>(File.ReadAllText(file));if(Guid.TryParseExact(m.Id,"N",out _)&&m.Source.Length>3&&m.Source[1]==':'&&m.Target.Length>3&&m.Target[1]==':'&&m.Backup==m.Source+".LumiBackup-"+m.Id&&file==Record(m)&&Path.GetFileName(m.Target)==Path.GetFileName(m.Source)&&(Linked(m)||Directory.Exists(m.Backup)))all.Add(m);}catch{}
  }
  return all;
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string p,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool DeviceIoControl(SafeFileHandle h,uint code,byte[] input,int size,IntPtr output,int length,out uint done,IntPtr overlap);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateDirectoryW(string p,IntPtr attrs);
 static void NewDir(string p){Need(CreateDirectoryW(p,IntPtr.Zero),"目录已存在或不能创建。"+p);}
 static void Link(MovePlan m){
  NewDir(m.Source);
  try{
   using var h=CreateFileW(m.Source,0x40000000,0,IntPtr.Zero,3,0x02200000,IntPtr.Zero);
   var path=System.Text.Encoding.Unicode.GetBytes(@"\??\"+m.Target);
   using var mem=new MemoryStream();using var writer=new BinaryWriter(mem);
   writer.Write(0xa0000003u);writer.Write(checked((ushort)(path.Length+12)));writer.Write((ushort)0);
   writer.Write((ushort)0);writer.Write((ushort)path.Length);writer.Write((ushort)(path.Length+2));writer.Write((ushort)0);writer.Write(path);writer.Write(0);
   Need(!h.IsInvalid&&DeviceIoControl(h,0x900a4,mem.ToArray(),(int)mem.Length,IntPtr.Zero,0,out _,IntPtr.Zero),"建立原路径入口失败。");
  }catch{Directory.Delete(m.Source,false);throw;}
 }
 public static bool Linked(MovePlan m)=>string.Equals(new DirectoryInfo(m.Source).LinkTarget,m.Target,StringComparison.OrdinalIgnoreCase);
 record Part(string Name,long Size,long Time,bool Dir);
 static List<Part> Tree(string root,CancellationToken ct){
  var parts=new List<Part>();var dirs=new Stack<DirectoryInfo>();dirs.Push(new(root));
  while(dirs.TryPop(out var d)){
   Need((d.Attributes&Risk)==0&&SweepEngine.Safe(d.FullName),"不支持链接、加密或离线目录。");
   foreach(var f in d.EnumerateFileSystemInfos()){
    ct.ThrowIfCancellationRequested();
    Need((f.Attributes&Risk)==0&&!f.Name.Contains(".LumiBackup-",StringComparison.OrdinalIgnoreCase),"含特殊文件，已停止。"+f.Name);
    bool folder=f is DirectoryInfo;
    if(folder)dirs.Push((DirectoryInfo)f);
    else{
     Need(!new[]{".exe",".sys",".dll",".msi",".com"}.Contains(f.Extension,StringComparer.OrdinalIgnoreCase),"检测到程序组件，请使用软件自己的迁移功能。");
     SweepEngine.Verify(f.FullName,new(f.FullName,"",((FileInfo)f).Length,f.LastWriteTimeUtc.Ticks,true));
    }
    parts.Add(new(Path.GetRelativePath(root,f.FullName),folder?0:((FileInfo)f).Length,folder?0:f.LastWriteTimeUtc.Ticks,folder));
   }
  }
  return parts.OrderBy(x=>x.Name,StringComparer.Ordinal).ToList();
 }
 public static string Estimate(MovePlan m,CancellationToken ct){
  var items=Tree(m.Source,ct);var bytes=items.Sum(x=>x.Size);
  Need(items.Count>0&&new DriveInfo(Path.GetPathRoot(m.Target)).AvailableFreeSpace>bytes,"目录为空，或目标盘空间不足。");
  return $"{items.Count(x=>!x.Dir)} 个文件，共 {SweepItem.Format(bytes)}";
 }
 internal static byte[] Digest(string p,CancellationToken ct){
  using var stream=File.Open(p,FileMode.Open,FileAccess.Read,FileShare.Read);
  using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
  var buf=System.Buffers.ArrayPool<byte>.Shared.Rent(262144);
  try{int n;while((n=stream.Read(buf))!=0){ct.ThrowIfCancellationRequested();hash.AppendData(buf,0,n);}return hash.GetHashAndReset();}
  finally{System.Buffers.ArrayPool<byte>.Shared.Return(buf);}
 }
 static void Match(string a,string b,List<Part> items,CancellationToken ct){
  Need(items.SequenceEqual(Tree(a,ct))&&items.SequenceEqual(Tree(b,ct)),"目录内容有变动，已停止切换。");
  foreach(var item in items.Where(x=>!x.Dir))Need(Digest(Path.Combine(a,item.Name),ct).SequenceEqual(Digest(Path.Combine(b,item.Name),ct)),"文件校验不一致，已停止。");
 }
 public static void Run(MovePlan m,CancellationToken ct,IProgress<string> update){
  Need(Plan(m.Source,Path.GetDirectoryName(m.Target)).Target==m.Target&&!Exists(m.Backup),"目录已改变。");
  var items=Tree(m.Source,ct);
  Directory.CreateDirectory(Ledger);
  using(var fs=new FileStream(Record(m),FileMode.CreateNew)){JsonSerializer.Serialize(fs,m);fs.Flush(true);}
  NewDir(m.Target);
  var dest=new DirectoryInfo(m.Target);dest.SetAccessControl(new DirectoryInfo(m.Source).GetAccessControl());
  int i=0;
  foreach(var x in items){
   ct.ThrowIfCancellationRequested();var a=Path.Combine(m.Source,x.Name);var b=Path.Combine(m.Target,x.Name);
   Need(SweepEngine.Safe(a)&&SweepEngine.Safe(Path.GetDirectoryName(b)),"目录发生变化。");
   if(x.Dir){NewDir(b);new DirectoryInfo(b).SetAccessControl(new DirectoryInfo(a).GetAccessControl());}
   else{File.Copy(a,b,false);new FileInfo(b).SetAccessControl(new FileInfo(a).GetAccessControl());}
   if(++i%50==0)update?.Report($"正在复制 {i} / {items.Count} 项");
  }
  update?.Report("正在逐文件核对 SHA-256，请保持软件关闭…");
  Match(m.Source,m.Target,items,ct);ct.ThrowIfCancellationRequested();
  Directory.Move(m.Source,m.Backup);
  try{
   Need(items.SequenceEqual(Tree(m.Backup,ct))&&items.SequenceEqual(Tree(m.Target,ct)),"文件发生变化。");
   Link(m);Need(Linked(m)&&Directory.Exists(m.Source),"原路径未能连接。");
  }catch{
   if(Linked(m))Directory.Delete(m.Source,false);
   if(!Exists(m.Source))Directory.Move(m.Backup,m.Source);
   throw;
  }
 }
 public static void Undo(MovePlan m,CancellationToken ct){
  Need(SweepEngine.Safe(m.Backup)&&m.Backup==m.Source+".LumiBackup-"+m.Id&&SweepEngine.Safe(Path.GetDirectoryName(m.Source)),"备份或原位置不可用。");
  if(Exists(m.Source)){
   Need(Linked(m),"原位置已改变，无法自动恢复。");
   Match(m.Backup,m.Target,Tree(m.Backup,ct),ct);
   ct.ThrowIfCancellationRequested();Need(Linked(m),"入口已变动。");Directory.Delete(m.Source,false);
  }
  try{Directory.Move(m.Backup,m.Source);}catch{if(!Exists(m.Source)&&Directory.Exists(m.Target))Link(m);throw;}
  File.Delete(Record(m));
 }
}
