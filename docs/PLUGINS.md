# 大肥鱼干饭记 · 安装配套技能

想看大肥鱼钓鱼、累计真实用量或使用桌宠，先到[下载页](https://github.com/yueyexing98-ux/DaFeiYu/releases/tag/v0.21.0)选择系统对应的桌面版。想在 Agent 对话里试算钓鱼时间、查鱼价或找回隐藏的挂件，再安装下面的技能。用哪个客户端就装哪个，三个客户端可以共用一份桌面进度。

技能由作者通过 GitHub 分发，尚未进入三个平台的官方目录。执行本地命令需 Node.js 18 或更高版本，无需另外安装 npm 依赖。技能不会自动下载或启动桌面程序，也不会重复计量。

## 从压缩包安装

下载 [DaFeiYu-plugins-0.21.0.zip](https://github.com/yueyexing98-ux/DaFeiYu/releases/download/v0.21.0/DaFeiYu-plugins-0.21.0.zip)，与[校验值](https://github.com/yueyexing98-ux/DaFeiYu/releases/download/v0.21.0/DaFeiYu-plugins-0.21.0.sha256)核对后完整解压。请保留整个解压目录，包括隐藏的 `.agents` 和 `.claude-plugin`。在包含本说明和 `plugins` 文件夹的目录打开终端，选择对应命令。

### Codex

```sh
codex plugin marketplace add .
codex plugin add dafeiyu@shy-plugins
```

### Claude Code

```sh
claude plugin marketplace add ./
claude plugin install dafeiyu@shy-plugins
```

### DSH 桌面版

首次运行过 DSH 桌面版后，完全退出它。在终端使用桌面版自带的 `dsh` 命令。npm 版命令行可能无法管理桌面配置。

```sh
dsh plugin --profile desktop add ./dsh-plugin-dafeiyu-0.21.0.tgz
```

重新打开客户端，新建会话，试试问「大肥鱼，2,500 万 Token 能钓多久？」。从空桶算起，会得到两碗米饭，主竿能钓 60 分钟，随机上钩 20 次。

## 从作者仓库安装

已通过压缩包安装的用户可以跳过这一节。网络可访问 GitHub 且已安装 Git 时，Codex 和 Claude Code 可以直接添加作者的插件市场。

**Codex**

```sh
codex plugin marketplace add https://github.com/yueyexing98-ux/DaFeiYu.git
codex plugin add dafeiyu@shy-plugins
```

**Claude Code**

```sh
claude plugin marketplace add https://github.com/yueyexing98-ux/DaFeiYu.git
claude plugin install dafeiyu@shy-plugins
```

**DSH** 支持自定义插件索引的版本可以启用该选项，在「发现」中添加下方地址，再搜索「大肥鱼」。核对来源为 `yueyexing98-ux/DaFeiYu`，包名为 `dsh-plugin-dafeiyu`。如遇网络连接失败，可用上方压缩包安装。

```text
https://raw.githubusercontent.com/yueyexing98-ux/DaFeiYu/main/distribution/dsh/index.json
```

## 卸载

只运行对应客户端的命令。卸载技能会保留挂件、米饭和游戏进度。若还使用同一市场里的其他插件，请保留市场来源。

| 客户端 | 卸载技能 | 移除作者市场 |
| --- | --- | --- |
| Codex | `codex plugin remove dafeiyu@shy-plugins` | `codex plugin marketplace remove shy-plugins` |
| Claude Code | `claude plugin uninstall dafeiyu@shy-plugins` | `claude plugin marketplace remove shy-plugins` |
| DSH 桌面版 | 退出后运行 `dsh plugin --profile desktop remove dsh-plugin-dafeiyu` | 在「发现」中移除添加的自定义索引 |

试算和查价不需要存档。查询本人进度时，技能只读取当前电脑的挂件计量记录与存档，摘要会进入本次对话。详见[隐私说明](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/docs/PRIVACY.md)。

作者 [星月夜Shy](https://space.bilibili.com/1668680184) · 免费分享，禁止商用，二创请署名。详见[使用许可](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/LICENSE)。
