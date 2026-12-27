using System.IO.Compression;
using System.Text.Json;

static class PackCheck {
 public static void Run(){
  var log=new List<string>();
  void Check(bool ok,string label){
   log.Add((ok?"PASS ":"FAIL ")+label);File.WriteAllLines("pack-check.txt",log);
   if(!ok)throw new InvalidOperationException(label);
  }
  FramePetCheck.Run();Check(true,"Frame actions, playback, image and fps limits");
  RigCheck.Run();Check(true,"Both native rigs, action rendering, package validation");
  var samples=Directory.CreateDirectory(Path.GetFullPath("角色包")).FullName;
  var test=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumiPack-"+Guid.NewGuid().ToString("N"))).FullName;
  var config=Path.Combine(test,"appearance.json");
  var original=new CompanionSkin{Title="HOME",Lines="在这里"};
  File.WriteAllText(config,JsonSerializer.Serialize(new{People=new[]{original},Index=0}));
  var book=SkinBook.Load(test);
  Check(book.People.Count==2&&book.Current==original&&book.People[1].Layout==1,"Add Gemini once, preserve existing settings");
  book.Index=1;book=book.Store(test);
  Check(SkinBook.Load(test).Current.Avatar==PetArchive.Gemini,"Remember Gemini selection");
  book.Remove(1);book=book.Store(test);
  Check(SkinBook.Load(test).People.Count==1,"Gemini stays removed");
  string framePath=Path.Combine(samples,"逐帧示例.zip");
  FrameTemplate.Write(framePath);
  var sheet=new PetArchive(framePath).Inspect(framePath);
  Check(sheet.Style=="frames"&&sheet.Actions!=0&&sheet.Name=="龙龙练习版","Editable frame example");
  var lumi=Path.Combine(samples,"小龙娘.lumipet");
  var gem=Path.Combine(samples,"Gemini娘.lumipet");
  PetArchive.Export(new(),lumi);PetArchive.Export(CompanionSkin.Gemini(),gem);
  foreach(var file in new[]{lumi,gem}){
   var archive=new PetArchive(file);var ch=archive.Inspect(file);
   Check(!archive.Frames&&archive.Layout==(file==lumi?0:1)&&ch.Layout==archive.Layout&&
    archive.Files.ContainsKey("lumi-cake.enabled")==(file==lumi)&&SkinBook.Portrait(file).PixelHeight>0,"Archive round trip "+ch.Name);
   book.People.Add(ch);
  }
  book.People.Add(sheet);book.Index=3;
  book=book.Store(test);
  var imported=SkinBook.Load(test);
  Check(imported.Current.Style=="frames"&&imported.People.Count==4&&imported.People.Skip(1).All(p=>File.Exists(p.Avatar)&&Path.GetDirectoryName(p.Avatar)==Path.Combine(test,"Media")),"Managed local copies");
  var slim=imported.Draft();
  while(slim.People.Count>1)slim.Remove(1);
  imported.PruneRemoved(slim.Store(test),test);
  Check(new[]{lumi,gem,framePath}.All(File.Exists)&&!Directory.EnumerateFiles(Path.Combine(test,"Media")).Any(),"Preserve original packages on removal");
  string invalid=Path.Combine(test,"invalid.zip");
  foreach(string key in new[]{"../idle.png","app.exe","pet.json","C:/idle.png"}){
   using(var stream=File.Create(invalid))
   using(var zip=new ZipArchive(stream,ZipArchiveMode.Create)){
    using(var output=zip.CreateEntry("pet.json").Open())output.Write("""{"version":1,"name":"a","type":"frames"}"""u8);
    using(var output=zip.CreateEntry(key).Open())output.WriteByte(0);
   }
   bool reject=false;
   try{_ = new PetArchive(invalid);}catch(InvalidDataException){reject=true;}
   Check(reject,"Refuse "+key);
  }
  File.Delete(invalid);File.Delete(config);Directory.Delete(Path.Combine(test,"Media"));Directory.Delete(test);
  File.Delete("pack-error.txt");
 }
}
