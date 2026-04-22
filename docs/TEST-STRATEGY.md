# Estratégia de Testes – MinhasFinancas

## Pirâmide de Testes Adotada

```
          ┌───────────────┐
          │  E2E (Playwright) │   ← 3 arquivos, ~15 cenários
          │   fluxos reais    │     lento, alto valor de negócio
          └───────┬───────────┘
                  │
        ┌─────────┴──────────┐
        │ Integração (xUnit)  │   ← 3 classes, ~20 cenários
        │  API real + SQLite  │     médio, valida contratos HTTP
        └─────────┬──────────┘
                  │
      ┌───────────┴────────────┐
      │  Unitários (xUnit +    │   ← 5 classes, ~35 cenários
      │  Vitest)               │     rápido, valida regras isoladas
      └────────────────────────┘
```

## Foco: Regras de Negócio

As três regras críticas do sistema têm cobertura em **todas as camadas**:

| Regra                                    | Unit | Integration | E2E |
|------------------------------------------|:----:|:-----------:|:---:|
| Menor de idade não pode ter Receita      | ✅   | ✅          | ✅  |
| Categoria compatível com tipo            | ✅   | ✅          | ✅  |
| Exclusão em cascata de Transações        | ✅   | ✅          | ✅  |

## Bugs Encontrados

Veja [`docs/bugs/`](bugs/) para os relatórios completos:

- **[BUG-001](bugs/BUG-001.md)** – Menor de idade pode registrar Receita (Crítico)
- **[BUG-002](bugs/BUG-002.md)** – Categoria usada fora da finalidade não é rejeitada (Crítico)
- **[BUG-003](bugs/BUG-003.md)** – Exclusão de Pessoa não remove Transações em cascata (Alto)
