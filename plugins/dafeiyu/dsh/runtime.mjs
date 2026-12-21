// DSH Desktop only. No lifecycle scripts, shell interpolation or global installs.
import { createHash, randomUUID } from 'node:crypto'
import { execFile, spawn } from 'node:child_process'
import { createReadStream, createWriteStream } from 'node:fs'
import { lstat, mkdir, mkdtemp, readFile, readdir, rename, rm } from 'node:fs/promises'
import { get } from 'node:https'
import { fileURLToPath } from 'node:url'
import { dirname, join, isAbsolute } from 'node:path'
import { promisify } from 'node:util'
import { pipeline } from 'node:stream/promises'
import { Transform } from 'node:stream'
import { setTimeout as wait } from 'node:timers/promises'

const exec = promisify(execFile)
const here = fileURLToPath(new URL('.', import.meta.url))
const release = JSON.parse(await readFile(join(here, 'release.json'), 'utf8'))
const origin = 'https://github.com/yueyexing98-ux/DaFeiYu/releases/download/dsh-v' + release.version + '/'
const hosts = new Set(['github.com', 'release-assets.githubusercontent.com', 'objects.githubusercontent.com'])
const systems = { win32: 'win', linux: 'linux', darwin: 'osx' }

export function target(platform = process.platform, arch = process.arch) {
  const id = systems[platform] + '-' + arch
  const record = release.targets[id]
  if (!record) return null
  return Object.freeze({ ...record, id, url: origin + record.file,
    folder: 'desktop-' + release.version + '-' + id,
    executable: { win32: 'DaFeiYu.exe', linux: 'DaFeiYu/lib/DaFeiYu', darwin: 'DaFeiYu.app' }[platform] })
}

export async function info(path) {
  try { return await lstat(path) }
  catch (e) { if (e.code !== 'ENOENT') throw e }
}

async function digest(path) {
  const hash = createHash('sha256')
  for await (const chunk of createReadStream(path)) hash.update(chunk)
  return hash.digest('hex')
}

export async function verifyArchive(path, spec) {
  const stat = await info(path)
  if (!stat?.isFile() || stat.size !== spec.size || await digest(path) !== spec.sha256)
    throw new Error('integrity')
}

// Authenticate the complete extracted tree, including libraries. Refuse links,
// extra files and devices, even if a previous launch already succeeded.
export async function verifyTree(root, spec) {
  const names = []
  async function walk(folder, prefix, depth) {
    if (depth > 8 || !(await info(folder))?.isDirectory()) throw new Error('integrity')
    const entries = await readdir(folder, { withFileTypes: true })
    if (!entries.length || entries.length > spec.count) throw new Error('integrity')
    for (const entry of entries) {
      const rel = prefix + entry.name
      if (entry.isDirectory()) await walk(join(folder, entry.name), rel + '/', depth + 1)
      else if (entry.isFile() && names.length < spec.count) names.push(rel)
      else throw new Error('integrity')
    }
  }
  await walk(root, '', 0)
  if (names.length !== spec.count) throw new Error('integrity')
  const hash = createHash('sha256')
  for (const name of names.sort()) {
    const path = join(root, name)
    const stat = await lstat(path)
    if (!stat.isFile() || stat.nlink !== 1 || stat.size > 150 * 1024 * 1024) throw new Error('integrity')
    hash.update(await digest(path) + '  ' + name + '\n')
  }
  if (hash.digest('hex') !== spec.tree) throw new Error('integrity')
}

export function trustedSource(url) {
  return url.protocol === 'https:' && hosts.has(url.hostname) && !url.username && !url.password && !url.port
}

async function response(url, signal) {
  for (let redirects = 0; redirects <= 4; redirects++) {
    if (!trustedSource(url)) throw new Error('origin')
    const res = await new Promise((resolve, reject) => {
      const req = get(url, { signal, headers: { 'User-Agent': 'DaFeiYu-DSH', Accept: 'application/octet-stream' } }, resolve)
      req.on('error', reject)
    })
    if (res.statusCode === 200) return res
    res.destroy()
    if (![301, 302, 303, 307, 308].includes(res.statusCode) || !res.headers.location) break
    url = new URL(res.headers.location, url)
  }
  throw new Error('network')
}

// Only the pinned release can be fetched. No account, cookies, telemetry or
// profile details are sent to GitHub. Bound both transfer time and byte count.
export async function download(spec, path, signal) {
  const controller = new AbortController()
  const cancel = () => controller.abort()
  // A slow but active connection can still complete the 64 MB Linux build.
  const timeout = setTimeout(cancel, 15 * 60 * 1000)
  const idle = setTimeout(cancel, 45000)
  signal?.addEventListener('abort', cancel, { once: true })
  try {
    signal?.throwIfAborted()
    const res = await response(new URL(spec.url), controller.signal)
    idle.refresh()
    let bytes = 0
    const limit = new Transform({ transform(chunk, encoding, done) {
      idle.refresh()
      bytes += chunk.length
      done(bytes > spec.size ? new Error('integrity') : null, chunk)
    } })
    await pipeline(res, limit, createWriteStream(path, { flags: 'wx', mode: 0o600 }), { signal: controller.signal })
    if (bytes !== spec.size) throw new Error('network')
  } catch (e) {
    signal?.throwIfAborted()
    if (e.message === 'integrity' || e.message === 'origin' ||
        ['EACCES', 'EPERM', 'ENOSPC', 'EEXIST'].includes(e.code)) throw e
    throw new Error('network')
  } finally {
    clearTimeout(idle)
    clearTimeout(timeout)
    signal?.removeEventListener('abort', cancel)
  }
}

function windowsSystem() {
  const root = process.env.SystemRoot
  if (!root || !/^[a-z]:\\Windows$/i.test(root)) throw new Error('system')
  return join(root, 'System32')
}

// Explicit allowlist. Do not inherit API keys, Electron flags, shell hooks or
// process injection settings from the agent's environment.
export function childEnvironment(source = process.env) {
  const keys = [
    'SystemRoot', 'WINDIR', 'USERPROFILE', 'LOCALAPPDATA', 'APPDATA', 'ProgramData',
    'ProgramFiles', 'ProgramFiles(x86)', 'ProgramW6432', 'TEMP', 'TMP', 'TMPDIR',
    'HOME', 'USER', 'LOGNAME', 'LANG', 'LC_ALL', 'LC_CTYPE', 'TZ', 'USERNAME',
    'DISPLAY', 'WAYLAND_DISPLAY', 'XAUTHORITY', 'DBUS_SESSION_BUS_ADDRESS', 'PULSE_SERVER',
    'XDG_RUNTIME_DIR', 'XDG_DATA_HOME', 'XDG_CONFIG_HOME', 'XDG_SESSION_TYPE', 'XDG_CURRENT_DESKTOP',
    'DSH_HOME', 'CODEX_HOME', 'CLAUDE_CONFIG_DIR', 'MINIMAX_HOME', 'DAFEIYU_USAGE_DIR'
  ]
  const env = {}
  for (const key of keys) if (source[key]) env[key] = source[key]
  env.PATH = process.platform === 'win32' ? windowsSystem() : '/usr/bin:/bin:/usr/sbin:/sbin'
  return env
}

async function unpack(archive, folder, signal) {
  const env = childEnvironment()
  const options = { signal, windowsHide: true, timeout: 90000, cwd: folder, env }
  const mac = process.platform === 'darwin'
  const tar = process.platform === 'win32' ? join(windowsSystem(), 'tar.exe') : '/usr/bin/tar'
  try {
    if (mac) {
      await exec('/usr/bin/ditto', ['-x', '-k', archive, folder], options)
      // Preserve Gatekeeper review for an Internet download.
      const stamp = Math.floor(Date.now() / 1000).toString(16)
      await exec('/usr/bin/xattr', ['-w', 'com.apple.quarantine', '0081;' + stamp + ';DaFeiYu;', join(folder, 'DaFeiYu.app')], options)
    } else {
      const flag = process.platform === 'linux' ? '-xzf' : '-xf'
      await exec(tar, [flag, archive, '-C', folder], options)
    }
  } catch { throw new Error('extract') }
}

export async function ensurePrivateFolder(path) {
  if (!isAbsolute(path)) throw new Error('directory')
  try { await mkdir(path, { mode: 0o700 }) }
  catch (e) { if (e.code !== 'EEXIST') throw e }
  const stat = await lstat(path)
  if (!stat.isDirectory() || (process.platform !== 'win32' && (stat.uid !== process.getuid() || stat.mode & 0o022)))
    throw new Error('directory')
}

// All writes stay inside this profile's private cache. The actual game uses its
// existing save location. A failed download cannot replace a working desktop.
export async function prepare(root, spec, signal, { bundled = here, repair = false } = {}) {
  signal?.throwIfAborted()
  await ensurePrivateFolder(root)
  const folder = join(root, spec.folder)
  const executable = join(folder, spec.executable)
  const previous = await info(folder)
  if (previous && !previous.isDirectory()) throw new Error('directory')
  if (previous && !repair) {
    await verifyTree(folder, spec)
    return executable
  }
  const staging = await mkdtemp(join(root, '.install-'))
  try {
    let archive = join(bundled, spec.file)
    if (!await info(archive)) {
      archive = join(staging, spec.file)
      try { await download(spec, archive, signal) }
      catch (e) {
        if (e.message !== 'network') throw e
        await wait(1200, undefined, { signal })
        archive = join(staging, 'retry-' + spec.file)
        await download(spec, archive, signal)
      }
    }
    await verifyArchive(archive, spec)
    signal?.throwIfAborted()
    const files = join(staging, 'app')
    await mkdir(files, { mode: 0o700 })
    await unpack(archive, files, signal)
    await verifyTree(files, spec)
    signal?.throwIfAborted()
    // Prepare and validate the replacement before touching an existing copy.
    // Never delete an unknown file in a damaged installation, or game saves.
    let backup = null
    if (repair && previous) {
      // Retain damaged or modified copies only. A verified, identical release
      // can be discarded with the temporary files after a successful swap.
      try {
        await verifyTree(folder, spec)
        backup = join(staging, 'previous')
      } catch {
        backup = folder + '.backup-' + randomUUID()
      }
    }
    signal?.throwIfAborted()
    if (backup) await rename(folder, backup)
    try { await rename(files, folder) }
    catch (e) {
      if (!await info(folder)) {
        if (backup) await rename(backup, folder)
        throw e
      }
      await verifyTree(folder, spec)
    }
    return executable
  } finally {
    // mkdtemp created this unique directory for this attempt.
    await rm(staging, { recursive: true, force: true, maxRetries: 2 })
  }
}

export async function openDesktop(executable, signal, profileDir) {
  signal?.throwIfAborted()
  if (!profileDir || !isAbsolute(profileDir)) throw new Error('directory')
  const env = childEnvironment()
  const mac = process.platform === 'darwin'
  const command = mac ? '/usr/bin/open' : executable
  const args = mac ? ['-n', executable, '--args'] : []
  args.push('--dsh-profile', profileDir)
  await new Promise((resolve, reject) => {
    const child = spawn(command, args, {
      shell: false, detached: true, stdio: 'ignore', env, cwd: dirname(executable)
    })
    const timer = setTimeout(success, 1600)
    function success() {
      clearTimeout(timer)
      child.unref()
      resolve()
    }
    child.once('error', () => { clearTimeout(timer); reject(new Error('launch')) })
    child.once('exit', code => {
      clearTimeout(timer)
      if (code === 0) success() // The native single-instance check may restore an existing widget.
      else reject(new Error('launch'))
    })
  })
}
