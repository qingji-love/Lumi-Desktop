using Microsoft.Win32;
using System.Runtime.InteropServices;
static unsafe class GraphicsMemory{
 [DllImport("dxgi.dll")]static extern int CreateDXGIFactory1(ref Guid iid,out nint factory);
 [StructLayout(LayoutKind.Sequential)]struct Desc{
  public fixed char Name[128];
  public uint vendor,device,subsys,revision;
  public nuint dedicated,system,shared;
  public uint low,high,flags;
 }
 static nint Slot(nint p,int index)=>Marshal.ReadIntPtr(Marshal.ReadIntPtr(p),index*IntPtr.Size);
 public static readonly long Capacity=Read();
 static long Read(){
  // Count present PCI display devices, never the number of display outputs.
  try{
   long bytes=0;
   foreach(var key in Rescue.CurrentPciDisplays()){
    using var driver=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\"+key);
    if(driver?.GetValue("HardwareInformation.qwMemorySize") is long size&&size>0)bytes+=size;
   }
   if(bytes>0)return bytes;
  }catch(Exception){}
  try{return Fallback();}catch(Exception){return 0;}
 }
 static long Fallback(){
  long bytes=0;var iid=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
  if(CreateDXGIFactory1(ref iid,out var f)<0)return 0;
  try{
   var next=(delegate* unmanaged[Stdcall]<nint,uint,nint*,int>)Slot(f,12);
   for(uint i=0;i<128;i++){
    nint adapter=0;if(next(f,i,&adapter)<0)break;
    try{
     Desc d=default;
     var desc=(delegate* unmanaged[Stdcall]<nint,Desc*,int>)Slot(adapter,10);
     if(desc(adapter,&d)>=0&&(d.flags&2)==0){
      var label=new string(d.Name);
      if(label.Contains("virtual",StringComparison.OrdinalIgnoreCase)||label.Contains("remote display",StringComparison.OrdinalIgnoreCase))continue;
      bytes=Math.Max(bytes,(long)d.dedicated);
     }
    }finally{Marshal.Release(adapter);}
   }
  }finally{Marshal.Release(f);}
  return bytes;
 }
}
