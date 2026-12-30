using System.Text.Json;
sealed record PetEntry(string Key,string Text,string Group){
 public static List<PetEntry> Read(JsonElement root,bool frames,int layout){
  var entries=new List<PetEntry>();
  var labels=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  if(frames){
   foreach(var a in root.GetProperty("actions").EnumerateObject()){
    var title=FramePet.DefaultLabel(a.Name);
    if(root.TryGetProperty("labels",out var l)&&l.ValueKind==JsonValueKind.Object&&l.TryGetProperty(a.Name,out var n)&&n.ValueKind==JsonValueKind.String)title=n.GetString();
    labels[a.Name]=title;
   }
  }else foreach(var a in Enum.GetValues<Act>())labels[a.ToString().ToLowerInvariant()]=Adventure.TitlesFor(layout)[(int)a];
  if(!root.TryGetProperty("menu",out var menu)){
   foreach(var (key,text) in labels)entries.Add(new(key,text,""));
   return entries;
  }
  if(menu.ValueKind!=JsonValueKind.Array||menu.GetArrayLength() is 0 or >64)throw new InvalidDataException("menu 应包含 1 至 64 个动作。");
  foreach(var row in menu.EnumerateArray()){
   string Get(string prop,string fallback){
    if(row.ValueKind!=JsonValueKind.Object||!row.TryGetProperty(prop,out var val))return fallback;
    if(val.ValueKind!=JsonValueKind.String||val.GetString().Trim().Length is 0 or >64||val.GetString().Any(char.IsControl))throw new InvalidDataException("菜单文字无效");
    return val.GetString().Trim();
   }
   var id=row.ValueKind==JsonValueKind.String?row.GetString():Get("action","");
   if(!labels.TryGetValue(id,out var title))throw new InvalidDataException("菜单未找到动作 "+id);
   entries.Add(new(id,Get("label",title),Get("group","")));
  }
  return entries;
 }
}
sealed partial class Pet{
 List<PetEntry> petEntries;
 void PlayEntry(string key){
  if(paused)return;
  if(framePet!=null){
   if(!framePet.Labels.ContainsKey(key))return;
   if(key is "sleep_start" or "sleep_loop" or "sleep" && (framePet.Labels.ContainsKey("sleep_loop")||framePet.Labels.ContainsKey("sleep"))){EndFun();life.Nap();return;}
   if(key=="sleep_end"&&life.Sleep>.45){EndFun();life.Wake();return;}
  }
  var act=Enum.GetValues<Act>().FirstOrDefault(a=>a.ToString().Equals(key,StringComparison.OrdinalIgnoreCase));
  Play(act);
  if(framePet!=null&&act==Act.Rest){spokenClip=null;framePet.Play(key,life.T);}
 }
 internal static void FillMenu(ToolStripItemCollection items,IEnumerable<PetEntry> list,Action<string> select){
  var groups=new Dictionary<string,ToolStripItemCollection>();
  foreach(var row in list){
   var parent=items;
   if(row.Group!=""&&!groups.TryGetValue(row.Group,out parent)){
    var folder=new ToolStripMenuItem(row.Group.Replace("&","&&"));
    items.Add(folder);groups[row.Group]=parent=folder.DropDownItems;
   }
   parent.Add(row.Text.Replace("&","&&"),null,(_,_)=>select(row.Key));
  }
 }
}
