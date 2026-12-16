import path from 'node:path'
import { expect, test } from '@playwright/test'

// One serial flow against the throwaway E2E database: each step builds on the data of the previous one.
// The database is recreated every time the API starts, so the first test always sees an empty portfolio.
test.describe.configure({ mode: 'serial' })
test.use({ viewport: { width: 1280, height: 800 } })

const samples = path.resolve('..', 'backend', 'StockDesk.Tests', 'Samples')
const positionsFile = path.join(samples, 'generic-positions.csv')
const invalidFile = path.join(samples, 'generic-positions-invalid.csv')
const tradesFile = path.join(samples, 'generic-trades.csv')

test('starts with an empty portfolio', async ({ page }) => {
  await page.goto('/portfolio')
  await expect(page.getByTestId('position-count')).toHaveText('0')
  await expect(page.getByTestId('empty-state')).toContainText('אין עדיין פוזיציות')
  await expect(page.locator('mat-expansion-panel')).toHaveCount(5)
})

test('importing the positions sample shows the result', async ({ page }) => {
  await page.goto('/import')
  await expect(page.getByTestId('upload-button')).toHaveCount(0)
  await page.getByTestId('file-input').setInputFiles(positionsFile)
  await expect(page.getByTestId('selected-file')).toContainText('generic-positions.csv')
  await page.getByTestId('upload-button').click()
  await expect(page.getByTestId('import-result')).toContainText('יובאו 6 פוזיציות')
  await expect(page.getByTestId('import-failure')).toHaveCount(0)
})

test('the portfolio now lists the six positions', async ({ page }) => {
  await page.goto('/portfolio')
  await expect(page.getByTestId('position-count')).toHaveText('6')
  await expect(page.locator('[data-testid="position-row"]:visible')).toHaveCount(6)
  await expect(page.getByTestId('positions-panel')).toContainText('TEVA')
  await expect(page.getByTestId('positions-panel')).toContainText('מיטב')
  await expect(page.getByTestId('positions-panel')).toContainText('קולמקס')
  await expect(page.locator('mat-expansion-panel')).toHaveCount(6)
  await expect(page.getByTestId('empty-state')).toHaveCount(0)
})

test('importing the same file again keeps six positions', async ({ page }) => {
  await page.goto('/import')
  await page.getByTestId('file-input').setInputFiles(positionsFile)
  await page.getByTestId('upload-button').click()
  await expect(page.getByTestId('import-result')).toContainText('יובאו 6 פוזיציות')
  await page.goto('/portfolio')
  await expect(page.getByTestId('position-count')).toHaveText('6')
  await expect(page.locator('[data-testid="position-row"]:visible')).toHaveCount(6)
})

test('an invalid file shows every line error and changes nothing', async ({ page }) => {
  await page.goto('/import')
  await page.getByTestId('file-input').setInputFiles(invalidFile)
  await page.getByTestId('upload-button').click()
  await expect(page.getByTestId('import-failure')).toContainText('לא בוצע שינוי בנתונים')
  await expect(page.getByTestId('error-row')).toHaveCount(8)
  await expect(page.getByTestId('error-row').first()).toContainText('3')
  await expect(page.getByTestId('import-result')).toHaveCount(0)
  await page.goto('/portfolio')
  await expect(page.getByTestId('position-count')).toHaveText('6')
})

test('importing trades twice skips the ones already stored', async ({ page }) => {
  await page.goto('/import')
  await page.getByTestId('file-input').setInputFiles(tradesFile)
  await page.getByTestId('upload-button').click()
  await expect(page.getByTestId('import-result')).toContainText('יובאו 6 עסקאות')
  await page.getByTestId('file-input').setInputFiles(tradesFile)
  await page.getByTestId('upload-button').click()
  await expect(page.getByTestId('import-result')).toContainText('יובאו 0 עסקאות (6 כבר היו קיימות)')
  await page.goto('/portfolio')
  await expect(page.getByTestId('position-count')).toHaveText('6')
})

test.describe('on a phone', () => {
  test.use({ viewport: { width: 360, height: 740 } })

  test('positions are cards and nothing overflows horizontally', async ({ page }) => {
    await page.goto('/portfolio')
    await expect(page.locator('[data-testid="position-card"]:visible')).toHaveCount(6)
    await expect(page.locator('[data-testid="position-row"]:visible')).toHaveCount(0)
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    )
    expect(overflow).toBe(false)
  })
})

test('an open portfolio updates live when another tab imports', async ({ context }) => {
  const portfolio = await context.newPage()
  await portfolio.goto('/portfolio')
  await expect(portfolio.getByTestId('position-count')).toHaveText('6')
  await expect(portfolio.getByTestId('live-status')).toHaveAttribute('data-state', 'connected')

  const importer = await context.newPage()
  await importer.goto('/import')
  await importer.getByTestId('file-input').setInputFiles({
    name: 'meitav-only.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from(
      'broker,symbol,market,quantity,avg_buy_price,currency,sector,country\nMeitav,TEVA,Tase,7,50,Ils,,\n',
    ),
  })
  await importer.getByTestId('upload-button').click()
  await expect(importer.getByTestId('import-result')).toContainText('יובאו 1 פוזיציות')

  // Meitav is replaced by one position; Colmex keeps its three. No reload on the first page.
  await expect(portfolio.getByTestId('position-count')).toHaveText('4')
})
