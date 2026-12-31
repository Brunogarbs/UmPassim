using Microsoft.EntityFrameworkCore;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Infra.Tests;

[Collection(ColecaoPostgres.Nome)]
public class MigrationsTests(PostgresFixture banco)
{
    [Fact]
    public async Task Modelo_nao_tem_mudancas_sem_migration()
    {
        await using var contexto = banco.CriarContexto();

        Assert.False(contexto.Database.HasPendingModelChanges(),
            "O modelo mudou sem migration. Rode: dotnet ef migrations add <Nome> --project src/UmPassim.Infra --output-dir Persistencia/Migrations");
        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
    }
}
