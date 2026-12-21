# 大肥鱼干饭记

让桌上的大肥鱼靠你的 Token 用量攒米饭、出海钓鱼，再把卖鱼赚到的金币换成新船。它是一款独立运行的桌面挂件，无需在 Codex 内安装扩展，也无需提供 API 密钥。

**[下载最新版](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest)** · [作者星月夜Shy 的 B 站主页](https://space.bilibili.com/1668680184) · [使用许可](LICENSE)

本项目免费提供，源码公开。欢迎分享、学习和二创，**禁止商用，发布二创须署名「星月夜Shy」**。如果你花钱买了这款挂件，方便的话，请通过 B 站私信告诉我购买渠道。谢谢你！

![大肥鱼在甲板钓鱼、在小屋休息和作为桌宠时的菜单](docs/modes.png)

[上手说明](desktop/使用说明.txt) · [鱼价和成长表](design/balance/README.md) · [68 种鱼获](reviews/12-atlas/atlas.png) · [接入其他 Agent](integrations/README.md) · [开发与测试](docs/BUILD.md) · [本版检查记录](docs/QA.md) · [第三方声明](THIRD_PARTY_NOTICES.md)

## 在 Agent 里使用大肥鱼

### DSH 桌面版

在「插件 → 添加插件」里填入下面的包名，安装并启用即可，无需加版本号。

```text
dsh-plugin-dafeiyu
```

如果客户端提示重启，按提示重启即可。如果镜像还没同步，可选择 [npm 官方源](https://www.npmjs.com/package/dsh-plugin-dafeiyu)，或[下载 GitHub 安装包](https://github.com/yueyexing98-ux/DaFeiYu/releases/download/dsh-v0.22.1/dsh-plugin-dafeiyu-0.22.1.tgz)后从本地添加。

打开插件开关会启动大肥鱼，已隐藏到托盘时会把她唤回。关闭开关会保存进度并退出由插件启动的挂件，主竿、自动竿和 Token 计量一起停止。再次启用后接着玩，关闭期间的用量不会补发米饭。

从旧版升级时，请先在旧挂件的「更多设置」里点「退出挂件」，再更新插件并重启 DSH。保留存档即可。

在 DSH 输入框单独发送 `/dafeiyu` 能打开或唤回挂件。`/dafeiyu status` 检查安装，`/dafeiyu repair` 重新安装程序并保留存档。Windows x64 程序已随安装包提供。macOS 和 Linux 首次启用时从本仓库下载对应的桌面版并校验。系统要求见下表。

### Codex

在装有 Codex CLI 和 Git 的电脑上打开终端，依次运行下面两行。Windows 的 PowerShell 如果提示找不到 `codex`，可以[用桌面应用自带的命令安装](docs/PLUGINS.md#windows-桌面版)。

```sh
codex plugin marketplace add yueyexing98-ux/DaFeiYu --sparse .agents/plugins --sparse plugins/dafeiyu
codex plugin add dafeiyu@shy-plugins
```

`shy-plugins` 是星月夜Shy 的插件市场名。已经下载项目的用户也可以[从本地安装](docs/PLUGINS.md#从压缩包安装)。安装后新建 Codex 对话，试试问「大肥鱼，2,500 万 Token 能钓多久？」

Codex 和 [Claude Code](docs/PLUGINS.md#从作者仓库安装) 提供试算、查鱼价、查询进度和唤回已隐藏挂件的对话技能。动画和实时计量由桌面挂件负责。如果 DSH 已经启动了大肥鱼，可以直接共用，不需要再开一个。技能脚本需要 Node.js 18 或更高版本。插件由作者分发，尚未上架官方目录。

[下载三端插件包](https://github.com/yueyexing98-ux/DaFeiYu/releases/download/dsh-v0.22.1/DaFeiYu-plugins-0.22.1.zip) · [安装和卸载指南](docs/PLUGINS.md) · [隐私说明](docs/PRIVACY.md)

## 下载和启动

点击下表中对应的文件名即可下载。Windows 和 Linux 请保留解压后的全部文件。GitHub 自动生成的 Source code 压缩包供开发者构建使用。

| 系统 | 发行包 | 启动方法 |
| --- | --- | --- |
| Windows 10 / 11 x64 | [DaFeiYu-win-x64.zip](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest/download/DaFeiYu-win-x64.zip) | 解压后双击 `DaFeiYu.exe`，系统需要 .NET Framework 4.8 |
| macOS 15+，Apple 芯片 | [DaFeiYu-osx-arm64.zip](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest/download/DaFeiYu-osx-arm64.zip) | 将 `DaFeiYu.app` 拖入「应用程序」后打开 |
| macOS 15+，Intel | [DaFeiYu-osx-x64.zip](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest/download/DaFeiYu-osx-x64.zip) | 同上 |
| Linux x64 | [DaFeiYu-linux-x64.tar.gz](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest/download/DaFeiYu-linux-x64.tar.gz) | 解压后运行 `./DaFeiYu/DaFeiYu`，保留 `lib` 目录 |
| Linux ARM64 | [DaFeiYu-linux-arm64.tar.gz](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest/download/DaFeiYu-linux-arm64.tar.gz) | 同上 |

Windows 包未进行发行者签名。macOS 包使用临时签名，未经 Apple 公证，系统可能阻止启动。Linux 需要使用 glibc 的桌面系统、X11 或 XWayland，透明效果需要合成器，音频需要 PulseAudio 或兼容的 PipeWire 服务。

启动时会显示[三步玩法和免费使用提醒](docs/startup.png)。勾选「不再提醒」立即生效。想恢复提醒，可以退出挂件，删除下方数据目录中的 `startup-notice.off`，再打开挂件。点击 B 站或 GitHub 按钮会在默认浏览器中打开链接。

### 隐藏后怎么找回来

Windows 上点击任务栏右下角的 **∧**，找到**白米饭碗图标**。左键单击即可显示，也可以右键选择「显示挂件」。Windows 有时会把图标放到时钟旁。想让它常驻，可以从折叠区拖到时钟旁。

如果找不到图标，**重新双击程序或快捷方式**即可唤回正在运行的挂件。macOS 可从菜单栏恢复，Linux 也可从任务栏恢复。要彻底关闭，请点「更多设置 → 退出挂件」。

## 第一次上船

1. 从木船船尾点右下角「去钓鱼」。三个模式都能从「··· → Token 用量 → 全部来源」查看今日、近 7 天和近 30 天用量。
2. 每 **1,000 万 Token** 攒一碗白米饭。点击饭桶看准确库存和离下一碗还差多少。长按饭桶，拖一碗给大肥鱼。甲板菜单里可关闭默认开启的「自动吃饭」。
3. 每碗支持 **30 分钟、随机上钩 10 次**。主竿在离开甲板、隐藏或正常退出时暂停，回到甲板自动续上。自动竿独立计时，不吃米饭，退出后停止。
4. 点鱼筐查看库存、售卖鱼获、装备钓竿、翻图鉴或去船厂换船。更高档船有更大的船舱和更多自动竿位。换更高级的主竿和船只会抵扣已购最高档的标价。
5. 回到小屋可以开灯、坐沙发或弹钢琴。大肥鱼读书和睡觉时会等你点她。开启桌宠模式后，她还会躲进屏幕边缘，靠近露出的呆毛就能把她拖出来。

[行走中返回](reviews/16-return/return.mp4) · [甲板与船体](reviews/17-water/water.mp4) · [原声吉他和互动音效试听](reviews/18-fleet/listening.m4a) · [模拟养成路线](reviews/18-fleet/README.md)

## 用量与隐私

有关技能和独立桌面应用各自处理的数据、保留时间和清理方法，请见[隐私说明](docs/PRIVACY.md)。

- 挂件显示时每秒检查本机日志。Codex 读取本机已有的会话用量，已入账进度会保留。其他 Agent 从启用后开始累计，暂停期间的记录不会补发。
- 支持 Claude Code、DeepSeek DSH、MiniMax Code 等兼容的本地日志。来源有可识别的真实用量后才出现。没有用量记录的封闭客户端无法直接统计。其他工具可用[本地计量接口](integrations/README.md)写入真实用量。
- 挂件会在用户目录和应用数据目录中查找常见会话、用量目录。读取日志时提取时间、计数、来源、限额及去重信息。进度保存在本机，不上传对话或存档。不要将用量文件、存档和错误日志公开上传。
- 迁移前先退出两端的挂件，备份目标目录，再复制整个 `CodexPulse` 文件夹。独立存档不能直接合并。

| 平台 | 数据目录 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\CodexPulse` |
| macOS | `~/Library/Application Support/CodexPulse` |
| Linux | `$XDG_DATA_HOME/CodexPulse`，默认 `~/.local/share/CodexPulse` |

## 署名和许可

角色设计参考 [YunYueSama 的 codex-deepseek-pet](https://github.com/YunYueSama/codex-deepseek-pet)。本项目重绘角色、重做动作，并加入用量统计、钓鱼、船舱与跨平台桌面交互。项目与 DeepSeek 官方无隶属关系。请保留[原项目署名许可](src/whale/LICENSE)及[素材声明](src/whale/ASSET_LICENSE.md)。

星月夜Shy 有权授权的新增代码、文档和自制资源采用[《大肥鱼干饭记》非商业使用与署名许可 1.0](LICENSE)。分发时保留许可和署名，并说明改动。第三方材料按各自条款使用，详见[第三方声明](THIRD_PARTY_NOTICES.md)。

二创发布时可以直接使用以下署名，并在下一行说明改动。

> 基于星月夜Shy 的[《大肥鱼干饭记》](https://github.com/yueyexing98-ux/DaFeiYu)二次创作。角色设计参考 [YunYueSama 的 codex-deepseek-pet](https://github.com/YunYueSama/codex-deepseek-pet)。
