// node --test tests/dsh-desktop.test.mjs. No real profile, network or GUI.
import assert from 'node:assert/strict'
import { test } from 'node:test'
import { createHash } from 'node:crypto'
import { mkdtemp, readFile, readdir, mkdir, writeFile, link, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { dirname, join } from 'node:path'
import { controller, interactive, attachDesktop } from '../plugins/dafeiyu/dsh/desktop.mjs'
import { target, childEnvironment, trustedSource, verifyTree, verifyArchive, prepare, download } from '../plugins/dafeiyu/dsh/runtime.mjs'

const digest = input => createHash('sha256').update(input).digest('hex')
const pkg = new URL('../plugins/dafeiyu/', import.meta.url)
const demo = Object.freeze({ file: 'mock.zip', folder: 'desktop', size: 3, count: 1,
  sha256: digest('zip'), executable: 'app', tree: digest(digest('ok') + '  app\n') })
async function temp(t) {
  const dir = await mkdtemp(join(tmpdir(), 'dafeiyu-dsh-'))
  t.after(async () => {
    assert.equal(dirname(dir), tmpdir())
    await rm(dir, { recursive: true, force: true })
  })
  const profile = { dir, name: 'desktop' }
  const root = join(dir, 'dafeiyu')
  const folder = join(root, demo.folder)
  const executable = join(folder, demo.executable)
  return { dir, root, profile, folder, executable }
}

test('five fixed assets, no arbitrary source, no install scripts', async () => {
  const meta = JSON.parse(await readFile(new URL('package.json', pkg), 'utf8'))
  assert.equal(meta.scripts, undefined)
  assert.equal(meta.dependencies, undefined)
  for (const [system, arch] of [['win32','x64'],['linux','arm64'],['linux','x64'],['darwin','arm64'],['darwin','x64']]) {
    const spec = target(system, arch)
    assert.ok(spec.size > 1000000 && spec.size < 70000000)
    assert.equal(spec.url, 'https://github.com/yueyexing98-ux/DaFeiYu/releases/download/dsh-v' + meta.version + '/' + spec.file)
    assert.equal(spec.folder, 'desktop-' + meta.version + '-' + spec.id)
    assert.match(spec.sha256, /^[a-f0-9]{64}$/)
    assert.match(spec.tree, /^[a-f0-9]{64}$/)
    assert.ok(trustedSource(new URL(spec.url)))
  }
  assert.equal(target('linux', 'ia32'), null)
  assert.equal(target('win32', 'arm64'), null)
  for (const url of ['http://github.com/', 'https://github.com.bad.example/', 'file:///etc/', 'https://x@github.com/', 'https://github.com:4433/'])
    assert.equal(trustedSource(new URL(url)), false)
})

test('non-desktop, SSH, missing X11 and untrusted commands cannot invoke a desktop', async t => {
  const {profile} = await temp(t)
  for (const name of ['web', 'headless', 'cli']) {
    const other = {...profile, name}
    assert.equal(interactive(other, 'win32', {}), false)
    assert.equal((await controller(other).invoke()).kind, 'error')
    attachDesktop({ get: () => other })
  }
  assert.equal(interactive(profile, 'win32', {SSH_CONNECTION:'session'}), false)
  assert.equal(interactive(profile, 'linux', {WAYLAND_DISPLAY:'wayland-0'}), false)
  assert.equal(interactive(profile, 'linux', {DISPLAY:':0'}), true)
  assert.equal(interactive(profile, 'darwin', {}), true)
  const env = childEnvironment({CODEX_HOME:'record', API_KEY:'secret', NODE_OPTIONS:'override', PATH:'unsafe', LD_PRELOAD:'unsafe'})
  assert.equal(env.CODEX_HOME, 'record')
  assert.equal(env.API_KEY, undefined)
  assert.equal(env.NODE_OPTIONS, undefined)
  assert.equal(env.LD_PRELOAD, undefined)
  assert.notEqual(env.PATH, 'unsafe')
  const app = controller(profile, {spec:demo, prepare:assert.fail, launch:assert.fail})
  assert.equal((await app.invoke('help')).kind, 'success')
  assert.equal((await app.invoke('https://example.com')).kind, 'error')
  assert.equal((await app.invoke('repair --system')).kind, 'error')
  app.dispose()
  assert.equal((await app.invoke()).kind, 'error')
})

test('authenticates archives, executable and extra files before opening', async t => {
  const {folder, dir, executable, root} = await temp(t)
  const archive = join(dir, demo.file)
  await writeFile(archive, 'zip')
  await verifyArchive(archive, demo)
  await writeFile(archive, 'bad')
  await assert.rejects(verifyArchive(archive, demo), /integrity/)
  await mkdir(folder, {recursive:true, mode:0o700})
  await writeFile(executable, 'ok')
  await verifyTree(folder, demo)
  await assert.rejects(prepare(root, demo, undefined, {repair:true,bundled:dir}), /integrity/)
  assert.equal(await readFile(executable, 'utf8'), 'ok')
  assert.deepEqual(await readdir(root), ['desktop'])
  await writeFile(executable, 'no')
  await assert.rejects(verifyTree(folder,demo), /integrity/)
  await writeFile(executable, 'ok')
  await writeFile(join(folder, 'other'), 'extra')
  await assert.rejects(verifyTree(folder,demo), /integrity/)
  await rm(join(folder, 'other'))
  await link(executable, join(dir,'second'))
  await assert.rejects(verifyTree(folder,demo), /integrity/)
})

test('rejects unknown hosts and honors cancellation before writing anything', async t => {
  const {dir} = await temp(t)
  const archive = join(dir, demo.file)
  const spec = {...demo, url: 'https://invalid.example/asset'}
  await assert.rejects(download(spec, archive), /origin/)
  const stop = new AbortController()
  stop.abort()
  await assert.rejects(download(spec, archive, stop.signal), { name: 'AbortError' })
  assert.deepEqual(await readdir(dir), [])
})

const local = interactive({name:'desktop', dir:tmpdir()})
test('old open marker cannot block activation, re-enable, restore or repair', {skip:!local}, async t => {
  const {profile, root, folder, executable} = await temp(t)
  await mkdir(folder, {recursive:true, mode:0o700})
  await writeFile(executable,'ok')
  await writeFile(join(root, 'opened'), '0.21.0')
  let opens = 0
  const opts = {spec:demo, launch:async (path, signal, dir) => {
    assert.equal(path,executable)
    assert.equal(dir,profile.dir)
    assert.equal(signal.aborted,false)
    opens++
  }}
  const one = controller(profile,opts)
  const batch = await Promise.all([one.invoke(), one.invoke(), one.invoke()])
  assert.equal(batch.every(r=>r.kind==='success'),true)
  assert.equal(opens,1)
  one.dispose()
  assert.equal((await one.invoke()).kind,'error')
  const two = controller(profile,opts)
  assert.equal((await two.invoke()).kind,'success')
  assert.equal(opens,2)
  assert.equal((await two.invoke()).kind,'success')
  assert.equal(opens,3)
  assert.equal(await readFile(join(root,'opened'),'utf8'),'0.21.0')
  await writeFile(executable,'no')
  assert.match((await two.invoke('status')).text,/校验失败/)
  assert.match((await two.invoke()).text,/校验失败/)
  assert.equal(opens,3)
  two.dispose()
  const later=controller(profile,{spec:demo,prepare:async()=>{later.dispose();return executable},launch:assert.fail})
  assert.equal((await later.invoke()).kind,'error')
  const repair=controller(profile,{...opts,prepare:async (path,spec,signal,options)=>{
    assert.equal(options.repair,true)
    return executable
  }})
  assert.equal((await repair.invoke('repair')).kind,'success')
  assert.equal(opens,4)
  repair.dispose()
})

const archives = process.env.DAFEIYU_TEST_RELEASE
test('pinned desktop archive and complete installed tree on current platform', {skip:!archives}, async t => {
  const {root} = await temp(t)
  const spec = target()
  const executable = await prepare(root,spec,undefined,{bundled:archives})
  assert.equal(executable,join(root,spec.folder,spec.executable))
  await verifyTree(join(root,spec.folder),spec)
  assert.equal(await prepare(root,spec),executable)
  assert.equal(await prepare(root,spec,undefined,{bundled:archives,repair:true}),executable)
  assert.deepEqual(await readdir(root), [spec.folder])
  const extra = join(root,spec.folder,'additional.txt')
  await writeFile(extra, 'preserve')
  await assert.rejects(prepare(root,spec), /integrity/)
  assert.equal(await prepare(root,spec,undefined,{bundled:archives,repair:true}),executable)
  const backups = (await readdir(root)).filter(n=>n.includes('.backup-'))
  assert.equal(backups.length,1)
  assert.equal(await readFile(join(root,backups[0],'additional.txt'),'utf8'),'preserve')
  await verifyTree(join(root,spec.folder),spec)
})
