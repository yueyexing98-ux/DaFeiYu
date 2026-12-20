# Claude Code · Anthropic 目录

[提交入口](https://claude.ai/directory/manage) · [提交指南](https://claude.com/docs/plugins/submit) · [送审检查表](https://claude.com/docs/plugins/pre-submission-checklist) · [目录权限](https://claude.com/docs/directory/publish) · [官方仓库说明](https://github.com/anthropics/claude-plugins-official)

## 来源表单

| 字段 | 建议内容 |
| --- | --- |
| 提交类型 | Plugin bundle |
| Repository | `yueyexing98-ux/DaFeiYu` |
| Plugin path | `plugins/dafeiyu` |
| Branch or tag | 建议选择实际发布的标签，例如 `v0.21.0`。标签须先在 GitHub 存在，跟踪标签时每次升级要主动更新 |
| name | `dafeiyu` |
| displayName | 大肥鱼干饭记 |
| author.name | `yueyexing98-ux`，使用仓库账号以符合单一文字系统的名称要求。README、许可和简介材料中保留原作者「星月夜Shy」署名 |
| 示例命令 | `/dafeiyu:dafeiyu 2500 万 Token 能钓多久？` |

门户读取 GitHub 仓库的指定子目录，其中有 `.claude-plugin/plugin.json`、双语 README、完整许可和图标。本地 `Claude-Code/DaFeiYu-Claude-Code-0.21.0.zip` 供审阅及本地加载。正式提交走 **GitHub 源**，无需给 Anthropic 官方插件仓库发 PR。

## Data handling 填写参考

以下按实际功能起草。以门户字段当日措辞为准，任何关于账号持有人或组织的承诺由作者本人确认。

- **Local data access.** On explicit request, the helper processes local game and usage accounting records to calculate saved progress. Records can contain source labels, session file names, timestamps and deduplication IDs. Only a summary of gameplay counts and status is returned to the host. The skill never reads raw agent conversations or requires credentials.
- **External services.** The helper has no network calls, telemetry, third-party connectors or remote storage. Its output goes to the current conversation. If a user follows a release or support link, the browser visits GitHub or Bilibili separately.
- **Retention.** The skill keeps no independent query history. On macOS and Linux it can create an empty temporary marker to ask an existing widget to reappear. The companion's accounting records and saves remain on the user's computer until removed. Chat retention is controlled by the host or workspace.
- **Audience.** Designed for general users of coding assistants. No child-directed features, paid features, real-money transactions or financial rewards. The publisher should confirm the intended age group in the form.
- **Test access.** No DaFeiYu account is required. The example prompts and synthetic fixtures in the repository work without a personal account or API key for this product.

## 提交与复核

1. 准备具有提交权限的付费 Claude 账号。个人套餐可由本人提交，团队或企业按门户的角色要求操作。在对应组织连接对仓库有写入权限的 GitHub 账号。
2. 依次选择 Submit new、Plugin bundle，在 Source 填入仓库和插件目录。每次更新对应提交后重新点 Validate。
3. 核对实际展示的名称、README、图标及链接。填写上述数据处理信息，由本人填写能收到审核通知的邮箱，并确认[目录条款](https://support.claude.com/en/articles/13145338-anthropic-software-directory-terms)和[政策](https://support.claude.com/en/articles/13145358-anthropic-software-directory-policy)。
4. 建议初次使用手动发布。通过门户检查后提交，获批再发布。若选择主分支持续跟踪，注意每次推送均可能触发复查。

新版 CLI 可以先运行以下检查。旧客户端可能提示不认识目录专用的图标与网址字段。命令行检查不覆盖名称占用、身份验证和门户的安全扫描。

```sh
claude plugin validate plugins/dafeiyu --profile directory --strict
claude plugin validate . --strict
```
