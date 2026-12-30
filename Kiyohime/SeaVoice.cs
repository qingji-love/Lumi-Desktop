using M=System.Windows.Media;
using U=System.Windows.Controls;
sealed partial class Nest {
 static readonly string[] voicedLines=ThemeStyle.DefaultScript.Replace("\r","").Split('\n');
 static string SilentFile=>Path.Combine(Preferences.Folder,"sea-voice.off");
 bool voiceEnabled=!File.Exists(SilentFile);
 U.TextBlock voiceStatus;
 M.MediaPlayer seaVoice;
 int currentVoice=-1;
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
   player.Play();
  };
  player.MediaEnded+=(_,_)=>{if(seaVoice==player)StopSeaVoice();};
  player.MediaFailed+=(_,e)=>{if(seaVoice==player)StopSeaVoice();System.Diagnostics.Trace.WriteLine(e.ErrorException);};
  try{player.Open(new Uri(path));}
  catch(Exception e){StopSeaVoice();System.Diagnostics.Trace.WriteLine(e);}
 }
}
