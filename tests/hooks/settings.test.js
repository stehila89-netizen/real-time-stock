import { describe, it } from 'node:test'
import assert from 'node:assert/strict'
import fs from 'node:fs'
import path from 'node:path'
import { REPO_ROOT } from '../helpers/run-hook.js'

const settings = JSON.parse(fs.readFileSync(path.join(REPO_ROOT, '.claude', 'settings.json'), 'utf8'))
const commands = settings.hooks.PreToolUse.flatMap(entry => entry.hooks.map(hook => hook.command))

describe('.claude/settings.json hook wiring', () => {
  it('runs every hook from an absolute path so a cd does not break it (Q1.4)', () => {
    for (const command of commands) {
      assert.match(command, /^node "\$CLAUDE_PROJECT_DIR\/\.claude\/hooks\/[\w-]+\.js"$/)
    }
  })

  it('points every hook command at a script that exists', () => {
    for (const command of commands) {
      const script = command.match(/\.claude\/hooks\/[\w-]+\.js/)[0]
      assert.ok(fs.existsSync(path.join(REPO_ROOT, script)), `${script} is missing`)
    }
  })

  it('wires every script in .claude/hooks/', () => {
    const scripts = fs.readdirSync(path.join(REPO_ROOT, '.claude', 'hooks'))
    for (const script of scripts) {
      assert.ok(commands.some(command => command.includes(script)), `${script} is not wired`)
    }
  })

  it('checks NotebookEdit and Bash in the boundary hook (Q1.6)', () => {
    const entry = settings.hooks.PreToolUse.find(e => e.hooks.some(h => h.command.includes('enforce-agent-boundaries')))
    for (const tool of ['Edit', 'Write', 'NotebookEdit', 'Bash']) {
      assert.ok(entry.matcher.split('|').includes(tool), `${tool} is not matched`)
    }
  })
})
