---
name: dafeiyu
description: Help with DaFeiYu (大肥鱼干饭记), the desktop fishing companion. Use for setup, local rice and catch progress, fish prices, fishing estimates or restoring its hidden widget.
---

# DaFeiYu · 大肥鱼干饭记

Respond in the user's language. If invoked for setup without a specific task, explain the three steps below, offer the matching [desktop download](https://github.com/yueyexing98-ux/DaFeiYu/releases/latest) and show a 25 million token example. Setup needs no access to personal files.

- 每用 1,000 万 Token，攒一碗饭。点右下角「去钓鱼」，默认自动吃饭，也可以长按饭桶把饭拖给大肥鱼。
- 每碗钓 30 分钟，随机上钩 10 次。回小屋、进入桌宠、隐藏或正常退出会暂停主竿。自动竿不耗米饭，程序退出后停止。
- 点鱼筐售卖鱼获，金币可换竿、换船。点「··· → Token 用量 → 全部来源」核对用量。其他 Agent 从启用后计入，已有的 Codex 用量可以计入。

## Local actions

Use Node.js 18+ to run the bundled [helper](scripts/harbor.mjs) with a quoted absolute path resolved from this skill's directory. For example, from the skill directory run `node scripts/harbor.mjs plan 25000000`. Pass individual arguments. Never interpolate free-form input into a shell command. Choose the narrowest action.

- `plan <tokens> [rod]` uses only the supplied nonnegative whole token count. Convert 万 or 亿 to digits. Rods 1–6 are 竹竿、铜竿、铁竿、银竿、金竿、钻石竿. Omit the rod to compare all six. Report full bowls, time, remainder and long-run expected sale value. Actual catches vary. Assume an empty bucket and no auto rods. Don't imply a game transaction occurred.
- `prices` lists the 68 current base prices. Filter the results in your answer. Older saved catches can retain older quotes. `rates` gives rod and ship prices plus automatic rod means per 30 minutes.
- `status` is for an explicit request about the user's own saved progress on this computer. It reads only the widget's accounting files and game save. Report only the requested totals, as last saved. Do not open agent logs, ask for a save upload, or run on a remote host to inspect a local desktop. A missing, old or unreadable record is unknown. Don't treat it as zero or change any file.
- `show` is for a request to bring back the hidden widget. It signals a running copy. Acknowledgment means a request was received, not proof of visibility. If it isn't running, guide the user to open their existing app or shortcut. Never start an arbitrary executable, install a service, change security settings or re-record token usage.
- `setup` only identifies the local platform and corresponding release links. Opening a link is the user's choice. Download and launch are separate from installing the skill. Windows x64 needs .NET Framework 4.8. macOS 15+ packages are ad hoc signed and unnotarized. Linux needs a glibc desktop with X11 or XWayland. Windows packages are unsigned. Verify the archive against the checksum for the same release.

Without Node.js, use the packaged [rules](scripts/rules.json) for calculations. For local status, guide the user to the bucket and basket. For tray recovery, click the rice bowl or reopen the app. No action here sells fish, spends rice, edits saves or requires an API key.
