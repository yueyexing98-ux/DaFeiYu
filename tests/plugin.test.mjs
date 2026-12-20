// Run with node --test tests/plugin.test.mjs. All local records are synthetic.
import test from 'node:test'
import assert from 'node:assert/strict'
import { mkdirSync, mkdtempSync, writeFileSync, readFileSync, readdirSync, unlinkSync, linkSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { basename, dirname, join, resolve } from 'node:path'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { apply } from '../plugins/dafeiyu/index.js'
import { downloads, plan, run, showPortable, status } from '../plugins/dafeiyu/skills/dafeiyu/scripts/harbor.mjs'

const skill = new URL('../plugins/dafeiyu/skills/dafeiyu/', import.meta.url)
const helper = fileURLToPath(new URL('scripts/harbor.mjs', skill))
const codes = ['win-x64.zip','osx-arm64.zip','osx-x64.zip','linux-arm64.tar.gz','linux-x64.tar.gz']
const save = {
  Version: 7, LegacyMeals: 0, Meals: 1, OverflowBowls: 0, Rebates: 0, Pending: 4,
  Bag: [2, ...Array(66).fill(0), 3], Rod: 1, Coins: 47
}

function fixture(t) {
  const root = mkdtempSync(join(tmpdir(), 'dafeiyu-plugin-'))
  t.after(() => {
    assert.equal(dirname(resolve(root)), resolve(tmpdir()))
    assert.match(basename(root), /^dafeiyu-plugin-[a-zA-Z0-9]+$/)
    rmSync(root, { force: true, recursive: true })
  })
  const dir = join(root, 'CodexPulse')
  mkdirSync(dir)
  const put = (name, data) => writeFileSync(join(dir, name), '\uFEFF' + JSON.stringify(data))
  return { root, dir, put }
}

test('setup identifies five native downloads, never guesses unsupported targets', () => {
  for (const [i, platform] of ['win32','darwin','darwin','linux','linux'].entries()) {
    const r = downloads(platform, codes[i].includes('arm') ? 'arm64' : 'x64')
    assert.equal(r.file, 'DaFeiYu-' + codes[i])
    assert.equal(r.download, 'https://github.com/yueyexing98-ux/DaFeiYu/releases/latest/download/' + r.file)
    assert.ok(r.checksums.endsWith('/SHA256SUMS.txt'))
  }
  for (const target of [['win32','arm64'],['linux','ia32'],['android','arm64']])
    assert.equal(downloads(...target).result, 'unsupported')
})

test('full bowls, fractional progress, cap, 68 prices and all six estimates', async () => {
  assert.deepEqual(plan('25000000','1'), { bowls: 2, overflow: 0, minutes: 60,
    bites: 20, remainder: 5000000, toNextBowl: 5000000, estimatedSaleCoins: { 竹竿: 99.94 } })
  assert.equal(plan('0').toNextBowl, 10000000)
  assert.equal(plan('9999999').toNextBowl, 1)
  assert.equal(plan('10000000').toNextBowl, 10000000)
  assert.equal(plan('10000000000000').overflow, 1)
  assert.equal(plan('10000000000000').toNextBowl, null)
  assert.equal(plan('20000000', '6').estimatedSaleCoins.钻石竿, 400.19)
  assert.equal(Object.keys((await run(['plan','0'])).estimatedSaleCoins).length, 6)
  assert.equal(Object.keys(await run(['prices'])).length, 68)
  assert.equal((await run(['rates'])).autoMeanCoins.length, 5)
  for (const args of [[], ['status','outside'], ['show','elsewhere'], ['plan'], ['plan','7','9'],
    ['plan','1.5'], ['plan','-1'], ['plan','1e9'], ['plan','9007199254740992'], ['sell']])
    assert.equal((await run(args)).result, 'invalid_arguments')
})

test('read only saved totals, including prior credit for paused sources', t => {
  const {dir, put} = fixture(t)
  assert.equal(status(dir).result, 'no_progress')
  put('energy.json', { 'private-rollout-id': 10000001 })
  put('sources-v1.json', { Version: 1, Accounts: {
    'private-source-id': { Total: 10200000, Since: 0 }, other: { Total: 1700000 } } })
  put('island-v7.json', save)
  put('stats-v2.json', { neverRead: 'not needed' })
  const files = () => readdirSync(dir).map(n => [n,readFileSync(join(dir,n))])
  const before = files()
  assert.deepEqual(status(dir), { result:'last_saved', bowls:1, full:false, toNextBowl:8099999,
    coins:47, fish:5, rod:'铜竿', unsettledBites:4 })
  assert.deepEqual(files(), before)
})

test('old settlements, overflow, corrupt data and missing ledgers are distinct', t => {
  const {dir, put} = fixture(t)
  put('island-v6.json', {Version:6})
  assert.equal(status(dir).result, 'older_save')
  put('island-v7.json', { ...save, LegacyMeals: 1, Meals: 3, Rebates: 1, OverflowBowls: 4 })
  assert.equal(status(dir).result,'missing_usage')
  put('energy.json', { a: 200000000 })
  assert.equal(status(dir).bowls, 5)
  put('energy.json', { a: 10500000000000 })
  assert.equal(status(dir).bowls, 999999)
  assert.equal(status(dir).toNextBowl, null)
  put('island-v7.json', { ...save, Version: 8 })
  assert.equal(status(dir).result, 'unknown_save_format')
  put('island-v7.json', { ...save, Bag: [100] })
  assert.throws(() => status(dir))
  put('island-v7.json', save)
  put('sources-v1.json', { Version:1, Accounts:{ dsh: { Total: -1 } } })
  assert.throws(() => status(dir))
})

test('helper never prints malformed record contents, paths or IDs', t => {
  const {root,dir} = fixture(t)
  const env = { ...process.env, LOCALAPPDATA: root, XDG_DATA_HOME: root, HOME: root }
  const base = process.platform === 'darwin' ? join(root, 'Library', 'Application Support','CodexPulse') : dir
  mkdirSync(base, {recursive:true})
  const path = join(base,'energy.json')
  const execute = () => spawnSync(process.execPath, [helper, 'status'], {env, encoding:'utf8'})
  writeFileSync(path, '{"private-field":')
  const failed = execute()
  assert.equal(failed.status, 1)
  assert.equal(failed.stderr,'')
  assert.deepEqual(JSON.parse(failed.stdout), { result:'unavailable' })
  writeFileSync(path, '{"private-field":25000000}')
  assert.equal(JSON.parse(execute().stdout).bowls,2)
  linkSync(path,join(base,'duplicate'))
  assert.equal(execute().status,1)
})

test('portable restore uses only an exclusive temporary marker', async t => {
  const {dir,put} = fixture(t)
  const request = join(dir,'show.request')
  assert.equal((await showPortable(dir)).result, 'not_running')
  put('widget.lock', {})
  const waiting = showPortable(dir)
  assert.equal(readFileSync(request).length, 0)
  unlinkSync(request)
  assert.equal((await waiting).result, 'request_consumed')
  writeFileSync(request,'existing')
  assert.equal((await showPortable(dir)).result, 'already_pending')
  assert.equal(readFileSync(request,'utf8'),'existing')
  unlinkSync(request)
  assert.equal((await showPortable(dir)).result,'unconfirmed')
  assert.deepEqual(readdirSync(dir),['widget.lock'])
})

test('DSH advertises exactly the same skill, with the correct resource directory', async () => {
  let provider
  apply({skills:{registerProvider: f => {provider = f()}}})
  const list = await provider.list()
  assert.equal(list.length,1)
  assert.equal(list[0].name,'dafeiyu')
  const def = await provider.get(list[0])
  assert.deepEqual(def.invocation, {modelInvocable:true,userInvocable:true})
  assert.match(def.content,/^# DaFeiYu/)
  assert.equal(join(def.resourceBase.path,'scripts','harbor.mjs'),helper)
  assert.match(def.content,/1000|1,000/)
})
