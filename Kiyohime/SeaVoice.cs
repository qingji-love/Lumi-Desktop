using M=System.Windows.Media;
using U=System.Windows.Controls;
sealed partial class Nest {
 static readonly string[] voicedLines=ThemeStyle.DefaultScript.Replace("\r","").Split('\n');
 static string SilentFile=>Path.Combine(Preferences.Folder,"sea-voice.off");
 bool voiceEnabled=!File.Exists(SilentFile);
 U.TextBlock voiceStatus;
 M.MediaPlayer seaVoice;
 int currentVoice=-1;
 U.StackPanel wave;
 readonly System.Windows.Threading.DispatcherTimer levelTimer=new(){Interval=TimeSpan.FromMilliseconds(40)};
 byte[] pcm=[];
 int pcmOffset;
 void ShowLevel(){
  if(seaVoice==null||pcmOffset<4)return;
  int pos=pcmOffset+(int)(seaVoice.Position.TotalSeconds*44100)*2;
  for(int i=0;i<7;i++){
   int first=pos+(i-3)*600;
   double total=0;
   for(int j=Math.Max(first,pcmOffset);j<first+600&&j+1<pcm.Length;j+=8)
    total+=Math.Abs((double)BitConverter.ToInt16(pcm,j));
   ((U.Border)wave.Children[i]).Height=3+Math.Min(17,total/8800);
  }
 }

 void ShowVoiceState(){
  voiceStatus.Text=voiceEnabled?"语音 开":"语音 关";
  voiceStatus.ToolTip=voiceEnabled?"关闭清姬语音":"开启并播放当前台词";
 }
 void ToggleSeaVoice(){
  voiceEnabled=!voiceEnabled;
  ShowVoiceState();
  try{
   Directory.CreateDirectory(Preferences.Folder);
   if(voiceEnabled)File.Delete(SilentFile);else File.WriteAllText(SilentFile,"off");
  }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){System.Diagnostics.Trace.WriteLine(ex);}
  if(voiceEnabled&&currentVoice>=0)VoiceLine(voicedLines[currentVoice]);else StopSeaVoice();
 }
 void StopSeaVoice(){
  var old=seaVoice;
  seaVoice=null;
  old?.Close();
  levelTimer.Stop();
  pcm=[];
  if(wave!=null)wave.Visibility=System.Windows.Visibility.Hidden;
  if(old!=null)sky.Speaking(false);
 }
 void VoiceLine(string words){
  StopSeaVoice();
  currentVoice=Array.IndexOf(voicedLines,words.Trim().Trim('「','」'));
  if(!voiceEnabled||currentVoice<0||!Sea||!homeTalk.IsVisible||(!IsActive&&!sky.AudioForeground)||wardrobe?.IsVisible==true)return;
  var path=Path.Combine(KiyohimeRuntime.Root,"SeaVoice",currentVoice.ToString("D2")+".wav");
  if(!File.Exists(path))return;
  var player=seaVoice=new M.MediaPlayer{Volume=.72};
  player.MediaOpened+=(_,_)=>{
   if(seaVoice!=player)return;
   sky.Speaking(true);
   if(pcmOffset>=4){wave.Visibility=System.Windows.Visibility.Visible;levelTimer.Start();}
   player.Play();
  };
  player.MediaEnded+=(_,_)=>{if(seaVoice==player)StopSeaVoice();};
  player.MediaFailed+=(_,e)=>{if(seaVoice==player)StopSeaVoice();System.Diagnostics.Trace.WriteLine(e.ErrorException);};
  try{
   if(new FileInfo(path).Length<4000000)pcm=File.ReadAllBytes(path);
   int offset=pcm.AsSpan().IndexOf("data"u8);
   pcmOffset=offset<0?-1:offset+8;
   player.Open(new Uri(path));
  }
  catch(Exception e){StopSeaVoice();System.Diagnostics.Trace.WriteLine(e);}
 }
}
