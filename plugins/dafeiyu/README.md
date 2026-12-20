# 大肥鱼干饭记 · DaFeiYu

![大肥鱼的白米饭碗](./assets/rice.png)

把平时的 Token 用量换算成米饭，看看够大肥鱼在甲板上钓多久。随时查鱼价、比较六档钓竿的收益，或找回藏到托盘里的大肥鱼。

## 试试这样问

- 「大肥鱼，2,500 万 Token 能钓多久？」从空桶开始，能攒两碗饭，钓一小时，还余 500 万 Token 进度。
- 「大肥鱼，竹竿和钻石竿一碗饭分别能赚多少？」会给出长期平均售价，实际收入取决于钓到并卖出的鱼。
- 「查一下大肥鱼还差多少 Token 能攒下一碗饭。」在本机读取最近保存的进度。
- 「帮我把大肥鱼从托盘叫回来。」只向已经运行的桌面挂件发送显示请求。

## 第一次上船

已从目录安装的用户可以直接提问。若要使用作者仓库作为安装来源，请先确认仓库里有插件目录。Claude Code 2.1.275 及以上可在对话中输入以下命令。

```text
/plugin install dafeiyu --marketplace yueyexing98-ux/DaFeiYu
```

安装技能即可试算和查 68 种鱼的价格。要看动画、累计真实用量或钓鱼，请另行[下载桌面挂件](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest)。根据操作系统和芯片选择文件，核对同一版本的 SHA256SUMS.txt。Windows x64 解压后双击 DaFeiYu.exe，macOS 15 以上打开 DaFeiYu.app，Linux x64 或 ARM64 需要图形桌面。Windows 包未做发行者签名，macOS 包未经公证。请保留系统的安全检查。

在甲板上，默认自动吃饭。也可以长按饭桶拖出一碗白米饭，喂给大肥鱼。每碗能钓 30 分钟，随机上钩 10 次。点鱼筐卖鱼，再换竿、换船。回小屋或进入桌宠会暂停主竿。三个客户端共用同一用户的桌面进度。

## 本地权限

本地命令使用 Node.js 18 或更高版本及内置模块。没有 Node.js 也可以根据随附数值表试算。技能不在安装时执行脚本，不设开机自启，不下载程序，不访问网络，不读取会话原文，也不会再次上报 Token。只有明确要求查询本人进度时，才读取 CodexPulse 中的 energy.json、sources-v1.json 和 island-v7.json，检查是否存在旧存档，返回选定的计数。结果会进入当前对话，请留意客户端的数据政策。

唤回操作在 Windows 通过系统 PowerShell 发送本机会话事件，在 macOS 和 Linux 通过挂件数据目录中的短暂空文件请求显示。若程序已关闭，请重新打开原来的应用。技能无法投喂、售卖、代购或更改存档。卸载技能会保留独立安装的桌面挂件和本地进度。

## English

DaFeiYu turns a token count into bowls of rice, fishing time and estimated catch value. Compare six rods or look up any of 68 fish prices without a save. The animated desktop app is a separate download. Install it once on the same computer for live metering. On request, the skill can read saved totals or signal a running copy to reappear. Node.js 18 or later runs these local commands without installing packages. The helper never fetches code, contacts a service, opens chat logs or edits the game save. Results can appear in the current conversation. Removing the skill leaves the app and progress intact.

## 作者与支持

作者 [星月夜Shy](https://space.bilibili.com/1668680184) · [使用说明](https://github.com/yueyexing98-ux/DaFeiYu) · [隐私说明](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/docs/PRIVACY.md) · [反馈问题](https://github.com/yueyexing98-ux/DaFeiYu/issues)

仅限非商业使用、分享、学习和二创。二创须署名「星月夜Shy」并说明改动，详见 [LICENSE](./LICENSE)。桌面角色设计参考 [YunYueSama 的作品](https://github.com/YunYueSama/codex-deepseek-pet)。技能包只含原创饭碗图标，桌面程序及其[第三方声明](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/THIRD_PARTY_NOTICES.md)另行分发。项目由作者独立制作。
