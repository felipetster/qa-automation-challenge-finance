import { test, expect } from '@playwright/test'

/**
 * Smoke tests: validam que a aplicação carrega e as rotas principais existem.
 * São os primeiros a rodar no CI — se quebrarem, os demais não fazem sentido.
 */

test.describe('Smoke Tests - Navegação principal', () => {
  test('home deve carregar sem erros', async ({ page }) => {
    await page.goto('/')
    await expect(page).not.toHaveTitle(/erro|error|not found/i)
    await expect(page.locator('body')).not.toBeEmpty()
  })

  test('página de pessoas deve carregar', async ({ page }) => {
    await page.goto('/pessoas')
    await page.waitForLoadState('networkidle')
    // Verifica que não há erro 404 ou tela em branco
    await expect(page.locator('body')).not.toContainText(/cannot get|not found|404/i)
  })

  test('página de categorias deve carregar', async ({ page }) => {
    await page.goto('/categorias')
    await page.waitForLoadState('networkidle')
    await expect(page.locator('body')).not.toContainText(/cannot get|not found|404/i)
  })

  test('página de transações deve carregar', async ({ page }) => {
    await page.goto('/transacoes')
    await page.waitForLoadState('networkidle')
    await expect(page.locator('body')).not.toContainText(/cannot get|not found|404/i)
  })

  test('página de totais deve carregar', async ({ page }) => {
    await page.goto('/totais')
    await page.waitForLoadState('networkidle')
    await expect(page.locator('body')).not.toContainText(/cannot get|not found|404/i)
  })

  test('sidebar deve exibir links de navegação', async ({ page }) => {
    await page.goto('/')
    await page.waitForLoadState('networkidle')

    // Verifica presença dos links principais
    const nav = page.getByRole('navigation').or(page.locator('aside, nav'))
    await expect(nav).toBeVisible({ timeout: 8000 })
  })

  test('não deve exibir erros de console críticos', async ({ page }) => {
    const errors: string[] = []
    page.on('console', msg => {
      if (msg.type() === 'error') errors.push(msg.text())
    })

    await page.goto('/')
    await page.waitForLoadState('networkidle')

    // Filtra erros conhecidos de rede (API offline em dev)
    const criticos = errors.filter(
      e =>
        !e.includes('Failed to fetch') &&
        !e.includes('net::ERR') &&
        !e.includes('favicon'),
    )

    expect(criticos).toHaveLength(0)
  })
})
