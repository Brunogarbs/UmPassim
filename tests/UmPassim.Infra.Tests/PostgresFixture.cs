using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using UmPassim.Infra.Identidade;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Infra.Tests;

/// <summary>
/// Sobe um Postgres descartável (Docker) uma vez por execução e aplica as migrations.
/// Cada teste cria os próprios dados com Ids novos, então não há limpeza entre testes.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var contexto = CriarContexto();
        await contexto.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public UmPassimDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<UmPassimDbContext>();
        UmPassimDbContext.Configurar(options, ConnectionString);
        return new UmPassimDbContext(options.Options);
    }

    public async Task<Usuario> CriarUsuarioAsync()
    {
        var sufixo = Guid.NewGuid().ToString("N")[..12];
        var usuario = new Usuario
        {
            Nome = "Usuário " + sufixo,
            Email = sufixo + "@exemplo.com",
            NormalizedEmail = (sufixo + "@exemplo.com").ToUpperInvariant(),
        };

        await using var contexto = CriarContexto();
        contexto.Users.Add(usuario);
        await contexto.SaveChangesAsync();
        return usuario;
    }
}

[CollectionDefinition(Nome)]
public sealed class ColecaoPostgres : ICollectionFixture<PostgresFixture>
{
    public const string Nome = "postgres";
}
