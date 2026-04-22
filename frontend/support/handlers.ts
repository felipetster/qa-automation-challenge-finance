import { http, HttpResponse } from 'msw'

const BASE = 'http://localhost:3000/api'

// Dados de exemplo reutilizados nos mocks
export const mockPessoas = [
  {
    id: 'aaaaaaaa-0000-0000-0000-000000000001',
    nome: 'João Adulto',
    dataNascimento: '1990-01-01',
  },
  {
    id: 'bbbbbbbb-0000-0000-0000-000000000002',
    nome: 'Pedro Menor',
    dataNascimento: new Date(Date.now() - 15 * 365.25 * 24 * 3600 * 1000)
      .toISOString()
      .split('T')[0],
  },
]

export const mockCategorias = [
  { id: 'cccccccc-0000-0000-0000-000000000001', nome: 'Salário', finalidade: 'Receita' },
  { id: 'dddddddd-0000-0000-0000-000000000001', nome: 'Alimentação', finalidade: 'Despesa' },
  { id: 'eeeeeeee-0000-0000-0000-000000000001', nome: 'Transferência', finalidade: 'Ambas' },
]

export const handlers = [
  // Pessoas
  http.get(`${BASE}/pessoas`, () =>
    HttpResponse.json({ items: mockPessoas, total: mockPessoas.length, page: 1, pageSize: 10 }),
  ),
  http.get(`${BASE}/pessoas/:id`, ({ params }) => {
    const pessoa = mockPessoas.find(p => p.id === params.id)
    return pessoa
      ? HttpResponse.json(pessoa)
      : new HttpResponse(null, { status: 404 })
  }),
  http.post(`${BASE}/pessoas`, async ({ request }) => {
    const body = await request.json() as any
    const nova = { id: crypto.randomUUID(), ...body }
    return HttpResponse.json(nova, { status: 201 })
  }),
  http.delete(`${BASE}/pessoas/:id`, () => new HttpResponse(null, { status: 204 })),

  // Categorias
  http.get(`${BASE}/categorias`, () =>
    HttpResponse.json({ items: mockCategorias, total: mockCategorias.length, page: 1, pageSize: 10 }),
  ),
  http.post(`${BASE}/categorias`, async ({ request }) => {
    const body = await request.json() as any
    return HttpResponse.json({ id: crypto.randomUUID(), ...body }, { status: 201 })
  }),

  // Transações
  http.get(`${BASE}/transacoes`, () =>
    HttpResponse.json({ items: [], total: 0, page: 1, pageSize: 10 }),
  ),
  http.post(`${BASE}/transacoes`, async ({ request }) => {
    const body = await request.json() as any

    // Simula regra de negócio: menor não pode ter receita
    const pessoa = mockPessoas.find(p => p.id === body.pessoaId)
    if (pessoa && body.tipo === 'Receita') {
      const nascimento = new Date(pessoa.dataNascimento)
      const idade = (Date.now() - nascimento.getTime()) / (365.25 * 24 * 3600 * 1000)
      if (idade < 18) {
        return HttpResponse.json(
          { error: 'Menor de idade não pode ter receitas' },
          { status: 422 },
        )
      }
    }

    return HttpResponse.json({ id: crypto.randomUUID(), ...body }, { status: 201 })
  }),

  // Totais
  http.get(`${BASE}/totais/por-pessoa`, () =>
    HttpResponse.json([{ pessoaId: mockPessoas[0].id, nome: 'João Adulto', saldo: 1500, receitas: 3000, despesas: 1500 }]),
  ),
  http.get(`${BASE}/totais/por-categoria`, () =>
    HttpResponse.json([]),
  ),
]
