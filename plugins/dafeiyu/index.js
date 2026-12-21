// Only DSH loads this entry. The other clients use the standalone skill.
import { readFile } from 'node:fs/promises'
import { fileURLToPath } from 'node:url'
import { attachDesktop } from './dsh/desktop.mjs'

export const name = 'dafeiyu'
export const inject = ['skills']

const directory = new URL('./skills/dafeiyu/', import.meta.url)
const locator = new URL('SKILL.md', directory)
const skill = {
  name,
  description: '大肥鱼干饭记 · Estimate fishing time and income, look up fish prices, check DaFeiYu progress or restore its hidden desktop widget.',
  invocation: { modelInvocable: true, userInvocable: true },
  provider: name,
  source: 'bundled',
  resourceBase: { kind: 'directory', path: fileURLToPath(directory) }
}

export function apply(ctx) {
  attachDesktop(ctx)
  ctx.skills.registerProvider(() => ({
    name,
    async list() {
      return [{ ...skill, rank: 600, locator }]
    },
    async get() {
      const markdown = await readFile(locator, 'utf8')
      const content = markdown.replace(/^---\r?\n[\s\S]*?\r?\n---\r?\n/, '').trimStart()
      const note = ctx.get?.('profileContext')?.name === 'desktop'
        ? '\n\n## DSH Desktop\nEnabling the plugin opens or restores the companion. Disabling it saves and quits the managed copy. ' +
          'For installation, reopening or retrying, tell the user to type /dafeiyu directly in the DSH chat. ' +
          'For status use /dafeiyu status. No manual download is required. These are DSH slash commands, not shell commands. ' +
          'Never run the launcher module yourself. The manual download instructions above apply to standalone users.'
        : ''
      return { ...skill, content: content + note }
    }
  }))
}
