// Only "status" reads saved data. "show" signals an existing app. No network.
import { spawnSync } from 'node:child_process'
import { constants, closeSync, fstatSync, lstatSync, openSync, readFileSync, realpathSync, unlinkSync } from 'node:fs'
import { homedir } from 'node:os'
import { isAbsolute, join } from 'node:path'
import { setTimeout as delay } from 'node:timers/promises'
import { fileURLToPath } from 'node:url'

const rules = JSON.parse(readFileSync(new URL('rules.json', import.meta.url), 'utf8'))
const { rods, tokensPerBowl, bowlLimit, minutes, bites, saveVersion } = rules
const releases = 'https://github.com/yueyexing98-ux/DaFeiYu/releases/latest'
const rounded = n => Math.round(n * 100) / 100

function whole(value) {
  if (!Number.isSafeInteger(value) || value < 0) throw new Error('invalid number')
  return value
}

function object(value) {
  if (!value || typeof value !== 'object' || Array.isArray(value)) throw new Error('invalid object')
  return value
}

function total(values) {
  return values.reduce((sum, item) => whole(sum + whole(item)), 0)
}

export function downloads(platform, arch) {
  const id = { win32: 'win', darwin: 'osx', linux: 'linux' }[platform]
  if (!id || !['x64', 'arm64'].includes(arch) || (id === 'win' && arch !== 'x64'))
    return { platform, arch, result: 'unsupported', releases }
  const file = 'DaFeiYu-' + id + '-' + arch + (id === 'linux' ? '.tar.gz' : '.zip')
  return { platform, arch, file, releases, download: releases + '/download/' + file,
    checksums: releases + '/download/SHA256SUMS.txt' }
}

export function plan(tokens, rod) {
  if (!/^(0|[1-9][0-9]{0,15})$/.test(tokens) || !Number.isSafeInteger(Number(tokens)) ||
      (rod !== undefined && !/^[1-6]$/.test(rod))) return { result: 'invalid_arguments' }
  const full = Math.floor(Number(tokens) / tokensPerBowl)
  const bowls = Math.min(bowlLimit, full)
  const selected = rod ? [rods[Number(rod) - 1]] : rods
  return { bowls, overflow: full - bowls, minutes: bowls * minutes, bites: bowls * bites,
    remainder: Number(tokens) % tokensPerBowl,
    toNextBowl: bowls === bowlLimit ? null : tokensPerBowl - Number(tokens) % tokensPerBowl,
    estimatedSaleCoins: Object.fromEntries(selected.map(r => [r.name, rounded(r.meanCoins * bowls)])) }
}

function localFolder() {
  let base
  if (process.platform === 'win32') base = process.env.LOCALAPPDATA
  if (process.platform === 'darwin') base = join(homedir(), 'Library', 'Application Support')
  if (process.platform === 'linux') base = process.env.XDG_DATA_HOME || join(homedir(), '.local', 'share')
  if (!base || !isAbsolute(base)) throw new Error('unsupported data location')
  return join(base, 'CodexPulse')
}

function regular(path) {
  const stat = lstatSync(path, { throwIfNoEntry: false })
  if (!stat) return false
  if (!stat.isFile() || stat.nlink !== 1) throw new Error('unexpected file')
  return true
}

// Reject links and special files. Never emit the JSON, its keys, or OS errors.
function record(folder, name, mib) {
  const path = join(folder, name)
  if (!regular(path)) return null
  const fd = openSync(path, constants.O_RDONLY | (constants.O_NOFOLLOW || 0))
  try {
    const stat = fstatSync(fd)
    if (!stat.isFile() || stat.size > mib * 1024 * 1024) throw new Error('invalid size')
    return object(JSON.parse(readFileSync(fd, 'utf8').replace(/^\uFEFF/, '')))
  } finally { closeSync(fd) }
}

function dataExists(folder) {
  const stat = lstatSync(folder, { throwIfNoEntry: false })
  if (!stat) return false
  if (!stat.isDirectory()) throw new Error('unexpected directory')
  return true
}

export function status(folder) {
  if (!dataExists(folder)) return { result: 'no_progress' }
  const codex = record(folder, 'energy.json', 32)
  const other = record(folder, 'sources-v1.json', 128)
  const save = record(folder, 'island-v' + saveVersion + '.json', 32)
  if (!save) {
    for (let version = 1; version < saveVersion; version++)
      if (regular(join(folder, 'island-v' + version + '.json'))) return { result: 'older_save' }
    if (regular(join(folder, 'fed-v1.txt'))) return { result: 'older_save' }
  }
  if (!codex && !other) return { result: save ? 'missing_usage' : 'no_progress' }
  if (other && other.Version !== 1) return { result: 'unknown_usage_format' }
  const agents = other ? Object.values(object(other.Accounts)).map(item => item.Total) : []
  const tokens = total([total(Object.values(codex || {})), total(agents)])
  const earned = Math.floor(tokens / tokensPerBowl)
  let bowls = Math.min(earned, bowlLimit)
  const stock = {}
  if (save) {
    if (save.Version !== saveVersion) return { result: 'unknown_save_format' }
    const legacy = whole(save.LegacyMeals)
    const used = whole(save.Meals)
    const refunds = whole(save.Rebates)
    if (legacy > used || refunds > legacy || !Array.isArray(save.Bag) ||
        save.Bag.length !== Object.keys(rules.fish).length || !rods[whole(save.Rod)])
      throw new Error('invalid save')
    // Match Fishery.Available including the earlier ten-bowl conversion.
    const available = Math.max(0, earned - whole(legacy * 10)) - (used - legacy)
      - whole(save.OverflowBowls) + refunds
    bowls = Math.min(bowlLimit, Math.max(0, available))
    stock.fish = total(save.Bag)
    stock.coins = whole(save.Coins)
    stock.rod = rods[save.Rod].name
    stock.unsettledBites = whole(save.Pending)
  }
  return { result: 'last_saved', bowls, full: bowls === bowlLimit,
    toNextBowl: bowls === bowlLimit ? null : tokensPerBowl - tokens % tokensPerBowl, ...stock }
}

// Use the same single-instance signal as a second launch. Never start a
// downloaded executable, execute user input, or change PowerShell policy.
function showWindows() {
  const system = process.env.SystemRoot
  if (!system || !isAbsolute(system)) return { result: 'use_tray' }
  const ps = join(system, 'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe')
  const command = [
    '$ErrorActionPreference = "Stop"',
    'try { $event = [System.Threading.EventWaitHandle]::OpenExisting("Local\\CodexPulse_Show_1") }',
    'catch [System.Threading.WaitHandleCannotBeOpenedException] { exit 3 }',
    'try { if (!$event.Set()) { exit 4 } } finally { $event.Dispose() }',
  ].join('\n')
  const child = spawnSync(ps, ['-NoLogo', '-NoProfile', '-NonInteractive', '-Command', command],
    { windowsHide: true, timeout: 5000, stdio: 'ignore' })
  return { result: child.status === 0 ? 'signal_sent' : child.status === 3 ? 'not_running' : 'use_tray' }
}

export async function showPortable(folder) {
  if (!dataExists(folder) || !regular(join(folder, 'widget.lock'))) return { result: 'not_running' }
  const path = join(folder, 'show.request')
  let fd
  try {
    fd = openSync(path, 'wx', 0o600)
  } catch (error) {
    if (error.code === 'EEXIST') return { result: 'already_pending' }
    throw error
  }
  const created = fstatSync(fd)
  closeSync(fd)
  for (let i = 0; i < 30; i++) {
    await delay(100)
    const pending = lstatSync(path, { throwIfNoEntry: false })
    if (!pending || pending.ino !== created.ino || pending.dev !== created.dev)
      return { result: 'request_consumed' }
  }
  // A stale widget.lock can survive app exit. Remove only our own empty marker.
  const pending = lstatSync(path, { throwIfNoEntry: false })
  if (pending?.ino === created.ino && pending.dev === created.dev && pending.size === 0) unlinkSync(path)
  return { result: 'unconfirmed' }
}

export async function run(args) {
  const [action, value, rod] = args
  if (action === 'plan' && args.length >= 2 && args.length <= 3) return plan(value, rod)
  if (args.length !== 1) return { result: 'invalid_arguments' }
  if (action === 'setup') return downloads(process.platform, process.arch)
  if (action === 'prices') return rules.fish
  if (action === 'rates') return { rods, autoMeanCoins: rules.autoMeanCoins, minutes, hullPrices: rules.hullPrices }
  if (action === 'status') return status(localFolder())
  if (action === 'show') return process.platform === 'win32' ? showWindows() : showPortable(localFolder())
  return { result: 'invalid_arguments' }
}

if (process.argv[1] && realpathSync(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    const outcome = await run(process.argv.slice(2))
    console.log(JSON.stringify(outcome))
    if (outcome.result === 'invalid_arguments') process.exitCode = 2
  } catch {
    console.log(JSON.stringify({ result: 'unavailable' }))
    process.exitCode = 1
  }
}
