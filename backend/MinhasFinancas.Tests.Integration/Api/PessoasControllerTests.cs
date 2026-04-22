using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MinhasFinancas.Tests.Integration.Fixtures;

namespace MinhasFinancas.Tests.Integration.Api;

/// <summary>
/// Testes de integração para /api/pessoas.
/// Cobre CRUD e a regra de exclusão em cascata de transações.
/// </summary>
[Collection("Integration")]
public class PessoasControllerTests : IntegrationTestBase
{
    public PessoasControllerTests(MinhasFinancasWebFactory factory) : base(factory) { }

    // ──────────────────────────────────────────────────────────────
    // CRUD
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "POST /pessoas - dados válidos deve retornar 201 com ID")]
    public async Task PostPessoa_DadosValidos_DeveRetornar201()
    {
        var payload = new
        {
            nome = "Maria Oliveira",
            dataNascimento = DateTime.Today.AddYears(-28).ToString("yyyy-MM-dd")
        };

        var response = await Client.PostAsJsonAsync("/api/pessoas", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.TryGetProperty("id", out var idProp).Should().BeTrue();
        idProp.GetGuid().Should().NotBeEmpty();
    }

    [Fact(DisplayName = "GET /pessoas - deve retornar lista paginada")]
    public async Task GetPessoas_DeveRetornarListaPaginada()
    {
        await CriarPessoaAsync("Pessoa A");
        await CriarPessoaAsync("Pessoa B");

        var response = await Client.GetAsync("/api/pessoas?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.TryGetProperty("items", out var items).Should().BeTrue();
        items.GetArrayLength().Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact(DisplayName = "GET /pessoas/{id} existente deve retornar 200 com dados")]
    public async Task GetPessoa_Existente_DeveRetornar200()
    {
        var id = await CriarPessoaAsync("Carlos Souza");

        var response = await Client.GetAsync($"/api/pessoas/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("nome").GetString().Should().Be("Carlos Souza");
    }

    [Fact(DisplayName = "GET /pessoas/{id} inexistente deve retornar 404")]
    public async Task GetPessoa_Inexistente_DeveRetornar404()
    {
        var response = await Client.GetAsync($"/api/pessoas/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "PUT /pessoas/{id} deve atualizar nome")]
    public async Task PutPessoa_DadosValidos_DeveAtualizar()
    {
        var id = await CriarPessoaAsync("Nome Original");

        var payload = new
        {
            nome = "Nome Atualizado",
            dataNascimento = DateTime.Today.AddYears(-25).ToString("yyyy-MM-dd")
        };

        var response = await Client.PutAsJsonAsync($"/api/pessoas/{id}", payload);

        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NoContent);

        var getResp = await Client.GetAsync($"/api/pessoas/{id}");
        var body = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("nome").GetString().Should().Be("Nome Atualizado");
    }

    // ──────────────────────────────────────────────────────────────
    // Regra 3: Exclusão em cascata de transações
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "DELETE /pessoas/{id} deve remover a pessoa e suas transações em cascata")]
    public async Task DeletePessoa_ComTransacoes_DeveRemoverEmCascata()
    {
        // Arrange: cria pessoa, categoria e transação vinculada
        var pessoaId = await CriarPessoaAsync("Pessoa Para Deletar");
        var categoriaId = await CriarCategoriaAsync("Moradia", "Despesa");

        var transacaoResp = await CriarTransacaoAsync(pessoaId, categoriaId, "Despesa", 800m);
        transacaoResp.EnsureSuccessStatusCode();
        var transacaoBody = await transacaoResp.Content.ReadFromJsonAsync<JsonElement>();
        var transacaoId = transacaoBody.GetProperty("id").GetGuid();

        // Act: deleta a pessoa
        var deleteResp = await Client.DeleteAsync($"/api/pessoas/{pessoaId}");
        deleteResp.StatusCode.Should().BeOneOf(
            HttpStatusCode.NoContent,
            HttpStatusCode.OK,
            because: "deleção de pessoa existente deve ser bem-sucedida");

        // Assert: transação não deve mais existir
        var transacaoGetResp = await Client.GetAsync($"/api/transacoes/{transacaoId}");
        transacaoGetResp.StatusCode.Should().Be(HttpStatusCode.NotFound,
            because: "transações da pessoa deletada devem ser removidas em cascata");

        // BUG CANDIDATE: se a transação ainda existir, documentar em docs/bugs/BUG-003.md
    }

    [Fact(DisplayName = "DELETE /pessoas/{id} sem transações deve remover normalmente")]
    public async Task DeletePessoa_SemTransacoes_DeveRemover()
    {
        var pessoaId = await CriarPessoaAsync("Pessoa Sem Transações");

        var deleteResp = await Client.DeleteAsync($"/api/pessoas/{pessoaId}");

        deleteResp.StatusCode.Should().BeOneOf(
            HttpStatusCode.NoContent,
            HttpStatusCode.OK);

        var getResp = await Client.GetAsync($"/api/pessoas/{pessoaId}");
        getResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "DELETE /pessoas/{id} inexistente deve retornar 404")]
    public async Task DeletePessoa_Inexistente_DeveRetornar404()
    {
        var response = await Client.DeleteAsync($"/api/pessoas/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ──────────────────────────────────────────────────────────────
    // Validações de entrada
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "POST /pessoas - nome vazio deve retornar 400")]
    public async Task PostPessoa_NomeVazio_DeveRetornar400()
    {
        var payload = new
        {
            nome = "",
            dataNascimento = DateTime.Today.AddYears(-20).ToString("yyyy-MM-dd")
        };

        var response = await Client.PostAsJsonAsync("/api/pessoas", payload);

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.BadRequest,
            HttpStatusCode.UnprocessableEntity);
    }
}
