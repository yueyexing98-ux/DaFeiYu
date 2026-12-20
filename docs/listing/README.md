# 大肥鱼干饭记 · 目录送审准备

当前版本为 **0.21.0 本地候选版**。作者为 **星月夜Shy**。这份材料用于准备送审，未上传到目录，也没有获得平台背书。GitHub 现有的 v0.20.0 是独立桌面应用。

| 目标 | 交付形式 | 申请方式 |
| --- | --- | --- |
| [Codex](CODEX.md) | 含根级 plugin.json 的专用 ZIP | OpenAI 目录的桌面技能提交流程。发布后能否在某个客户端显示取决于目录分发与版本 |
| [Claude Code](CLAUDE.md) | GitHub 插件目录、清单、README 和许可，另备本地预览 ZIP | 在 Anthropic 开发者门户选择 Plugin bundle，填写仓库与子目录 |
| [DeepSeek Harness](DSH.md) | DSH 插件包、中英文资料、固定提交的索引、维护者咨询稿 | DSH 当前不预置索引，未找到第三方申请全局收录的入口。只有添加索引的用户才能在「发现」中搜索 |

三个客户端安装的是同一项技能的不同包装。**安装后可直接试算、查价。桌宠动画和实时用量记录需要另外启动一次桌面挂件。** 客户端之间不传输会话或进度。技能使用本机现有记录，既不计量，也不启动第二份挂件。

## 送审前

1. 作者确认提交身份、联系邮箱和目录条款。作品保留[原有非商业与署名许可](../../LICENSE)。平台可能要求额外的展示、推广或分发授权，请本人确认后再接受。不要将本项目填成 MIT、Apache 或无条件可商用。
2. 经作者确认后，将候选源码推送到 [yueyexing98-ux/DaFeiYu](https://github.com/yueyexing98-ux/DaFeiYu)。推送前不要在表单里把候选链接标为已公开。在无登录浏览器中核对主页、隐私说明、许可、支持渠道和插件子目录均能访问。
3. 桌面应用与插件分开发行。若要让首次下载的用户看到三步玩法，请同步发布验证过的 0.21.0 桌面包及 SHA256SUMS.txt。不要覆盖旧版资产。把 DSH 索引锚定到实际公开且内容一致的提交，详见 [DSH 说明](DSH.md)。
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
node --test tests/plugin.test.mjs
python -B scripts/pack-plugins.py --commit HEAD
```

省略 `--commit` 仍能生成三个离线包和说明，适合源码 ZIP。这样不会生成指向未知提交的 DSH 索引。带提交参数的构建会生成索引草稿，脚本不执行上传、提交或推送。
