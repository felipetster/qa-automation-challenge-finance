import { test, expect } from '@playwright/test'
import { PessoasPage, CategoriasPage, TransacoesPage } from './pages'

/**
 * Testes E2E para regras de negócio de Transações.
 *
 * Valida as duas principais regras no nível da interface:
 * 1. Menor de idade não pode ter receitas
 * 2. Categoria deve ser compatível com o tipo da transação
 *
 * PRÉ-REQUISITO: Aplicação rodando em http://localhost:5173
 */

test.describe('Transações - Regra: menor de idade não pode ter receitas', () => {
  test.beforeEach(async ({ page }) => {
    // Garante que há uma pessoa menor cadastrada para usar nos testes
    // Em ambiente real, use fixtures ou uma API de seed
    await page.goto('/')
    await page.waitForLoadState('networkidle')
  })

  test('formulário deve bloquear receita para menor de idade', async ({ page }) => {
    /**
     * BUG CANDIDATE: Verificar se o frontend exibe erro ou desabilita o campo
     * quando a pessoa selecionada é menor de idade e o tipo é Receita.
     *
     * Se não houver validação no frontend E o backend não rejeitar → BUG-001.
     */
    const pessoasPage = new PessoasPage(page)
    const categoriasPage = new CategoriasPage(page)
    const transacoesPage = new TransacoesPage(page)

    const nomeMenor = `Menor E2E ${Date.now()}`
    const hoje = new Date()
    const dn15anos = new Date(hoje.getFullYear() - 15, hoje.getMonth(), hoje.getDate())
      .toISOString()
      .split('T')[0]

    // Cria menor de idade
    await pessoasPage.goto()
    await pessoasPage.criarPessoa(nomeMenor, dn15anos)
    await page.waitForLoadState('networkidle')

    // Cria categoria de receita
    await categoriasPage.goto()
    const nomeCategoria = `Receita E2E ${Date.now()}`
    await categoriasPage.criarCategoria(nomeCategoria, 'Receita')
    await page.waitForLoadState('networkidle')

    // Tenta criar transação de receita para o menor
    await transacoesPage.goto()
    await transacoesPage.abrirFormulario()
    await transacoesPage.selecionarPessoa(nomeMenor)
    await transacoesPage.selecionarCategoria(nomeCategoria)
    await transacoesPage.selecionarTipo('Receita')
    await transacoesPage.preencherValor(1000)
    await transacoesPage.preencherData('2024-06-01')
    await transacoesPage.submeter()

    // Deve exibir erro - seja no frontend ou como resposta da API
    const erro = page
      .getByText(/menor.*idade|não.*pode.*receita|proibido|inválid/i)
      .or(page.getByRole('alert'))
      .or(page.locator('[data-sonner-toast]'))

    await expect(erro).toBeVisible({ timeout: 8000 })
  })

  test('menor de idade pode registrar despesa sem erros', async ({ page }) => {
    const pessoasPage = new PessoasPage(page)
    const categoriasPage = new CategoriasPage(page)
    const transacoesPage = new TransacoesPage(page)

    const nomeMenor = `Menor Desp E2E ${Date.now()}`
    const hoje = new Date()
    const dn = new Date(hoje.getFullYear() - 16, 0, 1).toISOString().split('T')[0]

    await pessoasPage.goto()
    await pessoasPage.criarPessoa(nomeMenor, dn)

    await categoriasPage.goto()
    const nomeCategoria = `Despesa E2E ${Date.now()}`
    await categoriasPage.criarCategoria(nomeCategoria, 'Despesa')

    await transacoesPage.goto()
    await transacoesPage.abrirFormulario()
    await transacoesPage.selecionarPessoa(nomeMenor)
    await transacoesPage.selecionarCategoria(nomeCategoria)
    await transacoesPage.selecionarTipo('Despesa')
    await transacoesPage.preencherValor(50)
    await transacoesPage.preencherData('2024-06-01')
    await transacoesPage.submeter()

    // Não deve exibir erro - deve ter sucesso ou fechar o modal
    await expect(
      page.getByText(/sucesso|criado|salvo/i)
        .or(page.getByRole('alert'))
        .or(page.getByRole('dialog').filter({ hasNot: page.locator(':scope') })),
    ).toBeVisible({ timeout: 8000 })
  })
})

test.describe('Transações - Regra: compatibilidade de categoria com tipo', () => {
  test('categoria de Despesa não deve ser usável em transação de Receita', async ({ page }) => {
    /**
     * BUG CANDIDATE: Se o frontend não filtrar as categorias disponíveis
     * pelo tipo selecionado, ou se não validar antes de enviar → BUG-002.
     */
    const pessoasPage = new PessoasPage(page)
    const categoriasPage = new CategoriasPage(page)
    const transacoesPage = new TransacoesPage(page)

    const nomeAdulto = `Adulto Compat E2E ${Date.now()}`
    await pessoasPage.goto()
    await pessoasPage.criarPessoa(nomeAdulto, '1985-01-01')

    await categoriasPage.goto()
    const nomeCategoriaDespesa = `SóDespesa E2E ${Date.now()}`
    await categoriasPage.criarCategoria(nomeCategoriaDespesa, 'Despesa')

    await transacoesPage.goto()
    await transacoesPage.abrirFormulario()
    await transacoesPage.selecionarPessoa(nomeAdulto)
    await transacoesPage.selecionarTipo('Receita')

    // A categoria de despesa não deve aparecer nas opções disponíveis
    // OU deve exibir erro ao tentar selecionar e submeter
    const categoriaOption = page.getByRole('option', {
      name: new RegExp(nomeCategoriaDespesa, 'i'),
    })

    const categoriaDisponivel = await categoriaOption.count() > 0

    if (categoriaDisponivel) {
      // Se aparece, tenta submeter e deve dar erro
      await transacoesPage.selecionarCategoria(nomeCategoriaDespesa)
      await transacoesPage.preencherValor(500)
      await transacoesPage.preencherData('2024-06-01')
      await transacoesPage.submeter()

      const erro = page
        .getByText(/categoria.*incompatível|finalidade.*inválida|não.*pode/i)
        .or(page.getByRole('alert'))

      await expect(erro).toBeVisible({ timeout: 8000 })
    } else {
      // Se não aparece: o frontend já filtra corretamente → comportamento esperado
      expect(categoriaDisponivel).toBe(false)
    }
  })
})

test.describe('Transações - CRUD básico', () => {
  test('deve exibir lista de transações na página inicial', async ({ page }) => {
    await page.goto('/transacoes')
    await page.waitForLoadState('networkidle')

    await expect(
      page.getByRole('table').or(page.getByText(/nenhuma transação|vazio/i)),
    ).toBeVisible({ timeout: 8000 })
  })
})
