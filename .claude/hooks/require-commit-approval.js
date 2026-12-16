#!/usr/bin/env node
// PreToolUse guardrail: enforces .claude/rules/git-workflow.md ("never commit or
// push without explicit approval"). Instead of blocking, it makes Claude Code
// ask the user before any `git commit` or `git push` (this includes pushing a
// release tag). The user decides each time.
//
// Output: JSON with permissionDecision "ask" on stdout, exit 0. Any other
// command passes untouched.
//
// Tests: tests/hooks/require-commit-approval.test.js.

// `git commit`, `git push`, also with global flags (`git -C dir commit`) and
// inside compound commands (`npm test && git commit -m x`).
const GIT_WRITE = /(^|[;&|(\s])git\s+(?:-[^\s]+\s+(?:[^\s-][^\s]*\s+)?)*(commit|push)\b/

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

  const command = typeof payload?.tool_input?.command === 'string' ? payload.tool_input.command : ''
  const match = command.match(GIT_WRITE)

  if (match) {
    process.stdout.write(JSON.stringify({
      hookSpecificOutput: {
        hookEventName: 'PreToolUse',
        permissionDecision: 'ask',
        permissionDecisionReason: `git ${match[2]} needs your explicit approval (git-workflow.md).`
      }
    }))
  }

  process.exit(0)
})
