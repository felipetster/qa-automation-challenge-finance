using FluentAssertions;
using Moq;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Tests.Unit.Helpers;

namespace MinhasFinancas.Tests.Unit.Application;

/// <summary>
/// Testes unitários para CategoriaService.
/// </summary>
public class CategoriaServiceTests
{
    private readonly Mock<ICategoriaRepository> _categoriaRepoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly CategoriaService _sut;

    public CategoriaServiceTests()
    {
        _categoriaRepoMock = new Mock<ICategoriaRepository>();
        _uowMock = new Mock<IUnitOfWork>();
        _sut = new CategoriaService(_categoriaRepoMock.Object, _uowMock.Object);
    }

    [Theory(DisplayName = "Criar categoria com finalidade válida deve persistir")]
    [InlineData(Finalidade.Receita)]
    [InlineData(Finalidade.Despesa)]
    [InlineData(Finalidade.Ambas)]
    public async Task CriarCategoria_FinalidadeValida_DevePersistir(Finalidade finalidade)
    {
        var dto = new CategoriaDto { Nome = "Categoria Teste", Finalidade = finalidade };

        _categoriaRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Categoria>()))
            .ReturnsAsync((Categoria c) => c);

        var act = async () => await _sut.CreateAsync(dto);

        await act.Should().NotThrowAsync();
        _uowMock.Verify(u => u.CommitAsync(), Times.Once);
    }

    [Fact(DisplayName = "Listar categorias deve retornar lista paginada")]
    public async Task ListarCategorias_DeveRetornarLista()
    {
        var categorias = new List<Categoria>
        {
            CategoriaBuilder.Receita("Salário"),
            CategoriaBuilder.Despesa("Moradia")
        };

        _categoriaRepoMock
            .Setup(r => r.GetAllAsync(It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(categorias);

        var resultado = await _sut.GetAllAsync(1, 10);

        resultado.Should().HaveCount(2);
    }
}
