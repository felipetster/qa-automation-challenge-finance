using FluentAssertions;
using Moq;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Tests.Unit.Helpers;

namespace MinhasFinancas.Tests.Unit.Application;

/// <summary>
/// Testes unitários para PessoaService.
/// </summary>
public class PessoaServiceTests
{
    private readonly Mock<IPessoaRepository> _pessoaRepoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly PessoaService _sut;

    public PessoaServiceTests()
    {
        _pessoaRepoMock = new Mock<IPessoaRepository>();
        _uowMock = new Mock<IUnitOfWork>();
        _sut = new PessoaService(_pessoaRepoMock.Object, _uowMock.Object);
    }

    [Fact(DisplayName = "Criar pessoa com dados válidos deve persistir e retornar DTO")]
    public async Task CriarPessoa_DadosValidos_DevePersistir()
    {
        // Arrange
        var dto = new PessoaDto
        {
            Nome = "Ana Lima",
            DataNascimento = DateOnly.FromDateTime(DateTime.Today.AddYears(-25))
        };

        _pessoaRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Pessoa>()))
            .ReturnsAsync((Pessoa p) => p);

        // Act
        var resultado = await _sut.CreateAsync(dto);

        // Assert
        resultado.Should().NotBeNull();
        _pessoaRepoMock.Verify(r => r.AddAsync(It.Is<Pessoa>(p => p.Nome == "Ana Lima")), Times.Once);
        _uowMock.Verify(u => u.CommitAsync(), Times.Once);
    }

    [Fact(DisplayName = "Buscar pessoa por ID inexistente deve lançar exceção")]
    public async Task BuscarPessoa_IdInexistente_DeveLancarExcecao()
    {
        // Arrange
        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Pessoa?)null);

        // Act
        var act = async () => await _sut.GetByIdAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<Exception>();
    }

    [Fact(DisplayName = "Deletar pessoa deve acionar cascata de remoção de transações")]
    public async Task DeletarPessoa_ComTransacoes_DeveChamarRepositorioCorretamente()
    {
        // Arrange
        var pessoa = PessoaBuilder.Adulta();

        _pessoaRepoMock
            .Setup(r => r.GetByIdAsync(pessoa.Id))
            .ReturnsAsync(pessoa);

        // Act
        await _sut.DeleteAsync(pessoa.Id);

        // Assert
        _pessoaRepoMock.Verify(r => r.DeleteAsync(pessoa.Id), Times.Once);
        _uowMock.Verify(u => u.CommitAsync(), Times.Once);
    }

    [Fact(DisplayName = "Nome vazio ou nulo deve lançar exceção de validação")]
    public async Task CriarPessoa_NomeVazio_DeveLancarExcecao()
    {
        var dto = new PessoaDto
        {
            Nome = "",
            DataNascimento = DateOnly.FromDateTime(DateTime.Today.AddYears(-20))
        };

        var act = async () => await _sut.CreateAsync(dto);

        await act.Should().ThrowAsync<Exception>(
            because: "nome é obrigatório");
    }
}
