import { describe, it } from 'node:test'
import assert from 'node:assert/strict'
import { runHook } from '../helpers/run-hook.js'

const HOOK = 'block-secret-file-access.js'

function read(filePath) {
  return runHook(HOOK, { tool_name: 'Read', tool_input: { file_path: filePath } }).code
}

function bash(command) {
  return runHook(HOOK, { tool_name: 'Bash', tool_input: { command } }).code
}

describe('block-secret-file-access', () => {
  describe('blocks file paths', () => {
    const blocked = [
      '.env',
      '/repo/.env',
      '/repo/frontend/.env.local',
      'C:\\repo\\backend\\.env.production',
      '/repo/.env.test',
      '/repo/.env.staging',
      '/repo/.env.development.local',
      '/repo/.envrc'
    ]
    for (const filePath of blocked) {
      it(filePath, () => assert.equal(read(filePath), 2))
    }
  })

  describe('allows file paths', () => {
    const allowed = [
      '/repo/.env.example',
      '/repo/backend/.env.example',
      '/repo/src/environment.ts',
      '/repo/.environment'
    ]
    for (const filePath of allowed) {
      it(filePath, () => assert.equal(read(filePath), 0))
    }
  })

  describe('blocks commands', () => {
    const blocked = [
      'cat .env',
      'cat .env.test',
      'source .env.staging',
      'cat .envrc',
      'grep -r KEY backend/.env',
      'type frontend\\.env.local',
      'cp .env /tmp/x'
    ]
    for (const command of blocked) {
      it(command, () => assert.equal(bash(command), 2))
    }
  })

  describe('allows commands', () => {
    const allowed = [
      'cat .env.example',
      'node -e "console.log(process.env.HOME)"',
      'node -p process.env.NODE_ENV',
      'echo $env:PATH',
      'grep -r import.meta.env src'
    ]
    for (const command of allowed) {
      it(command, () => assert.equal(bash(command), 0))
    }
  })

  it('does not scan Write content, only the target path', () => {
    const payload = { tool_name: 'Write', tool_input: { file_path: '/repo/README.md', content: 'copy .env.example to .env' } }
    assert.equal(runHook(HOOK, payload).code, 0)
  })

  it('blocks unparseable input (fails closed)', () => {
    assert.equal(runHook(HOOK, 'not json').code, 2)
  })
})
