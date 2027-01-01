using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using UmPassim.Api.Autenticacao;
using UmPassim.Domain.Ciclos;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Metas;

public static class CiclosEndpoints
{
    /// <param name="Iniciado">Falso quando é só o ciclo que a pessoa começaria hoje.</param>
    public sealed record CicloResponse(string Titulo, DateOnly Inicio, DateOnly Fim, bool Iniciado)
    {
        public static CicloResponse De(Ciclo ciclo, bool iniciado) => new(ciclo.Titulo, ciclo.Inicio, ciclo.Fim, iniciado);
    }

    public static void MapCiclos(this IEndpointRouteBuilder app) => app.MapPost("/cycles", Criar).WithTags("Metas");

    /// <summary>Começa o ciclo da vez. Repetir o pedido devolve o mesmo ciclo.</summary>
    private static async Task<IResult> Criar(ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        await using var transacao = await banco.Database.BeginTransactionAsync(ct);
        await agenda.TravarAsync(usuarioId, ct);

        var novo = Ciclo.Novo(usuarioId, await agenda.HojeAsync(usuarioId, ct));
        if (await banco.Ciclos.SingleOrDefaultAsync(c => c.UsuarioId == usuarioId && c.Inicio == novo.Inicio, ct) is { } existente)
            return Results.Ok(CicloResponse.De(existente, iniciado: true));

        banco.Ciclos.Add(novo);
        await banco.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
        return Results.Created((string?)null, CicloResponse.De(novo, iniciado: true));
    }
}
