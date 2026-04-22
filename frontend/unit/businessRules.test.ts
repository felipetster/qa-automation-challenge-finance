import { describe, it, expect } from 'vitest'

/**
 * Testes unitários para lógica de validação de negócio no frontend.
 *
 * O frontend deve espelhar as mesmas regras do backend para dar feedback
 * imediato ao usuário antes de fazer a requisição.
 *
 * Estas funções refletem o que deve existir em @/lib/schemas ou @/lib/validators.
 */

// ─── Lógica de domínio esperada ──────────────────────────────────────────────

type Finalidade = 'Receita' | 'Despesa' | 'Ambas'
type TipoTransacao = 'Receita' | 'Despesa'

function calcularIdade(dataNascimento: string): number {
  const nascimento = new Date(dataNascimento)
  const hoje = new Date()
  let idade = hoje.getFullYear() - nascimento.getFullYear()
  const mes = hoje.getMonth() - nascimento.getMonth()
  if (mes < 0 || (mes === 0 && hoje.getDate() < nascimento.getDate())) {
    idade--
  }
  return idade
}

function isMenorDeIdade(dataNascimento: string): boolean {
  return calcularIdade(dataNascimento) < 18
}

function categoriaEhCompativel(finalidade: Finalidade, tipo: TipoTransacao): boolean {
  if (finalidade === 'Ambas') return true
  return finalidade === tipo
}

function validarTransacao(params: {
  dataNascimentoPessoa: string
  finalidadeCategoria: Finalidade
  tipoTransacao: TipoTransacao
}): { valido: boolean; erro?: string } {
  const { dataNascimentoPessoa, finalidadeCategoria, tipoTransacao } = params

  if (tipoTransacao === 'Receita' && isMenorDeIdade(dataNascimentoPessoa)) {
    return { valido: false, erro: 'Menor de idade não pode ter receitas' }
  }

  if (!categoriaEhCompativel(finalidadeCategoria, tipoTransacao)) {
    return {
      valido: false,
      erro: `Categoria de ${finalidadeCategoria.toLowerCase()} não pode ser usada em ${tipoTransacao.toLowerCase()}`,
    }
  }

  return { valido: true }
}

// ─── Testes: Cálculo de idade ─────────────────────────────────────────────────

describe('calcularIdade', () => {
  it('calcula 30 anos corretamente', () => {
    const trinta = new Date()
    trinta.setFullYear(trinta.getFullYear() - 30)
    expect(calcularIdade(trinta.toISOString())).toBe(30)
  })

  it('18 anos exatos deve retornar 18', () => {
    const dezoito = new Date()
    dezoito.setFullYear(dezoito.getFullYear() - 18)
    expect(calcularIdade(dezoito.toISOString())).toBe(18)
  })

  it('17 anos e 364 dias ainda é 17', () => {
    const quaseDezoito = new Date()
    quaseDezoito.setFullYear(quaseDezoito.getFullYear() - 18)
    quaseDezoito.setDate(quaseDezoito.getDate() + 1)
    expect(calcularIdade(quaseDezoito.toISOString())).toBe(17)
  })
})

// ─── Testes: isMenorDeIdade ───────────────────────────────────────────────────

describe('isMenorDeIdade', () => {
  it('retorna true para pessoa com 15 anos', () => {
    const quinze = new Date()
    quinze.setFullYear(quinze.getFullYear() - 15)
    expect(isMenorDeIdade(quinze.toISOString())).toBe(true)
  })

  it('retorna false para pessoa com 18 anos exatos', () => {
    const dezoito = new Date()
    dezoito.setFullYear(dezoito.getFullYear() - 18)
    expect(isMenorDeIdade(dezoito.toISOString())).toBe(false)
  })

  it('retorna false para adulto com 30 anos', () => {
    const trinta = new Date()
    trinta.setFullYear(trinta.getFullYear() - 30)
    expect(isMenorDeIdade(trinta.toISOString())).toBe(false)
  })
})

// ─── Testes: categoriaEhCompativel ───────────────────────────────────────────

describe('categoriaEhCompativel', () => {
  it('Receita × Receita → compatível', () => {
    expect(categoriaEhCompativel('Receita', 'Receita')).toBe(true)
  })

  it('Receita × Despesa → incompatível', () => {
    expect(categoriaEhCompativel('Receita', 'Despesa')).toBe(false)
  })

  it('Despesa × Despesa → compatível', () => {
    expect(categoriaEhCompativel('Despesa', 'Despesa')).toBe(true)
  })

  it('Despesa × Receita → incompatível', () => {
    expect(categoriaEhCompativel('Despesa', 'Receita')).toBe(false)
  })

  it('Ambas × Receita → compatível', () => {
    expect(categoriaEhCompativel('Ambas', 'Receita')).toBe(true)
  })

  it('Ambas × Despesa → compatível', () => {
    expect(categoriaEhCompativel('Ambas', 'Despesa')).toBe(true)
  })
})

// ─── Testes: validarTransacao (regras combinadas) ─────────────────────────────

describe('validarTransacao', () => {
  const adulto = new Date()
  adulto.setFullYear(adulto.getFullYear() - 30)
  const adultoISO = adulto.toISOString()

  const menor = new Date()
  menor.setFullYear(menor.getFullYear() - 15)
  const menorISO = menor.toISOString()

  it('adulto com categoria de Receita e tipo Receita → válido', () => {
    const result = validarTransacao({
      dataNascimentoPessoa: adultoISO,
      finalidadeCategoria: 'Receita',
      tipoTransacao: 'Receita',
    })
    expect(result.valido).toBe(true)
  })

  it('menor de idade com tipo Receita → inválido', () => {
    const result = validarTransacao({
      dataNascimentoPessoa: menorISO,
      finalidadeCategoria: 'Receita',
      tipoTransacao: 'Receita',
    })
    expect(result.valido).toBe(false)
    expect(result.erro).toContain('Menor de idade')
  })

  it('menor de idade com tipo Despesa → válido', () => {
    const result = validarTransacao({
      dataNascimentoPessoa: menorISO,
      finalidadeCategoria: 'Despesa',
      tipoTransacao: 'Despesa',
    })
    expect(result.valido).toBe(true)
  })

  it('adulto com categoria Despesa e tipo Receita → inválido', () => {
    const result = validarTransacao({
      dataNascimentoPessoa: adultoISO,
      finalidadeCategoria: 'Despesa',
      tipoTransacao: 'Receita',
    })
    expect(result.valido).toBe(false)
    expect(result.erro).toContain('Categoria')
  })

  it('adulto com categoria Ambas e tipo Receita → válido', () => {
    const result = validarTransacao({
      dataNascimentoPessoa: adultoISO,
      finalidadeCategoria: 'Ambas',
      tipoTransacao: 'Receita',
    })
    expect(result.valido).toBe(true)
  })
})
