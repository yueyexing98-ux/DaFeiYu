# 大肥鱼干饭记 · 目录送审准备

作者为 **星月夜Shy**。本资料用于准备送审，尚未提交到各平台的官方目录。玩家可从 GitHub 获取[桌面应用 0.21.0](https://github.com/yueyexing98-ux/DaFeiYu/releases/tag/v0.21.0) 或[三端插件包 0.22.1](https://github.com/yueyexing98-ux/DaFeiYu/releases/tag/dsh-v0.22.1)。

| 目标 | 交付形式 | 申请方式 |
| --- | --- | --- |
| [Codex](CODEX.md) | 含根级 plugin.json 的专用 ZIP | OpenAI 目录的桌面技能提交流程。发布后能否在某个客户端显示取决于目录分发与版本 |
| [Claude Code](CLAUDE.md) | GitHub 插件目录、清单、README 和许可，另备本地预览 ZIP | 在 Anthropic 开发者门户选择 Plugin bundle，填写仓库与子目录 |
| [DeepSeek Harness](DSH.md) | DSH 插件包、中英文资料、固定版本的索引、维护者咨询稿 | 可从「添加插件」直接安装，也可添加作者索引在「发现」里搜索。未找到第三方申请全局收录的入口 |

Codex 和 Claude Code 保持技能版 0.21.0，动画和实时用量记录需另外启动桌面挂件。DSH 0.22.1 插件在桌面启用时打开或唤回挂件，关闭时保存退出。三端均可试算、查价，共用本机进度。

## 送审前

1. 作者确认提交身份、联系邮箱和目录条款。作品保留[原有非商业与署名许可](../../LICENSE)。平台可能要求额外的展示、推广或分发授权，请本人确认后再接受。不要将本项目填成 MIT、Apache 或无条件可商用。
2. 核对 [yueyexing98-ux/DaFeiYu](https://github.com/yueyexing98-ux/DaFeiYu) 对应版本的提交，确保无登录时主页、隐私说明、许可、支持渠道和插件子目录均能访问。
3. 核对桌面版、三端插件包和各自的校验值，保留旧版资产。把 DSH 索引锚定到公开且内容一致的 npm 版本或 Git 提交，详见 [DSH 说明](DSH.md)。
4. 对照[审核用例](REVIEW.md)复测，按各平台流程提交。只有已经获批、发布并实际搜索到时，才对外写「在官方目录搜大肥鱼」。

## 通用资料

| 字段 | 填写内容 |
| --- | --- |
| 产品名称 | 大肥鱼干饭记 · DaFeiYu |
| 作者 | 星月夜Shy |
| GitHub 发布账号 | yueyexing98-ux |
| 中文简介 | 用 Token 攒米饭，陪大肥鱼出海钓鱼 |
| 英文简介 | Plan trips with token usage |
| 检索词 | 大肥鱼、干饭记、DaFeiYu、桌宠、Token 用量、钓鱼 |
| 网站 | https://github.com/yueyexing98-ux/DaFeiYu |
| 隐私说明 | https://github.com/yueyexing98-ux/DaFeiYu/blob/main/docs/PRIVACY.md |
| 支持渠道 | https://github.com/yueyexing98-ux/DaFeiYu/issues |
| 许可 | https://github.com/yueyexing98-ux/DaFeiYu/blob/main/LICENSE |
| 作者主页 | https://space.bilibili.com/1668680184 |
| 验证环境 | 在有本地执行能力的桌面客户端中使用 Node.js 18+。无需注册大肥鱼账号、购买服务或提供 API 密钥 |

## 可复现的打包方式

在项目根目录运行下列命令。前两条不依赖真实存档。最后一条需要 Git，且插件目录必须和指定提交一致。

```sh
python -B tests/check-balance.py
node --test tests/plugin.test.mjs tests/dsh-desktop.test.mjs
python -B scripts/pack-plugins.py --commit HEAD --desktop-dir release/dsh-v0.22.1
```

将 `DaFeiYu-win-x64.zip` 放在上述桌面发行目录内。省略 `--desktop-dir` 时 DSH 插件使用网络下载模式。省略 `--commit` 可在源码 ZIP 中打包，不生成 DSH 索引。脚本不执行上传、提交或推送。
