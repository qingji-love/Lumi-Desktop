static class Plain{
 public static string Origin(string path){
  bool Has(string key)=>path.Contains(key,StringComparison.OrdinalIgnoreCase);
  if(Has(@"\xwechat_files\")||Has(@"\WeChat Files\"))return "微信目录";
  if(Has(@"\Tencent Files\")||Has(@"\nt_qq\"))return "QQ 目录";
  if(Has(@"\Google\Chrome\"))return "Chrome 浏览器";
  if(Has(@"\Microsoft\Edge\"))return "Edge 浏览器";
  if(Has(@"\D3DSCache\"))return "Windows 图形缓存";
  if(Has(@"\CrashDumps\"))return "程序崩溃记录";
  if(Has(@"\steamapps\common\"))return "Steam 游戏";
  if(Has(@"\.ollama\"))return "Ollama";
  if(Has(@"\ComfyUI\"))return "ComfyUI";
  if(Has(@"\DerivedDataCache\"))return "虚幻引擎";
  foreach(string marker in new[]{@"\Program Files\",@"\Program Files (x86)\",@"\AppData\Roaming\",@"\AppData\Local\"}){
   int i=path.IndexOf(marker,StringComparison.OrdinalIgnoreCase);
   if(i<0)continue;
   var parts=path[(i+marker.Length)..].Split('\\');
   if(parts.Length>1)return parts[0].Equals("Temp",StringComparison.OrdinalIgnoreCase)?"临时目录":parts[0]+" 目录";
  }
  if(Has(@"\Downloads\"))return "下载目录";
  if(Has(@"\Windows\"))return "Windows 目录";
  if(Has(@"\Desktop\"))return "桌面";
  if(Has(@"\Documents\"))return "文档目录";
  return "来源未确认";
 }
 public static (string use,string effect) Explain(SweepItem x){
  var g=Library.Get(x.Group);
  string ext=Path.GetExtension(x.File).ToLowerInvariant();
  if(x.Group=="旧缓存与临时文件"&&x.File.Contains(@"\Cache\Cache_Data\",StringComparison.OrdinalIgnoreCase))return ("浏览器留存的网页副本，帮助页面快速打开。","关闭浏览器后再清理。下次访问可能需要重新下载。");
  if(x.Group=="工程生成缓存")return ("制作软件为加快预览或编译生成的中间文件。","等源工程备份好再清理，重新生成可能要花很长时间。");
  return ext switch{
   ".exe" when x.Group=="安装包与镜像"=>("名称像软件安装包，也可能是实际运行的程序。","请先确认已经装好且还能重新下载，拿不准就保留。"),
   ".exe"=>("程序启动文件，双击会运行软件。","移走可能无法启动。想删除整个软件请用软件商店卸载。"),
   ".dll" or ".ocx" or ".pyd"=>("程序运行时会调用的功能组件。","单独移走可能导致软件打不开或报错。建议保留。"),
   ".sys"=>("系统或硬件驱动程序的一部分。","移走可能导致系统或硬件异常，建议保留。"),
   ".msi" or ".msix"=>("Windows 软件安装或修复包。","确认不再需要修复或重装，并且能重新下载后再清理。"),
   ".log" or ".etl"=>("软件运行时留下的记录，用来查错误。","排查问题时需要。旧记录可在关闭软件后检查，删除会丢失历史。"),
   ".tmp" or ".temp"=>("工作时生成的临时副本，可能含未保存内容。","保存工作并关掉相关软件，确认不用恢复后再处理。"),
   ".dmp"=>("程序崩溃时保存的故障现场。","不再排查崩溃时可考虑清理。"),
   ".zip" or ".7z" or ".rar"=>("多个文件打包成的压缩包，可能是资料或安装包。","确认已完整解压或另有备份，避免丢掉唯一一份。"),
   ".bak" or ".old"=>("旧版本或自动备份，用来恢复误改的内容。","删除后可能无法找回旧版，先确认最新文件可以打开。"),
   ".sav" or ".save"=>("游戏进度存档。","可能丢失游戏进度，请先备份。"),
   ".db" or ".sqlite" or ".sqlite3"=>("软件数据库，可能保存聊天、设置或业务记录。","移走可能导致数据丢失，先通过原软件备份。"),
   ".json" or ".ini" or ".xml" or ".cfg"=>("程序设置或结构化数据。","移走可能导致偏好重置、项目无法打开，建议保留。"),
   ".bin"=>("程序或设备使用的数据块，仅凭后缀无法确认内容。","除非明确是可重建缓存，否则建议保留。"),
   ".gguf" or ".safetensors" or ".ckpt" or ".onnx"=>("本地 AI 模型，用来生成图片、文字或识别内容。","删除可能使聊天或绘图流程不能运行。确认不再使用再处理。"),
   ".uproject"=>("打开虚幻引擎游戏项目的入口文件，记录项目设置。","移走后可能打不开整个项目，请连同工程目录保留。"),
   ".umap"=>("虚幻引擎里的游戏地图，保存关卡布置。","移走会丢失场景或关卡，请随工程备份。"),
   ".uasset"=>("虚幻引擎项目里的素材，可能是角色、材质或游戏逻辑。","删除后场景可能缺少物体或功能，请随工程保留。"),
   ".fbx" or ".blend" or ".max" or ".obj"=>("可能是三维模型、场景或动画素材。","可能是可编辑原稿，确认已另存工程再处理。"),
   ".psd" or ".psb"=>("可分层编辑的图片原稿。","导出的图片通常不能恢复所有图层，建议保留原稿。"),
   ".iso"=>("整张光盘或系统安装介质的副本。","系统重装或离线安装可能会用到，核实备份后再处理。"),
   _=>(Library.Describe(x.File,x.Group).Split("  ·  ").Last(),g.Advice)
  };
 }
}
