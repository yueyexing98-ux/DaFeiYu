import { join, isAbsolute } from 'node:path'
import { readFile, writeFile, rename, unlink } from 'node:fs/promises'
import { randomUUID } from 'node:crypto'
import { ensurePrivateFolder, info, target, prepare, verifyTree, openDesktop } from './runtime.mjs'

const help = '输入 /dafeiyu 打开大肥鱼，或输入 /dafeiyu status 查看安装状态。'
const failures = {
  platform: '当前平台没有可用的桌面版。支持 Windows x64、macOS 15+ 和 Linux 的 x64 / ARM64。',
  desktop: '请在这台电脑的 DSH 桌面版中使用。远程和无桌面环境可继续查鱼价、试算收益。',
  integrity: '桌面文件校验失败，已停止启动。请退出挂件，用 /dafeiyu repair 重新安装。存档会保留。',
  network: '无法从 GitHub 获取桌面包。请检查网络，稍后输入 /dafeiyu 重试。',
  directory: '无法安全使用 DSH 桌面配置目录，请检查该目录的路径和权限。',
  extract: '系统解压失败。请确认系统解压工具可用、磁盘空间足够，再输入 /dafeiyu 重试。',
  launch: '系统未能启动大肥鱼。请检查系统安全提示、图形环境和运行要求。',
  ENOSPC: '磁盘空间不足。请清理空间后输入 /dafeiyu 重试。',
  EACCES: '当前用户无权读写大肥鱼安装目录，请检查文件权限。',
  EPERM: '无法更新正在使用的文件，请先退出大肥鱼后重试。',
  EBUSY: '请先在大肥鱼菜单中退出挂件，再输入 /dafeiyu repair。',
  aborted: '本次安装已取消。'
}
const error = text => ({ kind: 'error', text })
const success = text => ({ kind: 'success', text })

export function interactive(profile, platform = process.platform, env = process.env) {
  if (profile?.name !== 'desktop' || !profile.dir || !isAbsolute(profile.dir)) return false
  if (env.SSH_CONNECTION || env.SSH_TTY || env.SSH_CLIENT) return false
  return platform !== 'linux' || !!env.DISPLAY
}

// Distinguish a new installation from a host restart or a Cordis hot reload.
async function installation(profile) {
  const link = await info(join(profile.dir, 'node_modules', 'dsh-plugin-dafeiyu'))
  return '0.22.0-' + (link?.birthtimeMs || link?.ctimeMs || 'local')
}

async function marker(path) {
  const stat = await info(path)
  if (!stat) return ''
  if (!stat.isFile() || stat.size > 120) throw new Error('directory')
  return readFile(path, 'utf8')
}

async function record(path, value) {
  const temp = path + '-' + randomUUID()
  await writeFile(temp, value, { flag: 'wx', mode: 0o600 })
  try { await rename(temp, path) }
  catch (e) { await unlink(temp).catch(() => {}); throw e }
}

// No arbitrary executable names, URLs, paths or additional command arguments.
// All state belongs to the desktop profile. Saves have a separate location.
export function controller(profile, options = {}) {
  const spec = options.spec ?? target()
  const ready = options.prepare ?? prepare
  const launch = options.launch ?? openDesktop
  const active = new AbortController()
  let pending
  async function handle(action) {
    if (action === 'help') return success(help + '修复安装可用 /dafeiyu repair。')
    if (!['', 'status', 'repair', 'first'].includes(action)) return error(help)
    if (!interactive(profile)) return error(failures.desktop)
    if (!spec) return error(failures.platform)
    const root = join(profile.dir, 'dafeiyu')
    const folder = join(root, spec.folder)
    const stamp = join(root, 'opened')
    if (action === 'status') {
      if (pending) return success('正在准备桌面挂件，请稍候。')
      if (!await info(folder)) return success('大肥鱼技能已启用。输入 /dafeiyu 安装并启动桌宠。')
      await verifyTree(folder, spec)
      return success('大肥鱼桌面文件已就绪。输入 /dafeiyu 打开或唤回。')
    }
    await ensurePrivateFolder(root)
    const identity = await installation(profile)
    if (action === 'first' && await marker(stamp) === identity) return success('已完成首次启动。')
    const executable = await ready(root, spec, active.signal, { repair: action === 'repair' })
    active.signal.throwIfAborted()
    await launch(executable, active.signal)
    if (await marker(stamp) !== identity) await record(stamp, identity)
    return success('已请求打开大肥鱼。找不到窗口时，点托盘的白米饭图标。')
  }

  function invoke(action = '') {
    if (active.signal.aborted) return Promise.resolve(error(failures.aborted))
    const starts = ['', 'first', 'repair'].includes(action)
    if (starts && pending) return pending
    const result = handle(action).catch(e => {
      if (active.signal.aborted) return error(failures.aborted)
      return error(failures[e.code] || failures[e.message] || '未能打开大肥鱼。请检查插件权限，在 DSH 中输入 /dafeiyu 重试。')
    })
    if (!starts) return result
    pending = result.finally(() => { pending = undefined })
    return pending
  }
  return { invoke, dispose: () => active.abort() }
}

export function attachDesktop(ctx) {
  const profile = ctx.get?.('profileContext')
  if (profile?.name !== 'desktop') return
  const desktop = controller(profile)
  ctx.effect(() => () => desktop.dispose())
  ctx.inject(['commands'], c => {
    c.commands.register({
      name: 'dafeiyu',
      description: '打开或唤回大肥鱼桌宠 · 不消耗模型 Token',
      recordInput: false,
      handler: ({ rawInput = '' }) => {
        const action = rawInput.trim().toLowerCase()
        return action === 'first' ? error(help) : desktop.invoke(action)
      }
    })
  })
  // Only Electron's connected desktop host activates the first-run experience.
  // Do nothing in npm, dsh plugin add, --dump-config, web, headless or SSH.
  if (process.connected && process.send && process.env.DSH_PRIMARY_RUNTIME && interactive(profile)) {
    void desktop.invoke('first').then(result => {
      if (result.kind === 'error') ctx.logger('dafeiyu').warn(result.text)
    })
  }
}
