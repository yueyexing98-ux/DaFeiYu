# 大肥鱼干饭记 · 安装与卸载

## DSH 桌面版一键安装

打开 **插件 → 添加插件**，只填写下方包名，无需加版本号。点击安装并启用，如果 DSH 提示重启，按提示重启。

```text
dsh-plugin-dafeiyu
```

打开插件开关会启动大肥鱼，已隐藏到托盘时会把她唤回。关闭开关会保存进度并退出由插件启动的挂件，主竿、自动竿和 Token 计量一起停止。再次启用后接着玩，关闭期间的用量不会补发米饭。

从旧版升级时，请先在旧挂件的「更多设置」里点「退出挂件」，再更新插件并重启 DSH。保留存档即可。开关保持开启时，重启 DSH 也会唤回挂件。只退出 DSH 不会自动关闭独立的挂件进程。

如果只能看到旧版，切换到 [npm 官方源](https://www.npmjs.com/package/dsh-plugin-dafeiyu) 后重试，也可以[下载本次发布的 TGZ](https://github.com/yueyexing98-ux/DaFeiYu/releases/download/dsh-v0.22.1/dsh-plugin-dafeiyu-0.22.1.tgz) 从本地添加。

| 想做什么 | 在 DSH 输入框单独发送 |
| --- | --- |
| 打开或唤回大肥鱼 | `/dafeiyu` |
| 检查安装文件 | `/dafeiyu status` |
| 退出挂件后重新安装程序，保留存档 | `/dafeiyu repair` |

DSH 插件 0.22.1 配套桌面版 0.22.1。Windows 10/11 x64 程序随正式 TGZ 提供，需系统 tar 和 .NET Framework 4.8。macOS 15+ 和 Linux 的 x64、ARM64 首次启用会从作者的 GitHub 下载对应桌面包，先核对 SHA-256，解压后核对文件再启动。从 Git 源码直接安装时，Windows 也会下载。Windows 包未签名，macOS 包未经公证，系统可能阻止运行。Linux 需要 glibc 和 X11 或 XWayland。

DSH 的命令行、远程或无图形界面环境不会自动打开桌宠。Codex 和 Claude Code 的 0.21.0 版技能可直接试算和查价。动画和实时计量由挂件负责，三个客户端共用本机进度。已通过 DSH 启动挂件的用户可以直接使用，其他用户可以[下载并启动桌面版](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest)。使用技能脚本需要 Node.js 18 或以上。插件由作者分发，尚未进入平台官方目录。

## 从压缩包安装

下载 [DaFeiYu-plugins-0.22.1.zip](https://github.com/yueyexing98-ux/DaFeiYu/releases/download/dsh-v0.22.1/DaFeiYu-plugins-0.22.1.zip)，与[校验值](https://github.com/yueyexing98-ux/DaFeiYu/releases/download/dsh-v0.22.1/DaFeiYu-plugins-0.22.1.sha256)核对后完整解压。保留隐藏的 `.agents` 和 `.claude-plugin`。在包含本说明和 `plugins` 文件夹的目录打开终端，选择对应命令。

### Codex

在完整解压的目录或本仓库根目录打开终端。第一行末尾的点代表当前目录。

```sh
codex plugin marketplace add .
codex plugin add dafeiyu@shy-plugins
```

安装后新建对话即可使用。如果 DSH 已经打开大肥鱼，Codex 可以共用这个挂件。

### Claude Code

```sh
claude plugin marketplace add ./
claude plugin install dafeiyu@shy-plugins
```

### DSH 桌面版

首次运行过 DSH 桌面版后，完全退出它。在终端使用桌面版自带的 `dsh` 命令。npm 版命令行可能无法管理桌面配置。

```sh
dsh plugin --profile desktop add ./dsh-plugin-dafeiyu-0.22.1.tgz
```

重新打开客户端，新建会话，试试问「大肥鱼，2,500 万 Token 能钓多久？」从空桶算起，会得到两碗米饭，主竿能钓 60 分钟，随机上钩 20 次。

## 从作者仓库安装

已通过压缩包安装的用户可以跳过这一节。网络可访问 GitHub 且已安装 Git 时，Codex 和 Claude Code 可以直接添加作者的插件市场。

### Codex 命令行

在 PowerShell 或终端依次执行下面两行。第一行添加作者的插件市场，按需下载市场清单和插件，第二行安装并启用大肥鱼。如果已添加过这个市场，只需执行第二行。

```sh
codex plugin marketplace add yueyexing98-ux/DaFeiYu --sparse .agents/plugins --sparse plugins/dafeiyu
codex plugin add dafeiyu@shy-plugins
```

`shy-plugins` 是市场名。可用 `codex plugin list --marketplace shy-plugins` 检查安装结果。若当前 CLI 不支持 `--sparse`，第一行可换成 `codex plugin marketplace add yueyexing98-ux/DaFeiYu`。更多选项见 [Codex 插件文档](https://developers.openai.com/plugins/build/plugins#add-a-marketplace-from-the-cli)。

### Windows 桌面版

如果已安装 Codex 桌面应用和 Git，但 PowerShell 提示找不到 `codex`，可以在 Windows PowerShell 里运行下面三行。无需修改系统环境变量。

```powershell
$codex = Join-Path (Get-AppxPackage OpenAI.Codex).InstallLocation 'app\resources\codex.exe'
& $codex plugin marketplace add yueyexing98-ux/DaFeiYu --sparse .agents/plugins --sparse plugins/dafeiyu
& $codex plugin add dafeiyu@shy-plugins
```

安装后新建 Codex 对话，试试问「大肥鱼，2,500 万 Token 能钓多久？」如果插件列表还没刷新，保存当前工作并重启 Codex，在插件市场「星月夜Shy」里找「大肥鱼干饭记」。

### Claude Code

```sh
claude plugin marketplace add https://github.com/yueyexing98-ux/DaFeiYu.git
claude plugin install dafeiyu@shy-plugins
```

### DSH 自定义索引

如果你的 DSH 支持自定义插件索引，可以在「发现」中添加下方地址，再搜索「大肥鱼」。核对来源为 `yueyexing98-ux/DaFeiYu`，包名为 `dsh-plugin-dafeiyu`。如遇网络连接失败，可用上方压缩包安装。

```text
https://raw.githubusercontent.com/yueyexing98-ux/DaFeiYu/main/distribution/dsh/index.json
```

## 卸载

先在挂件里点「更多设置 → 退出挂件」。DSH 可在插件页直接卸载。用命令行时，只运行对应客户端的命令。卸载会保留米饭和游戏进度。若仍使用同一市场里的其他插件，请保留市场来源。

| 客户端 | 卸载技能 | 移除作者市场 |
| --- | --- | --- |
| Codex | `codex plugin remove dafeiyu@shy-plugins` | `codex plugin marketplace remove shy-plugins` |
| Claude Code | `claude plugin uninstall dafeiyu@shy-plugins` | `claude plugin marketplace remove shy-plugins` |
| DSH 桌面版 | 退出后运行 `dsh plugin --profile desktop remove dsh-plugin-dafeiyu` | 在「发现」中移除添加的自定义索引 |

如需释放程序空间，卸载 DSH 插件后可移除桌面配置下的 `dafeiyu` 目录，默认在 `~/.dsh/profiles/desktop/dafeiyu`。修复时保留的异常副本也在这里，删除前请检查是否有自行添加的文件。存档单独放在 `CodexPulse` 中。

试算和查价不需要存档。查询本人进度时，技能只读取当前电脑的挂件计量记录与存档，摘要会进入本次对话。详见[隐私说明](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/docs/PRIVACY.md)。

作者 [星月夜Shy](https://space.bilibili.com/1668680184) · 免费分享，禁止商用，二创请署名。详见[使用许可](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/LICENSE)。
