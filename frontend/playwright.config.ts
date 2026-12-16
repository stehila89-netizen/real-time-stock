import { defineConfig, devices } from '@playwright/test'

export default defineConfig({
  testDir: './tests/e2e',
  globalSetup: './tests/e2e/warm-up.ts',
  // The first request to a cold dev server compiles the app, which can take a while.
  timeout: 60_000,
  expect: { timeout: 15_000 },
  // One shared database and some tests change it, so the suite runs one test at a time, in file order.
  fullyParallel: false,
  workers: 1,
  reporter: 'list',
  use: { baseURL: 'http://localhost:4200', locale: 'he-IL' },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      // The e2e API runs in the "E2E" environment on its own throwaway database (StockDesk_E2E),
      // so tests never touch real data. It is never reused: if something already listens on
      // port 5080 (your dev API), Playwright stops with an error. Stop the dev API first.
      command: 'dotnet run --project ../backend/StockDesk.Api --no-launch-profile',
      url: 'http://localhost:5080/api/health',
      reuseExistingServer: false,
      timeout: 180_000,
      env: { ASPNETCORE_ENVIRONMENT: 'E2E' },
    },
    {
      command: 'npm start',
      url: 'http://localhost:4200',
      reuseExistingServer: true,
      timeout: 120_000,
    },
  ],
})
