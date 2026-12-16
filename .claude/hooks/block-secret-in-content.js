#!/usr/bin/env node
// PreToolUse guardrail: blocks writing a real-looking API key / password / token
// into a file. block-secret-file-access.js stops reading .env files; this one
// stops secrets from being WRITTEN into committed files (appsettings.json,
// environment.ts, docs, samples). Keys belong in `dotnet user-secrets` only.
//
// Inspects only the content fields of Edit / Write / NotebookEdit, and skips
// tests/ and .claude/hooks/ (they legitimately contain fake secrets).
// Placeholders pass: empty strings, <angle>, ${var}, "your-...", "changeme", "xxx".
//
// Tests: tests/hooks/block-secret-in-content.test.js.

const CONTENT_FIELDS = ['content', 'new_string', 'new_source']
const PATH_FIELDS = ['file_path', 'notebook_path']
const SKIP_PATH = /(^|[\/\\])(tests|\.claude[\/\\]hooks)[\/\\]/i

// name = "value" / "name": "value" where name looks like a credential and the
// value is 8+ chars without whitespace.
const ASSIGNMENT = /["']?\b[\w.-]*(api[_-]?key|apikey|secret|token|passw(?:or)?d|pwd|connectionstring)\b[\w.-]*["']?\s*[:=]\s*["']([^"'\s]{8,})["']/gi
// Well-known token shapes, regardless of the surrounding name.
const KNOWN_TOKEN = /\b(sk-ant-[\w-]{10,}|ghp_[A-Za-z0-9]{20,}|github_pat_[\w]{20,}|AKIA[0-9A-Z]{16}|xox[baprs]-[\w-]{10,})\b/
const PLACEHOLDER = /^(<.*>|\$\{.*\}|%.*%|your[\w-]*|change[\w-]*|placeholder|example|xxx+|\*+|todo|none|null)$/i

function findSecret(text) {
  const known = text.match(KNOWN_TOKEN)
  if (known) return known[1].slice(0, 6) + '...'
  for (const match of text.matchAll(ASSIGNMENT)) {
    const value = match[2]
    // A connection string with Windows auth has no secret in it.
    if (/connectionstring/i.test(match[1]) && !/(password|pwd)\s*=/i.test(value)) continue
    if (!PLACEHOLDER.test(value)) return `${match[1]} = ${value.slice(0, 2)}...`
  }
  return null
}

let input = ''
process.stdin.on('data', chunk => { input += chunk })
process.stdin.on('end', () => {
  let payload
  try {
    payload = JSON.parse(input)
  } catch {
    console.error('[guardrail] Blocked: hook input was not valid JSON.')
    process.exit(2)
  }

  const toolInput = payload?.tool_input ?? {}
  const target = PATH_FIELDS.map(field => toolInput[field]).find(value => typeof value === 'string') ?? ''
  if (SKIP_PATH.test(target)) process.exit(0)

  for (const field of CONTENT_FIELDS) {
    const value = toolInput[field]
    if (typeof value !== 'string') continue
    const found = findSecret(value)
    if (found) {
      console.error(
        `[guardrail] Blocked write to ${target || 'file'}: looks like a real secret (${found}). ` +
        'Use `dotnet user-secrets set` and leave an empty placeholder in the file.'
      )
      process.exit(2)
    }
  }

  process.exit(0)
})
