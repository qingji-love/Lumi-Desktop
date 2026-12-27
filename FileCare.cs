using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Diagnostics;
static partial class FileCare{
 [StructLayout(LayoutKind.Sequential)]struct Unique{public int pid;public System.Runtime.InteropServices.ComTypes.FILETIME start;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct App{
  public Unique process;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string service;
  public int type,status,session,restart;
 }
 [DllImport("rstrtmgr.dll",CharSet=CharSet.Unicode)]static extern int RmStartSession(out uint h,int opts,string key);
 [DllImport("rstrtmgr.dll",CharSet=CharSet.Unicode)]static extern int RmRegisterResources(uint h,uint count,string[] files,uint apps,nint a,uint services,nint b);
 [DllImport("rstrtmgr.dll")]static extern int RmGetList(uint h,out uint needed,ref uint count,[Out] App[] items,ref uint reasons);
 [DllImport("rstrtmgr.dll")]static extern int RmEndSession(uint h);
 public static TaskLoad[] Owners(string file)=>Owners([file]);
 public static TaskLoad[] Owners(string[] paths){
  if(paths.Length==0)return [];
  if(RmStartSession(out var h,0,Guid.NewGuid().ToString("N"))!=0)throw new IOException("无法启动占用查询");
  try{
   foreach(var batch in paths.Chunk(256))if(RmRegisterResources(h,(uint)batch.Length,batch,0,0,0,0)!=0)throw new IOException("无法注册查询");
   uint n=0,why=0;int rc=RmGetList(h,out var need,ref n,null,ref why);
   if(rc==0)return [];
   if(rc!=234)throw new IOException("查询失败");
   n=need;var apps=new App[n];
   if(RmGetList(h,out need,ref n,apps,ref why)!=0)throw new IOException("占用已变化，请重试");
   return apps.Take((int)n).Select(a=>new TaskLoad(a.name,a.process.pid,0,null){Birth=DateTime.FromFileTime(((long)a.process.start.dwHighDateTime<<32)|(uint)a.process.start.dwLowDateTime).Ticks}).ToArray();
  }finally{RmEndSession(h);}
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string file,uint access,int share,nint sa,int mode,uint options,nint template);
 [DllImport("kernel32.dll")]static extern bool GetFileInformationByHandle(SafeFileHandle h,out Info info);
 [StructLayout(LayoutKind.Sequential)]struct Info{
  public uint attrs,c1,c2,a1,a2,m1,m2,volume,hi,lo,links,i1,i2;
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern uint GetFinalPathNameByHandleW(SafeFileHandle h,System.Text.StringBuilder name,uint length,int flags);
 [DllImport("kernel32.dll")]static extern bool SetFileInformationByHandle(SafeFileHandle h,int kind,ref int data,int len);
 public static void Shred(string file,Func<string,bool> confirm){
  string path=Path.GetFullPath(file);
  if(path[1]!=':'||new DriveInfo(path[..1]).DriveType!=DriveType.Fixed||path[2..].Contains(':'))throw new IOException("请选择本机固定磁盘的普通文件。");
  foreach(var root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Windows),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),AppContext.BaseDirectory}){
   if(root.Length>0&&path.StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("该目录受保护。");
  }
  using var handle=Acquire(path);
  long len=RandomAccess.GetLength(handle);
  if(!confirm($"{path}\\n{len:N0} 字节\\n\\n覆盖一次并永久删除。中断也可能损坏数据，SSD、快照及备份可能保留副本。继续吗？".Replace("\\n","\n")))return;
  Erase(handle,len);
 }
 static SafeFileHandle Acquire(string path){
  var handle=CreateFileW(path,0xC0010000,0,0,3,0x00200000,0);
  if(handle.IsInvalid){handle.Dispose();throw new IOException("无法独占打开，请检查占用和权限。");}
  var final=new System.Text.StringBuilder(32768);
  if(GetFinalPathNameByHandleW(handle,final,32768,0)==0||!string.Equals(final.ToString(),@"\\?\"+path,StringComparison.OrdinalIgnoreCase)||
     !GetFileInformationByHandle(handle,out var info)||info.links!=1||(info.attrs&0x5E10)!=0){handle.Dispose();throw new IOException("不处理链接、压缩、加密、稀疏或特殊文件。");}
  return handle;
 }
 static void Erase(SafeFileHandle handle,long len){
  byte[] bytes=new byte[1024*1024];
  for(long pos=0;pos<len;pos+=bytes.Length)RandomAccess.Write(handle,bytes.AsSpan(0,(int)Math.Min(bytes.Length,len-pos)),pos);
  RandomAccess.FlushToDisk(handle);
  int yes=1;if(!SetFileInformationByHandle(handle,4,ref yes,4))throw new IOException("内容已覆盖，但删除失败。");
 }
}
