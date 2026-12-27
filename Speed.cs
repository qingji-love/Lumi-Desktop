using System.Net.Http;
using System.Diagnostics;
using W=System.Windows;
sealed partial class Aid{
 async Task MeasureSpeed(){
  if(busy||W.MessageBox.Show(W.Window.GetWindow(this),"通过系统路由访问 speed.cloudflare.com，约下载 10 MB、上传 2 MB 随机测试数据。服务方可见出口 IP，可能消耗计费流量。继续？","单连接网络测速",W.MessageBoxButton.YesNo,W.MessageBoxImage.Question,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
  Enable(false);
  try{
   Set("state","正在测速，最长约 35 秒…");
   using var timer=CancellationTokenSource.CreateLinkedTokenSource(cancel.Token);timer.CancelAfter(35000);
   Set("state",await Task.Run(()=>Transfer(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false},timer.Token)));
  }catch(Exception){Set("state","测速未完成，可能是网络、代理或测速站点超时。");}finally{Enable(true);}
 }
 internal static async Task<string> Transfer(HttpMessageHandler handler,CancellationToken ct){
  using var client=new HttpClient(handler){BaseAddress=new Uri("https://speed.cloudflare.com/")};
  var clock=Stopwatch.StartNew();
  using var probe=await client.GetAsync("__down?bytes=0",ct);probe.EnsureSuccessStatusCode();
  clock.Restart();using var ping=await client.GetAsync("__down?bytes=0",ct);ping.EnsureSuccessStatusCode();
  double ms=clock.Elapsed.TotalMilliseconds;
  clock.Restart();
  using var reply=await client.GetAsync("__down?bytes=10000000",HttpCompletionOption.ResponseHeadersRead,ct);reply.EnsureSuccessStatusCode();
  using var stream=await reply.Content.ReadAsStreamAsync(ct);
  byte[] buffer=new byte[65536];int received=0,n;
  while((n=await stream.ReadAsync(buffer,ct))>0){received+=n;if(received>10000000)throw new IOException();}
  if(received!=10000000)throw new IOException();
  double down=received*8e-6/clock.Elapsed.TotalSeconds;
  byte[] body=new byte[2000000];Random.Shared.NextBytes(body);
  using var upload=new ByteArrayContent(body);
  clock.Restart();
  using var sent=await client.PostAsync("__up",upload,ct);sent.EnsureSuccessStatusCode();
  return $"单次估算    ↓ {down:F1} Mbps      ↑ {16/clock.Elapsed.TotalSeconds:F1} Mbps      HTTPS 往返 {ms:F0} ms    ·    Cloudflare";
 }
}
