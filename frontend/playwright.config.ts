import { defineConfig, devices } from '@playwright/test'

/**
 * Configuração do Playwright para testes E2E.
 *
 * Por padrão, espera a aplicação rodando em http://localhost:5173 (Vite dev server).
 * Configure BASE_URL via variável de ambiente para apontar para outro ambiente:
 *   BASE_URL=http://localhost:4173 npx playwright test
 */
export default defineConfig({
  testDir: './e2e',
  fullyParallel: false, // serial para manter estado do banco previsível
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  workers: 1,
  reporter: [
    ['list'],
    ['html', { outputFolder: 'playwright-report', open: 'never' }],
  ],

  use: {
    baseURL: process.env.BASE_URL ?? 'http://localhost:5173',
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
  },

  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
  ],

  // Sobe a aplicação automaticamente no CI se o comando for fornecido.
  // Em desenvolvimento, rode a aplicação manualmente antes de executar os testes.
  // webServer: {
  //   command: 'cd ../app/web && npm run dev',
  //   url: 'http://localhost:5173',
  //   reuseExistingServer: !process.env.CI,
  // },
})
