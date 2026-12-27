using W=System.Windows;
using C=System.Windows.Controls;
using System.Diagnostics;
using System.Net.Http;
sealed partial class Rescue{
 record Candidate(string Model,string File,string Match){
  public override string ToString()=>Model+"   ·   "+Path.GetFileName(File);
 }
 string source=Folder;
 C.ComboBox choices;
 C.Button pick,apply;
 void InstallUi(C.StackPanel page){
  choices=(C.ComboBox)page.FindName("choices");pick=(C.Button)page.FindName("install");apply=(C.Button)page.FindName("apply");
  var label=(C.TextBlock)page.FindName("status");
  var test=(C.Button)page.FindName("test");
  pick.Click+=async(_,_)=>{
   var d=new Microsoft.Win32.OpenFolderDialog{Title="选择可信的已解压网卡驱动目录"};
   if(d.ShowDialog()!=true)return;
   source=d.FolderName;label.Text="正在匹配硬件…";await RefreshList();
   label.Text=choices.Items.Count>0?"已找到候选，请核对型号和文件。":"未找到匹配的网卡 INF，请检查目录。";
  };
  apply.Click+=async(_,_)=>{
   if(choices.SelectedItem is not Candidate target)return;
   if(W.MessageBox.Show(W.Window.GetWindow(this),$"设备    {target.Model}\n匹配    {target.Match}\n文件    {target.File}\n\n请确认来自可信厂商。Windows 将验证驱动并为匹配设备选择适用版本。其他匹配设备也可能更新，网络可能短暂中断。继续吗？","安装网卡驱动",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
   try{
    scan.IsEnabled=pick.IsEnabled=apply.IsEnabled=false;label.Text="正在请求 Windows 安装…";
    var check=new List<Candidate>();await Task.Run(()=>Inventory(source,check));
    if(!check.Contains(target)||target.File.IndexOfAny(['*','?'])>=0)throw new IOException();
    var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"pnputil.exe")){UseShellExecute=true,Verb="runas",ArgumentList={"/add-driver",target.File,"/install"}};
    using var proc=Process.Start(start);await proc.WaitForExitAsync();
    label.Text=proc.ExitCode switch{0=>"Windows 已处理安装请求，请核对设备状态。",3010=>"Windows 提示需要重启，请保存工作后重启。",_=>$"未完成安装，Windows 返回 {proc.ExitCode}。"};
   }catch(Exception){label.Text="已取消或未完成安装，请核对来源、权限和文件。";}
   finally{scan.IsEnabled=pick.IsEnabled=true;await RefreshList();}
  };
  test.Click+=async(_,_)=>{
   test.IsEnabled=false;label.Text="正在测试系统网络…";
   try{label.Text=await Connectivity(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false});}
   catch{label.Text="站点未响应，请检查手机共享、数据线和代理。";}
   finally{test.IsEnabled=true;}
  };
 }
 internal static async Task<string> Connectivity(HttpMessageHandler handler){
  using var http=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(8)};
  using var request=new HttpRequestMessage(HttpMethod.Head,"https://www.microsoft.com/");
  using var reply=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead);
  return (int)reply.StatusCode is >=200 and <400?"网络可达 · 系统路由，不保证流量经过手机。":"收到 HTTP "+(int)reply.StatusCode+"，请检查访问限制。";
 }
}
