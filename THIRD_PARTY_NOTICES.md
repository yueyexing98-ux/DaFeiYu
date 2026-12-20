# 大肥鱼干饭记 · 第三方声明

星月夜Shy 为《大肥鱼干饭记》新增的代码、文档和自制资源采用《大肥鱼干饭记》非商业使用与署名许可 1.0，见仓库根目录的 `LICENSE` 或随包的 `DaFeiYu-LICENSE.txt`。本项目免费分享，禁止商用，二创须署名星月夜Shy。下列上游素材和软件保留各自的许可。分发时请保留本说明、原作者署名、改动说明和相应许可全文。

Windows 和 Linux 发行包在 `Licenses/` 内附带声明。macOS 版本放在 `DaFeiYu.app/Contents/Resources/Licenses/`。下文列出的源码路径从仓库根目录开始，发行文件名相对于上述目录。

## 角色与设计参考

**原项目作者为 YunYueSama**  
**原仓库为 https://github.com/YunYueSama/codex-deepseek-pet**  
Copyright (c) 2026 YunYueSama

原项目使用《大肥鱼项目署名许可 1.0》。本项目参考角色设计，重新绘制角色并用程序制作动作，增加了本地用量统计、钓鱼、船舶和房间、界面、音频及多平台桌面宿主。这些改动由本项目完成。项目与 DeepSeek 官方无隶属关系，也未获得官方背书。

上游许可只覆盖作者有权授权的内容。上游提及的社区参考图仍有权属待核实之处。本次发行不附带这些参考原图，也不对底层角色设计、第三方作品或商标授予额外权利。如需补充署名或反馈权利问题，请联系[星月夜Shy](https://space.bilibili.com/1668680184)。

| 源码文件 | 发行文件 |
| --- | --- |
| `src/whale/LICENSE` | `Character-LICENSE.txt` |
| `src/whale/ASSET_LICENSE.md` | `Character-attribution.md` |

上游说明按原文保留，其中提到的内部目录和历史资源属于原仓库。

## 音乐、钢琴与环境声

详细来源、原始下载链接和改动见 `src/audio/CREDITS.md`，随包文件为 `Audio.md`。

- Matthew C. Wright 的 [Sweater Weather](https://matthewcwright.com/album/sweater-weather/) 中的 *Comfy Cozy*、*Nottoway Park* 和 *The Coziest* 采用 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)。本项目调整电平、淡入淡出、拼接、重采样并编码。试听片段使用同一署名及许可。
- Alexander Holm 的 [Salamander Grand Piano](https://freepats.zenvoid.org/Piano/acoustic-grand-piano.html#SalamanderGrandPiano) 采用 [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/)。经 Tone.js 取得采样，再截取、转为单声道、调音及淡出。
- Kenney Vleugels、rubberduck、jcpmcdonald 及 Memoraphile 为 You're Perfect Studio 制作的相关音效采用 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)。本项目截取、滤波、重采样并调整音量。

## 字体、数据与美术

macOS 与 Linux 随包字体 Harbor Round Subset 是 [Resource Han Rounded](https://github.com/CyanoHao/Resource-Han-Rounded) 的子集，已更名。Copyright © 2018–2022 Cyano Hao, portions © 2014–2021 Adobe。字体采用 SIL Open Font License 1.1，见 `desktop/OFL-License.txt` 及随包的 `HarborRound-OFL.txt`。Windows 版使用系统可用字体。

鱼获尺寸游戏参数参考 NOAA Fisheries、FishBase 等公开物种资料，逐项链接与估算方法见 `src/fish/MEASUREMENTS.md`。插画由项目中的几何建模和渲染脚本生成。当前图集不使用 NOAA 旧插画。

## 代码及运行时

| 组件 | 许可及随包文件 |
| --- | --- |
| [NVorbis 0.10.5](https://www.nuget.org/packages/NVorbis/0.10.5)，Andrew Ward | MIT，`NVorbis.txt`，源文件在 `src/audio/NVorbis-LICENSE.txt` |
| [ZstdSharp.Port 0.9.1](https://www.nuget.org/packages/ZstdSharp.Port/0.9.1)，Oleg Stepanischev | MIT，`ZstdSharp.txt` |
| [Zstandard](https://github.com/facebook/zstd)，Meta Platforms, Inc. and affiliates | BSD，`Zstandard.txt` |
| Windows 的 System.Text.Json 及其他 Microsoft .NET 支持库 | MIT，`NOTICE.txt` 及 `system.text.json.txt` 等去重保留的第三方声明 |
| macOS 和 Linux 的 .NET 10 运行时 | `dotnet-LICENSE.TXT` 及 `dotnet-THIRD-PARTY-NOTICES.TXT` |
| Avalonia 11.3.24、MicroCom.Runtime 0.11.0、Tmds.DBus.Protocol 0.21.3 | MIT，`NOTICE.txt` |
| SkiaSharp 2.88.9、HarfBuzzSharp 8.3.1.1 和原生依赖 | 各自的 `*-LICENSE.txt` 及 `*-THIRD-PARTY-NOTICES.txt` |

共同版权和许可文本见 `src/agent-libs/NOTICE.txt` 与该目录下的 `LICENSE-*.txt`。两个项目的 `packages.lock.json` 记录依赖版本。打包脚本从 NuGet 包及对应运行时复制平台声明。构建使用的 SDK、Blender 与打包工具不随应用分发。
