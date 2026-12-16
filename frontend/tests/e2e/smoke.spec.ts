import { expect, test } from '@playwright/test'

const screens = [
  { path: '/portfolio', title: 'תיק' },
  { path: '/watch', title: 'רשימת מעקב' },
  { path: '/rule', title: 'חוקים' },
  { path: '/trade', title: 'יומן מסחר' },
  { path: '/import', title: 'ייבוא' },
]

for (const viewport of [
  { name: 'mobile', width: 360, height: 740 },
  { name: 'desktop', width: 1280, height: 800 },
]) {
  test.describe(viewport.name, () => {
    test.use({ viewport: { width: viewport.width, height: viewport.height } })

    test('is Hebrew RTL and has no horizontal overflow', async ({ page }) => {
      await page.goto('/')
      await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')
      await expect(page.locator('html')).toHaveAttribute('lang', 'he')
      const overflow = await page.evaluate(
        () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
      )
      expect(overflow).toBe(false)
    })

    test('reaches all five screens from the navigation', async ({ page }) => {
      await page.goto('/')
      for (const screen of screens) {
        await page
          .getByRole('navigation')
          .getByRole('link', { name: screen.title, exact: true })
          .click()
        await expect(page).toHaveURL(new RegExp(`${screen.path}$`))
        await expect(page.getByRole('heading', { level: 1, name: screen.title })).toBeVisible()
      }
    })

    test('portfolio shows the empty summary from the real API and a live connection', async ({
      page,
    }) => {
      await page.goto('/portfolio')
      await expect(page.getByTestId('position-count')).toHaveText('0')
      await expect(page.getByTestId('empty-state')).toContainText('אין עדיין פוזיציות')
      await expect(page.locator('mat-expansion-panel')).toHaveCount(4)
      await expect(page.getByTestId('live-status')).toHaveAttribute('data-state', 'connected', {
        timeout: 15_000,
      })
    })
  })
}
