import { spawnSync } from 'node:child_process'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

export const REPO_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..')

// Runs a hook script the way Claude Code does: the payload as JSON on stdin,
// the decision in the exit code (0 = allow, 2 = block).
export function runHook(hookName, payload, env = {}) {
  const input = typeof payload === 'string' ? payload : JSON.stringify(payload)
  const result = spawnSync(process.execPath, [path.join(REPO_ROOT, '.claude', 'hooks', hookName)], {
    input,
    encoding: 'utf8',
    env: { ...cleanEnv(), ...env }
  })
  return { code: result.status, stderr: result.stderr }
}

// Strip the variables the hooks read, so the developer's own session can not
// leak into a test.
function cleanEnv() {
  const env = { ...process.env }
  delete env.AGENT_ROLE
  delete env.CLAUDE_PROJECT_DIR
  return env
}
