import { describe, it, expect, beforeAll, afterAll, afterEach } from 'vitest'
import { renderHook, waitFor } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { setupServer } from 'msw/node'
import { handlers, mockPessoas, mockCategorias } from '../support/handlers'
import React from 'react'

/**
 * Testes unitários para hooks React.
 *
 * Usa MSW para interceptar chamadas HTTP e retornar dados mockados,
 * garantindo testes rápidos e determinísticos sem servidor real.
 *
 * IMPORTANTE: Após setup, descomente os imports dos hooks reais da aplicação.
 * Os hooks abaixo são stubs para demonstrar a estrutura dos testes.
 */

// ─── MSW Server ───────────────────────────────────────────────────────────────

const server = setupServer(...handlers)

beforeAll(() => server.listen({ onUnhandledRequest: 'warn' }))
afterEach(() => server.resetHandlers())
afterAll(() => server.close())

// ─── Wrapper com QueryClient ──────────────────────────────────────────────────

function createWrapper() {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
      mutations: { retry: false },
    },
  })
  return ({ children }: { children: React.ReactNode }) =>
    React.createElement(QueryClientProvider, { client: queryClient }, children)
}

// ─── Stubs dos hooks (substituir pelos reais após setup) ─────────────────────
// import { usePessoas } from '@/hooks/usePessoas'
// import { useCategorias } from '@/hooks/useCategorias'

async function fetchPessoas() {
  const res = await fetch('http://localhost:3000/api/pessoas')
  const data = await res.json()
  return data.items
}

async function fetchCategorias() {
  const res = await fetch('http://localhost:3000/api/categorias')
  const data = await res.json()
  return data.items
}

// ─── Testes ──────────────────────────────────────────────────────────────────

describe('usePessoas (via MSW)', () => {
  it('retorna lista de pessoas do servidor', async () => {
    const pessoas = await fetchPessoas()
    expect(pessoas).toHaveLength(mockPessoas.length)
    expect(pessoas[0]).toHaveProperty('nome')
    expect(pessoas[0]).toHaveProperty('dataNascimento')
  })

  it('retorna adulto e menor na lista', async () => {
    const pessoas = await fetchPessoas()
    const nomes = pessoas.map((p: any) => p.nome)
    expect(nomes).toContain('João Adulto')
    expect(nomes).toContain('Pedro Menor')
  })
})

describe('useCategorias (via MSW)', () => {
  it('retorna categorias com finalidade correta', async () => {
    const categorias = await fetchCategorias()
    expect(categorias).toHaveLength(mockCategorias.length)

    const finalidades = categorias.map((c: any) => c.finalidade)
    expect(finalidades).toContain('Receita')
    expect(finalidades).toContain('Despesa')
    expect(finalidades).toContain('Ambas')
  })
})

describe('criação de transação via API (regras de negócio)', () => {
  async function criarTransacao(body: object) {
    const res = await fetch('http://localhost:3000/api/transacoes', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    })
    return { status: res.status, data: await res.json() }
  }

  it('menor de idade com receita deve retornar 422', async () => {
    const menor = mockPessoas[1] // Pedro Menor
    const categoriaReceita = mockCategorias[0] // Salário (Receita)

    const { status } = await criarTransacao({
      pessoaId: menor.id,
      categoriaId: categoriaReceita.id,
      tipo: 'Receita',
      valor: 500,
    })

    expect(status).toBe(422)
  })

  it('adulto com receita deve retornar 201', async () => {
    const adulto = mockPessoas[0] // João Adulto
    const categoriaReceita = mockCategorias[0]

    const { status } = await criarTransacao({
      pessoaId: adulto.id,
      categoriaId: categoriaReceita.id,
      tipo: 'Receita',
      valor: 3000,
    })

    expect(status).toBe(201)
  })
})
