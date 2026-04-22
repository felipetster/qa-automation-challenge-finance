using FluentAssertions;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Tests.Unit.Helpers;

namespace MinhasFinancas.Tests.Unit.Domain;

/// <summary>
/// Testes unitários para a entidade Pessoa.
/// Valida regras de negócio relacionadas à idade e status da pessoa.
/// </summary>
public class PessoaTests
{
    // ──────────────────────────────────────────────────────────────
    // Regra: cálculo de idade
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Pessoa com 30 anos deve ter IsAdulta = true")]
    public void Pessoa_ComTrintaAnos_DeveSerAdulta()
    {
        var pessoa = PessoaBuilder.ComIdade(30);

        pessoa.IsAdulta().Should().BeTrue();
    }

    [Fact(DisplayName = "Pessoa com 18 anos exatos deve ser adulta")]
    public void Pessoa_ComDezoitoAnosExatos_DeveSerAdulta()
    {
        var dataNascimento = DateOnly.FromDateTime(DateTime.Today.AddYears(-18));
        var pessoa = PessoaBuilder.ComDataNascimento(dataNascimento);

        pessoa.IsAdulta().Should().BeTrue();
    }

    [Fact(DisplayName = "Pessoa com 17 anos deve ser menor de idade")]
    public void Pessoa_ComDezesseteAnos_DeveSerMenor()
    {
        var pessoa = PessoaBuilder.ComIdade(17);

        pessoa.IsAdulta().Should().BeFalse();
    }

    [Fact(DisplayName = "Pessoa com 17 anos e 364 dias ainda é menor de idade")]
    public void Pessoa_Com17AnosE364Dias_AindaEhMenor()
    {
        // Aniversário de 18 anos é amanhã
        var dataNascimento = DateOnly.FromDateTime(DateTime.Today.AddYears(-18).AddDays(1));
        var pessoa = PessoaBuilder.ComDataNascimento(dataNascimento);

        pessoa.IsAdulta().Should().BeFalse();
    }

    [Theory(DisplayName = "Idades limítrofes: menor de 18 anos deve ser menor de idade")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(17)]
    public void Pessoa_ComIdadeAbaixoDe18_DeveSerMenor(int idade)
    {
        var pessoa = PessoaBuilder.ComIdade(idade);

        pessoa.IsAdulta().Should().BeFalse();
    }

    [Theory(DisplayName = "Idades limítrofes: 18 anos ou mais deve ser adulta")]
    [InlineData(18)]
    [InlineData(21)]
    [InlineData(65)]
    [InlineData(100)]
    public void Pessoa_ComIdade18OuMais_DeveSerAdulta(int idade)
    {
        var pessoa = PessoaBuilder.ComIdade(idade);

        pessoa.IsAdulta().Should().BeTrue();
    }

    // ──────────────────────────────────────────────────────────────
    // Regra: menor de idade não pode ter receitas
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Menor de idade não pode registrar transação do tipo Receita")]
    public void PessoaMenorDeIdade_NaoPodeRegistrarReceita()
    {
        var menor = PessoaBuilder.Menor();

        var podeReceita = menor.PodeRegistrarTipo(TipoTransacao.Receita);

        podeReceita.Should().BeFalse(
            because: "menores de idade não podem ter receitas conforme regra de negócio");
    }

    [Fact(DisplayName = "Menor de idade pode registrar transação do tipo Despesa")]
    public void PessoaMenorDeIdade_PodeRegistrarDespesa()
    {
        var menor = PessoaBuilder.Menor();

        var podeDespesa = menor.PodeRegistrarTipo(TipoTransacao.Despesa);

        podeDespesa.Should().BeTrue();
    }

    [Fact(DisplayName = "Adulto pode registrar transação do tipo Receita")]
    public void PessoaAdulta_PodeRegistrarReceita()
    {
        var adulto = PessoaBuilder.Adulta();

        var podeReceita = adulto.PodeRegistrarTipo(TipoTransacao.Receita);

        podeReceita.Should().BeTrue();
    }

    [Fact(DisplayName = "Adulto pode registrar transação do tipo Despesa")]
    public void PessoaAdulta_PodeRegistrarDespesa()
    {
        var adulto = PessoaBuilder.Adulta();

        var podeDespesa = adulto.PodeRegistrarTipo(TipoTransacao.Despesa);

        podeDespesa.Should().BeTrue();
    }
}
