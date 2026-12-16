#!/usr/bin/env node
// PreToolUse guardrail: hard-blocks any tool access to env/secret files,
// regardless of which tool is used to reach them (Read, Edit, Write, Bash,
// Grep, Glob...). permissions.deny only covers the exact tool+pattern listed
// and can't see inside a Bash command string - this hook inspects the target
// of every call, so `cat .env`, `Read(.env)` and `grep -r KEY backend/.env`
// are all caught the same way.
//
// Env files hold API keys (LINEAR_API_KEY, FIGMA_API_KEY, ...) that an agent
// must never read back out or echo into a report.
//
// Hooks run even under --permission-mode bypassPermissions - they are a
// separate enforcement layer from the permission system, which is why this
// guardrail does not rely on permissions.deny alone.
//
// Tests: tests/hooks/block-secret-file-access.test.js.

// A secret env file is any file named `.env`, `.envrc`, or `.env.<anything>`
// (`.env.local`, `.env.test`, `.env.staging`, ...) anywhere in the tree.
// `.env.example` is deliberately NOT matched: it is committed template
// content agents are allowed to read and write.
const ENV_FILE_NAME = String.raw`\.env(?!\.example(?![\w.-]))(?:rc)?(?:\.[\w-]+)*(?![\w.-])`

// The name must start a path segment, so `process.env`, `import.meta.env` and
// `$env:` (where `.env` follows a word character or `$`) are not matched.
const SECRET_FILE_PATTERN = new RegExp(String.raw`(^|[\/\\])${ENV_FILE_NAME}`, 'i')
const SECRET_IN_COMMAND_PATTERN = new RegExp(String.raw`(^|[\s"'=\/\\:<>|;&(*` + '`' + String.raw`])${ENV_FILE_NAME}`, 'i')

// Only fields that NAME a target are inspected. Deliberately not scanning the
// whole tool_input: a Write's `content` can legitimately mention an env file
// (setup docs, .env.example templates, this hook's own source) without
// touching one — scanning content made the hook unable to edit itself.
const PATH_FIELDS = ['file_path', 'path', 'notebook_path']

let input = ''
process.stdin.on('data', chunk => { input += chunk })
process.stdin.on('end', () => {
  let payload
  try {
    payload = JSON.parse(input)
  } catch {
    // Fail closed: a payload we can not read is a payload we can not vouch for.
    console.error('[guardrail] Blocked: hook input was not valid JSON.')
    process.exit(2)
  }

  const toolInput = payload?.tool_input ?? {}

  const blockedPath = PATH_FIELDS
    .map(field => toolInput[field])
    .find(value => typeof value === 'string' && SECRET_FILE_PATTERN.test(value))

  // A shell command can reach a secret file without ever naming a path field:
  // `cat .env`, `grep -r KEY .env`, `type frontend\.env`.
  const command = typeof toolInput.command === 'string' ? toolInput.command : ''
  const blockedCommand = SECRET_IN_COMMAND_PATTERN.test(command)

  if (blockedPath || blockedCommand) {
    console.error(
      `[guardrail] Blocked ${payload?.tool_name ?? 'tool'} call touching an env/secret file` +
      `${blockedPath ? `: ${blockedPath}` : ''}. Use .env.example instead.`
    )
    process.exit(2)
  }

  process.exit(0)
})
