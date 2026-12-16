import { describe, it } from 'node:test'
import assert from 'node:assert/strict'
import { runHook } from '../helpers/run-hook.js'

const HOOK = 'block-secret-in-content.js'

function write(filePath, content) {
  return runHook(HOOK, { tool_name: 'Write', tool_input: { file_path: filePath, content } }).code
}

describe('block-secret-in-content', () => {
  describe('blocks', () => {
    const blocked = [
      '{ "Finnhub": { "ApiKey": "d1a2b3c4d5e6f7g8h9i0" } }',
      'apiKey = "abcd1234efgh5678"',
      'export const environment = { token: \'abcdefghijkl\' }',
      '"Password": "hunter2hunter2"',
      'key: sk-ant-api03-abcdefghijklmnop',
      'ghp_abcdefghijklmnopqrstuvwxyz'
    ]
    for (const content of blocked) {
      it(content, () => assert.equal(write('/repo/backend/appsettings.json', content), 2))
    }
  })

  describe('allows', () => {
    const allowed = [
      '{ "Finnhub": { "ApiKey": "" } }',
      'apiKey = "<key>"',
      '"ApiKey": "your-key-here"',
      '"ApiKey": "${FINNHUB_KEY}"',
      'Server=(localdb)\\\\MSSQLLocalDB;Database=StockDesk;Trusted_Connection=True',
      'dotnet user-secrets set "Finnhub:ApiKey" "<key>"',
      'const tokenCount = 12345678'
    ]
    for (const content of allowed) {
      it(content, () => assert.equal(write('/repo/backend/appsettings.json', content), 0))
    }
  })

  it('skips tests/ and hook sources', () => {
    assert.equal(write('/repo/tests/hooks/x.test.js', 'apiKey = "abcd1234efgh5678"'), 0)
    assert.equal(write('/repo/.claude/hooks/x.js', 'apiKey = "abcd1234efgh5678"'), 0)
  })

  it('checks Edit new_string', () => {
    const code = runHook(HOOK, { tool_name: 'Edit', tool_input: { file_path: '/repo/a.ts', old_string: 'x', new_string: 'secret = "abcd1234efgh"' } }).code
    assert.equal(code, 2)
  })

  it('fails closed on invalid JSON', () => {
    assert.equal(runHook(HOOK, 'not json').code, 2)
  })
})
