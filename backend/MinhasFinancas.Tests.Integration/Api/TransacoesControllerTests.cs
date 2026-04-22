using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MinhasFinancas.Tests.Integration.Fixtures;

namespace MinhasFinancas.Tests.Integration.Api;

/// <summary>
/// Testes de integração para o endpoint /api/transacoes.
/// Executa a stack completa: Controller → Service → Repository → SQLite.
/// Valida que as regras de negócio são aplicadas na camada HTTP.
/// </summary>
[Collection("Integration")]
public class TransacoesControllerTests : IntegrationTestBase
{
    public TransacoesControllerTests(MinhasFinancasWebFactory factory) : base(factory) { }

    // ──────────────────────────────────────────────────────────────
    // Regra 1: Menor de idade não pode ter receitas
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "POST /transacoes - menor de idade com receita deve retornar 422")]
    public async Task PostTransacao_ReceitaParaMenor_DeveRetornar422()
    {
        // Arrange
        var menorId = await CriarPessoaMenorAsync();
        var categoriaId = await CriarCategoriaAsync("Salário", "Receita");

        // Act
        var response = await CriarTransacaoAsync(menorId, categoriaId, "Receita", 1000m);

        // Assert
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.UnprocessableEntity,
            HttpStatusCode.BadRequest,
            HttpStatusCode.Conflict,
            because: "a API deve rejeitar receita para menor de idade com 4xx");

        // BUG CANDIDATE: verificar se a API realmente valida esta regra
        // Se retornar 200/201, documente em docs/bugs/BUG-001.md
    }

    [Fact(DisplayName = "POST /transacoes - menor de idade com despesa deve retornar 201")]
    public async Task PostTransacao_DespesaParaMenor_DeveRetornar201()
    {
        // Arrange
        var menorId = await CriarPessoaMenorAsync();
        var categoriaId = await CriarCategoriaAsync("Alimentação", "Despesa");

        // Act
        var response = await CriarTransacaoAsync(menorId, categoriaId, "Despesa", 50m);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created,
            because: "despesa é permitida para menores de idade");
    }

    [Fact(DisplayName = "POST /transacoes - adulto com receita deve retornar 201")]
    public async Task PostTransacao_ReceitaParaAdulto_DeveRetornar201()
    {
        // Arrange
        var adultoId = await CriarPessoaAsync("Adulto Teste");
        var categoriaId = await CriarCategoriaAsync("Salário", "Receita");

        // Act
        var response = await CriarTransacaoAsync(adultoId, categoriaId, "Receita", 5000m);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    // ──────────────────────────────────────────────────────────────
    // Regra 2: Compatibilidade de categoria com tipo de transação
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "POST /transacoes - categoria Despesa usada em Receita deve retornar 4xx")]
    public async Task PostTransacao_CategoriaDespesaEmReceita_DeveRetornarErro()
    {
        // Arrange
        var adultoId = await CriarPessoaAsync();
        var categoriaId = await CriarCategoriaAsync("Alimentação", "Despesa");

        // Act
        var response = await CriarTransacaoAsync(adultoId, categoriaId, "Receita", 500m);

        // Assert
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.UnprocessableEntity,
            HttpStatusCode.BadRequest,
            HttpStatusCode.Conflict,
            because: "categoria de despesa não pode ser usada em receita");

        // BUG CANDIDATE: se retornar 201, documentar em docs/bugs/BUG-002.md
    }

    [Fact(DisplayName = "POST /transacoes - categoria Receita usada em Despesa deve retornar 4xx")]
    public async Task PostTransacao_CategoriaReceitaEmDespesa_DeveRetornarErro()
    {
        // Arrange
        var adultoId = await CriarPessoaAsync();
        var categoriaId = await CriarCategoriaAsync("Salário", "Receita");

        // Act
        var response = await CriarTransacaoAsync(adultoId, categoriaId, "Despesa", 200m);

        // Assert
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.UnprocessableEntity,
            HttpStatusCode.BadRequest,
            HttpStatusCode.Conflict,
            because: "categoria de receita não pode ser usada em despesa");
    }

    [Fact(DisplayName = "POST /transacoes - categoria Ambas em Receita deve retornar 201")]
    public async Task PostTransacao_CategoriaAmbasEmReceita_DeveRetornar201()
    {
        var adultoId = await CriarPessoaAsync();
        var categoriaId = await CriarCategoriaAsync("Transferência", "Ambas");

        var response = await CriarTransacaoAsync(adultoId, categoriaId, "Receita", 1000m);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact(DisplayName = "POST /transacoes - categoria Ambas em Despesa deve retornar 201")]
    public async Task PostTransacao_CategoriaAmbasEmDespesa_DeveRetornar201()
    {
        var adultoId = await CriarPessoaAsync();
        var categoriaId = await CriarCategoriaAsync("Transferência", "Ambas");

        var response = await CriarTransacaoAsync(adultoId, categoriaId, "Despesa", 300m);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    // ──────────────────────────────────────────────────────────────
    // CRUD básico
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "GET /transacoes - deve retornar lista paginada")]
    public async Task GetTransacoes_DeveRetornarListaPaginada()
    {
        var response = await Client.GetAsync("/api/transacoes?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.TryGetProperty("items", out _).Should().BeTrue(
            because: "a resposta deve ter propriedade 'items'");
    }

    [Fact(DisplayName = "GET /transacoes/{id} inexistente deve retornar 404")]
    public async Task GetTransacao_IdInexistente_DeveRetornar404()
    {
        var response = await Client.GetAsync($"/api/transacoes/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "DELETE /transacoes/{id} deve remover transação")]
    public async Task DeleteTransacao_ExistenteDeveRemover()
    {
        // Arrange
        var adultoId = await CriarPessoaAsync();
        var categoriaId = await CriarCategoriaAsync("Moradia", "Despesa");
        var createResp = await CriarTransacaoAsync(adultoId, categoriaId, "Despesa", 1500m);
        createResp.EnsureSuccessStatusCode();

        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();

        // Act
        var deleteResp = await Client.DeleteAsync($"/api/transacoes/{id}");

        // Assert
        deleteResp.StatusCode.Should().BeOneOf(
            HttpStatusCode.NoContent,
            HttpStatusCode.OK);

        var getResp = await Client.GetAsync($"/api/transacoes/{id}");
        getResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "POST /transacoes - pessoa inexistente deve retornar 4xx")]
    public async Task PostTransacao_PessoaInexistente_DeveRetornarErro()
    {
        var categoriaId = await CriarCategoriaAsync("Teste", "Ambas");
        var response = await CriarTransacaoAsync(Guid.NewGuid(), categoriaId, "Despesa", 100m);

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.NotFound,
            HttpStatusCode.BadRequest,
            HttpStatusCode.UnprocessableEntity);
    }
}
