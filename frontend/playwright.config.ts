import { defineConfig, devices } from '@playwright/test'

export default defineConfig({
  testDir: './tests/e2e',
  globalSetup: './tests/e2e/warm-up.ts',
  // The first request to a cold dev server compiles the app, which can take a while.
  timeout: 60_000,
  expect: { timeout: 15_000 },
  fullyParallel: true,
  reporter: 'list',
  use: { baseURL: 'http://localhost:4200', locale: 'he-IL' },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  // Starts both apps; reuses them when they are already running.
  webServer: [
    {
      command: 'dotnet run --project ../backend/StockDesk.Api',
      url: 'http://localhost:5080/api/health',
      reuseExistingServer: true,
      timeout: 120_000,
    },
    {
      command: 'npm start',
      url: 'http://localhost:4200',
      reuseExistingServer: true,
      timeout: 120_000,
    },
  ],
})
