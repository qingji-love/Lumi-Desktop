using System.Runtime.InteropServices;
using System.Text;
record AdRule(string Path,string Title,string Class,int Width,int Height);
static class PopupWatch{
 public static readonly HashSet<AdRule> Rules=new();
 static readonly Dictionary<nint,(AdRule rule,int pid)> minimized=new();
 public static int Hits{get;private set;}
 const string U="user32.dll";
 delegate bool Visitor(nint h,nint p);
 [DllImport(U)]static extern bool EnumWindows(Visitor v,nint data);
 [DllImport(U)]static extern bool IsWindowVisible(nint h);
 [DllImport(U)]static extern bool IsIconic(nint h);
 [DllImport(U)]static extern bool ShowWindowAsync(nint h,int cmd);
 [DllImport(U)]static extern int GetWindowThreadProcessId(nint h,out int pid);
 [DllImport(U,CharSet=CharSet.Unicode)]static extern int GetWindowTextW(nint h,StringBuilder text,int count);
 [DllImport(U,CharSet=CharSet.Unicode)]static extern int GetClassNameW(nint h,StringBuilder text,int count);
 [DllImport(U)]static extern bool GetWindowRect(nint h,out Rectangle r);
 [DllImport(U)]static extern int GetWindowLongW(nint h,int index);
 [DllImport(U)]static extern nint GetAncestor(nint h,int flags);
 [DllImport(U)]static extern nint WindowFromPoint(Point p);
 [DllImport(U)]static extern nint GetWindow(nint h,int cmd);
 [DllImport(U)]static extern bool IsWindowEnabled(nint h);
 [DllImport(U)]static extern uint GetDpiForWindow(nint h);
 static readonly System.Windows.Forms.Timer timer=new(){Interval=950};
 public static void Start(){
  timer.Tick+=(_,_)=>{if(Rules.Count>0)Visible(true);};timer.Start();
  System.Windows.Forms.Application.ApplicationExit+=(_,_)=>Clear();
 }
 public static bool Suggest(string title)=>new[]{"广告","限时优惠","今日特惠","优惠券","限时促销","开屏推广","领取福利","热门推荐","限时折扣","sponsored","special offer"}.Any(s=>title.Contains(s,StringComparison.OrdinalIgnoreCase));
 static AdRule Inspect(nint h){
  if(h==0||!IsWindowVisible(h)||IsIconic(h)||!IsWindowEnabled(h)||!GetWindowRect(h,out var r))return null;
  GetWindowThreadProcessId(h,out int pid);if(pid==Environment.ProcessId||pid<=4)return null;
  var owner=GetWindow(h,4);if(owner!=0&&!IsWindowEnabled(owner))return null;
  uint style=(uint)GetWindowLongW(h,-16);
  if((style&0x40040000)!=0||((style&0x80000000)==0&&owner==0))return null;
  var scale=Math.Max(1,GetDpiForWindow(h)/96d);
  int w=(int)((r.Width-r.X)/scale),height=(int)((r.Height-r.Y)/scale);
  if(w<100||height<50||w>860||height>660)return null;
  var title=new StringBuilder(512);if(GetWindowTextW(h,title,512) is 0 or 511)return null;
  var cls=new StringBuilder(256);if(GetClassNameW(h,cls,256)==0||cls.ToString() is "#32770" or "#32768" or "tooltips_class32")return null;
  var path=SafeTask.PathOf(pid);
  if(path.Length==0||path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase))return null;
  return new(path,title.ToString(),cls.ToString(),w,height);
 }
 public static AdRule UnderCursor()=>Inspect(GetAncestor(WindowFromPoint(Cursor.Position),2));
 public static HashSet<AdRule> Visible(bool act=false){
  var list=new HashSet<AdRule>();
  EnumWindows((h,_)=>{
   try{
    var rule=Inspect(h);if(rule==null)return true;
    if(Suggest(rule.Title))list.Add(rule);
    if(act&&Rules.Contains(rule)){
     GetWindowThreadProcessId(h,out int pid);
     if(ShowWindowAsync(h,7)){minimized[h]=(rule,pid);Hits++;}
    }
   }catch{}
   return true;
  },0);
  return list;
 }
 public static void Remove(AdRule rule){
  Rules.Remove(rule);
  foreach(var (h,s) in minimized.ToArray()){
   if(rule!=s.rule)continue;minimized.Remove(h);
   GetWindowThreadProcessId(h,out int pid);
   var title=new StringBuilder(512);GetWindowTextW(h,title,512);
   if(pid==s.pid&&IsIconic(h)&&title.ToString()==rule.Title&&SafeTask.PathOf(pid)==rule.Path)ShowWindowAsync(h,4);
  }
 }
 public static void Clear(){foreach(var rule in Rules.ToArray())Remove(rule);}
}
