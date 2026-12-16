import { chromium } from '@playwright/test'

// The Angular dev server compiles each lazy route on first request. Visit every screen once,
// with a long timeout, so the tests themselves never pay the cold-start cost.
export default async function warmUp(): Promise<void> {
  const browser = await chromium.launch()
  const page = await browser.newPage()
  for (const path of ['/portfolio', '/watch', '/rule', '/trade', '/import']) {
    await page.goto(`http://localhost:4200${path}`, { timeout: 120_000 })
    await page.locator('main').waitFor({ timeout: 120_000 })
  }
  await browser.close()
}
