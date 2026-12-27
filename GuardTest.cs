using System.Net;
using System.Net.Sockets;
using System.Text;
using W=System.Windows;
using System.Windows.Media.Imaging;
static class GuardTest{
 static async Task<RiskHit> Run(){
  using var watch=new Receive(true);
  var folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumiWatcher-"+Guid.NewGuid().ToString("N"))).FullName;
  var tmp=Path.Combine(folder,"私服.txt.crdownload");var path=Path.ChangeExtension(tmp,null);
  var tcs=new TaskCompletionSource<RiskHit>(TaskCreationOptions.RunContinuationsAsynchronously);
  watch.Alert=h=>tcs.TrySetResult(h);
  watch.Configure([folder],true);
  File.WriteAllText(tmp,"harmless plain text");await Task.Delay(2700);
  if(watch.Checked!=0||tcs.Task.IsCompleted)throw new Exception("temporary file");
  File.Move(tmp,path);var hit=await tcs.Task.WaitAsync(TimeSpan.FromSeconds(25));
  if(hit.File!=path||!File.Exists(path)||watch.Errors!=0||hit.Rules!="")throw new Exception("read-only scan");
  watch.Configure([folder],false);
  File.Delete(path);Directory.Delete(folder);
  try{new ModelConfig("http://example.org/v1","test").Endpoint();throw new Exception("remote HTTP");}catch(IOException){}
  using var server=new TcpListener(IPAddress.Loopback,0);server.Start();
  var api=new DragonApi(new ModelConfig("http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port+"/v1","local","dummy"));
  using var timeout=new CancellationTokenSource(8000);
  var reply=api.Reply("测试",hit,[("你好","你好呀")],timeout.Token);
  using var client=await server.AcceptTcpClientAsync(timeout.Token);
  using var stream=client.GetStream();
  var bytes=new List<byte>();var buffer=new byte[8192];int split=-1,len=0;
  while(true){
   var count=await stream.ReadAsync(buffer,timeout.Token);if(count==0)throw new IOException();
   bytes.AddRange(buffer.Take(count));var head=Encoding.ASCII.GetString(bytes.ToArray());split=head.IndexOf("\r\n\r\n");
   if(split<0)continue;
   if(!head.StartsWith("POST /v1/chat/completions ")||!head.Contains("Authorization: Bearer dummy"))throw new Exception("request");
   len=int.Parse(head[..split].Split("\r\n").First(x=>x.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase)).Split(':')[1]);
   if(bytes.Count>=split+4+len)break;
  }
  var json=Encoding.UTF8.GetString(bytes.ToArray(),split+4,len);
  if(json.Contains("LumiWatcher")||json.Contains(hit.Hash)||json.Contains("harmless")||!json.Contains("assistant"))throw new Exception("privacy");
  var data=Encoding.UTF8.GetBytes("""{"choices":[{"message":{"content":"成功"}}]}""");
  await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {data.Length}\r\nConnection: close\r\n\r\n"));
  await stream.WriteAsync(data);
  if(await reply!="成功")throw new Exception("response");
  var parts=new List<string>();
  var vision=api.Reply("看图",null,[],timeout.Token,["data:image/jpeg;base64,AA==","data:image/jpeg;base64,AQ=="],parts.Add);
  using var vc=await server.AcceptTcpClientAsync(timeout.Token);
  using var vs=vc.GetStream();
  using var reader=new StreamReader(vs,Encoding.ASCII);
  int bodySize=0;
  while(await reader.ReadLineAsync(timeout.Token) is {Length:>0} header)
   if(header.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))bodySize=int.Parse(header.Split(':')[1]);
  char[] body=new char[bodySize];if(await reader.ReadBlockAsync(body,timeout.Token)!=bodySize)throw new IOException();
  using var doc=System.Text.Json.JsonDocument.Parse(new string(body));
  if(!doc.RootElement.GetProperty("stream").GetBoolean()||doc.RootElement.GetProperty("messages")[1].GetProperty("content").GetArrayLength()!=3)throw new Exception("image request");
  var events=Encoding.UTF8.GetBytes("data: {\"choices\":[{\"delta\":{\"content\":\"你\"}}]}\n\ndata: {\"choices\":[{\"delta\":{\"content\":\"好\"}}]}\n\ndata: [DONE]\n\n");
  await vs.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\nContent-Length: {events.Length}\r\nConnection: close\r\n\r\n"));
  await vs.WriteAsync(events);
  if(await vision!="你好"||parts.Count!=2)throw new Exception("streaming");
  using var models=new TcpListener(IPAddress.Loopback,0);models.Start();
  var lookup=SimpleSetup.Discover("http://127.0.0.1:"+((IPEndPoint)models.LocalEndpoint).Port+"/v1","dummy");
  using var c2=await models.AcceptTcpClientAsync(timeout.Token);
  using var s2=c2.GetStream();
  var firstLine=await new StreamReader(s2).ReadLineAsync(timeout.Token);
  if(firstLine!="GET /v1/models HTTP/1.1")throw new Exception("model endpoint");
  var payload=Encoding.UTF8.GetBytes("""{"data":[{"id":"image-test"},{"id":"large-chat"},{"id":"tiny-mini"}]}""");
  await s2.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n"));
  await s2.WriteAsync(payload);
  if(!(await lookup).SequenceEqual(new[]{"tiny-mini","large-chat"}))throw new Exception("model picker");
  return hit;
 }
 public static void Check(){
  var hit=Task.Run(Run).GetAwaiter().GetResult();
  Receive.Live=new Guardian(Guid.NewGuid());Receive.Live.Pending.Enqueue(hit);
  var bubble=new Whisper(Whisper.Example(),()=>{},()=>{},()=>{},true);
  bubble.CheckPictures();
  var root=(W.FrameworkElement)bubble.Content;
  root.Measure(new W.Size(468,double.PositiveInfinity));root.Arrange(new W.Rect(root.DesiredSize));root.UpdateLayout();
  var img=new RenderTargetBitmap(468,(int)Math.Ceiling(root.ActualHeight),96,96,System.Windows.Media.PixelFormats.Pbgra32);img.Render(root);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));using var f=File.Create("对话提醒.png");enc.Save(f);
  bubble.Close();File.WriteAllText("guard-check.txt","PASS watch, partial file, rename, local scan, no removal, HTTP loopback, context, privacy, response, model discovery, bubble, crop, redact, JPEG, vision, streaming");
 }
}
