using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
record SweepItem(string File,string Group,long Bytes,long Modified,bool Eligible,string Ticket=null,long Created=0,long Access=0){
 [JsonIgnore]public bool Picked{get;set;}
 [JsonIgnore]public string Name=>Path.GetFileName(File);
 [JsonIgnore]public string Size=>Format(Bytes);
 [JsonIgnore]public string Born=>Date(Created);
 [JsonIgnore]public string Changed=>Date(Modified);
 [JsonIgnore]public string Last=>Date(Access);
 [JsonIgnore]public string Age=>Access<=0||Access>DateTime.UtcNow.Ticks?"未知":(DateTime.Now.Date-new DateTime(Access,DateTimeKind.Utc).ToLocalTime().Date).Days switch{0=>"今天",var n=>$"{n} 天前"};
 public static string Date(long ticks)=>ticks>0?new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd"):"未知";
 public static string Format(long n)=>n>=1099511627776?$"{n/1099511627776d:0.##} TiB":n>=1073741824?$"{n/1073741824d:0.##} GiB":n>=1048576?$"{n/1048576d:0.##} MiB":n>=1024?$"{n/1024d:0.#} KiB":$"{n} B";
}
sealed class SweepEngine{
 public bool Gentle{get;set;}
 public static string Store=>Path.Combine(Preferences.Folder,"Quarantine");
 readonly string testVault;
 public int Skipped{get;private set;}
 public SweepEngine(string test=null){testVault=test;}
 static string Root(string path)=>Path.GetPathRoot(path);
 static string Extra(string path)=>Path.Combine(Root(path),".LumiQuarantine");
 static string Sid=>System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
 string Vault(string file)=>testVault??(string.Equals(Root(file),Root(Store),StringComparison.OrdinalIgnoreCase)?Store:Path.Combine(Extra(file),Sid));
 static bool Under(string path,string dir)=>!string.IsNullOrEmpty(dir)&&(path.Equals(dir,StringComparison.OrdinalIgnoreCase)||path.StartsWith(dir.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase));
 static readonly string[] locked=[Environment.GetFolderPath(Environment.SpecialFolder.Windows),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),AppContext.BaseDirectory.TrimEnd('\\'),Preferences.Folder];
 static bool Protected(string path){
  foreach(var root in locked)if(Under(path,root))return true;
  return false;
 }
 internal static bool Safe(string path){
  try{
   if(path.Length<3||path[1]!=':'||path[2..].Contains(':')||new DriveInfo(path[..1]).DriveType!=DriveType.Fixed)return false;
   for(string p=path;p!=null&&p.Length>3;p=Path.GetDirectoryName(p)){
    if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return false;
   }
   return true;
  }catch{return false;}
 }
 static bool Skip(string file,string root)=>file.Contains(".LumiBackup-",StringComparison.OrdinalIgnoreCase)||Under(file,SafeBox.Home)||Under(file,Store)||Under(file,Path.Combine(root,".LumiQuarantine"))||Under(file,Path.Combine(root,"$Recycle.Bin"))||Under(file,Path.Combine(root,"System Volume Information"));
 public List<SweepItem> ScanMany(string[] inputs,CancellationToken ct,IProgress<int> progress=null){
  var rows=new List<SweepItem>();int skipped=0;
  foreach(var path in inputs.Distinct(StringComparer.OrdinalIgnoreCase)){
   ct.ThrowIfCancellationRequested();
   try{rows.AddRange(Scan(path,ct,progress));skipped+=Skipped;}
   catch(IOException)when(inputs.Length>1){skipped++;}
  }
  Skipped=skipped;return rows;
 }
 internal static void Validate(SweepItem row){Guard(row.File);Verify(row.File,row);}
 public List<SweepItem> Scan(string input,CancellationToken ct,IProgress<int> progress=null){
  string folder=Path.TrimEndingDirectorySeparator(Path.GetFullPath(input));var root=Root(folder);
  Skipped=0;
  if(Safe(folder)&&File.Exists(folder)&&!Skip(folder,root)){
   var f=new FileInfo(folder);
   if((f.Attributes&FileAttributes.Offline)!=0)throw new IOException("文件未下载到本机。");
   bool block=Protected(folder)||(f.Attributes&FileAttributes.System)!=0;
   return [new(folder,Library.Classify(folder,f.Extension.ToLowerInvariant(),f.LastWriteTimeUtc.Ticks,block).Name,f.Length,f.LastWriteTimeUtc.Ticks,!block,null,f.CreationTimeUtc.Ticks,f.LastAccessTimeUtc.Ticks)];
  }
  if(!Safe(folder)||!Directory.Exists(folder)||Skip(folder,root))throw new IOException("请选择本地固定磁盘、文件夹或普通文件，系统保留区与链接不参与扫描。");
  int count=0;Skipped=0;var rows=new List<SweepItem>();
  var stack=new Stack<DirectoryInfo>();stack.Push(new(folder));

  while(stack.TryPop(out var directory)){
   ct.ThrowIfCancellationRequested();
   try{
    if((directory.Attributes&FileAttributes.ReparsePoint)!=0){Skipped++;continue;}
    bool managed=Protected(directory.FullName);
    foreach(var entry in directory.EnumerateFileSystemInfos()){
     ct.ThrowIfCancellationRequested();
     count++;
     if(Gentle&&count%256==0&&ct.WaitHandle.WaitOne(12))ct.ThrowIfCancellationRequested();
     if(count%2048==0)progress?.Report(count);
     try{
      var attrs=entry.Attributes;string path=entry.FullName;
      if((attrs&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0){Skipped++;continue;}
      if(entry is DirectoryInfo child){
       if(Skip(path,root)||testVault!=null&&Under(path,testVault)){Skipped++;continue;}
       stack.Push(child);continue;
      }
      var f=(FileInfo)entry;
      bool restricted=managed||(attrs&FileAttributes.System)!=0;
      var g=Library.Classify(path,f.Extension.ToLowerInvariant(),f.LastWriteTimeUtc.Ticks,restricted);
      rows.Add(new(path,g.Name,f.Length,f.LastWriteTimeUtc.Ticks,!restricted,null,f.CreationTimeUtc.Ticks,f.LastAccessTimeUtc.Ticks));
     }catch(Exception e)when(e is IOException or UnauthorizedAccessException){Skipped++;}
    }
   }catch(Exception e)when(e is IOException or UnauthorizedAccessException){Skipped++;}
  }
  return rows;
 }
 [DllImport("kernel32.dll")]static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle file,out Info data);
 [StructLayout(LayoutKind.Sequential)]struct Info{public uint attrs,a,b,c,d,e,f,vol,hi,lo,count,i,j;}
 internal static void Verify(string file,SweepItem row){
  if(!row.Eligible||!Safe(file))throw new IOException("路径不可用或包含链接。");
  using var h=File.OpenHandle(file,FileMode.Open,FileAccess.Read,FileShare.None);
  var f=new FileInfo(file);
  if(!GetFileInformationByHandle(h,out var st)||st.count!=1||(f.Attributes&(FileAttributes.System|FileAttributes.Offline))!=0||f.Length!=row.Bytes||f.LastWriteTimeUtc.Ticks!=row.Modified||row.Created!=0&&row.Created!=f.CreationTimeUtc.Ticks)throw new IOException("多重硬链接、系统文件或文件已发生变化。");
 }
 static void Guard(string path){
  if(Protected(path)||Skip(path,Root(path))||Path.GetFullPath(path)!=path||path.Split('\\').Any(n=>n.Contains('~')))throw new IOException("受保护路径或短路径。");
 }
 public void Hold(SweepItem row){
  if(row.Ticket!=null)throw new IOException();
  Guard(row.File);Verify(row.File,row);
  var vault=Vault(row.File);
  var parent=Path.GetDirectoryName(vault);
  if(Directory.Exists(parent)&&!Safe(parent))throw new IOException();
  Directory.CreateDirectory(vault);
  if(!Safe(vault))throw new IOException();
  string path=Path.Combine(vault,Guid.NewGuid().ToString("N"));
  using(var fs=new FileStream(path+".json",FileMode.CreateNew,FileAccess.Write,FileShare.None)){JsonSerializer.Serialize(fs,row with{Ticket=Path.GetFileName(path)});fs.Flush(true);}
  try{Verify(row.File,row);File.Move(row.File,path+".item");}catch{File.Delete(path+".json");throw;}
 }
 public List<SweepItem> Held(){
  var rows=new List<SweepItem>();
  foreach(var d in DriveInfo.GetDrives().Where(x=>x.DriveType==DriveType.Fixed).Select(x=>Vault(x.Name)).Distinct()){
   if(!Safe(d))continue;
   try{
    foreach(var f in Directory.EnumerateFiles(d,"*.json")){
     try{
      if(!Safe(f)||new FileInfo(f).Length>65536)continue;
      var row=JsonSerializer.Deserialize<SweepItem>(File.ReadAllText(f));
      if(row!=null&&Guid.TryParseExact(row.Ticket,"N",out _)&&Vault(row.File)==d&&Path.GetFileName(f)==row.Ticket+".json"&&Path.GetFullPath(row.File)==row.File&&File.Exists(Path.ChangeExtension(f,"item")))rows.Add(row);
     }catch(Exception){}
    }
   }catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
  }
  return rows;
 }
 public string HeldPath(SweepItem row)=>Path.Combine(Vault(row.File),row.Ticket+".item");
 public void Finish(SweepItem row,bool erase){
  if(!Guid.TryParseExact(row.Ticket,"N",out _))throw new IOException();
  var path=Path.Combine(Vault(row.File),row.Ticket);
  Verify(path+".item",row);
  if(erase)File.Delete(path+".item");
  else{
   if(row.Created!=0||row.Group!="系统临时"||!Under(row.File,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Temp")))Guard(row.File);
   if(!Safe(Path.GetDirectoryName(row.File))||File.Exists(row.File))throw new IOException("原目录不存在或有同名文件。");
   File.Move(path+".item",row.File);
  }
  File.Delete(path+".json");
 }
 public static void Test(){
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumiSweep-"+Guid.NewGuid().ToString("N"))).FullName;
  var sub=Directory.CreateDirectory(Path.Combine(dir,"Downloads")).FullName;
  var engine=new SweepEngine(Path.Combine(dir,"isolate"));
  var file=Path.Combine(sub,"draft.umap");File.WriteAllText(file,"only a test");
  var temp=Path.Combine(dir,"work.tmp");File.WriteAllText(temp,"old");File.SetLastWriteTimeUtc(temp,DateTime.UtcNow.AddDays(-25));
  engine.Gentle=true;
  using(var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){
   var sample=engine.Scan(dir,default).Single(x=>x.File==file);
   if(sample.Picked||sample.Bytes!=locked.Length||!Plain.Explain(sample).use.Contains("地图"))throw new Exception("locked metadata");
  }
  var rows=engine.Scan(dir,default);
  if(rows.Count!=2||rows.Single(x=>x.File==file).Group!="游戏与三维工程"||rows.Any(x=>x.Created<=0||x.Access<=0))throw new Exception("classification");
  var row=rows.Single(x=>x.File==temp);
  engine.Hold(row);var held=engine.Held().Single();
  File.WriteAllText(temp,"conflict");
  try{engine.Finish(held,false);throw new Exception("overwritten");}catch(IOException){}
  File.Delete(temp);engine.Finish(held,false);
  if(File.ReadAllText(temp)!="old")throw new Exception("restore");
  engine.Hold(row);engine.Finish(engine.Held().Single(),true);
  if(File.Exists(temp)||!File.Exists(file))throw new Exception("purge");
  File.AppendAllText(file,"changed");
  try{engine.Hold(rows.Single(x=>x.File==file));throw new Exception("changed file");}catch(IOException){}
  File.Delete(file);Directory.Delete(engine.testVault);Directory.Delete(sub);Directory.Delete(dir);
  File.WriteAllText("sweep-check.txt","PASS exclusive lock metadata, nested folders, classification, metadata, isolate, restore, conflict, purge, changed file");
 }
}
