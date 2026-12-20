# 构建、测试与发布

在源码根目录执行命令。使用发行包的玩家可直接看[启动说明](../desktop/使用说明.txt)。编译只需要已提交的资源，不需要重做模型或下载音频素材。

## Windows

需要 Windows x64、.NET Framework 4.8（含 WPF）、.NET 10 SDK、PowerShell 和可用的 NuGet 源。构建脚本使用系统 Framework 编译器，先根据 `src/agent-libs/packages.lock.json` 还原计量和音频依赖，再内嵌到应用。

```powershell
.\scripts\build.ps1 -Verify
```

应用生成在 `artifacts\windows\DaFeiYu.exe`。去掉 `-Verify` 只构建应用。验证程序和测试画面生成在 `artifacts\verify`，不会进入 Windows 发行包。使用传统编译器时可能看到 CS1685 和 CS1702，分别涉及重复类型与依赖引用的 System.Memory 版本。测试包括加载内嵌依赖、解码压缩日志与播放混音。

完成验证构建后可以分项复核。最后两条需要 Python 3.10+，互操作测试还需要支持 ES 模块的 Node.js。

```powershell
.\tests\ports\check.ps1 -Timing
.\tests\celui\check-touch.ps1
.\tests\check-sleeves.ps1
.\tests\check-interop.ps1
python -B tests/check-balance.py
```

窗口检查会创建独立的 Windows 测试桌面和临时数据目录，不切换当前桌面。托盘检查覆盖隐藏、恢复、最小化、主竿暂停与单实例恢复路径。用 `-NoticeOnly` 可单独运行启动提醒的窗口测试。链接由测试程序拦截，不打开浏览器。系统通知区域的图标位置仍由 Windows 管理。

## macOS 和 Linux

使用 .NET 10 SDK。常规构建使用 `desktop/packages.lock.json`，发布时按目标架构还原运行时。

```sh
dotnet restore desktop/DaFeiYu.csproj --locked-mode
dotnet build desktop/DaFeiYu.csproj -c Release --no-restore
mkdir -p artifacts/portable
cd artifacts/portable
dotnet ../../desktop/bin/Release/net10.0/DaFeiYu.dll --self-check
```

自检使用独立临时存档，图片与报告写在当前目录。在有图形桌面的目标平台上，可改用 `--window-check` 验证窗口、菜单和用量刷新。正常启动时不带检测参数。Linux 使用 X11 或 XWayland。

## 生成分发文件

在 Windows 上先完成验证构建，安装 Python 3.10+ 和 [rcodesign](https://github.com/indygreg/apple-platform-rs) 后，从项目根目录运行以下命令。

```powershell
.\scripts\release-desktop.ps1
python -B tests/check-release.py
python -B scripts/pack-source.py
```

- `release/` 生成 5 个安装包与 `SHA256SUMS.txt`。macOS 包使用临时签名，脚本校验 Mach-O 架构、签名覆盖范围和资源摘要。打包检查无法代替系统设备和交互测试。
- `dist/` 生成 `DaFeiYu-source.zip` 与配套的 SHA-256。脚本按公开文件清单取材，检查常见个人路径、过大文件和压缩包内容。添加源目录时同步更新 `scripts/pack-source.py`。
- Windows 可运行 `Get-FileHash .\release\DaFeiYu-win-x64.zip`，与校验文件对应行比对。Linux 可在发行包目录运行 `sha256sum -c SHA256SUMS.txt`，macOS 使用 `shasum -a 256 -c SHA256SUMS.txt`。全量校验要求五个包都在同一目录。

### 生成美术与音频资源

- 船舱和窗外动态景物使用 Blender 5.1。运行 `reviews/11-seascape/render.ps1` 会先从 `reviews/08-perspective/` 下的脚本建模，再渲染房间和日光遮罩。`.blend` 中间文件写入 `artifacts/cabins/`。
- `reviews/10-celui/render.ps1` 的 `-Plate` 接受 `fittings`、`ships` 或 `tokens`。`reviews/12-atlas/render.ps1` 生成鱼获图集。构建 Windows 应用后，可在 Windows PowerShell 5.1 中运行同目录的 `catalog.ps1` 和 `export.ps1`，预览和单张插画保存在 `artifacts/atlas/`。
- 音频来源和处理方式见[音频声明](../src/audio/CREDITS.md)及 `scripts/prepare-audio.py`。字体子集来源与重建工具见[第三方声明](../THIRD_PARTY_NOTICES.md)和 `scripts/subset-font.py`。

## 发布检查

1. 复核[第三方声明](../THIRD_PARTY_NOTICES.md)和[上游素材范围](../src/whale/ASSET_LICENSE.md)，确认角色相关权利。
2. 保留[项目许可](../LICENSE)和第三方许可。检查五个包的 `Licenses/DaFeiYu-LICENSE.txt` 和 `THIRD_PARTY_NOTICES.md` 是否与源码一致。
3. 核对 Git 暂存清单。将各平台发行包、源码包和摘要作为 Release 附件。避免加入用户日志、游戏数据和历史工作目录。
