import fs from 'node:fs'
import path from 'node:path'
import { expect, test, type APIRequestContext } from '@playwright/test'

// The e2e API answers with a fixed fake in place of Claude (no network): it recognises a few keywords.
// "טבע" -> daily drop of TEVA, "טכנולוגיה" -> sector limit, "נבידיה" -> a stock that is not held,
// "תקלה" -> the translation service is down, anything else -> cannot be expressed as a rule.
test.describe.configure({ mode: 'serial' })
test.use({ viewport: { width: 1280, height: 800 } })

const api = 'http://localhost:5080'
const positionsFile = path.resolve(
  '..',
  'backend',
  'StockDesk.Tests',
  'Samples',
  'generic-positions.csv',
)

async function ruleCount(request: APIRequestContext): Promise<number> {
  return ((await (await request.get(`${api}/api/rule`)).json()) as unknown[]).length
}

test.beforeAll(async ({ request }) => {
  const imported = await request.post(`${api}/api/import`, {
    multipart: {
      file: {
        name: 'generic-positions.csv',
        mimeType: 'text/csv',
        buffer: fs.readFileSync(positionsFile),
      },
    },
  })
  expect(imported.ok()).toBe(true)
  const rules = (await (await request.get(`${api}/api/rule`)).json()) as { id: number }[]
  for (const rule of rules) await request.delete(`${api}/api/rule/${rule.id}`)
})

test('the sentence field and the translate button are at the top of the rules screen', async ({
  page,
}) => {
  await page.goto('/rule')
  await expect(page.getByTestId('translate-card')).toBeVisible()
  await expect(page.getByTestId('translate')).toHaveText('תרגם לכלל')
  const field = await page.getByTestId('sentence').boundingBox()
  const add = await page.getByTestId('add-rule').boundingBox()
  expect(add!.y).toBeLessThan(field!.y)
  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')
})

test('a sentence becomes a preview and nothing is saved until "שמירה"', async ({
  page,
  request,
}) => {
  await page.goto('/rule')
  await page.getByTestId('sentence').fill('תתריע לי אם טבע יורדת יותר מ-5% ביום')
  await page.getByTestId('translate').click()

  await expect(page.getByTestId('preview-sentence')).toHaveText('ירידה יומית של 5% או יותר ב-TEVA')
  expect(await ruleCount(request)).toBe(0)

  await page.getByTestId('preview-save').click()
  await expect(page.getByTestId('rule-item')).toHaveCount(1)
  await expect(page.getByTestId('rule-sentence')).toHaveText('ירידה יומית של 5% או יותר ב-TEVA')
  await expect(page.getByTestId('rule-preview')).toHaveCount(0)
  expect(await ruleCount(request)).toBe(1)
})

test('the saved rule is exactly the one shown in the preview (sector rule)', async ({ page }) => {
  await page.goto('/rule')
  await page.getByTestId('sentence').fill('לא יותר מ-15% מהתיק בטכנולוגיה')
  await page.getByTestId('translate').click()
  const previewText = await page.getByTestId('preview-sentence').innerText()

  await page.getByTestId('preview-save').click()
  await expect(page.getByTestId('rule-item')).toHaveCount(2)
  await expect(page.getByTestId('rule-list')).toContainText(previewText.trim())
})

test('"עריכה" opens the normal form filled in, and saving there creates the rule', async ({
  page,
  request,
}) => {
  const before = await ruleCount(request)
  await page.goto('/rule')
  await page.getByTestId('sentence').fill('תודיע לי כשמניה יורדת 20% מהמחיר שקניתי')
  await page.getByTestId('translate').click()
  await expect(page.getByTestId('preview-sentence')).toContainText('20%')

  await page.getByTestId('preview-edit').click()
  await expect(page.getByTestId('rule-form')).toBeVisible()
  await expect(page.getByTestId('rule-preview')).toHaveCount(0)
  await expect(page.getByTestId('rule-threshold')).toHaveValue('20')
  expect(await ruleCount(request)).toBe(before)

  await page.getByTestId('rule-threshold').fill('25')
  await page.getByTestId('save-rule').click()
  await expect(page.getByTestId('rule-item')).toHaveCount(before + 1)
  await expect(page.getByTestId('rule-list')).toContainText('25%')
})

test('an unclear sentence shows a Hebrew message and no preview', async ({ page, request }) => {
  const before = await ruleCount(request)
  await page.goto('/rule')
  await page.getByTestId('sentence').fill('מה דעתך על השוק היום?')
  await page.getByTestId('translate').click()

  await expect(page.getByTestId('translate-error')).toContainText('לא הצלחתי להפוך את המשפט לכלל')
  await expect(page.getByTestId('rule-preview')).toHaveCount(0)
  expect(await ruleCount(request)).toBe(before)
})

test('a stock that is not in the portfolio is named in the message', async ({ page }) => {
  await page.goto('/rule')
  await page.getByTestId('sentence').fill('תתריע אם נבידיה יורדת 5%')
  await page.getByTestId('translate').click()

  await expect(page.getByTestId('translate-error')).toContainText('NVDA לא נמצא בתיק')
  await expect(page.getByTestId('rule-preview')).toHaveCount(0)
})

test('when the translation service is down the message offers the manual form', async ({
  page,
}) => {
  await page.goto('/rule')
  await page.getByTestId('sentence').fill('תקלה בשירות')
  await page.getByTestId('translate').click()

  await expect(page.getByTestId('translate-error')).toContainText('אפשר להוסיף את הכלל ידנית')
  await expect(page.getByTestId('rule-preview')).toHaveCount(0)
})

test('the button shows a loading state while waiting', async ({ page }) => {
  await page.route('**/api/rule/parse', async (route) => {
    await new Promise((resolve) => setTimeout(resolve, 700))
    await route.continue()
  })
  await page.goto('/rule')
  await page.getByTestId('sentence').fill('טבע יורדת 5% ביום')
  await page.getByTestId('translate').click()

  await expect(page.getByTestId('translate')).toHaveText('מתרגם...')
  await expect(page.getByTestId('translate')).toBeDisabled()
  await expect(page.getByTestId('rule-preview')).toBeVisible()
  await expect(page.getByTestId('translate')).toHaveText('תרגם לכלל')
})

test('the message and the preview contain no advice wording', async ({ page }) => {
  await page.goto('/rule')
  await page.getByTestId('sentence').fill('טבע יורדת 5% ביום')
  await page.getByTestId('translate').click()
  await expect(page.getByTestId('rule-preview')).toBeVisible()
  const text = await page.getByTestId('translate-card').innerText()
  for (const word of ['מומלץ', 'לקנות', 'למכור', 'כדאי', 'הזדמנות', 'להחזיק']) {
    expect(text).not.toContain(word)
  }
})

test.describe('on a phone', () => {
  test.use({ viewport: { width: 360, height: 740 } })

  test('the translate card and its preview have no horizontal overflow', async ({ page }) => {
    await page.goto('/rule')
    await page.getByTestId('sentence').fill('לא יותר מ-15% מהתיק בטכנולוגיה')
    await page.getByTestId('translate').click()
    await expect(page.getByTestId('rule-preview')).toBeVisible()
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    )
    expect(overflow).toBe(false)
  })
})
