import { defineConfig, devices } from '@playwright/test';

/**
 * Testes E2E: precisam do backend rodando (docker compose up) e do frontend em http://localhost:5173
 * Rode com npm run e2e
 */
export default defineConfig({
    testDir: './e2e',
    timeout: 60_000,
    retries: process.env.CI ? 2 : 0,
    reporter: [['html', { open: 'never' }]],
    use: {
        baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5173',
        trace: 'retain-on-failure',
        screenshot: 'only-on-failure',
    },
    projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
    webServer: process.env.E2E_BASE_URL
        ? undefined
        : { command: 'npm run dev', url: 'http://localhost:5173', reuseExistingServer: true },
});