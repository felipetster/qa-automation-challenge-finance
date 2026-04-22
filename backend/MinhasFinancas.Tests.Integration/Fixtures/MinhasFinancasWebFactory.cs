using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MinhasFinancas.Infrastructure.Data;

namespace MinhasFinancas.Tests.Integration.Fixtures;

/// <summary>
/// Factory que sobe a aplicação real em memória para testes de integração.
/// Substitui o banco SQLite por um banco SQLite em arquivo temporário
/// para garantir isolamento e reprodutibilidade entre os testes.
/// </summary>
public class MinhasFinancasWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove o DbContext registrado pela aplicação
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<MinhasFinancasDbContext>));

            if (descriptor is not null)
                services.Remove(descriptor);

            // Registra um DbContext apontando para SQLite de teste isolado
            services.AddDbContext<MinhasFinancasDbContext>(options =>
                options.UseSqlite($"Data Source={_dbPath}"));
        });
    }

    public async Task InitializeAsync()
    {
        // Garante que o banco de testes está criado e migrado antes dos testes
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MinhasFinancasDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public new async Task DisposeAsync()
    {
        // Remove o arquivo de banco após os testes
        await base.DisposeAsync();

        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }
}

/// <summary>
/// Collection fixture para compartilhar a factory entre todos os testes de integração.
/// Evita recriar a aplicação a cada classe de teste.
/// </summary>
[CollectionDefinition("Integration")]
public class IntegrationCollection : ICollectionFixture<MinhasFinancasWebFactory> { }
