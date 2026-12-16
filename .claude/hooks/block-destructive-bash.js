#!/usr/bin/env node
// PreToolUse guardrail: blocks destructive shell patterns before they run.
// A hook is a hard boundary: it applies even when the agent's plan or prompt
// would allow the command, and even when the agent runs with
// --permission-mode bypassPermissions.
//
// Matching a command string is best effort. It catches the common spellings
// (flag order, split flags, long flags), not every way a shell can express the
// same thing. Tests: tests/hooks/block-destructive-bash.test.js.
//
// Access to env/secret FILES is handled by block-secret-file-access.js, which
// runs on every tool. Do not add a bare /\.env\b/ rule here: it also matches
// `process.env`, `import.meta.env` and `$env:`, which blocked ordinary commands.

const DENY_RULES = [
  { name: 'rm with both -r and -f', test: isRecursiveForceRm },
  {
    // --force and -f (alone or combined, e.g. -uf), and a +refspec.
    // --force-with-lease stays allowed: it refuses to overwrite unseen work.
    name: 'git push --force',
    test: command => /\bgit\s+push\b[^;&|\n]*?\s(?:--force(?![\w-])|-[a-zA-Z]*f[a-zA-Z]*(?![\w-])|\+[\w/.-])/.test(command)
  },
  { name: 'git reset --hard', test: command => /\bgit\s+reset\b[^;&|\n]*\s--hard\b/.test(command) },
  { name: 'DROP TABLE / DATABASE', test: command => /\bDROP\s+(TABLE|DATABASE)\b/i.test(command) },
  {
    // A DELETE with no WHERE before the statement ends (`;`) or the command ends.
    name: 'DELETE without WHERE',
    test: command => /\bdelete\s+from\s+[\w."`]+(?![^;]*\bwhere\b)/i.test(command)
  }
]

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

  const command = payload?.tool_input?.command ?? ''
  const rule = DENY_RULES.find(({ test }) => test(command))

  if (rule) {
    console.error(`[guardrail] Blocked destructive command (${rule.name}): ${command}`)
    process.exit(2) // exit code 2 = block the tool call
  }

  process.exit(0)
})

// Flags may come in any order, split or combined, before or after the path:
// rm -rf, rm -fr, rm -r -f, rm -Rf, rm --recursive --force, rm dir -rf.
function isRecursiveForceRm(command) {
  for (const [, args] of command.matchAll(/\brm\s+([^;&|\n]*)/g)) {
    const flags = args.split(/\s+/).filter(token => token.startsWith('-'))
    const recursive = flags.some(flag => flag === '--recursive' || /^-[a-zA-Z]*[rR]/.test(flag))
    const force = flags.some(flag => flag === '--force' || /^-[a-zA-Z]*f/.test(flag))
    if (recursive && force) return true
  }
  return false
}
