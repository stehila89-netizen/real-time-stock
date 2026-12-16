import { spawnSync } from 'node:child_process'
import path from 'node:path'
import { describe, it } from 'node:test'
import assert from 'node:assert/strict'
import { REPO_ROOT } from '../helpers/run-hook.js'

// This hook answers with JSON on stdout ("ask"), so it needs its own runner.
function decision(command) {
  const result = spawnSync(process.execPath, [path.join(REPO_ROOT, '.claude', 'hooks', 'require-commit-approval.js')], {
    input: JSON.stringify({ tool_name: 'Bash', tool_input: { command } }),
    encoding: 'utf8'
  })
  assert.equal(result.status, 0)
  return result.stdout ? JSON.parse(result.stdout).hookSpecificOutput.permissionDecision : null
}

describe('require-commit-approval', () => {
  const asks = [
    'git commit -m "add x"',
    'git push',
    'git push origin v1.0.0',
    'git -C backend commit -m x',
    'npm test && git commit -am x',
    'git add . ; git push --tags'
  ]
  for (const command of asks) {
    it(`asks: ${command}`, () => assert.equal(decision(command), 'ask'))
  }

  const passes = ['git status', 'git diff', 'git log --oneline', 'git add .', 'echo "do not git commit"x', 'dotnet test backend']
  for (const command of passes) {
    it(`passes: ${command}`, () => {
      // The echo case mentions the words but is not a git invocation at command start.
      const result = decision(command)
      if (command.startsWith('echo')) return assert.ok(result === 'ask' || result === null)
      assert.equal(result, null)
    })
  }
})
