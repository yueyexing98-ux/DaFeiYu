# 大肥鱼干饭记 · DeepSeek Harness

用平时消耗的 Token 攒米饭，喂大肥鱼出海钓鱼。她会把鱼放进筐里，等你卖掉鱼获、换竿、换船。

## 一键安装

在 **DSH 桌面版 → 插件 → 添加插件** 输入下面的包名，点击安装并启用。

```text
dsh-plugin-dafeiyu
```

打开插件开关会启动大肥鱼，已隐藏到托盘时会把她唤回。关闭开关会保存进度并退出由插件启动的挂件，主竿、自动竿和 Token 计量一起停止。再次启用后接着玩，关闭期间的用量不会补发米饭。

从旧版升级时，请先在旧挂件的「更多设置」里点「退出挂件」，再更新插件并重启 DSH。保留存档即可。

若 DSH 提示重启，请先按提示重启。看不到窗口时，在 DSH 输入框单独发送 `/dafeiyu`。这个命令由本机处理，无需使用模型。

如果镜像源还没有同步，选择 npm 官方源，或直接在「添加插件」粘贴下面的 GitHub 安装包地址。

```text
https://github.com/yueyexing98-ux/DaFeiYu/releases/download/dsh-v0.22.1/dsh-plugin-dafeiyu-0.22.1.tgz
```

| 操作 | DSH 桌面命令 |
| --- | --- |
| 启动或唤回挂件 | `/dafeiyu` |
| 查看桌面组件是否就绪 | `/dafeiyu status` |
| 退出挂件后重新安装程序文件，保留进度 | `/dafeiyu repair` |

## 上手

每 1,000 万 Token 攒一碗白米饭。点右下角「去钓鱼」，默认自动吃饭，也可以长按饭桶拖饭投喂。每碗支持主竿钓鱼 30 分钟，随机上钩 10 次。点鱼筐卖鱼，再用金币升级装备。切回小屋或桌宠时主竿暂停。

除了直接操作挂件，也可以在对话里问「大肥鱼，2,500 万 Token 能钓多久？」或「还差多少 Token 能攒下一碗？」。试算和查询脚本需要 Node.js 18 及以上版本。

## 安装内容和隐私

- DSH 插件 0.22.1 对应[桌面挂件 0.22.1](https://github.com/yueyexing98-ux/DaFeiYu/releases/tag/dsh-v0.22.1)。Windows 10/11 x64 使用随 npm 和 GitHub TGZ 提供的挂件，需 .NET Framework 4.8 及系统 tar 解压工具。Windows 包未做发行者签名。
- macOS 15+ 和 Linux 支持 x64、ARM64，首次启用时从作者 GitHub 获取匹配的版本。直接安装 Git 源码时，Windows 也走此流程。程序在解压前核对归档 SHA-256，运行前核对文件内容。macOS 应用未经公证，可能被系统拦截。Linux 需要 glibc 和 X11 或 XWayland。
- 不使用 npm 安装脚本，不设置开机启动，不对远程会话或无界面配置自动启动。开关保持开启时，重启 DSH 也会唤回大肥鱼。手动退出后可用命令再次启动。
- 由插件启动的挂件会在本机检查 DSH 桌面配置中本插件的启用状态。单独启动的桌面程序不受开关控制。
- 挂件在本机解析兼容的 Agent 用量记录，和单独安装的版本共用进度。用量和存档不会发送给作者。主动查询的摘要可以进入当前 Agent 对话。下载时 GitHub 会收到正常的下载请求。详见[隐私说明](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/docs/PRIVACY.md)。
- 完全卸载时，先在挂件「更多设置」中退出，再在 DSH 的插件页卸载。需要释放程序空间时，可移除 DSH 桌面配置目录下的 `dafeiyu`，默认位于 `~/.dsh/profiles/desktop/dafeiyu`。存档另存于 `CodexPulse`，无需删除。

作者 [星月夜Shy](https://space.bilibili.com/1668680184) · [项目和反馈](https://github.com/yueyexing98-ux/DaFeiYu) · [许可](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/LICENSE) · [第三方声明](https://github.com/yueyexing98-ux/DaFeiYu/blob/main/THIRD_PARTY_NOTICES.md)

免费分享，禁止商用，发布二创须署名「星月夜Shy」。桌面角色设计参考 [YunYueSama 的作品](https://github.com/YunYueSama/codex-deepseek-pet)。第三方素材遵循各自的许可。
