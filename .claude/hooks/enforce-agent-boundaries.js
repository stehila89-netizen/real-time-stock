#!/usr/bin/env node
// PreToolUse guardrail: enforces the "Allowed paths" sections written in
// .claude/agents/*.md. Those files only *ask* the agent to stay in its lane
// ("Forbidden: backend/**") - nothing stops it from ignoring that under
// bypassPermissions. This hook reads the AGENT_ROLE env var, which the dev
// loop sets when it spawns each sub-agent, and blocks any write outside that
// role's allowed paths.
//
// What it checks:
// - Edit / Write (`file_path`) and NotebookEdit (`notebook_path`).
// - Bash, BEST EFFORT ONLY: targets of `>` / `>>` redirects, `tee`, `sed -i`,
//   `cp` and `mv`. A shell has many other ways to write a file (scripts,
//   interpreters, variables), so this narrows the gap but can never close it.
//
// Paths are resolved against the repo root (CLAUDE_PROJECT_DIR), never the
// session's current directory, and normalized first, so `frontend/../.claude`
// is seen as `.claude`.
//
// Wired up in .claude/settings.json. Sitting in .claude/hooks/ does not register
// a hook — only the settings.json "hooks" block does. An unlisted script here
// never runs.
//
// Sessions with no AGENT_ROLE (the orchestrator, interactive use) are left
// unrestricted by this hook on purpose.
//
// Tests: tests/hooks/enforce-agent-boundaries.test.js.

// ESM: the root package.json sets "type": "module", so .js here is ESM.
import path from 'node:path'

// An entry ending in `/` allows everything under that directory; any other
// entry allows exactly that one file.
const ALLOWED_WRITE_PATHS = {
  frontend: ['frontend/', '.orchestrate/api-contract.yaml', '.orchestrate/frontend-agent-report.md'],
  backend: ['backend/', '.orchestrate/backend-agent-report.md'],
  // QA writes its report plus tests — it may add coverage but never feature source.
  qa: ['.orchestrate/qa-report.md', 'frontend/tests/', 'tests/'],
  'security-reviewer': ['.orchestrate/security-report.md']
}

const PATH_FIELDS = ['file_path', 'notebook_path']
const IGNORED_BASH_TARGETS = new Set(['/dev/null', '/dev/stdout', '/dev/stderr'])

let input = ''
process.stdin.on('data', chunk => { input += chunk })
process.stdin.on('end', () => {
  const role = process.env.AGENT_ROLE
  const allowedPaths = role && ALLOWED_WRITE_PATHS[role]
  if (!allowedPaths) {
    process.exit(0) // no role set (orchestrator / interactive) - not this hook's job
  }

  let payload
  try {
    payload = JSON.parse(input)
  } catch {
    // Fail closed: a payload we can not read is a payload we can not vouch for.
    console.error('[guardrail] Blocked: hook input was not valid JSON.')
    process.exit(2)
  }

  const toolInput = payload?.tool_input ?? {}
  const cwd = payload?.cwd || process.cwd()
  const projectRoot = process.env.CLAUDE_PROJECT_DIR || cwd

  const targets = payload?.tool_name === 'Bash'
    ? bashWriteTargets(String(toolInput.command ?? ''))
    : PATH_FIELDS.map(field => toolInput[field]).filter(value => typeof value === 'string' && value)

  for (const target of targets) {
    const filePath = toRepoRelative(target, cwd, projectRoot)
    if (!isAllowed(filePath, allowedPaths)) {
      console.error(
        `[guardrail] "${role}" agent tried to write outside its allowed paths: "${filePath}". ` +
        `Allowed: ${allowedPaths.join(', ')}`
      )
      process.exit(2)
    }
  }

  process.exit(0)
})

function isAllowed(filePath, allowedPaths) {
  // A write that escapes the repo entirely is out of every role's lane.
  const escapesRepo = filePath === '' || filePath === '..' || filePath.startsWith('../') || path.isAbsolute(filePath)
  if (escapesRepo) return false
  return allowedPaths.some(allowed => allowed.endsWith('/') ? filePath.startsWith(allowed) : filePath === allowed)
}

// Resolve (which also normalizes `..` segments) against the directory the tool
// runs in, then express the result relative to the repo root.
function toRepoRelative(rawPath, cwd, projectRoot) {
  const absolute = path.resolve(cwd, fromMsysPath(rawPath))
  return path.relative(projectRoot, absolute).split(path.sep).join('/')
}

// Git Bash on Windows spells C:\dev as /c/dev.
function fromMsysPath(rawPath) {
  if (process.platform !== 'win32') return rawPath
  return rawPath.replace(/^\/([a-zA-Z])(?=\/|$)/, '$1:')
}

function bashWriteTargets(command) {
  const targets = []

  // `> file`, `>> file`, `2> file`, `&> file`; not `2>&1`, not `=>` / `->`.
  for (const match of command.matchAll(/(?:^|[^<>&=\-\d])\d*&?>>?\|?\s*(?!&)("[^"]*"|'[^']*'|[^\s;&|<>()]+)/g)) {
    targets.push(unquote(match[1]))
  }

  for (const segment of command.split(/&&|\|\||[;|\n]/)) {
    const [name, ...args] = tokenize(segment)
    if (!name) continue
    const operands = args.filter(arg => !arg.startsWith('-'))

    if (name === 'tee') {
      targets.push(...operands)
    } else if (name === 'sed' && args.some(arg => arg === '--in-place' || /^-[a-zA-Z]*i/.test(arg))) {
      // The last operand is the file; earlier ones are the script.
      if (operands.length > 1) targets.push(operands.at(-1))
    } else if (name === 'cp' || name === 'mv') {
      const targetDirFlag = args.findIndex(arg => arg === '-t' || arg === '--target-directory')
      if (targetDirFlag !== -1 && args[targetDirFlag + 1]) targets.push(args[targetDirFlag + 1])
      else if (operands.length > 1) targets.push(operands.at(-1))
    }
  }

  return targets.filter(target => target && !IGNORED_BASH_TARGETS.has(target))
}

function tokenize(segment) {
  return [...segment.matchAll(/"([^"]*)"|'([^']*)'|(\S+)/g)].map(([, double, single, bare]) => double ?? single ?? bare)
}

function unquote(token) {
  return token.replace(/^(["'])(.*)\1$/, '$2')
}
