# DeepSeek Harness · DSH

[插件索引规范](https://deepseek-harness.github.io/deepseek-harness/en/guide/plugin-market) · [打包与安装](https://deepseek-harness.github.io/deepseek-harness/en/develop/basic/publish) · [官方贡献指引](https://github.com/deepseek-ai/deepseek-harness/blob/master/CONTRIBUTING.md) · [维护者讨论区](https://github.com/deepseek-ai/deepseek-harness/discussions)

## 目前的收录方式

DSH 官方文档写明客户端不预置索引，第三方可自行提供插件索引，官方贡献指引建议给仓库添加 `dsh-plugin` 主题。目前没有查到面向第三方的全局目录送审入口。下列材料便于维护者审阅，也能让主动订阅索引的用户在「发现」里搜索大肥鱼。仓库主题、外部索引或本地安装都不能代表官方收录。

| 字段 | 内容 |
| --- | --- |
| 包名 | `dsh-plugin-dafeiyu` |
| 作者 | 星月夜Shy |
| 技能名 | `dafeiyu` |
| 发行物 | `DSH/dsh-plugin-dafeiyu-0.21.0.tgz` |
| 插件路径 | `plugins/dafeiyu` |
| 搜索词 | 大肥鱼、DaFeiYu、桌宠、米饭、钓鱼、Token |
| 安装行为 | 注册一个技能，允许用户和模型调用。没有依赖安装脚本、守护进程、联网服务或重复计量 |
| 数据处理 | [隐私说明](../PRIVACY.md) |

## 给维护者的咨询稿

**标题**　大肥鱼干饭记 · 本地 Token 可视化和钓鱼桌宠，咨询第三方插件收录

> 维护者好，我是星月夜Shy，制作了大肥鱼干饭记（DaFeiYu）。用户可以在 DSH 中按 Token 数试算米饭、钓鱼时间和收益，查询鱼价，也能按需读取桌面挂件的本地进度或唤回挂件。插件只注册一个技能，安装时不会自动执行安装脚本，也不需要账号或 API 密钥。动画挂件与技能分开发行，技能不会读取对话日志。
>
> 项目地址为 https://github.com/yueyexing98-ux/DaFeiYu ，插件位于 plugins/dafeiyu，包名为 dsh-plugin-dafeiyu。项目仅供非商业使用、分享、学习和署名二创。
>
> 我在文档中看到了自定义插件索引和 GitHub 的 dsh-plugin 主题。请问目前是否有面向第三方的官方收录、默认索引或推荐展示流程？如果可以申请，我愿意按要求提供固定提交、插件包、审核用例和兼容性记录。谢谢！

以上为待作者确认的草稿，未发送。请等到对应提交可以公开访问后再发出。

## 验证与分发

1. 首次运行桌面版后完全退出 DSH，使用**桌面版自带**的 `dsh` 命令，进入已解压的资料目录。npm 版的 CLI 可能拒绝管理保留的 `desktop` 配置。需要命令行版时可改用相应的 `headless` 或 `web` 配置。
2. 用以下命令安装本地包。重新打开 DSH，在技能列表查找 `dafeiyu`，试问「大肥鱼，2500 万 Token 能钓多久？」。主程序未运行时也可以试算。

```sh
dsh plugin --profile desktop add ./DSH/dsh-plugin-dafeiyu-0.21.0.tgz
dsh plugin --profile desktop list
```

需要移除时，先退出 DSH，再执行 `dsh plugin --profile desktop remove dsh-plugin-dafeiyu`。卸载只移除技能，保留桌面挂件和存档。

## 发布可搜索的索引

使用真实 Git 提交运行 `python -B scripts/pack-plugins.py --commit HEAD`，生成的 `DSH/index.json` 含固定 40 位提交、插件子目录、版本、作者和内嵌图标。索引草稿中的时间取自提交时间。正式分发时用实际发布时间，可传入 `--published-at` 指定 Unix 秒数。

确认该提交已推送且公开可读后，再单独托管索引。若变基、压缩提交或重新打包导致哈希变化，先根据公开提交重建索引。可把文件放在仓库主分支的 `distribution/dsh/index.json`，用下面的直链作为索引地址。**此为计划路径，目前未上线。**

```text
https://raw.githubusercontent.com/yueyexing98-ux/DaFeiYu/main/distribution/dsh/index.json
```

索引必须由 HTTPS 直接返回 2xx，不能经跳转。发布后应先检查未登录状态下的响应和 Git 来源，再在 DSH 中启用「自定义插件索引」，到「发现」添加索引源并搜索「大肥鱼」。点击安装前核对来源地址、提交和目录。不要要求用户关闭兼容性检查。
