import fs from 'node:fs'
import path from 'node:path'
import { expect, test, type APIRequestContext } from '@playwright/test'

// Runs against the throwaway E2E database with the stub provider: the three TASE positions get demo prices
// (all in ILS, so no exchange rate is needed); the three US positions have no price. One flow, in order.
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

async function importPositions(request: APIRequestContext) {
  const response = await request.post(`${api}/api/import`, {
    multipart: {
      file: {
        name: 'generic-positions.csv',
        mimeType: 'text/csv',
        buffer: fs.readFileSync(positionsFile),
      },
    },
  })
  expect(response.ok()).toBe(true)
}

async function deleteAllRules(request: APIRequestContext) {
  const rules = (await (await request.get(`${api}/api/rule`)).json()) as { id: number }[]
  for (const rule of rules) await request.delete(`${api}/api/rule/${rule.id}`)
}

async function waitForPrices(request: APIRequestContext) {
  await expect
    .poll(async () => ((await (await request.get(`${api}/api/quote`)).json()) as unknown[]).length)
    .toBe(3)
}

test.beforeAll(async ({ request }) => {
  await importPositions(request)
  await deleteAllRules(request)
  await waitForPrices(request)
})

test('starts empty, with the add button above the list area', async ({ page }) => {
  await page.goto('/rule')
  await expect(page.getByTestId('empty-state')).toContainText('עדיין לא הגדרת כללים')
  const add = await page.getByTestId('add-rule').boundingBox()
  const empty = await page.getByTestId('empty-state').boundingBox()
  expect(add!.y).toBeLessThan(empty!.y)
})

test('adding a rule through the form shows it as a Hebrew sentence', async ({ page }) => {
  await page.goto('/rule')
  await page.getByTestId('add-rule').click()
  await page.getByTestId('rule-threshold').fill('1')
  await page.getByTestId('save-rule').click()

  await expect(page.getByTestId('rule-sentence')).toHaveText('מקסימום 1% מהתיק בכל מניה')
  await expect(page.getByTestId('rule-form')).toHaveCount(0)
  await expect(page.getByTestId('rule-status')).toContainText('מופר (3)')
})

test('the portfolio lists each violation as a fact and the navigation shows a count', async ({
  page,
}) => {
  await page.goto('/portfolio')
  await expect(page.getByTestId('violation-item')).toHaveCount(3)
  await expect(page.getByTestId('violation-item').first()).toContainText(
    'הכלל שלך: מקסימום 1% מהתיק במניה.',
  )
  await expect(page.getByTestId('violations-panel')).toContainText('הדגמה')
  await expect(page.getByTestId('violation-badge')).toHaveText('3')
})

test('a rule with a limit of 100 percent breaks nothing, and the violations disappear', async ({
  page,
}) => {
  await page.goto('/rule')
  await page.getByTestId('edit-rule').click()
  await page.getByTestId('rule-threshold').fill('100')
  await page.getByTestId('save-rule').click()

  await expect(page.getByTestId('rule-status')).toHaveText('לא מופר')
  await page.goto('/portfolio')
  await expect(page.getByTestId('no-violations')).toContainText('אין הפרות')
  await expect(page.getByTestId('violation-badge')).toHaveCount(0)
})

test('an open portfolio shows a new violation without reload', async ({ page, request }) => {
  await page.goto('/portfolio')
  await expect(page.getByTestId('no-violations')).toBeVisible()

  const rules = (await (await request.get(`${api}/api/rule`)).json()) as { id: number }[]
  const update = await request.put(`${api}/api/rule/${rules[0].id}`, {
    data: {
      type: 'MaxPosition',
      symbol: null,
      groupKind: null,
      groupValue: null,
      threshold: 1,
      enabled: true,
    },
  })
  expect(update.ok()).toBe(true)

  await expect(page.getByTestId('violation-item')).toHaveCount(3)
  await expect(page.getByTestId('violation-badge')).toHaveText('3')

  const clear = await request.put(`${api}/api/rule/${rules[0].id}`, {
    data: {
      type: 'MaxPosition',
      symbol: null,
      groupKind: null,
      groupValue: null,
      threshold: 100,
      enabled: true,
    },
  })
  expect(clear.ok()).toBe(true)
  await expect(page.getByTestId('no-violations')).toBeVisible()
})

test('a rule that cannot be checked says so instead of looking fine', async ({ page, request }) => {
  const created = await request.post(`${api}/api/rule`, {
    data: {
      type: 'MaxGroup',
      symbol: null,
      groupKind: 'Sector',
      groupValue: 'Nonexistent',
      threshold: 10,
      enabled: true,
    },
  })
  expect(created.status()).toBe(201)

  await page.goto('/rule')
  await expect(page.getByTestId('rule-status').filter({ hasText: 'לא נבדק' })).toContainText(
    'לא נמצאו פוזיציות בקבוצה',
  )
  await page.goto('/portfolio')
  await expect(page.getByTestId('not-checked-note')).toContainText('1 כללים לא נבדקו')
})

test('a rule about a US stock without a price is not checked, not fine', async ({
  page,
  request,
}) => {
  const created = await request.post(`${api}/api/rule`, {
    data: {
      type: 'DailyChange',
      symbol: 'AAPL',
      groupKind: null,
      groupValue: null,
      threshold: 5,
      enabled: true,
    },
  })
  expect(created.status()).toBe(201)

  await page.goto('/rule')
  await expect(
    page.getByTestId('rule-item').filter({ hasText: 'AAPL' }).getByTestId('rule-status'),
  ).toContainText('לא נבדק: אין מחיר לפוזיציה')
})

test('a threshold of zero is rejected in the form and nothing is saved', async ({
  page,
  request,
}) => {
  const before = ((await (await request.get(`${api}/api/rule`)).json()) as unknown[]).length
  await page.goto('/rule')
  await page.getByTestId('add-rule').click()
  await page.getByTestId('rule-threshold').fill('0')
  await page.getByTestId('save-rule').click()

  await expect(page.getByTestId('rule-form')).toBeVisible()
  await expect(page.getByTestId('rule-form')).toContainText('יש להזין אחוז בין 0 ל-100')
  const after = ((await (await request.get(`${api}/api/rule`)).json()) as unknown[]).length
  expect(after).toBe(before)
})

test('a group rule offers the sector names from the portfolio', async ({ page }) => {
  await page.goto('/rule')
  await page.getByTestId('add-rule').click()
  await page.getByTestId('rule-type').click()
  await page.getByRole('option', { name: 'מקסימום בקבוצה' }).click()
  await page.getByTestId('rule-group-value').click()

  await expect(page.getByRole('option', { name: 'בריאות' })).toBeVisible()
  await expect(page.getByRole('option', { name: 'טכנולוגיה' })).toBeVisible()
  await expect(page.getByRole('option', { name: 'אחר...' })).toBeVisible()
})

test('a rule can be switched off and shows as off', async ({ page }) => {
  await page.goto('/rule')
  const item = page.getByTestId('rule-item').filter({ hasText: 'AAPL' })
  await item.getByTestId('rule-toggle').getByRole('switch').click()

  await expect(item.getByTestId('rule-status')).toHaveText('כבוי')
})

test('deleting asks first and then removes the rule', async ({ page }) => {
  await page.goto('/rule')
  await expect(page.getByTestId('rule-item').first()).toBeVisible()
  const before = await page.getByTestId('rule-item').count()
  await page.getByTestId('delete-rule').last().click()
  await expect(page.getByTestId('rule-list')).toContainText('למחוק את הכלל?')
  await expect(page.getByTestId('rule-item')).toHaveCount(before)

  await page.getByTestId('confirm-delete').click()
  await expect(page.getByTestId('rule-item')).toHaveCount(before - 1)
})

test.describe('on a phone', () => {
  test.use({ viewport: { width: 360, height: 740 } })

  test('the rules screen and its form have no horizontal overflow', async ({ page }) => {
    await page.goto('/rule')
    await expect(page.getByTestId('add-rule')).toBeVisible()
    await page.getByTestId('add-rule').click()
    await expect(page.getByTestId('rule-form')).toBeVisible()
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    )
    expect(overflow).toBe(false)
  })

  test('the violations panel fits the portfolio screen', async ({ page, request }) => {
    const rules = (await (await request.get(`${api}/api/rule`)).json()) as {
      id: number
      type: string
    }[]
    const first = rules.find((r) => r.type === 'MaxPosition')!
    await request.put(`${api}/api/rule/${first.id}`, {
      data: {
        type: 'MaxPosition',
        symbol: null,
        groupKind: null,
        groupValue: null,
        threshold: 1,
        enabled: true,
      },
    })

    await page.goto('/portfolio')
    await expect(page.getByTestId('violation-item')).toHaveCount(3)
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    )
    expect(overflow).toBe(false)
  })
})
