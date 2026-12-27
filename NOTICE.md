# Lumi Desktop 授权范围

Copyright © 2026 Lumi Desktop contributors

本项目采用分文件授权。未列明的第三方材料仍归各自权利人所有。仓库中的许可只在相关权利人有权授予的范围内生效。

## 程序主体 · GPL-3.0-only

除下文单列的文件和第三方材料外，项目原创源代码、构建脚本、项目配置和程序文档依 [GNU GPL 第 3 版](LICENSE) 提供，仅限第 3 版。允许商业使用代码。程序按现状提供，在法律允许的范围内不提供担保。分发二进制时请按 GPL 第 6 节提供对应源码，保留许可和版权声明，并注明改动及日期。

**第 7 节附加许可**　对本项目权利人拥有授权权利的程序部分，允许将其与下文单列的独立创作素材一起打包或嵌入资源后分发，前提是程序部分仍适用 GPL，独立素材按其各自授权使用。该许可不将非商业限制施加到程序代码上，也不授予素材商用权。可以移除或替换素材。其他贡献者和第三方的权利不因本声明而改变。

## 换肤接口 · MIT

以下接口定义及配套规范按 [MIT](LICENSES/MIT.txt) 单独提供，可供主题编辑器、转换器或其他宿主使用。

- ThemeStyle.cs 中不依赖桌宠主程序的样式类型和校验。
- 角色包制作说明.txt、离线安装/Themes/主题配置表.html 中的原创文字、格式说明和示例配置。
- 示例.lumiskin 内的 theme.json 配置模板。此条不包括包内的图片和音视频。

ThemePack.cs、SkinBook.cs、Wardrobe.cs、PetArchive.cs 等宿主实现仍属于 GPL 主体。使用接口不要求独立制作的主题采用 GPL。

## 角色和创作素材 · CC BY-NC-SA 4.0

由 Lumi Desktop 创作者授权的原创角色形象、插画、壁纸、音乐、动画、图标和演示画面采用 [署名—非商业性使用—相同方式共享 4.0 国际](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans)，见[完整条款](LICENSES/CC-BY-NC-SA-4.0.txt)。

范围包括根目录的 PNG、JPG、ICO、CEL 和 ANIM 素材，Assets 内的图片、视频及绑定动画包中的创作内容，以及示例.lumiskin 内的美术素材。程序截图中的第三方标志和程序代码仍按原条款处理。

允许非商业复制、分享和改编。请保留署名、来源及许可链接，注明修改。分享改编作品时按相同或兼容许可提供。商业用途请事先取得相应权利人的单独授权。仅使用接口自行创作且不含本项目素材的主题由作者自行决定授权。未授予冒充官方或暗示官方背书的权利。

## 第三方

- 图标相关声明见 [Lucide](Lucide-LICENSE.txt) 和 [Simple Icons](SimpleIcons-LICENSE.md)。软件目录中的名称、商标和链接归各自权利人所有。
- 可选扫描组件来自 [YARA-X](https://github.com/VirusTotal/yara-x) 与 [ReversingLabs](https://github.com/reversinglabs/reversinglabs-yara-rules)。本源码目录不含这两项组件。分发含组件的版本时需随附对应许可。
- Inno Setup 简体中文翻译保留原文件中的来源说明。安装编译器、.NET 运行时与厂商驱动按各自条款提供。
