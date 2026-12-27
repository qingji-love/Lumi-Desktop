using Microsoft.Win32.SafeHandles;
record FileSet(string Root,bool Folder,string[] Files,string[] Directories,long Bytes);
static partial class FileCare{
 static void Guard(string path,bool folder){
  if(path.Length<=3||path[1]!=':'||path[2..].Contains(':')||new DriveInfo(path[..1]).DriveType!=DriveType.Fixed)throw new IOException("请选本机固定磁盘中的文件或子目录。");
  var root=Path.GetPathRoot(path);
  foreach(var blocked in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Windows),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),AppContext.BaseDirectory,Path.Combine(root,"System Volume Information"),Path.Combine(root,"$Recycle.Bin")}){
   string f=blocked.TrimEnd('\\')+"\\",target=path.TrimEnd('\\')+"\\";
   if(f.Length>1&&(target.StartsWith(f,StringComparison.OrdinalIgnoreCase)||folder&&f.StartsWith(target,StringComparison.OrdinalIgnoreCase)))throw new IOException("路径与保护范围重叠，已停止。");
  }
  if(folder&&new[]{Environment.SpecialFolder.UserProfile,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.LocalApplicationData,Environment.SpecialFolder.ApplicationData,Environment.SpecialFolder.CommonApplicationData}.Any(k=>Environment.GetFolderPath(k).Equals(path,StringComparison.OrdinalIgnoreCase)))throw new IOException("请选择具体子目录。");
  for(string cur=path;cur!=null&&cur.Length>3;cur=Path.GetDirectoryName(cur))
   if((File.GetAttributes(cur)&FileAttributes.ReparsePoint)!=0)throw new IOException("包含链接或重解析点，已停止。");
 }
 public static FileSet Scan(string input){
  string path=Path.TrimEndingDirectorySeparator(Path.GetFullPath(input));bool dir=Directory.Exists(path);
  Guard(path,dir);
  var files=new List<string>();var dirs=new List<string>();long total=0;
  var todo=new Stack<string>();todo.Push(path);
  while(todo.TryPop(out string p)){
   bool folder=Directory.Exists(p);
   Guard(p,folder);
   if(folder){
    dirs.Add(p);
    foreach(var entry in Directory.EnumerateFileSystemEntries(p)){
     if(todo.Count+dirs.Count+files.Count>=20000)throw new IOException("超过 2 万项，请分子目录处理。");
     todo.Push(entry);
    }
   }else{files.Add(p);total+=new FileInfo(p).Length;}
  }
  dirs.Reverse();return new(path,dir,files.ToArray(),dirs.ToArray(),total);
 }
 public static bool Destroy(FileSet set,Func<string,bool> confirm){
  if(!set.Folder){Shred(set.Root,confirm);return !File.Exists(set.Root);}
  if(set.Files.Length>2048)throw new IOException("一次最多锁定 2048 个文件，请分子目录粉碎。");
  var locks=new List<SafeFileHandle>();int done=0;
  try{
   var check=Scan(set.Root);
   if(check.Bytes!=set.Bytes||!check.Files.Order().SequenceEqual(set.Files.Order())||!check.Directories.Order().SequenceEqual(set.Directories.Order()))throw new IOException("目录已变化，请刷新。");
   foreach(var p in set.Files)locks.Add(Acquire(p));
   if(locks.Sum(RandomAccess.GetLength)!=set.Bytes)throw new IOException("文件大小已变化，请刷新。");
   if(!confirm($"永久粉碎整个目录？\n{set.Root}\n\n含 {set.Directories.Length} 个目录和 {locks.Count} 个文件，共 {set.Bytes:N0} 字节。\n会覆盖一次并删除，不进回收站。中断可能只完成部分操作，SSD 与备份可能保留副本。\n请确认已备份。"))return false;
   foreach(var h in locks){Erase(h,RandomAccess.GetLength(h));h.Dispose();done++;}
   foreach(var p in set.Directories){Guard(p,true);Directory.Delete(p,false);}
   return true;
  }catch(Exception ex){throw new IOException($"已完成 {done} 个文件。"+ex.Message);}
  finally{foreach(var h in locks)h.Dispose();}
 }
}
