using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using MinhasFinancas.Infrastructure.Data;

namespace MinhasFinancas.Tests.Integration.Fixtures;

/// <summary>
/// Classe base para todos os testes de integração.
/// Fornece o HttpClient pré-configurado e helpers para setup/teardown do banco.
/// </summary>
[Collection("Integration")]
public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected readonly HttpClient Client;
    protected readonly MinhasFinancasWebFactory Factory;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    protected IntegrationTestBase(MinhasFinancasWebFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    public virtual Task InitializeAsync() => Task.CompletedTask;

    public virtual async Task DisposeAsync()
    {
        // Limpa o banco entre cada classe de teste para garantir isolamento
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MinhasFinancasDbContext>();

        db.Transacoes.RemoveRange(db.Transacoes);
        db.Categorias.RemoveRange(db.Categorias);
        db.Pessoas.RemoveRange(db.Pessoas);

        await db.SaveChangesAsync();
    }

    // ──────────────────────────────────────────────────────────────
    // Helpers para criar entidades via API
    // ──────────────────────────────────────────────────────────────

    protected async Task<Guid> CriarPessoaAsync(
        string nome = "Pessoa Teste",
        DateOnly? dataNascimento = null)
    {
        var dn = dataNascimento ?? DateOnly.FromDateTime(DateTime.Today.AddYears(-30));
        var payload = new { nome, dataNascimento = dn.ToString("yyyy-MM-dd") };
        var response = await Client.PostAsJsonAsync("/api/pessoas", payload);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    protected async Task<Guid> CriarPessoaMenorAsync(string nome = "Menor Teste")
    {
        var dn = DateOnly.FromDateTime(DateTime.Today.AddYears(-15));
        return await CriarPessoaAsync(nome, dn);
    }

    protected async Task<Guid> CriarCategoriaAsync(
        string nome = "Categoria Teste",
        string finalidade = "Ambas")
    {
        var payload = new { nome, finalidade };
        var response = await Client.PostAsJsonAsync("/api/categorias", payload);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    protected async Task<HttpResponseMessage> CriarTransacaoAsync(
        Guid pessoaId,
        Guid categoriaId,
        string tipo,
        decimal valor,
        string? descricao = null)
    {
        var payload = new
        {
            pessoaId,
            categoriaId,
            tipo,
            valor,
            data = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd"),
            descricao = descricao ?? $"Transação de {tipo}"
        };

        return await Client.PostAsJsonAsync("/api/transacoes", payload);
    }
}
