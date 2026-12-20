# 大肥鱼干饭记隐私说明

适用于 DaFeiYu 桌面挂件及配套技能 0.21.0。作者为[星月夜Shy](https://space.bilibili.com/1668680184)。

## 安装技能后会发生什么

安装技能不会替你安装挂件、启动常驻进程或为你开启计量。技能不设后台钩子，没有独立账号、广告、分析服务或远程服务器，不要求提供 API 密钥。

| 你发起的操作 | 本机处理的内容 | 返回到当前对话的内容 |
| --- | --- | --- |
| 试算、比较收益、查询售价 | 你给的数字与随包数值表 | 碗数、钓鱼时长、预期售价或价格表 |
| 选择桌面安装包 | 当前执行环境的操作系统和 CPU 架构 | 平台、文件名和 GitHub 下载链接 |
| 查询自己的进度 | 挂件目录里的 `energy.json`、`sources-v1.json` 和 `island-v7.json`，检查是否存在旧存档 | 已存米饭、离下一碗还差多少、鱼筐数量、金币、装备的竿和待结算上钩次数，或简单的状态标识 |
| 找回隐藏的挂件 | Windows 在本机会话发出显示事件。macOS 和 Linux 检查 `widget.lock`，并独占创建空的 `show.request` | 请求发出、已处理、未运行或未确认等状态 |

查询进度时，技能在内存解析记账文件和存档。这些文件可能含有来源名称、会话文件名、时间和去重标识。脚本只输出白名单中的汇总字段，不输出文件内容、路径、凭据或聊天原文。试算、查价和获取下载链接都不访问个人进度。技能不会写入游戏存档，也不重复上报用量。

## 独立桌面挂件

启动挂件后，挂件在当前用户的主目录、应用数据目录以及配置的 Agent 目录查找兼容用量记录。在挂件可见时，约每秒检查一次。为提取实际用量，程序会在本机读取可能包含对话的会话文件。计量保存的是 Token 计数、时间、来源、限额、会话文件标识、读取位置及去重信息。游戏另存米饭、金币、鱼获、船只、角色状态、窗口位置和偏好。发生异常时，本地错误日志可能含有文件路径。

Codex 可以计入本机已有的用量。其他来源从启用后开始累计，暂停期间的用量不会补发。用量面板展示最近 30 天内的统计，其他来源为去重额外保留约两天的明细。报表时间范围不代表所有缓存都在 30 天后清空。累计值、缓存、游戏存档、偏好、备份和诊断文件可能保留到用户自行移除为止。

## 数据接收方与保留

- 技能脚本及挂件不把对话、计量或存档发送给作者或第三方服务器。脚本结束后不另存查询结果。显示请求由挂件消费，若未收到响应，脚本会在约 3 秒后尝试清理自己创建的空文件。异常退出可能留下请求文件。
- 向 Agent 提问时，你的提问、工具输出和回答可能由所选客户端、模型提供商或所在工作区处理和保留。使用本地命令也可能产生客户端记录。保留期限取决于你选择的服务与工作区设置。只想在本机查看时，直接打开挂件菜单即可。
- 由客户端安装或更新插件时，目录和代码托管服务会按各自规则处理下载请求。点击 GitHub 或 B 站链接会让浏览器访问对应网站。向作者反馈时，只会提供你主动发送的信息。请勿在公开问题中上传聊天日志、令牌、私密路径或存档。

## 如何控制自己的数据

1. 在挂件的「··· → Token 用量 → 全部来源」中管理可暂停的来源。退出挂件可停止计量。卸载技能会移除 Agent 入口，保留独立的桌面应用与进度。
2. 要清除本机进度，先退出挂件。如需保留进度可自行备份，再移除对应的 `CodexPulse` 目录和不再需要的备份。此操作会清除存档和偏好，无法撤销。它不会清理 Agent 自己的日志，重开挂件可能再次读到 Codex 历史记录。
3. 要删除对话中的查询结果，请在相应客户端管理对话记录。

| 系统 | 挂件数据目录 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\CodexPulse` |
| macOS | `~/Library/Application Support/CodexPulse` |
| Linux | `$XDG_DATA_HOME/CodexPulse`，默认 `~/.local/share/CodexPulse` |

一般问题可前往 [GitHub Issues](https://github.com/yueyexing98-ux/DaFeiYu/issues)。隐私问题请通过 [B 站私信联系星月夜Shy](https://space.bilibili.com/1668680184)。

## English summary

DaFeiYu has no account or analytics backend. Installation adds a skill without starting the separate desktop app. The skill can calculate from supplied numbers and bundled prices, match a download to the local system, read saved game totals on request, or signal an existing local widget. It does not open agent session logs or transmit data over the network. Status reads the widget's accounting files and save locally. These files may contain session file names, source names, timestamps and identifiers. Only selected counts, the equipped rod and a status code are returned. The helper retains no separate history. The host and model provider may process and retain conversation and tool outputs under their own terms.

The optional desktop app reads compatible local logs for usage, timestamps, quotas and deduplication. It stores local accounting records, game progress, settings and diagnostics. The author receives no automatic uploads. Monthly reports cover 30 days. The app may keep totals, caches, backups and saves until you remove them. Quit the app to stop monitoring and remove the local data directory and backups to erase progress. Uninstalling the skill leaves them intact. Managing your agent's logs and chat history is separate. Visiting links and installing from directories involve their respective providers. Contact the author privately via [Bilibili](https://space.bilibili.com/1668680184).
