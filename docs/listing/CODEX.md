# Codex · OpenAI 插件目录

[提交入口](https://platform.openai.com/plugins) · [上传流程](https://developers.openai.com/plugins/deploy/submission) · [桌面插件说明](https://developers.openai.com/plugins/deploy/desktop-only) · [审核规范](https://developers.openai.com/plugins/plugin-guidelines)

## 要提交的文件

选 `Codex/DaFeiYu-Codex-0.21.0.zip`。ZIP 最外层是 `plugin.json`，里面只有一份插件清单。不要上传整个资料包、桌面应用、Claude 插件或项目源码 ZIP。

选择 **Skills only**。本包通过 `extensions.com.openai.requires_local_executor` 声明桌面执行，包含首次设置技能，不使用本地或远程 MCP、OAuth、生命周期钩子或外部应用引用。官方对本地 MCP 的合作方限制不直接适用于此架构。若门户拒绝桌面字段，按官方说明向平台代表核实组织权限，保留真实桌面依赖。

## 可核对的目录内容

- 稳定标识为 `dafeiyu`，展示名为 **DaFeiYu 大肥鱼干饭记**。英文主文案和简体中文翻译均随 ZIP 提供。
- 推荐分类为 Productivity，主题色为 `#245D5C`，暗色为 `#A2CFCA`。图标使用作者绘制的方形白米饭碗，128 × 128 PNG。
- 说明使用英文原文和 `zh-CN` 翻译。三个对话示例涵盖试算、存档查询和唤回。桌面挂件界面以中文为主。
- 发布主体由通过验证的 OpenAI 开发者身份决定，可能与作品署名不同。请核对显示名及支持链接。不得冒用 OpenAI、DeepSeek 或 Anthropic 官方身份。

英文短说明

> Plan trips with token usage

中文介绍

> 把 Token 用量换算成米饭和钓鱼时间，比较六档鱼竿的预期收益，查询 68 种鱼获的售价。可以按需查看本机存档里的米饭、鱼获和金币，或唤回隐藏的大肥鱼。试算无需存档。本地命令需要 Node.js 18 或更高版本，动画挂件需单独下载，支持 Windows、macOS 和 Linux。技能不读取聊天日志。

## 门户操作

1. 确认组织及项目，完成[个人或企业验证](https://platform.openai.com/settings/organization/general)。组织所有者或具备 Apps Management Write 权限的成员可提交。
2. 选择已验证的 Developer identity，上传专用 ZIP。核对 Metadata & Skills 的扫描结果，修复阻断问题后再提交。
3. 首次体验可用「2,500 万 Token 够钓多久？」验证，预期两碗、60 分钟、20 次上钩。测试不需要外部账号。请同时查阅[权限清单与测试用例](REVIEW.md)。
4. 审核通过后由作者选择发布。使用符合资格的本地桌面客户端查找「大肥鱼」和「DaFeiYu」，记录实际的可用界面及地区。桌面限定插件的安装入口可能仅出现在 ChatGPT 桌面端。不要对外承诺所有 Codex CLI 都支持直接从官方目录搜索或一键安装。

OpenAI 关于五个正向、三个反向用例及演示录像的必填要求针对 MCP 首次审核。纯技能包按文档省略 `review`。随附的审核用例用于复核，不会伪造凭据、演示地址或通过记录。
