# DeepSeek Harness · DSH

[插件索引规范](https://deepseek-harness.github.io/deepseek-harness/en/guide/plugin-market) · [打包与安装](https://deepseek-harness.github.io/deepseek-harness/en/develop/basic/publish) · [官方贡献指引](https://github.com/deepseek-ai/deepseek-harness/blob/master/CONTRIBUTING.md) · [维护者讨论区](https://github.com/deepseek-ai/deepseek-harness/discussions)

## 目前的收录方式

DSH 官方文档写明客户端不预置索引，第三方可自行提供插件索引，官方贡献指引建议给仓库添加 `dsh-plugin` 主题。目前没有查到面向第三方的全局目录送审入口。下列材料便于维护者审阅，也能让主动订阅索引的用户在「发现」里搜索大肥鱼。仓库主题、外部索引或本地安装都不能代表官方收录。

| 字段 | 内容 |
| --- | --- |
| 包名 | `dsh-plugin-dafeiyu` |
| 作者 | 星月夜Shy |
| 技能名 | `dafeiyu` |
| 发行物 | `DSH/dsh-plugin-dafeiyu-0.22.1.tgz`，配套桌面程序 0.22.1 |
| 插件路径 | `plugins/dafeiyu` |
| 搜索词 | 大肥鱼、DaFeiYu、桌宠、米饭、钓鱼、Token |
| 安装行为 | 注册技能与本机桌面命令。DSH 桌面版启用会打开或唤回挂件，关闭会保存、停表并退出。无 npm 安装脚本或开机启动 |
| 桌面程序 | 正式 TGZ 含 Windows x64 版。macOS、Linux 和源码安装从项目 GitHub 获取固定版本。核对归档 SHA-256 和解压后的文件树 |
| 数据处理 | [隐私说明](../PRIVACY.md) |

## 给维护者的咨询稿

**标题**　大肥鱼干饭记 · 本地 Token 可视化和钓鱼桌宠，咨询第三方插件收录

> 维护者好，我是星月夜Shy，制作了大肥鱼干饭记（DaFeiYu）。DSH 桌面版启用插件时会打开或唤回钓鱼挂件，关闭时会存档退出。Windows x64 程序随包提供，其他支持的平台从项目 GitHub 获取并校验。挂件在本机从兼容日志提取用量，不上传存档或对话。用户可用 /dafeiyu 唤回挂件，也能在对话里查鱼价、试算收益和查询本机进度。插件没有 npm 安装脚本，无需大肥鱼账号或 API 密钥。
>
> 项目地址为 https://github.com/yueyexing98-ux/DaFeiYu ，插件位于 plugins/dafeiyu，包名为 dsh-plugin-dafeiyu。项目仅供非商业使用、分享、学习和署名二创。
>
> 我在文档中看到了自定义插件索引和 GitHub 的 dsh-plugin 主题。请问目前是否有面向第三方的官方收录、默认索引或推荐展示流程？如果可以申请，我愿意按要求提供固定提交、插件包、审核用例和兼容性记录。谢谢！

以上为待作者确认的草稿，未发送。请等到对应提交可以公开访问后再发出。

## 验证与分发

1. 在 DSH 桌面版「插件 → 添加插件」填入正式包名 `dsh-plugin-dafeiyu` 或本地 TGZ 路径。安装并启用后检查挂件是否出现。关闭插件后应保存并退出，再次启用应恢复原有进度。若提示重启，按提示重启。用 `/dafeiyu status` 检查安装，退出挂件后用 `/dafeiyu` 再打开。
2. 也可先退出 DSH，进入资料目录，用**桌面版自带**的命令行执行下方命令。重新打开 DSH 后试问「大肥鱼，2500 万 Token 能钓多久？」。在 `headless` 或 `web` 配置中只提供技能，不自动启动桌宠。

```sh
dsh plugin --profile desktop add ./DSH/dsh-plugin-dafeiyu-0.22.1.tgz
dsh plugin --profile desktop list
```

需要移除时，先退出挂件和 DSH，再执行 `dsh plugin --profile desktop remove dsh-plugin-dafeiyu`。卸载后保留缓存和存档。清理方法见[隐私说明](../PRIVACY.md)。

## 发布可搜索的索引

使用 `python -B scripts/pack-plugins.py --commit HEAD --desktop-dir release/dsh-v0.22.1` 生成固定 Git 提交的索引。npm 版本公开且完整性验证通过后，添加 `--npm-index --published-at <Unix秒数>` 可生成固定版本的 npm 索引。Windows 发行 ZIP 需放在指定目录内并与清单一致。

作者维护的索引地址如下。更新时先推送插件，再把新索引放到主分支的 `distribution/dsh/index.json`。若变基或压缩提交导致哈希变化，请先根据公开提交重建索引。

```text
https://raw.githubusercontent.com/yueyexing98-ux/DaFeiYu/main/distribution/dsh/index.json
```

索引必须由 HTTPS 直接返回 2xx，不能经跳转。发布后检查匿名访问、来源和目标版本，再在 DSH 中启用「自定义插件索引」，到「发现」添加索引源并搜索「大肥鱼」。安装前核对包名和版本，保留客户端的兼容性检查。
