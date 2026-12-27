record Guide(string Name,string Purpose,string Advice,int Risk){
 public string Badge=>Risk switch{0=>"优先检查",1=>"确认后清理",2=>"建议保留",_=>"仅统计"};
}
static class Library{
 static readonly Dictionary<string,Guide> rules=new();
 static Guide G(string name,string use,string advice,int risk,params string[] types){
  var g=new Guide(name,use,advice,risk);rules[name]=g;foreach(var t in types)rules[t]=g;return g;
 }
 static readonly Guide Cache=G("旧缓存与临时文件","临时目录的工作副本、浏览器或图形缓存。","超过 7 天。先关闭相关软件，确认无需恢复后可清理。",0);
 static readonly Guide Render=G("工程生成缓存","编译、导入或渲染时生成的中间文件。","通常能重建。先确认源工程完整，重建可能耗时。",1);
 static readonly Guide Temp=G("日志与临时副本","程序日志、临时文件及故障转储。","排障或恢复未完成时保留。其余可在退出应用后检查。",1,".log",".dmp",".tmp",".temp",".etl",".trace");
 static readonly Guide Setup=G("安装包与镜像","安装或修复软件、游戏和系统的离线介质。","确认已安装且可以重新下载。离线驱动包建议留一份。",1,".msi",".msix",".msixbundle",".apk",".iso",".img",".cab",".msp",".appx");
 static readonly Guide Unfinished=G("未完成下载","下载器分段、续传或未合并的数据。","只清理已放弃的任务，先确认下载器已停止。",1,".crdownload",".part",".incomplete",".download",".aria2",".td");
 static readonly Guide Archives=G("压缩包与备份","打包文件、历史版本或自动保存的副本。","核对解压结果和备份，避免丢失唯一副本。",1,".zip",".7z",".rar",".tar",".gz",".bak",".old",".xz",".bz2",".backup",".z01");
 static readonly Guide Models=G("AI 模型与权重","本地推理、训练、绘图的模型及参数。","核对工作流依赖和下载来源，再决定是否移除。",2,".gguf",".safetensors",".ckpt",".onnx",".pth",".pt",".tflite");
 static readonly Guide Game=G("游戏与三维工程","引擎项目、关卡、动画、场景及三维源文件。","建议整套保留。单删贴图、关卡或资产会破坏引用。",2,".uproject",".umap",".uasset",".unity",".prefab",".blend",".ma",".mb",".max",".fbx",".spp",".sbs",".c4d",".obj",".gltf",".glb",".usd",".zpr");
 static readonly Guide GameData=G("游戏资源与存档","游戏安装数据、资源包或玩家进度。","先备份存档。已安装的游戏优先用卸载程序处理。",2,".pak",".ucas",".utoc",".sav",".save",".vpk",".bundle",".rpf");
 static readonly Guide Art=G("设计与剪辑源文件","分层图像、设计稿、工程时间线及编辑记录。","导出的图片或视频不能代替源文件，建议连同素材保留。",2,".psd",".psb",".ai",".aep",".prproj",".drp",".dwg",".kra",".clip",".cdr",".indd",".sai",".sketch");
 static readonly Guide Docs=G("文档与表格","工作文稿、表格、演示、合同或笔记。","可能是原始资料。核对内容、归属和备份后再决定。",2,".doc",".docx",".pdf",".xlsx",".xls",".ppt",".pptx",".md",".txt",".csv",".wps",".rtf",".odt",".ods",".epub");
 static readonly Guide Code=G("源码与项目配置","源代码、工程清单、脚本及配置文件。","请确认版本管理和本地未提交改动，优先保留。",2,".cs",".cpp",".c",".h",".hpp",".py",".ts",".tsx",".js",".jsx",".java",".go",".rs",".sln",".csproj",".json",".yml",".yaml",".xml",".html",".css",".ini",".toml",".ps1",".bat",".sh",".cfg",".lua",".vue");
 static readonly Guide Images=G("图片与纹理","照片、界面图片、扫描件或工程贴图。","先区分原片和导出副本。留意工程里的引用。",2,".png",".jpg",".jpeg",".gif",".webp",".dds",".tga",".tif",".tiff",".exr",".hdr",".bmp",".heic",".svg",".raw",".cr2",".nef");
 static readonly Guide Video=G("视频与音频","录屏、原始素材、配音或导出成片。","优先检查重复导出和旧录屏，保留原始素材。",2,".mp4",".mov",".avi",".mkv",".mp3",".m4a",".aac",".wav",".ogg",".flac",".wmv",".webm",".mxf",".flv");
 static readonly Guide Data=G("数据库与虚拟磁盘","应用数据库、虚拟机磁盘及快照。","可能包含完整系统或业务数据。先用原应用备份。",2,".db",".sqlite",".sqlite3",".vmdk",".vhd",".vhdx",".vdi",".qcow2",".sql",".mdf",".pst",".ost");
 static readonly Guide Program=G("程序与运行组件","可执行文件、共享库和程序运行依赖。","优先从系统卸载应用，避免单删组件造成启动失败。",2,".exe",".dll",".sys",".ocx",".pyd",".jar",".so",".dylib",".mui");
 static readonly Guide Other=G("待辨认文件","扩展名或现有路径不足以确定具体用途。","无法确认用途时请保留，先打开所在目录核对。",2);
 static readonly Guide Managed=G("系统与已安装组件","系统、已安装程序或管家自身的运行文件。","请通过系统设置或软件卸载入口处理。此处不移动。",3);
 public static Guide Get(string key)=>rules.GetValueOrDefault(key,Other);
 public static Guide Classify(string path,string ext,long modified,bool managed){
  if(managed)return Managed;
  bool Has(string part)=>path.Contains(part,StringComparison.OrdinalIgnoreCase);
  if(modified<DateTime.UtcNow.AddDays(-7).Ticks&&
    ((Has(@"\AppData\Local\Temp\")||Has(@"\Windows\Temp\"))&&ext is ".tmp" or ".temp" or ".log" or ".etl"||
    Has(@"\D3DSCache\")&&ext==".bin"||Has(@"\CrashDumps\")&&ext==".dmp"||
    Has(@"\Cache\Cache_Data\")&&(Has(@"\Chrome\User Data\")||Has(@"\Edge\User Data\"))))return Cache;
  if(Has(@"\DerivedDataCache\")||Has(@"\Saved\Cooked\")||Has(@"\Library\ShaderCache\")||Has(@"\Media Cache Files\")||Has(@"\Intermediate\Build\"))return Render;
  if(Has(@"\.ollama\models\blobs\"))return Models;
  if(ext==".exe"&&(Path.GetFileName(path).Contains("setup",StringComparison.OrdinalIgnoreCase)||Path.GetFileName(path).Contains("installer",StringComparison.OrdinalIgnoreCase)))return Setup;
  return Get(ext);
 }
 public static string Describe(string path,string group){
  string ext=Path.GetExtension(path).ToLowerInvariant();
  var what=ext switch{
   ".uasset"=>"Unreal 资产，可能被关卡或蓝图引用。",".umap"=>"Unreal 关卡，保存场景和对象布局。",".uproject"=>"Unreal 工程入口，记录项目和插件配置。",".blend"=>"Blender 可编辑场景。",".ma" or ".mb"=>"Maya 可编辑场景。",".psd" or ".psb"=>"Photoshop 分层源文件。",".prproj"=>"Premiere 剪辑项目，依赖外部素材。",".fbx"=>"三维模型、骨骼或动画交换文件。",".log"=>"运行记录，常用于排查错误。",".dmp"=>"崩溃时保存的诊断数据。",".bak"=>"旧版本或备份副本。",".tmp"=>"临时工作文件，有时用于恢复未保存的内容。",".safetensors" or ".gguf"=>"模型参数，移除后相应模型可能无法加载。",_=>Get(group).Purpose};
  return (ext.Length>0?ext+"  ·  ":"")+what;
 }
}
