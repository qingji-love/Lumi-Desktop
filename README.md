# Lumi Desktop

**小龙娘管家 · 银河余音**　｜　1.1.1　｜　Windows 10 / 11 x64　｜　.NET 8 · WPF · WinForms

轻点星空，等小龙娘抬起手，再点掌心的星钻。六个入口沿星轨展开。你可以查看电脑状态、排查网络问题，也可以回到桌面，换一位陪你工作的伙伴。

![模拟 Windows 桌面中的星轨仪表盘](preview.jpg)

[下载安装包 · Windows x64](https://github.com/qingji-love/Lumi-Desktop/releases/download/v1.1.1-kiyohime/Lumi-1.1.1-Kiyohime-Setup-x64.exe)　｜　[原版 1.1.0 素材来源](https://github.com/qingji-love/Lumi-Desktop/releases/download/v1.1.0/Lumi-Desktop-1.1.0-full.zip)

## 1.1.1 清姬主题专属适配

修复选择完整主题包后没有弹出确认框的问题。原有 1.1.0 主题 ZIP 可继续使用。

[适配版安装包](https://github.com/qingji-love/Lumi-Desktop/releases/download/v1.1.1-kiyohime/Lumi-1.1.1-Kiyohime-Setup-x64.exe) · [完整主题 ZIP](https://github.com/qingji-love/Lumi-Kiyohime/releases/download/v1.1.0-kiyohime/Lumi-Kiyohime-Complete-1.1.0.zip) · [视频与安装指南](https://github.com/qingji-love/Lumi-Kiyohime)

1. 退出管家并安装适配版。首次运行仍使用原有银河余音或你之前的主题。
2. 打开「换肤与角色 → 导入主题」，选择下载好的完整 ZIP 并确认。约需 1 GB 空闲空间，保留原压缩包，勿重新打包。管家会自动重启。
3. 首页可点语音、牵绊、再临、闲谈和生日。点击封面进入近景，再点展开折扇。昼夜默认在 06:00 和 18:00 切换，可在主题外观中手动调整。
4. 右击桌宠选择「切回银河余音」恢复原有主题与角色。以后可在同一菜单中重新启用清姬。

清姬专属界面由主程序内的独立模块提供，只识别本次完整包。包内只有配置与媒体，不加载外部程序。原版 v1.1.0 及通用 ZIP 导入方式保留。编译本分支时请使用本分支源码，并按下文补齐原版壁纸素材。

## 1.1.0 更新

- 在「换肤与角色」中导出独立主题 ZIP，分享界面、背景和音乐，保留自己的角色和签名。导入独立主题会预览在当前角色上，旧版整套主题仍可导入。
- 调整硬件概览、健康体检、进程、文件、工具、网络和软件商店等页面的字号、换行和滚动区域。
- 修复在管家与同一进程的其他窗口之间切换时背景音乐中断的问题。切到其他应用或最小化后仍会暂停。

## 第一次打开

1. 双击托盘图标打开主窗口。单击封面空白处唤起星钻，或按 **G** 直接打开星轨。滚轮切换，**Esc** 逐级返回。
2. 按 **Ctrl + K** 搜索「硬件概览」「重复文件」或「网络诊断」。执行文件和系统操作前，请先核对影响范围。
3. 点右上角「换肤与角色」，切换到哈基米，预览动作，改一条签名。按「保存并应用」留下修改。
4. **M** 切换声音，**H** 进入纯壁纸，**F11** 切换全屏。离开窗口时音乐自动暂停。

## 星轨上的六个入口

| 入口 | 可以做什么 |
| --- | --- |
| 电脑体检 | 查看硬件、性能趋势、进程资源和系统日志 |
| 文件助手 | 找大文件、核对重复项、按类别整理和恢复暂存文件 |
| 系统工具 | 管理启动项、处理弹窗和文件占用 |
| 安全守护 | 本地扫描、接收目录监听、隔离与恢复、网络权限 |
| 网络急救 | 分段诊断、常规修复、离线驱动和代理工具 |
| 软件商店 | 查找软件、查看更新和管理已安装应用 |

详细操作及限制见 [使用说明](使用说明.txt)。

## 在 Windows 上运行源码

准备 .NET 8 SDK。推荐下载 [原版 1.1.0 素材来源](https://github.com/qingji-love/Lumi-Desktop/releases/download/v1.1.0/Lumi-Desktop-1.1.0-full.zip) 并解压。若使用 Git 克隆或 GitHub 自动生成的源码包，请从完整包复制 Nocturne-VI.mp4 到 Assets 目录。

在 PowerShell 中运行：

```powershell
dotnet build .\Lumi.csproj -c Release
$dest = ".\bin\Release\net8.0-windows"
Copy-Item .\离线安装\Themes $dest -Recurse -Force
& "$dest\Lumi.exe"
```

如果壁纸无法播放，请确认 `Assets/Nocturne-VI.mp4` 已完整下载，大小约 464 MiB。首次还原依赖可能需要联网。

### 验证构建

退出管家后，在同一 PowerShell 会话中运行。测试会在临时目录生成截图和日志，请勿将它们公开。

```powershell
$exe = (Resolve-Path "$dest\Lumi.exe").Path
$qa = New-Item -ItemType Directory (Join-Path $env:TEMP ([guid]::NewGuid()))
foreach ($test in "--settings-test", "--orbit-check") {
    $p = Start-Process $exe -ArgumentList $test -WorkingDirectory $qa.FullName -Wait -PassThru
    if ($p.ExitCode) { throw "检查未通过，请查看 $qa" }
}
```

### 可选组件与隐私

- **本地扫描**使用 YARA-X 和 ReversingLabs 规则。源码仓库不分发引擎和规则。可在「接收守护」中按需从 GitHub 补装并校验，另选目录后才启用监听。保留系统防护，核对命中后再决定如何处置。
- **聊天**使用用户配置的 Chat Completions 服务。图片需要支持视觉输入的模型。可粘贴、拖入或框选，确认发送前请裁剪或遮挡敏感信息。发送时会附最近四轮文字，涉及提醒时还有风险摘要。请核对服务商、隐私条款和计费。
- **安装包维护者**另需将 Inno Setup 6.5+ 完整工具目录放在 `离线安装/InnoSetup`。将补装并校验的 yr.exe、rl.yar 和对应的 YARA-X-LICENSE.txt、ReversingLabs-LICENSE.txt 放在 `离线安装/engine`，再用 PowerShell 7 运行 `离线安装/分发构建.ps1`。这些外部依赖不纳入 Git。普通开发无需制作安装包。

## 做一套自己的主题

从 [角色包制作说明](角色包制作说明.txt) 或 [主题配置表](离线安装/Themes/主题配置表.html) 开始。复制 [示例包](离线安装/Themes/示例.lumiskin) 后改成 ZIP 解压，替换封面、桌宠、各级菜单素材和聊天参数。打包时将 theme.json 放在根目录，再通过「导入主题」导入。主题提供素材和配置，功能按钮与确认操作由程序负责。

## 许可证与二次创作

Lumi Desktop 的程序代码开源。随附的角色、美术、音乐等创作素材另有非商业授权。

| 想做的事 | 适用条款 |
| --- | --- |
| 修改、运行或分发管家程序 | [GPL-3.0-only](LICENSE)。可以商用代码。对外分发程序或修改版时，请遵守 GPL 对许可证、修改说明和对应源码的要求。 |
| 编写第三方主题工具、复用换肤接口 | [MIT](LICENSES/MIT.txt)。可独立复用 [ThemeStyle.cs](ThemeStyle.cs)、[角色包说明](角色包制作说明.txt) 和 [主题配置表](离线安装/Themes/主题配置表.html)，保留版权和许可声明。 |
| 画同人、做动作或分享含原作素材的主题 | [CC BY-NC-SA 4.0](LICENSES/CC-BY-NC-SA-4.0.txt)。请署名、标明改动并附许可链接。仅限非商业使用，公开改编作品时以相同或兼容的许可共享。商业用途须另获授权。 |

完全自制且不含原作素材的主题可以自行选择许可证。想商业分发管家，请先替换受限素材或取得单独授权，并核对第三方组件许可。项目代码的商用许可不包含品牌背书。

**署名示例**　角色素材来自 Lumi Desktop《银河余音》1.1.0，作者为 Lumi Desktop 创作者，采用 [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/)。本次修改了服装与待机动作。发布时请附原作来源链接，并按实际情况调整改动说明。

详细文件范围、组合分发许可和第三方声明见 [NOTICE.md](NOTICE.md)。

