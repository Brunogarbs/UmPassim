using Microsoft.EntityFrameworkCore;
using UmPassim.Domain.Ciclos;
using UmPassim.Infra.Identidade;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Metas;

/// <summary>Que dia é hoje para a pessoa e em que ciclo ela está.</summary>
public sealed class Agenda(UmPassimDbContext banco, TimeProvider relogio)
{
    public async Task<DateOnly> HojeAsync(Guid usuarioId, CancellationToken ct) =>
        Fusos.Hoje(await banco.Users.Where(u => u.Id == usuarioId).Select(u => u.Fuso).SingleAsync(ct), relogio);

    /// <summary>O ciclo mais novo que ainda não terminou, ou nulo.</summary>
    public Task<Ciclo?> CicloAsync(Guid usuarioId, DateOnly hoje, CancellationToken ct) =>
        banco.Ciclos.Where(c => c.UsuarioId == usuarioId && c.Fim >= hoje).OrderByDescending(c => c.Inicio).FirstOrDefaultAsync(ct);

    /// <summary>
    /// Segura a linha da pessoa até o fim da transação: dois pedidos ao mesmo tempo não passam juntos pelo limite de metas.
    /// </summary>
    public Task TravarAsync(Guid usuarioId, CancellationToken ct) =>
        banco.Database.ExecuteSqlAsync($"select 1 from usuarios where id = {usuarioId} for update", ct);
}
