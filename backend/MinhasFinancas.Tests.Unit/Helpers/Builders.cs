using MinhasFinancas.Domain.Entities;

namespace MinhasFinancas.Tests.Unit.Helpers;

/// <summary>
/// Builders para criação de entidades de teste com valores padrão sensatos.
/// Facilita a leitura dos testes evitando repetição de setup.
/// </summary>
public static class PessoaBuilder
{
    public static Pessoa Adulta(string nome = "João Silva") =>
        new()
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            DataNascimento = DateOnly.FromDateTime(DateTime.Today.AddYears(-30))
        };

    public static Pessoa Menor(string nome = "Pedro Menor") =>
        new()
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            DataNascimento = DateOnly.FromDateTime(DateTime.Today.AddYears(-17))
        };

    public static Pessoa ComIdade(int anos, string nome = "Pessoa") =>
        new()
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            DataNascimento = DateOnly.FromDateTime(DateTime.Today.AddYears(-anos))
        };

    public static Pessoa ComDataNascimento(DateOnly dataNascimento, string nome = "Pessoa") =>
        new()
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            DataNascimento = dataNascimento
        };
}

public static class CategoriaBuilder
{
    public static Categoria Receita(string nome = "Salário") =>
        new()
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Finalidade = Finalidade.Receita
        };

    public static Categoria Despesa(string nome = "Alimentação") =>
        new()
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Finalidade = Finalidade.Despesa
        };

    public static Categoria Ambas(string nome = "Transferência") =>
        new()
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Finalidade = Finalidade.Ambas
        };
}

public static class TransacaoBuilder
{
    public static Transacao Receita(Pessoa pessoa, Categoria categoria, decimal valor = 5000m) =>
        new()
        {
            Id = Guid.NewGuid(),
            PessoaId = pessoa.Id,
            Pessoa = pessoa,
            CategoriaId = categoria.Id,
            Categoria = categoria,
            Tipo = TipoTransacao.Receita,
            Valor = valor,
            Data = DateOnly.FromDateTime(DateTime.Today),
            Descricao = "Receita de teste"
        };

    public static Transacao Despesa(Pessoa pessoa, Categoria categoria, decimal valor = 100m) =>
        new()
        {
            Id = Guid.NewGuid(),
            PessoaId = pessoa.Id,
            Pessoa = pessoa,
            CategoriaId = categoria.Id,
            Categoria = categoria,
            Tipo = TipoTransacao.Despesa,
            Valor = valor,
            Data = DateOnly.FromDateTime(DateTime.Today),
            Descricao = "Despesa de teste"
        };
}
