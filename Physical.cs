using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
record Physical(string Name,bool Wireless,bool Up){
 [StructLayout(LayoutKind.Sequential,Size=2048)]
 unsafe struct Entry{
  public ulong Luid;public uint Index;public Guid Id;
  public fixed char Alias[257],Description[257];
  public uint Length;public fixed byte Current[32],Permanent[32];
  public uint Mtu,Type,Tunnel,Media,PhysicalMedium,Access,Direction;
  public byte Flags;
 }
 [DllImport("iphlpapi.dll")]static extern uint ConvertInterfaceGuidToLuid(ref Guid guid,out ulong luid);
 [DllImport("iphlpapi.dll")]static extern uint GetIfEntry2(ref Entry row);
 public static unsafe Physical[] Read(){
  var result=new List<Physical>();
  foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
   Entry row=default;
   if(!Guid.TryParse(n.Id,out var id)||ConvertInterfaceGuidToLuid(ref id,out row.Luid)!=0||GetIfEntry2(ref row)!=0)continue;
   if((row.Flags&1)==0||row.Type is not (6 or 71)||row.PhysicalMedium==10||row.Length!=6)continue;
   result.Add(new(n.Name,row.Type==71,n.OperationalStatus==OperationalStatus.Up));
  }
  return result.OrderByDescending(a=>a.Up).ToArray();
 }
}
