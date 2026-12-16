import { describe, it } from 'node:test'
import assert from 'node:assert/strict'
import { runHook } from '../helpers/run-hook.js'

const HOOK = 'block-destructive-bash.js'

function bash(command) {
  return runHook(HOOK, { tool_name: 'Bash', tool_input: { command } }).code
}

describe('block-destructive-bash', () => {
  describe('blocks', () => {
    const blocked = [
      'rm -rf node_modules',
      'rm -fr build',
      'rm -r -f build',
      'rm -f -r build',
      'rm -Rf build',
      'rm --recursive --force build',
      'rm build -rf',
      'git push --force',
      'git push -f origin main',
      'git push origin main -f',
      'git push origin +main',
      'git reset --hard HEAD~1',
      'psql -c "DROP TABLE item"',
      'psql -c "drop database app"',
      'psql -c "DELETE FROM item"',
      'psql -c "DELETE FROM item;"',
      'psql -c "DELETE FROM item; SELECT 1"'
    ]
    for (const command of blocked) {
      it(command, () => assert.equal(bash(command), 2))
    }
  })

  describe('allows', () => {
    const allowed = [
      'rm file.txt',
      'rm -r empty-dir',
      'rm -f stale.log',
      'git push',
      'git push -u origin feat/item',
      'git push --force-with-lease',
      'git push --follow-tags',
      'git reset HEAD file.txt',
      'psql -c "DELETE FROM item WHERE id = 1"',
      'psql -c "DELETE FROM item WHERE id = 1; SELECT 1"',
      'npm run typecheck'
    ]
    for (const command of allowed) {
      it(command, () => assert.equal(bash(command), 0))
    }
  })

  it('blocks unparseable input (fails closed)', () => {
    assert.equal(runHook(HOOK, 'not json').code, 2)
  })
})
