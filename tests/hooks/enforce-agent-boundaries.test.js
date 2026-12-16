import { describe, it } from 'node:test'
import assert from 'node:assert/strict'
import path from 'node:path'
import { runHook } from '../helpers/run-hook.js'

const HOOK = 'enforce-agent-boundaries.js'
const ROOT = path.resolve('/repo')
const at = (...parts) => path.join(ROOT, ...parts)

function write(role, filePath, { cwd = ROOT, projectDir = ROOT, tool = 'Write' } = {}) {
  const field = tool === 'NotebookEdit' ? 'notebook_path' : 'file_path'
  const payload = { tool_name: tool, cwd, tool_input: { [field]: filePath } }
  return runHook(HOOK, payload, envFor(role, projectDir)).code
}

function bash(role, command, { cwd = ROOT } = {}) {
  const payload = { tool_name: 'Bash', cwd, tool_input: { command } }
  return runHook(HOOK, payload, envFor(role, ROOT)).code
}

function envFor(role, projectDir) {
  const env = {}
  if (role) env.AGENT_ROLE = role
  if (projectDir) env.CLAUDE_PROJECT_DIR = projectDir
  return env
}

describe('enforce-agent-boundaries', () => {
  describe('Edit/Write paths', () => {
    it('allows a frontend write inside frontend/', () => {
      assert.equal(write('frontend', at('frontend', 'src', 'page.tsx')), 0)
    })

    it('allows a frontend write to its report', () => {
      assert.equal(write('frontend', at('.orchestrate', 'frontend-agent-report.md')), 0)
    })

    it('blocks a frontend write to backend/', () => {
      assert.equal(write('frontend', at('backend', 'src', 'index.ts')), 2)
    })

    it('blocks a frontend write to .claude/', () => {
      assert.equal(write('frontend', at('.claude', 'settings.json')), 2)
    })

    it('blocks path traversal out of an allowed prefix (Q1.1)', () => {
      assert.equal(write('frontend', 'frontend/../.claude/settings.json'), 2)
    })

    it('blocks absolute path traversal out of an allowed prefix', () => {
      assert.equal(write('frontend', `${at('frontend')}${path.sep}..${path.sep}.claude${path.sep}settings.json`), 2)
    })

    it('blocks a write outside the repo', () => {
      assert.equal(write('frontend', path.resolve('/elsewhere/file.ts')), 2)
    })

    it('blocks a file that only shares a prefix with an allowed report', () => {
      assert.equal(write('qa', at('.orchestrate', 'qa-report.md.bak')), 2)
    })

    it('resolves against CLAUDE_PROJECT_DIR, not the session cwd (Q1.5)', () => {
      const cwd = at('frontend')
      assert.equal(write('frontend', at('frontend', 'src', 'x.ts'), { cwd }), 0)
    })

    it('does not let QA write frontend/src through a cwd of frontend/ (Q1.5)', () => {
      const cwd = at('frontend')
      assert.equal(write('qa', at('frontend', 'src', 'x.ts'), { cwd }), 2)
    })

    it('allows QA to write under frontend/tests/', () => {
      assert.equal(write('qa', at('frontend', 'tests', 'e2e', 'x.spec.ts')), 0)
    })

    it('no longer allows QA to write frontend/e2e/ (Q3.3)', () => {
      assert.equal(write('qa', at('frontend', 'e2e', 'x.spec.ts')), 2)
    })

    it('allows the security reviewer to write only its report (Q6.3)', () => {
      assert.equal(write('security-reviewer', at('.orchestrate', 'security-report.md')), 0)
      assert.equal(write('security-reviewer', at('frontend', 'src', 'x.ts')), 2)
    })

    it('falls back to payload.cwd when CLAUDE_PROJECT_DIR is unset', () => {
      assert.equal(write('frontend', at('frontend', 'x.ts'), { projectDir: null }), 0)
    })

    it('checks NotebookEdit (Q1.6)', () => {
      assert.equal(write('frontend', at('backend', 'nb.ipynb'), { tool: 'NotebookEdit' }), 2)
    })

    it('leaves sessions with no AGENT_ROLE unrestricted', () => {
      assert.equal(write(null, at('.claude', 'settings.json')), 0)
    })
  })

  describe('Bash writes (best effort, Q1.6)', () => {
    const blocked = [
      'echo hi > backend/x.ts',
      'echo hi >> .claude/settings.json',
      'echo hi | tee backend/x.ts',
      'echo hi | tee -a .plan/000-backlog.md',
      "sed -i 's/a/b/' .claude/settings.json",
      'cp frontend/a.ts backend/a.ts',
      'mv frontend/a.ts ../outside.ts',
      'echo hi > frontend/../.claude/x'
    ]
    for (const command of blocked) {
      it(`blocks for qa: ${command}`, () => assert.equal(bash('qa', command), 2))
    }

    const allowed = [
      'npm test',
      'echo hi > frontend/tests/unit/x.test.ts',
      'npm test 2>&1',
      'npm test > /dev/null',
      'cat frontend/src/page.tsx',
      'node -e "[1].map(x => x)"'
    ]
    for (const command of allowed) {
      it(`allows for qa: ${command}`, () => assert.equal(bash('qa', command), 0))
    }

    it('resolves relative Bash targets against the shell cwd', () => {
      assert.equal(bash('frontend', 'echo hi > src/x.ts', { cwd: at('frontend') }), 0)
      assert.equal(bash('frontend', 'echo hi > ../backend/x.ts', { cwd: at('frontend') }), 2)
    })
  })

  it('blocks unparseable input when a role is set (fails closed)', () => {
    assert.equal(runHook(HOOK, 'not json', { AGENT_ROLE: 'frontend', CLAUDE_PROJECT_DIR: ROOT }).code, 2)
  })
})
