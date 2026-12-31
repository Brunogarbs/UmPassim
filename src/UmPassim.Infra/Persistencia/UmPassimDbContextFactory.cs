using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UmPassim.Infra.Persistencia;

/// <summary>
/// Usada só pelo <c>dotnet ef</c> (migrations), sem precisar subir a Api.
/// Lê <c>ConnectionStrings__UmPassim</c> do ambiente; sem ela, usa o Postgres do docker-compose.
/// </summary>
internal sealed class UmPassimDbContextFactory : IDesignTimeDbContextFactory<UmPassimDbContext>
{
    private const string ConnectionStringDeDesenvolvimento =
        "Host=localhost;Port=5433;Database=umpassim;Username=umpassim;Password=umpassim_dev";

    public UmPassimDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable($"ConnectionStrings__{UmPassimDbContext.NomeDaConnectionString}")
            ?? ConnectionStringDeDesenvolvimento;

        var options = new DbContextOptionsBuilder<UmPassimDbContext>();
        UmPassimDbContext.Configurar(options, connectionString);
        return new UmPassimDbContext(options.Options);
    }
}
