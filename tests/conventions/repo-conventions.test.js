import { describe, it } from 'node:test'
import assert from 'node:assert/strict'
import fs from 'node:fs'
import path from 'node:path'
import { REPO_ROOT } from '../helpers/run-hook.js'

const SKIP_DIRS = new Set(['node_modules', 'bin', 'obj', 'dist', '.angular', '.git', 'test-results', 'playwright-report', 'Migrations'])

function walk(dir, filter, out = []) {
  if (!fs.existsSync(dir)) return out
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    if (SKIP_DIRS.has(entry.name)) continue
    const full = path.join(dir, entry.name)
    if (entry.isDirectory()) walk(full, filter, out)
    else if (filter(full)) out.push(full)
  }
  return out
}

const rel = file => path.relative(REPO_ROOT, file).replaceAll('\\', '/')
const read = file => fs.readFileSync(file, 'utf8')

const frontendSrc = path.join(REPO_ROOT, 'frontend', 'src')
const frontendFiles = walk(frontendSrc, f => /\.(ts|html)$/.test(f))
const componentTs = walk(frontendSrc, f => f.endsWith('.component.ts'))

describe('frontend conventions', () => {
  it('has components to check', () => assert.ok(componentTs.length > 0))

  it('every component has sibling .html and .scss files (V7)', () => {
    for (const ts of componentTs) {
      const base = ts.replace(/\.ts$/, '')
      assert.ok(fs.existsSync(`${base}.html`), `${rel(ts)}: missing .html`)
      assert.ok(fs.existsSync(`${base}.scss`), `${rel(ts)}: missing .scss`)
    }
  })

  it('no component uses an inline template or inline styles (V7)', () => {
    for (const ts of componentTs) {
      const source = read(ts)
      assert.doesNotMatch(source, /\btemplate\s*:/, `${rel(ts)}: inline template`)
      assert.doesNotMatch(source, /\bstyles\s*:/, `${rel(ts)}: inline styles`)
      assert.match(source, /templateUrl:/, `${rel(ts)}: no templateUrl`)
      assert.match(source, /styleUrl:/, `${rel(ts)}: no styleUrl`)
    }
  })

  it('uses only RTL-safe utilities and no inline style attributes (V8)', () => {
    const forbidden = /(^|[\s"'`])(ml|mr|pl|pr)-\d|(^|[\s"'`])(left|right)-\d|text-(left|right)\b|\sstyle="/
    for (const file of frontendFiles.filter(f => f.endsWith('.html'))) {
      assert.doesNotMatch(read(file), forbidden, `${rel(file)}: LTR-only utility or inline style`)
    }
  })

  it('has no trailing semicolons in TypeScript (V9)', () => {
    for (const file of frontendFiles.filter(f => f.endsWith('.ts'))) {
      const offending = read(file).split('\n').findIndex(line => /;\s*$/.test(line) && !line.trim().startsWith('//'))
      assert.equal(offending, -1, `${rel(file)}:${offending + 1} ends with a semicolon`)
    }
  })

  it('models live in models/ with the .model.ts suffix', () => {
    for (const file of walk(path.join(frontendSrc, 'app', 'models'), f => f.endsWith('.ts'))) {
      assert.match(file, /\.model\.ts$/, `${rel(file)} should end with .model.ts`)
    }
  })
})

describe('safety (V11, V13)', () => {
  const sources = [
    ...walk(path.join(REPO_ROOT, 'backend'), f => /\.(cs|json|csproj)$/.test(f)),
    ...frontendFiles
  ]

  it('has no env files committed in the tree', () => {
    const envFiles = walk(REPO_ROOT, f => /(^|[\\/])\.env(\.[\w-]+)*$/.test(f) && !f.endsWith('.example'))
    assert.deepEqual(envFiles.map(rel), [])
  })

  it('keeps API keys empty in appsettings.json', () => {
    const settings = JSON.parse(read(path.join(REPO_ROOT, 'backend', 'StockDesk.Api', 'appsettings.json')))
    assert.equal(settings.Finnhub.ApiKey, '')
    assert.ok(!/password|pwd=/i.test(settings.ConnectionStrings.StockDesk), 'connection string must not hold a password')
  })

  it('has no secret-looking literals in source', () => {
    const pattern = /(sk-ant-[\w-]{10,}|ghp_[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16}|["']?api[_-]?key["']?\s*[:=]\s*["'][^"'\s<$]{8,}["'])/i
    for (const file of sources) {
      assert.doesNotMatch(read(file), pattern, `${rel(file)}: looks like a secret`)
    }
  })

  it('has no order-placing names in backend or frontend (read-only product)', () => {
    const pattern = /\b(PlaceOrder|SubmitOrder|CancelOrder|ModifyOrder|placeOrder|submitOrder|cancelOrder)\b/
    for (const file of sources) {
      assert.doesNotMatch(read(file), pattern, `${rel(file)}: order-placing name`)
    }
  })
})
