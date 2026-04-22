# MinhasFinancas – Test Suite

Repositório de testes para o sistema **MinhasFinancas** (controle de gastos residenciais).  
Contém exclusivamente os testes — o código-fonte da aplicação não está incluído.

---

## Índice

- [Setup](#setup)
- [Como rodar cada tipo de teste](#como-rodar-cada-tipo-de-teste)
- [Estrutura da pirâmide](#estrutura-da-pirâmide)
- [Bugs encontrados](#bugs-encontrados)
- [Justificativa das escolhas](#justificativa-das-escolhas)

---

## Setup

### Pré-requisitos

| Ferramenta  | Versão mínima |
|-------------|---------------|
| .NET SDK    | 8.0           |
| Node.js     | 20 LTS        |
| npm         | 10+           |

### 1. Clone os dois repositórios lado a lado

```bash
# Código-fonte da aplicação
git clone <url-do-repositorio-da-aplicacao> app

# Este repositório de testes
git clone <url-deste-repositorio> tests
```

Estrutura esperada no seu workspace:

```
workspace/
├── app/          ← código-fonte da aplicação (não modificado)
│   ├── api/
│   └── web/
└── tests/        ← este repositório
    ├── backend/
    ├── frontend/
    └── docs/
```

### 2. Configurar referências do backend

Edite os arquivos `.csproj` para apontar para o código da aplicação:

**`backend/MinhasFinancas.Tests.Unit/MinhasFinancas.Tests.Unit.csproj`**
```xml
<ItemGroup>
  <ProjectReference Include="..\..\app\api\MinhasFinancas.Domain\MinhasFinancas.Domain.csproj" />
  <ProjectReference Include="..\..\app\api\MinhasFinancas.Application\MinhasFinancas.Application.csproj" />
</ItemGroup>
```

**`backend/MinhasFinancas.Tests.Integration/MinhasFinancas.Tests.Integration.csproj`**
```xml
<ItemGroup>
  <ProjectReference Include="..\..\app\api\MinhasFinancas.API\MinhasFinancas.API.csproj" />
  <ProjectReference Include="..\..\app\api\MinhasFinancas.Infrastructure\MinhasFinancas.Infrastructure.csproj" />
</ItemGroup>
```

### 3. Instalar dependências do frontend

```bash
cd tests/frontend
npm install
npx playwright install --with-deps chromium
```

---

## Como rodar cada tipo de teste

### Testes Unitários – Backend (xUnit)

```bash
cd tests/backend
dotnet restore
dotnet test MinhasFinancas.Tests.Unit -v normal
```

Com cobertura de código:

```bash
dotnet test MinhasFinancas.Tests.Unit \
  --collect:"XPlat Code Coverage" \
  --results-directory ./coverage
```

---

### Testes de Integração – Backend (xUnit + WebApplicationFactory)

Os testes de integração sobem a aplicação em memória com um banco SQLite temporário. Nenhum servidor precisa estar rodando.

```bash
cd tests/backend
dotnet test MinhasFinancas.Tests.Integration -v normal
```

---

### Testes Unitários – Frontend (Vitest)

```bash
cd tests/frontend
npm run test:unit
```

Modo watch (desenvolvimento):

```bash
npm run test:unit:watch
```

Com cobertura:

```bash
npm run test:unit:coverage
```

---

### Testes E2E – Frontend (Playwright)

**Pré-requisito:** aplicação rodando localmente.

```bash
# Terminal 1 – sobe a API
cd app/api
dotnet run --project MinhasFinancas.API --urls http://localhost:3000

# Terminal 2 – sobe o frontend
cd app/web
npm run dev   # http://localhost:5173

# Terminal 3 – executa os testes E2E
cd tests/frontend
npm run test:e2e
```

Opções adicionais:

```bash
# Ver testes rodando no browser
npm run test:e2e:headed

# Interface visual do Playwright
npm run test:e2e:ui

# Apontar para ambiente diferente
BASE_URL=http://localhost:4173 npm run test:e2e
```

---

### Todos os testes de uma vez

```bash
# Backend (da pasta backend/)
dotnet test

# Frontend (da pasta frontend/)
npm run test:all
```

---

## Estrutura da pirâmide

```
              ┌──────────────────────────┐
              │    E2E (Playwright)      │
              │  smoke + regras via UI   │
              │  ~15 cenários            │
              └────────────┬─────────────┘
                           │
              ┌────────────┴─────────────┐
              │  Integração (xUnit)      │
              │  Controllers + SQLite    │
              │  ~20 cenários            │
              └────────────┬─────────────┘
                           │
         ┌─────────────────┴────────────────┐
         │        Unitários                  │
         │  xUnit (Domain + Services)        │
         │  Vitest (lógica + hooks + MSW)    │
         │  ~35 cenários                     │
         └───────────────────────────────────┘
```

### Backend (`backend/`)

```
MinhasFinancas.Tests.Unit/
├── Domain/
│   ├── PessoaTests.cs          # cálculo de idade, isAdulta(), permissões por tipo
│   └── CategoriaTests.cs       # matriz de compatibilidade finalidade × tipo
├── Application/
│   ├── TransacaoServiceTests.cs # regras de negócio com repos mockados (Moq)
│   ├── PessoaServiceTests.cs    # CRUD + cascade via service
│   └── CategoriaServiceTests.cs # criação e listagem
└── Helpers/
    └── Builders.cs              # builders fluentes para entidades de teste

MinhasFinancas.Tests.Integration/
├── Fixtures/
│   ├── MinhasFinancasWebFactory.cs  # WebApplicationFactory + SQLite isolado
│   └── IntegrationTestBase.cs       # base class com helpers HTTP
└── Api/
    ├── TransacoesControllerTests.cs # regras de negócio via HTTP end-to-end
    ├── PessoasControllerTests.cs    # CRUD + cascade delete
    └── CategoriasAndTotaisTests.cs  # categorias e cálculo de totais
```

### Frontend (`frontend/`)

```
unit/
├── businessRules.test.ts   # lógica de domínio pura (sem framework)
├── formatters.test.ts      # funções utilitárias de formatação
└── hooks.test.ts           # hooks React via MSW (sem browser)

e2e/
├── smoke.spec.ts           # carregamento das rotas principais
├── pessoas.spec.ts         # CRUD de pessoas + cascata via UI
├── transacoes.spec.ts      # regras de negócio via interface
└── pages/
    └── index.ts            # Page Objects (PessoasPage, CategoriasPage, TransacoesPage)

support/
├── handlers.ts             # MSW handlers com simulação das regras de negócio
└── setupTests.ts           # configuração global do Vitest
```

---

## Bugs encontrados

Três bugs críticos foram identificados durante a elaboração dos testes, a partir da análise das regras de negócio e da estrutura do código-fonte.

### BUG-001 – Menor de idade pode registrar Receita
**Severidade:** Crítica  
**Camada:** Backend – `TransacaoService`  
Ao criar uma transação do tipo `Receita` para uma pessoa com menos de 18 anos, a API retorna `201 Created` em vez de rejeitar com `422`. A validação de idade não está implementada no serviço.  
→ [Relatório completo](docs/bugs/BUG-001.md)

---

### BUG-002 – Categoria usada fora de sua finalidade não é rejeitada
**Severidade:** Crítica  
**Camada:** Backend – `TransacaoService`  
Uma categoria com `Finalidade = Despesa` pode ser associada a uma transação de `Receita` (e vice-versa) sem qualquer erro. A compatibilidade entre `Categoria.Finalidade` e `Transacao.Tipo` não é validada.  
→ [Relatório completo](docs/bugs/BUG-002.md)

---

### BUG-003 – Exclusão de Pessoa não remove Transações em cascata
**Severidade:** Alta  
**Camada:** Backend – `DbContext` / `PessoaRepository`  
Ao excluir uma Pessoa, as Transações vinculadas permanecem no banco como registros órfãos. O `DeleteBehavior.Cascade` pode não estar configurado no `OnModelCreating`, ou o repositório não realiza a remoção explícita.  
→ [Relatório completo](docs/bugs/BUG-003.md)

---

## Justificativa das escolhas

### Por que xUnit no backend?

xUnit é o framework de testes padrão no ecossistema .NET moderno, com suporte nativo no SDK, integração com `dotnet test` e excelente integração com o CI da Microsoft. A interface `IAsyncLifetime` permite setup/teardown assíncrono limpo nos testes de integração.

### Por que Moq nos testes unitários?

Moq é a biblioteca de mocking mais utilizada no .NET. Permite isolar serviços dos seus repositórios com uma API fluente e legível, sem precisar de implementações stub manuais. A alternativa (NSubstitute) seria igualmente válida.

### Por que FluentAssertions?

As assertions do xUnit puro são verbosas e geram mensagens de falha difíceis de ler. FluentAssertions produz mensagens como `"Expected 422, but found 201 because menor de idade não pode ter receitas"`, tornando diagnóstico de falhas muito mais rápido.

### Por que WebApplicationFactory nos testes de integração?

Permite testar a stack completa (middleware, DI, controller, service, repository, banco) sem precisar de um servidor externo rodando. O banco é substituído por SQLite em arquivo temporário, garantindo isolamento total entre execuções.

### Por que Vitest no frontend?

Vitest é o runner nativo do ecossistema Vite (que a aplicação já usa). Compartilha a mesma configuração de transformação do código, é significativamente mais rápido que Jest em projetos TypeScript e tem uma API 100% compatível.

### Por que MSW nos testes de hooks?

MSW (Mock Service Worker) intercepta chamadas HTTP na camada de rede, sem precisar mockar `fetch` ou módulos internos. Isso significa que os hooks são testados exatamente como se comportam em produção, apenas com o servidor substituído. O mesmo conjunto de handlers pode ser reutilizado em testes unitários e E2E.

### Por que Page Objects no Playwright?

Page Objects encapsulam os seletores do DOM em classes reutilizáveis. Se o HTML da aplicação mudar (ex: troca de `label` de um botão), apenas o Page Object precisa ser atualizado — não todos os testes que usam aquele elemento. Isso mantém os testes E2E sustentáveis a longo prazo.

### Por que não buscar 100% de cobertura?

Cobertura de linha não garante qualidade. O foco foi em **cobertura de regras de negócio**: as três regras críticas têm testes em todas as camadas da pirâmide. Testar getters, DTOs e boilerplate de CRUD não agrega valor proporcional ao custo de manutenção.
