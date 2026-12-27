using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using A=System.Windows.Media.Animation;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;

sealed partial class Nest {
    sealed record Module(string Title,string English,string[] Pages,string Note);
    static readonly Module[] modules=[
        new("电脑体检","HEALTH",["health","well","procs"],"要分享电脑配置？在性能监控中打开硬件概览，可以复制文字或整张图片。"),
        new("文件助手","FILES",["files","repeat","cache","wechat","move","vault"],"一次扫描可以切换查看大文件、重复文件和缓存。暂存的文件还能恢复。"),
        new("系统工具","TOOLS",["tools","popup","unlock"],"文件被占用时，先查询占用进程。解除占用不会删除文件。"),
        new("安全守护","GUARD",["guard","guard-settings","clean","netperm","inbox","alerts"],"文件隔离与清理暂存分开保管。需要还原隔离文件时，请进入病毒查杀。"),
        new("网络急救","NETWORK",["aid","repair","drivers"],"建议先诊断，再按结果修复。断网时也能从本地或 U 盘查找网卡驱动。"),
        new("软件商店","STORE",["market","updates","uninstall"],"安装前请核对软件的发布者、版本和下载地址。"),
        new("管家设置","COMPANION",["general","actions","model","skins"],"陪伴设置和自主动作共用一次保存。模型配置和换肤可分别保存。")
    ];
    static string LocalId(string id)=>id switch{"large" or "categories"=>"files","startup"=>"tools","hardware"=>"health","journal"=>"well",_=>id};
    static int Area(string id)=>Array.FindIndex(modules,m=>m.Pages.Contains(LocalId(id)));
    static string LocalLabel(string id)=>id switch{
        "health"=>"性能监控","well"=>"健康体检","procs"=>"进程管理","files"=>"空间与大文件","tools"=>"启动项管理",
        "popup"=>"弹窗管理","unlock"=>"解锁与粉碎","guard"=>"防护概览","guard-settings"=>"接收守护",
        "netperm"=>"联网权限","aid"=>"网络诊断","drivers"=>"断网救援","market"=>"找软件","alerts"=>"安全记录",_=>Find(id).Name
    };
    readonly Dictionary<string,U.Button> links=new();
    string selectedRail;
    void ToOrbit(){
        int i=Area(current);
        sectorIndex=i>=0&&i<6?i:resumeSector>=0?resumeSector:Math.Max(0,sectorIndex);
        Navigate("home");OpenSectors();
    }
    void MarkRail(string route){
        selectedRail=LocalId(route);
        SamplePage(route);
    }
}
