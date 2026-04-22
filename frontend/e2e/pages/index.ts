import { Page, Locator, expect } from '@playwright/test'

/**
 * Page Objects para os testes E2E.
 * Encapsulam os seletores e ações das páginas, mantendo os testes
 * legíveis e desacoplados da implementação do DOM.
 */

export class BasePage {
  constructor(protected readonly page: Page) {}

  async waitForToast(texto?: string) {
    // Aguarda feedback visual após ações (toast, snackbar, alert)
    const toast = this.page.locator('[role="alert"], [data-sonner-toast], .toast').first()
    await expect(toast).toBeVisible({ timeout: 5000 })
    if (texto) {
      await expect(toast).toContainText(texto)
    }
    return toast
  }

  async confirmarDialog() {
    // Confirma diálogos de confirmação (ex: exclusão)
    const confirmBtn = this.page.getByRole('button', { name: /confirmar|sim|ok|deletar|excluir/i })
    if (await confirmBtn.isVisible()) {
      await confirmBtn.click()
    }
  }
}

// ─── Página de Pessoas ────────────────────────────────────────────────────────

export class PessoasPage extends BasePage {
  readonly url = '/pessoas'
  readonly btnNovaPessoa: Locator
  readonly inputNome: Locator
  readonly inputDataNascimento: Locator
  readonly btnSalvar: Locator
  readonly tabelaPessoas: Locator

  constructor(page: Page) {
    super(page)
    this.btnNovaPessoa = page.getByRole('button', { name: /nova pessoa|adicionar/i })
    this.inputNome = page.getByLabel(/nome/i)
    this.inputDataNascimento = page.getByLabel(/data.de.nascimento|nascimento/i)
    this.btnSalvar = page.getByRole('button', { name: /salvar|confirmar|criar/i })
    this.tabelaPessoas = page.getByRole('table')
  }

  async goto() {
    await this.page.goto(this.url)
    await this.page.waitForLoadState('networkidle')
  }

  async criarPessoa(nome: string, dataNascimento: string) {
    await this.btnNovaPessoa.click()
    await this.inputNome.fill(nome)
    await this.inputDataNascimento.fill(dataNascimento)
    await this.btnSalvar.click()
  }

  async deletarPessoa(nome: string) {
    const linha = this.page.getByRole('row', { name: new RegExp(nome, 'i') })
    const btnDeletar = linha.getByRole('button', { name: /excluir|deletar|remover/i })
    await btnDeletar.click()
    await this.confirmarDialog()
  }

  async pessoaEstaVisivel(nome: string) {
    return this.page.getByText(nome).isVisible()
  }
}

// ─── Página de Categorias ─────────────────────────────────────────────────────

export class CategoriasPage extends BasePage {
  readonly url = '/categorias'
  readonly btnNovaCategoria: Locator

  constructor(page: Page) {
    super(page)
    this.btnNovaCategoria = page.getByRole('button', { name: /nova categoria|adicionar/i })
  }

  async goto() {
    await this.page.goto(this.url)
    await this.page.waitForLoadState('networkidle')
  }

  async criarCategoria(nome: string, finalidade: 'Receita' | 'Despesa' | 'Ambas') {
    await this.btnNovaCategoria.click()
    await this.page.getByLabel(/nome/i).fill(nome)
    await this.page.getByLabel(/finalidade/i).selectOption(finalidade)
    await this.page.getByRole('button', { name: /salvar|confirmar|criar/i }).click()
  }
}

// ─── Página de Transações ─────────────────────────────────────────────────────

export class TransacoesPage extends BasePage {
  readonly url = '/transacoes'
  readonly btnNovaTransacao: Locator

  constructor(page: Page) {
    super(page)
    this.btnNovaTransacao = page.getByRole('button', { name: /nova transação|adicionar/i })
  }

  async goto() {
    await this.page.goto(this.url)
    await this.page.waitForLoadState('networkidle')
  }

  async abrirFormulario() {
    await this.btnNovaTransacao.click()
  }

  async selecionarPessoa(nome: string) {
    const select = this.page.getByLabel(/pessoa/i)
    await select.selectOption({ label: nome })
  }

  async selecionarCategoria(nome: string) {
    const select = this.page.getByLabel(/categoria/i)
    await select.selectOption({ label: nome })
  }

  async selecionarTipo(tipo: 'Receita' | 'Despesa') {
    const select = this.page.getByLabel(/tipo/i)
    await select.selectOption(tipo)
  }

  async preencherValor(valor: number) {
    await this.page.getByLabel(/valor/i).fill(valor.toString())
  }

  async preencherData(data: string) {
    await this.page.getByLabel(/data/i).fill(data)
  }

  async submeter() {
    await this.page.getByRole('button', { name: /salvar|confirmar|criar/i }).click()
  }
}
