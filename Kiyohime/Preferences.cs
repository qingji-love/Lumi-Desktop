global using System.IO;
using System.Text.Json;
record Preferences {
 [System.Text.Json.Serialization.JsonExtensionData]
 public Dictionary<string,JsonElement> ExtraSettings{get;init;}
 public bool MusicOnOpen{get;init;}=true;
 public bool Logging{get;init;}=true;
 public string[] FollowAvatars{get;init;}
 public bool Follows(string path)=>FollowAvatars?.Contains(path,StringComparer.OrdinalIgnoreCase)==true;
 public Preferences Follow(string path,bool on){
  var set=(FollowAvatars??[]).ToHashSet(StringComparer.OrdinalIgnoreCase);
  if(on)set.Add(path);else set.Remove(path);
  return this with{FollowAvatars=set.ToArray()};
 }
 public bool PetDialogue{get;init;}=true;
 public Dictionary<string,string[]> DisabledClips{get;init;}
 public string[] MutedClips(string path)=>DisabledClips?.GetValueOrDefault(path)??[];
 public Preferences SetClip(string path,string key,bool enabled){
  var copy=new Dictionary<string,string[]>(DisabledClips??new());
  var muted=MutedClips(path).ToHashSet(StringComparer.OrdinalIgnoreCase);
  if(enabled)muted.Remove(key);else muted.Add(key);
  copy[path]=muted.ToArray();
  return this with{DisabledClips=copy};
 }
 public int Trait{get;init;}
 public int Width{get;init;}=288;
 public int Sleep{get;init;}=60;
 public bool Fullscreen{get;init;}=true;
 public bool OnTop{get;init;}=true;
 public bool Wander{get;init;}=true;
 public bool Anchor{get;init;}=true;
 public int Actions{get;init;}=510 & ~(1<<(int)Act.Cake);
 public int? X{get;init;}
 public int? Y{get;init;}
 public static readonly int[] Sizes={180,228,288,360,450}, Times={0,60,180,300,900};
 public static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumiPet");
 public Preferences Validate()=>this with{Trait=Math.Clamp(Trait,0,2),Width=Sizes.Contains(Width)?Width:288,Sleep=Times.Contains(Sleep)?Sleep:60,Actions=Actions&510};
 public static Preferences Read(string dir){
  try{
   string p=Path.Combine(dir,dir==Folder?"kiyohime-preferences.json":"preferences.json");
   if(File.Exists(p))return (JsonSerializer.Deserialize<Preferences>(File.ReadAllText(p))??new()).Validate();
   if(dir==Folder&&File.Exists(Path.Combine(dir,"preferences.json")))
    return (JsonSerializer.Deserialize<Preferences>(File.ReadAllText(Path.Combine(dir,"preferences.json")))??new()).Validate();
   string old=Path.Combine(dir,"style.txt");
   if(File.Exists(old)&&int.TryParse(File.ReadAllText(old),out int id))return new Preferences{Trait=id}.Validate();
  }catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException){}
  return new();
 }
 public bool Save(string dir){
  try{
   Directory.CreateDirectory(dir);
   var f=Path.Combine(dir,dir==Folder?"kiyohime-preferences.json":"preferences.json");
   File.WriteAllText(f+".new",JsonSerializer.Serialize(Validate(),new JsonSerializerOptions{WriteIndented=true}));
   File.Move(f+".new",f,true);return true;
  }catch(Exception e)when(e is IOException or UnauthorizedAccessException){return false;}
 }
 public static void Test(){
  string d=Path.Combine(Path.GetTempPath(),"LumiCheck-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(d);File.WriteAllText(Path.Combine(d,"style.txt"),"2");
  var opts=Read(d);
  if(opts.Trait!=2||opts.Actions%8!=2)throw new Exception("migration");
  var next=opts with{Width=360,Sleep=180,Actions=0,OnTop=false,X=-1460,Y=500};
  if(!next.Save(d)||Read(d)!=next)throw new Exception("round trip");
  File.WriteAllText(Path.Combine(d,"preferences.json"),"{\"FutureSetting\":42}");
  if(!Read(d).Save(d)||Read(d).ExtraSettings?["FutureSetting"].GetInt32()!=42)throw new Exception("preserving other settings");
  File.WriteAllText(Path.Combine(d,"preferences.json"),"{");
  if(Read(d)!=new Preferences())throw new Exception("recovery");
  var a=new Adventure{Allowed=0};for(int i=0;i<1500;i++)a.Step(.05,new(100,100),288,new(0,0,1680,1000),new(i,2),true);
  if(a.Busy)throw new Exception("excluded activity");
  var l=new Life{Delay=180};for(int i=0;i<1250;i++)l.Step(.1);
  if(l.Sleep>.01)throw new Exception("early nap");
  for(int i=0;i<800;i++)l.Step(.1);
  if(l.Sleep<.9)throw new Exception("late nap");
  File.WriteAllText("preferences-check.txt","PASS migration, saved settings, corrupt data fallback, activity filter, delayed nap");
 }
}


