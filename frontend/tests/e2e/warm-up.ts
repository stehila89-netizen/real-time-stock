import { chromium } from '@playwright/test'

// Runs once before the tests.
// 1. Safety guard: refuse to run unless the API on port 5080 is the E2E one (own database).
// 2. Warm-up: the Angular dev server compiles each lazy route on first request, so visit every
//    screen once with a long timeout and the tests never pay the cold-start cost.
export default async function warmUp(): Promise<void> {
  const response = await fetch('http://localhost:5080/api/health')
  const health = (await response.json()) as { environment?: string }
  if (health.environment !== 'E2E') {
    throw new Error(
      `Refusing to run e2e tests: the API on port 5080 reports environment "${health.environment}", ` +
        'not "E2E". Stop your dev API and run the tests again so they use the throwaway database.',
    )
  }

  const browser = await chromium.launch()
  const page = await browser.newPage()
  for (const path of ['/portfolio', '/watch', '/rule', '/trade', '/import']) {
    await page.goto(`http://localhost:4200${path}`, { timeout: 120_000 })
    await page.locator('main').waitFor({ timeout: 120_000 })
  }
  await browser.close()
}
