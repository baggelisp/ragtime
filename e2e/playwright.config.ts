import { defineConfig, devices } from '@playwright/test'

const APP_URL = 'http://localhost:5173'
// A first run pulls SQL Server and the local models.
const STARTUP_TIMEOUT = 15 * 60_000
// A small model on a CI machine without a GPU needs a while to read five passages.
const TEST_TIMEOUT = 12 * 60_000

export default defineConfig({
    testDir: './tests',
    timeout: TEST_TIMEOUT,
    forbidOnly: Boolean(process.env.CI),
    reporter: process.env.CI
        ? [['github'], ['html', { open: 'never' }]]
        : 'list',
    use: {
        baseURL: APP_URL,
        // PLAYWRIGHT_CHANNEL=chrome uses the installed Chrome.
        channel: process.env.PLAYWRIGHT_CHANNEL,
        locale: 'en-GB',
        trace: 'retain-on-failure',
    },
    projects: [{ name: 'desktop', use: devices['Desktop Chrome'] }],
    webServer: {
        command: 'node start-app.mjs',
        url: `${APP_URL}/api/model`,
        timeout: STARTUP_TIMEOUT,
        reuseExistingServer: !process.env.CI,
        stdout: 'pipe',
        gracefulShutdown: { signal: 'SIGTERM', timeout: 15_000 },
    },
})
