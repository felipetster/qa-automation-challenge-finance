using FluentAssertions;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Tests.Unit.Helpers;

namespace MinhasFinancas.Tests.Unit.Domain;

/// <summary>
/// Testes unitários para a entidade Categoria.
/// Valida a regra de negócio de finalidade: uma categoria só pode ser usada
/// para transações compatíveis com sua finalidade (Receita, Despesa ou Ambas).
/// </summary>
public class CategoriaTests
{
    // ──────────────────────────────────────────────────────────────
    // Categoria de Receita
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Categoria de Receita é compatível com transação de Receita")]
    public void CategoriaReceita_EhCompativel_ComTransacaoReceita()
    {
        var categoria = CategoriaBuilder.Receita();

        categoria.EhCompativel(TipoTransacao.Receita).Should().BeTrue();
    }

    [Fact(DisplayName = "Categoria de Receita NÃO é compatível com transação de Despesa")]
    public void CategoriaReceita_NaoEhCompativel_ComTransacaoDespesa()
    {
        var categoria = CategoriaBuilder.Receita("Salário");

        categoria.EhCompativel(TipoTransacao.Despesa).Should().BeFalse(
            because: "categoria de receita não pode ser usada em despesas");
    }

    // ──────────────────────────────────────────────────────────────
    // Categoria de Despesa
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Categoria de Despesa é compatível com transação de Despesa")]
    public void CategoriaDespesa_EhCompativel_ComTransacaoDespesa()
    {
        var categoria = CategoriaBuilder.Despesa();

        categoria.EhCompativel(TipoTransacao.Despesa).Should().BeTrue();
    }

    [Fact(DisplayName = "Categoria de Despesa NÃO é compatível com transação de Receita")]
    public void CategoriaDespesa_NaoEhCompativel_ComTransacaoReceita()
    {
        var categoria = CategoriaBuilder.Despesa("Alimentação");

        categoria.EhCompativel(TipoTransacao.Receita).Should().BeFalse(
            because: "categoria de despesa não pode ser usada em receitas");
    }

    // ──────────────────────────────────────────────────────────────
    // Categoria de Ambas (aceita receita E despesa)
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Categoria Ambas é compatível com transação de Receita")]
    public void CategoriaAmbas_EhCompativel_ComTransacaoReceita()
    {
        var categoria = CategoriaBuilder.Ambas();

        categoria.EhCompativel(TipoTransacao.Receita).Should().BeTrue();
    }

    [Fact(DisplayName = "Categoria Ambas é compatível com transação de Despesa")]
    public void CategoriaAmbas_EhCompativel_ComTransacaoDespesa()
    {
        var categoria = CategoriaBuilder.Ambas();

        categoria.EhCompativel(TipoTransacao.Despesa).Should().BeTrue();
    }

    // ──────────────────────────────────────────────────────────────
    // Validação por teoria - tabela de compatibilidade
    // ──────────────────────────────────────────────────────────────

    [Theory(DisplayName = "Matriz de compatibilidade Categoria x Tipo de Transação")]
    [InlineData(Finalidade.Receita,  TipoTransacao.Receita,  true)]
    [InlineData(Finalidade.Receita,  TipoTransacao.Despesa,  false)]
    [InlineData(Finalidade.Despesa,  TipoTransacao.Despesa,  true)]
    [InlineData(Finalidade.Despesa,  TipoTransacao.Receita,  false)]
    [InlineData(Finalidade.Ambas,    TipoTransacao.Receita,  true)]
    [InlineData(Finalidade.Ambas,    TipoTransacao.Despesa,  true)]
    public void Categoria_MatrizDeCompatibilidade(
        Finalidade finalidade, TipoTransacao tipo, bool esperado)
    {
        var categoria = new Categoria { Id = Guid.NewGuid(), Nome = "Teste", Finalidade = finalidade };

        categoria.EhCompativel(tipo).Should().Be(esperado);
    }
}
