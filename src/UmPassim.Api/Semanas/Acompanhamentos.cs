using Microsoft.EntityFrameworkCore;
using UmPassim.Api.Metas;
using UmPassim.Domain.Calendario;
using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Semanas;

/// <summary>O que a pessoa combinou e o que ela fez, sempre só dela.</summary>
public sealed class Acompanhamentos(UmPassimDbContext banco)
{
    /// <summary>As que já tiveram plano: a guardada no Radar continua nas semanas em que correu.</summary>
    public Task<List<Meta>> MetasAsync(Guid usuarioId, CancellationToken ct) =>
        MetasEndpoints.Completas(banco, usuarioId).Include(m => m.Indicadores).ThenInclude(i => i.Medicoes)
            .Where(m => m.Planos.Any()).OrderBy(m => m.Area).ThenBy(m => m.Id).ToListAsync(ct);

    public Task<List<Registro>> RegistrosAsync(Guid usuarioId, DateOnly de, DateOnly ate, CancellationToken ct) =>
        banco.Registros.Where(r => r.UsuarioId == usuarioId && r.Data >= de && r.Data <= ate).ToListAsync(ct);

    /// <summary>O dinheiro guardado desde o começo: a conta do mês depende de todos os anteriores.</summary>
    public Task<List<Registro>> DoDinheiroAsync(Guid usuarioId, IEnumerable<Meta> metas, CancellationToken ct)
    {
        var ids = metas.Where(m => m.Tipo?.Acompanhamento == Acompanhamento.Dinheiro).Select(m => m.Id).ToList();
        return banco.Registros.Where(r => r.UsuarioId == usuarioId && ids.Contains(r.MetaId)).ToListAsync(ct);
    }

    public Task<List<CheckIn>> CheckInsAsync(Guid usuarioId, DateOnly de, DateOnly ate, CancellationToken ct) =>
        banco.CheckIns.Where(c => c.UsuarioId == usuarioId && c.Semana >= de && c.Semana <= ate).ToListAsync(ct);

    /// <summary>As semanas já fechadas desde um dia, da mais antiga para a mais nova.</summary>
    public async Task<List<Semana>> FechadasAsync(Guid usuarioId, DateOnly desde, DateOnly hoje, CancellationToken ct) =>
        [.. CheckIn.Fechadas(desde, hoje, (await CheckInsAsync(usuarioId, hoje.AddDays(-14), hoje, ct)).Select(c => c.Semana).ToHashSet())];

    public async Task<SemanaResponse> SemanaAsync(Guid usuarioId, Semana semana, DateOnly hoje, CancellationToken ct)
    {
        var anterior = semana.Inicio.AddDays(-7);
        var balanco = BalancoDaSemana.De(semana, await MetasAsync(usuarioId, ct), await RegistrosAsync(usuarioId, semana.Inicio, semana.Fim, ct));
        return SemanaResponse.De(balanco, PlanoEscolhido(await CheckInsAsync(usuarioId, anterior, anterior, ct), semana), hoje);
    }

    public static PlanoDaSemana PlanoEscolhido(IEnumerable<CheckIn> checkIns, Semana semana) =>
        checkIns.SingleOrDefault(c => c.Semana == semana.Inicio.AddDays(-7))?.ProximaSemana ?? PlanoDaSemana.Normal;

    /// <summary>As metas que se informam quando o mês fecha.</summary>
    public static IEnumerable<Meta> DoMes(IEnumerable<Meta> metas, DateOnly fechamento, Acompanhamento acompanhamento) =>
        metas.Where(m => m.Tipo!.Acompanhamento == acompanhamento && m.PlanoDoMes(fechamento) is not null);

    /// <summary>Há o que fechar na semana: uma meta semanal correndo ou, no fim do mês, uma mensal.</summary>
    public static bool TemOQueFechar(Semana semana, IReadOnlyCollection<Meta> metas) =>
        metas.Any(m => m.PlanoDaSemana(semana) is not null)
        || (FechamentoDoMes.EhFechamento(semana.Fim) && metas.Any(m => m.PlanoDoMes(semana.Fim) is not null));
}
