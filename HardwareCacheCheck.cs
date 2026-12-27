static class HardwareCacheCheck{
 static HardwareSnapshot Fixture(DateTimeOffset time)=>new(time,
  new(){[0]=new("Sample NVMe 1TB","SSD"),[1]=new("Sample Data 4TB","HDD")},
  ["系统    模拟系统","主板    Sample Board","固件    Sample EFI","处理器    Sample CPU",
   "内存    Sample RAM 32 GiB","显卡    Sample GPU","磁盘    Sample NVMe 1TB    SSD","磁盘    Sample Data 4TB    HDD","网卡    Sample Ethernet"],
  [new("C:",132L<<30,512L<<30),new("D:",251L<<30,420L<<30),new("E:",3L<<40,4L<<40)]);
 sealed class Simulated:IHardwareInventory{
  public HardwareResult Current{get;}=new(Fixture(DateTimeOffset.UtcNow));
  public bool Busy=>false;
  public Task<HardwareResult> Get(bool refresh=false)=>Task.FromResult(Current);
 }
 static readonly Simulated preview=new();
 internal static void UseSample(Health health,HardwareOverview overview)=>health.Inventory=overview.Inventory=preview;
 internal static Reading Sample(Reading row){
  var data=preview.Current.Snapshot;
  return row with{Hardware=data,Drives=data.Drives.Select(d=>d with{Live=true}).ToArray(),
   Extra=row.Extra with{Rates=[new("1 E:",22,28.14),new("0 C: D:",7.5,12.03)]}};
 }
 // Independent simulated inventory. No discovery commands or changes to a user's cache.
 public static HardwareSnapshot Run(string dir){
  var time=DateTimeOffset.UtcNow.AddDays(-7).AddMinutes(-5);
  var path=Path.Combine(dir,"hardware-test.json");
  var start=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
  int reads=0;bool fail=false;
  async Task<HardwareSnapshot> Read(){
   await start.Task;
   reads++;
   if(fail)throw new IOException();
   return Fixture(time);
  }
  HardwareStore Open()=>new(path,Read,()=>time);
  static void Check(bool ok,string name){if(!ok)throw new Exception("Hardware cache: "+name);}
  var disk=DiskLabels.Parse("主板    测试主板\r\n0|SSD|一号\n11|HDD|外接磁盘\n磁盘    一号    1 TiB",[],time);
  Check(disk.Specs.Length==2&&DiskLabels.For("11 E: F:",disk)==new DiskLabel("外接磁盘","HDD"),"disk mapping");
  var store=Open();var first=store.Get();
  Check(ReferenceEquals(first,store.Get(true)),"coalescing");
  start.SetResult();
  var original=first.GetAwaiter().GetResult().Snapshot;
  Check(original?.Labels.Count==2&&reads==1&&File.Exists(path),"initial write");
  store=Open();
  time=time.AddDays(7).AddSeconds(-1);
  Check(store.Get().Result.Snapshot?.Updated==original.Updated&&reads==1,"persisted week");
  time=time.AddSeconds(1);
  Check(store.Get().Result.Snapshot?.Updated==time&&reads==2,"seven days");
  time=time.AddMinutes(5);
  var fresh=store.Get(true).Result.Snapshot;
  Check(fresh?.Updated==time&&reads==3,"manual refresh");
  fail=true;
  Check(store.Get(true).Result.Warning.Length>0&&store.Get().Result.Snapshot==fresh&&reads==4,"failed refresh");
  Check(Open().Get().Result.Snapshot?.Updated==time&&reads==4,"saved fallback");
  fail=false;
  File.WriteAllText(path,"{");
  Check(Open().Get().Result.Snapshot?.Labels.Count==2&&reads==5,"broken cache");
  return fresh;
 }
}
