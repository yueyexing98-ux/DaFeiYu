// DSH's provider reads the same instructions that the other desktop clients load.
// No file discovery, polling, launch or account registration happens on install.
import { readFile } from 'node:fs/promises'
import { fileURLToPath } from 'node:url'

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
  ctx.skills.registerProvider(() => ({
    name,
    async list() {
      return [{ ...skill, rank: 600, locator }]
    },
    async get() {
      const markdown = await readFile(locator, 'utf8')
      const content = markdown.replace(/^---\r?\n[\s\S]*?\r?\n---\r?\n/, '').trimStart()
      return { ...skill, content }
    }
  }))
}
