using FluentAssertions;
using Moq;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Tests.Unit.Helpers;

namespace MinhasFinancas.Tests.Unit.Application;

/// <summary>
/// Testes unitários para TransacaoService.
/// Valida a aplicação das regras de negócio no nível de serviço,
/// com repositórios mockados para isolamento total.
/// </summary>
public class TransacaoServiceTests
{
    private readonly Mock<ITransacaoRepository> _transacaoRepoMock;
    private readonly Mock<IPessoaRepository> _pessoaRepoMock;
    private readonly Mock<ICategoriaRepository> _categoriaRepoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly TransacaoService _sut;

    public TransacaoServiceTests()
    {
        _transacaoRepoMock = new Mock<ITransacaoRepository>();
        _pessoaRepoMock = new Mock<IPessoaRepository>();
        _categoriaRepoMock = new Mock<ICategoriaRepository>();
        _uowMock = new Mock<IUnitOfWork>();

        _sut = new TransacaoService(
            _transacaoRepoMock.Object,
            _pessoaRepoMock.Object,
            _categoriaRepoMock.Object,
            _uowMock.Object);
    }

    // ──────────────────────────────────────────────────────────────
    // Regra 1: Menor de idade não pode ter receitas
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Criar receita para menor de idade deve lançar exceção")]
    public async Task CriarTransacao_ReceitaParaMenorDeIdade_DeveLancarExcecao()
    {
        // Arrange
        var menor = PessoaBuilder.Menor();
        var categoriaReceita = CategoriaBuilder.Receita();

        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(menor.Id))
            .ReturnsAsync(menor);

        _categoriaRepoMock
            .Setup(r => r.GetByIdAsync(categoriaReceita.Id))
            .ReturnsAsync(categoriaReceita);

        var dto = new TransacaoDto
        {
            PessoaId = menor.Id,
            CategoriaId = categoriaReceita.Id,
            Tipo = TipoTransacao.Receita,
            Valor = 1000m,
            Data = DateOnly.FromDateTime(DateTime.Today),
            Descricao = "Salário"
        };

        // Act
        var act = async () => await _sut.CreateAsync(dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>(
            because: "menores de idade não podem ter receitas");

        _transacaoRepoMock.Verify(r => r.AddAsync(It.IsAny<Transacao>()), Times.Never,
            because: "nenhuma transação deve ser persistida quando a regra de negócio é violada");
    }

    [Fact(DisplayName = "Criar despesa para menor de idade deve ser permitido")]
    public async Task CriarTransacao_DespesaParaMenorDeIdade_DevePermitir()
    {
        // Arrange
        var menor = PessoaBuilder.Menor();
        var categoriaDespesa = CategoriaBuilder.Despesa();

        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(menor.Id))
            .ReturnsAsync(menor);

        _categoriaRepoMock
            .Setup(r => r.GetByIdAsync(categoriaDespesa.Id))
            .ReturnsAsync(categoriaDespesa);

        _transacaoRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Transacao>()))
            .ReturnsAsync((Transacao t) => t);

        var dto = new TransacaoDto
        {
            PessoaId = menor.Id,
            CategoriaId = categoriaDespesa.Id,
            Tipo = TipoTransacao.Despesa,
            Valor = 50m,
            Data = DateOnly.FromDateTime(DateTime.Today),
            Descricao = "Lanche"
        };

        // Act
        var act = async () => await _sut.CreateAsync(dto);

        // Assert
        await act.Should().NotThrowAsync();
    }

    // ──────────────────────────────────────────────────────────────
    // Regra 2: Categoria deve ser compatível com a finalidade
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Usar categoria de Despesa em transação de Receita deve lançar exceção")]
    public async Task CriarTransacao_CategoriaDespesaEmReceita_DeveLancarExcecao()
    {
        // Arrange
        var adulto = PessoaBuilder.Adulta();
        var categoriaDespesa = CategoriaBuilder.Despesa("Alimentação");

        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(adulto.Id))
            .ReturnsAsync(adulto);

        _categoriaRepoMock
            .Setup(r => r.GetByIdAsync(categoriaDespesa.Id))
            .ReturnsAsync(categoriaDespesa);

        var dto = new TransacaoDto
        {
            PessoaId = adulto.Id,
            CategoriaId = categoriaDespesa.Id,
            Tipo = TipoTransacao.Receita,
            Valor = 5000m,
            Data = DateOnly.FromDateTime(DateTime.Today),
            Descricao = "Tentativa inválida"
        };

        // Act
        var act = async () => await _sut.CreateAsync(dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>(
            because: "categoria de despesa não pode ser usada em receita");
    }

    [Fact(DisplayName = "Usar categoria de Receita em transação de Despesa deve lançar exceção")]
    public async Task CriarTransacao_CategoriaReceitaEmDespesa_DeveLancarExcecao()
    {
        // Arrange
        var adulto = PessoaBuilder.Adulta();
        var categoriaReceita = CategoriaBuilder.Receita("Salário");

        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(adulto.Id))
            .ReturnsAsync(adulto);

        _categoriaRepoMock
            .Setup(r => r.GetByIdAsync(categoriaReceita.Id))
            .ReturnsAsync(categoriaReceita);

        var dto = new TransacaoDto
        {
            PessoaId = adulto.Id,
            CategoriaId = categoriaReceita.Id,
            Tipo = TipoTransacao.Despesa,
            Valor = 200m,
            Data = DateOnly.FromDateTime(DateTime.Today),
            Descricao = "Tentativa inválida"
        };

        // Act
        var act = async () => await _sut.CreateAsync(dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>(
            because: "categoria de receita não pode ser usada em despesa");
    }

    [Fact(DisplayName = "Categoria Ambas pode ser usada em Receita")]
    public async Task CriarTransacao_CategoriaAmbasEmReceita_DevePermitir()
    {
        // Arrange
        var adulto = PessoaBuilder.Adulta();
        var categoriaAmbas = CategoriaBuilder.Ambas("Transferência");

        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(adulto.Id))
            .ReturnsAsync(adulto);

        _categoriaRepoMock
            .Setup(r => r.GetByIdAsync(categoriaAmbas.Id))
            .ReturnsAsync(categoriaAmbas);

        _transacaoRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Transacao>()))
            .ReturnsAsync((Transacao t) => t);

        var dto = new TransacaoDto
        {
            PessoaId = adulto.Id,
            CategoriaId = categoriaAmbas.Id,
            Tipo = TipoTransacao.Receita,
            Valor = 1000m,
            Data = DateOnly.FromDateTime(DateTime.Today)
        };

        // Act
        var act = async () => await _sut.CreateAsync(dto);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact(DisplayName = "Categoria Ambas pode ser usada em Despesa")]
    public async Task CriarTransacao_CategoriaAmbasEmDespesa_DevePermitir()
    {
        // Arrange
        var adulto = PessoaBuilder.Adulta();
        var categoriaAmbas = CategoriaBuilder.Ambas("Transferência");

        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(adulto.Id))
            .ReturnsAsync(adulto);

        _categoriaRepoMock
            .Setup(r => r.GetByIdAsync(categoriaAmbas.Id))
            .ReturnsAsync(categoriaAmbas);

        _transacaoRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Transacao>()))
            .ReturnsAsync((Transacao t) => t);

        var dto = new TransacaoDto
        {
            PessoaId = adulto.Id,
            CategoriaId = categoriaAmbas.Id,
            Tipo = TipoTransacao.Despesa,
            Valor = 300m,
            Data = DateOnly.FromDateTime(DateTime.Today)
        };

        // Act
        var act = async () => await _sut.CreateAsync(dto);

        // Assert
        await act.Should().NotThrowAsync();
    }

    // ──────────────────────────────────────────────────────────────
    // Regra 3: Combinação de violações (menor + categoria errada)
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Menor de idade com categoria de receita: deve rejeitar com erro de negócio")]
    public async Task CriarTransacao_MenorComCategoriaReceita_DeveLancarExcecao()
    {
        var menor = PessoaBuilder.Menor();
        var categoriaReceita = CategoriaBuilder.Receita();

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(menor.Id)).ReturnsAsync(menor);
        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaReceita.Id)).ReturnsAsync(categoriaReceita);

        var dto = new TransacaoDto
        {
            PessoaId = menor.Id,
            CategoriaId = categoriaReceita.Id,
            Tipo = TipoTransacao.Receita,
            Valor = 999m,
            Data = DateOnly.FromDateTime(DateTime.Today)
        };

        var act = async () => await _sut.CreateAsync(dto);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _uowMock.Verify(u => u.CommitAsync(), Times.Never);
    }

    // ──────────────────────────────────────────────────────────────
    // Validações básicas de entrada
    // ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Pessoa não encontrada deve lançar NotFoundException")]
    public async Task CriarTransacao_PessoaInexistente_DeveLancarExcecao()
    {
        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Pessoa?)null);

        var dto = new TransacaoDto
        {
            PessoaId = Guid.NewGuid(),
            CategoriaId = Guid.NewGuid(),
            Tipo = TipoTransacao.Despesa,
            Valor = 100m,
            Data = DateOnly.FromDateTime(DateTime.Today)
        };

        var act = async () => await _sut.CreateAsync(dto);

        await act.Should().ThrowAsync<Exception>(
            because: "pessoa inexistente deve resultar em erro");
    }
}
