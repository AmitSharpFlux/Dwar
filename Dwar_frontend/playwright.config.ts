import { defineConfig, devices } from '@playwright/test'

/**
 * End-to-end tests against a running Dwar stack (frontend + gateway + APIs).
 *
 *   E2E_BASE_URL       frontend URL (default http://localhost:5173)
 *   E2E_EMAIL          admin account email (required)
 *   E2E_PASSWORD       admin account password (required)
 *   E2E_ALLOW_WRITES=1 also run tests that create/modify data (they only touch records prefixed "E2E")
 *
 * Point these at a dedicated test environment: write tests leave deactivated E2E records behind.
 */
export default defineConfig({
  testDir: './e2e',
  timeout: 60_000,
  expect: { timeout: 10_000 },
  fullyParallel: false,
  workers: 1,
  retries: process.env.CI ? 1 : 0,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5173',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    actionTimeout: 10_000,
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 } } }],
})
