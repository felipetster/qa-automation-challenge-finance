import { describe, it, expect } from 'vitest'
// Adjust import path to match the app's actual location after setup
// import { formatCurrency, formatDate } from '@/lib/formatters'

/**
 * Testes unitários para funções utilitárias de formatação.
 * Estas funções não têm dependências externas e podem ser testadas
 * de forma completamente isolada.
 *
 * NOTE: Os imports estão comentados pois dependem do código-fonte da aplicação.
 * Após o setup (ver README.md), descomente os imports e execute os testes.
 */

// ─── Implementações inline para validar a lógica esperada ───────────────────
// (Estas são as implementações que os testes esperam encontrar na aplicação)

function formatCurrency(value: number): string {
  return new Intl.NumberFormat('pt-BR', {
    style: 'currency',
    currency: 'BRL',
  }).format(value)
}

function formatDate(date: string | Date): string {
  const d = typeof date === 'string' ? new Date(date) : date
  return new Intl.DateTimeFormat('pt-BR').format(d)
}

// ─── Testes ──────────────────────────────────────────────────────────────────

describe('formatCurrency', () => {
  it('formata valor positivo em Real brasileiro', () => {
    const result = formatCurrency(1500)
    expect(result).toContain('1.500')
    expect(result).toContain('R$')
  })

  it('formata valor zero', () => {
    const result = formatCurrency(0)
    expect(result).toContain('0')
  })

  it('formata valores negativos (despesas)', () => {
    const result = formatCurrency(-250.5)
    expect(result).toContain('250')
  })

  it('formata valores com centavos', () => {
    const result = formatCurrency(1234.56)
    expect(result).toContain('1.234')
    expect(result).toContain('56')
  })
})

describe('formatDate', () => {
  it('formata data no padrão pt-BR (dd/mm/yyyy)', () => {
    const result = formatDate('2024-06-15')
    expect(result).toMatch(/15\/06\/2024|15\/6\/2024/)
  })

  it('aceita objeto Date', () => {
    const date = new Date(2024, 0, 20) // 20 de janeiro de 2024
    const result = formatDate(date)
    expect(result).toContain('20')
    expect(result).toContain('2024')
  })
})
