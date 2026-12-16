import fs from 'node:fs'
import path from 'node:path'
import { expect, test, type APIRequestContext } from '@playwright/test'

// Runs against the throwaway E2E database with the stub provider (no Finnhub key): TASE positions get
// demo prices, US positions have no provider and show "אין מחיר". The E2E API polls every 2 seconds.
test.describe.configure({ mode: 'serial' })
test.use({ viewport: { width: 1280, height: 800 } })

const positionsFile = path.resolve(
  '..',
  'backend',
  'StockDesk.Tests',
  'Samples',
  'generic-positions.csv',
)

async function importPositions(request: APIRequestContext) {
  const response = await request.post('http://localhost:5080/api/import', {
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

test.beforeAll(async ({ request }) => {
  await importPositions(request)
})

test('the quote endpoint serves demo TASE quotes in ILS, never in agorot', async ({ request }) => {
  await expect
    .poll(
      async () =>
        ((await (await request.get('http://localhost:5080/api/quote')).json()) as unknown[]).length,
    )
    .toBe(3)

  const quotes = (await (await request.get('http://localhost:5080/api/quote')).json()) as {
    symbol: string
    market: string
    price: number
    currency: string
    isStub: boolean
  }[]
  expect(quotes.map((q) => q.symbol).sort()).toEqual(['ESLT', 'NICE', 'TEVA'])
  for (const q of quotes) {
    expect(q.market).toBe('Tase')
    expect(q.currency).toBe('Ils')
    expect(q.isStub).toBe(true)
    expect(q.price).toBeGreaterThan(10)
    expect(q.price).toBeLessThan(1000)
  }
})

test('the portfolio shows demo prices, a total value and the price age', async ({ page }) => {
  await page.goto('/portfolio')
  await expect(page.getByTestId('total-value')).toContainText('₪')
  await expect(page.getByTestId('day-pnl')).toContainText('₪')
  await expect(page.getByTestId('quote-age')).toContainText('מעוכבים עד 15 דקות')
  await expect(page.getByTestId('stub-notice')).toContainText('נתוני הדגמה')
  await expect(page.locator('[data-testid="demo-label"]:visible')).toHaveCount(3)
})

test('positions without a provider say "אין מחיר" and are left out of the total', async ({
  page,
}) => {
  await page.goto('/portfolio')
  await expect(page.getByTestId('missing-prices')).toContainText('3 פוזיציות ללא מחיר')
  await expect(page.getByTestId('positions-panel')).toContainText('אין מחיר')
  await expect(page.getByTestId('fx-missing')).toHaveCount(0)
})

test('exposure percentages are filled and add up to 100 per table', async ({ page }) => {
  await page.goto('/portfolio')
  await expect(page.getByTestId('exposure-item').first()).toBeVisible()
  const panels = page.locator('mat-expansion-panel').filter({ hasText: 'חשיפה לפי מניה' })
  const percents = await panels
    .locator('[data-testid="exposure-item"] span:last-child')
    .allTextContents()
  const sum = percents.map((t) => parseFloat(t)).reduce((a, b) => a + b, 0)
  expect(sum).toBeGreaterThan(99.9)
  expect(sum).toBeLessThan(100.1)
})

test('a price changes on screen without reload', async ({ page }) => {
  await page.goto('/portfolio')
  const price = page
    .locator('[data-testid="position-row"]:visible', { hasText: 'TEVA' })
    .getByTestId('price')
  await expect(price).toContainText('₪')
  const first = (await price.textContent()) ?? ''
  await expect
    .poll(async () => (await price.textContent()) ?? '', { timeout: 40_000 })
    .not.toBe(first)
})

test.describe('on a phone', () => {
  test.use({ viewport: { width: 360, height: 740 } })

  test('cards show prices and the demo label with no horizontal overflow', async ({ page }) => {
    await page.goto('/portfolio')
    const card = page.locator('[data-testid="position-card"]:visible', { hasText: 'TEVA' })
    await expect(card.getByTestId('price')).toContainText('₪')
    await expect(card).toContainText('הדגמה')
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    )
    expect(overflow).toBe(false)
  })
})
