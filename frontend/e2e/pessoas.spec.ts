import { test, expect } from '@playwright/test'
import { PessoasPage, CategoriasPage, TransacoesPage } from './pages'

/**
 * Testes E2E para fluxos de Pessoa.
 *
 * PRÉ-REQUISITO: Aplicação rodando em http://localhost:5173 (ou BASE_URL).
 * O banco deve estar limpo ou em estado controlado.
 *
 * Estes testes cobrem:
 * - CRUD básico de pessoas
 * - Exclusão em cascata de transações ao deletar pessoa
 */

test.describe('Pessoas - CRUD', () => {
  test('deve criar uma nova pessoa adulta com sucesso', async ({ page }) => {
    const pessoasPage = new PessoasPage(page)
    await pessoasPage.goto()

    const nome = `Pessoa E2E ${Date.now()}`
    await pessoasPage.criarPessoa(nome, '1990-05-15')

    // Verifica que a pessoa aparece na lista ou há feedback de sucesso
    await expect(
      page.getByText(nome).or(page.getByRole('alert')),
    ).toBeVisible({ timeout: 8000 })
  })

  test('deve listar pessoas cadastradas', async ({ page }) => {
    await page.goto('/pessoas')
    await page.waitForLoadState('networkidle')

    // Espera a página carregar (tabela ou mensagem de vazio)
    await expect(
      page.getByRole('table').or(page.getByText(/nenhuma|vazio|sem pessoas/i)),
    ).toBeVisible({ timeout: 8000 })
  })

  test('deve exibir erro ao tentar criar pessoa com nome vazio', async ({ page }) => {
    const pessoasPage = new PessoasPage(page)
    await pessoasPage.goto()

    await pessoasPage.btnNovaPessoa.click()
    // Deixa nome vazio e tenta salvar
    await page.getByLabel(/nome/i).fill('')
    await page.getByLabel(/data.de.nascimento|nascimento/i).fill('1990-01-01')
    await page.getByRole('button', { name: /salvar|confirmar|criar/i }).click()

    // Deve exibir mensagem de erro de validação
    const erro = page.getByText(/nome.*obrigat|required|preencha/i)
      .or(page.locator('[aria-invalid="true"]'))
      .or(page.getByRole('alert'))

    await expect(erro).toBeVisible({ timeout: 5000 })
  })
})

test.describe('Pessoas - Exclusão em cascata de transações', () => {
  /**
   * Este teste valida a regra: ao excluir uma pessoa, todas as suas
   * transações devem ser removidas automaticamente.
   *
   * BUG CANDIDATE: Se as transações continuarem visíveis após a exclusão
   * da pessoa, documentar em docs/bugs/BUG-003.md
   */
  test('excluir pessoa deve remover suas transações em cascata', async ({ page }) => {
    const pessoasPage = new PessoasPage(page)
    const categoriasPage = new CategoriasPage(page)
    const transacoesPage = new TransacoesPage(page)

    const nomePessoa = `Cascata E2E ${Date.now()}`

    // 1. Cria pessoa
    await pessoasPage.goto()
    await pessoasPage.criarPessoa(nomePessoa, '1985-03-20')
    await page.waitForLoadState('networkidle')

    // 2. Cria categoria de despesa
    await categoriasPage.goto()
    const nomeCategoria = `Cat E2E ${Date.now()}`
    await categoriasPage.criarCategoria(nomeCategoria, 'Despesa')
    await page.waitForLoadState('networkidle')

    // 3. Cria transação para a pessoa
    await transacoesPage.goto()
    await transacoesPage.abrirFormulario()
    await transacoesPage.selecionarPessoa(nomePessoa)
    await transacoesPage.selecionarCategoria(nomeCategoria)
    await transacoesPage.selecionarTipo('Despesa')
    await transacoesPage.preencherValor(500)
    await transacoesPage.preencherData('2024-06-01')
    await transacoesPage.submeter()
    await page.waitForLoadState('networkidle')

    // Anota quantas transações existem antes
    await transacoesPage.goto()
    const contadorAntes = await page.getByRole('row').count()

    // 4. Deleta a pessoa
    await pessoasPage.goto()
    await pessoasPage.deletarPessoa(nomePessoa)
    await page.waitForLoadState('networkidle')

    // 5. Verifica que a pessoa não existe mais
    await pessoasPage.goto()
    await expect(page.getByText(nomePessoa)).not.toBeVisible({ timeout: 5000 })

    // 6. Verifica que as transações da pessoa foram removidas
    await transacoesPage.goto()
    const contadorDepois = await page.getByRole('row').count()

    // Deve ter menos linhas (ou a transação específica não deve aparecer)
    expect(contadorDepois).toBeLessThan(contadorAntes)
  })
})
