using System.Security.Claims;
using UmPassim.Api.Autenticacao;
using UmPassim.Api.Comum;
using UmPassim.Api.Metas;
using UmPassim.Domain.Calendario;
using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;

namespace UmPassim.Api.Semanas;

public static class CalendarioEndpoints
{
    public sealed record RegistroResponse(Guid MetaId, DateOnly Data, int Quantidade);

    /// <param name="Inicio">A segunda-feira da semana.</param>
    /// <param name="Mes">O dia em que o mês fecha, quando é nesta semana.</param>
    /// <param name="Feito">Já houve check-in; ainda dá para refazer.</param>
    public sealed record ParaFecharResponse(DateOnly Inicio, DateOnly? Mes, bool Feito);

    /// <param name="Fechamento">O último domingo do mês.</param>
    public sealed record MesSemValorResponse(Guid MetaId, string Titulo, DateOnly Fechamento);

    /// <param name="Registros">Só das metas semanais, nos dias do mês.</param>
    /// <param name="ParaFechar">Da semana mais antiga para a mais nova.</param>
    /// <param name="MesesSemValor">Meses que fecharam sozinhos sem a pessoa dizer quanto guardou.</param>
    public sealed record CalendarioResponse(
        DateOnly Hoje, IReadOnlyList<SemanaResponse> Semanas, IReadOnlyList<RegistroResponse> Registros,
        IReadOnlyList<ParaFecharResponse> ParaFechar, IReadOnlyList<MesSemValorResponse> MesesSemValor);

    public static void MapCalendario(this IEndpointRouteBuilder app) => app.MapGet("/calendar/{ano:int}/{mes:int}", Ver).WithTags("Semana");

    private static async Task<IResult> Ver(int ano, int mes, ClaimsPrincipal principal, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        if (ano is < 2000 or > 2100 || mes is < 1 or > 12)
            return new Validacao().Erro("mes", "Este mês não existe no calendário.").Resultado();

        var usuarioId = principal.UsuarioId();
        var hoje = await agenda.HojeAsync(usuarioId, ct);
        var (primeiro, ultimo) = (new DateOnly(ano, mes, 1), new DateOnly(ano, mes, DateTime.DaysInMonth(ano, mes)));
        var semanas = new List<Semana>();
        for (var semana = Semana.De(primeiro); semana.Inicio <= ultimo; semana = Semana.De(semana.Inicio.AddDays(7)))
            semanas.Add(semana);

        var metas = await acompanhamentos.MetasAsync(usuarioId, ct);
        var registros = await acompanhamentos.RegistrosAsync(usuarioId, semanas[0].Inicio, semanas[^1].Fim, ct);
        var checkIns = await acompanhamentos.CheckInsAsync(usuarioId, semanas[0].Inicio.AddDays(-7), semanas[^1].Inicio, ct);
        var paraFechar = CheckIn.ParaFechar(hoje).Where(s => Acompanhamentos.TemOQueFechar(s, metas)).ToList();
        var fechadas = (await acompanhamentos.CheckInsAsync(usuarioId, hoje.AddDays(-14), hoje, ct)).Select(c => c.Semana).ToHashSet();
        var semanais = metas.Where(m => m.Tipo!.Acompanhamento == Acompanhamento.Semanal).Select(m => m.Id).ToHashSet();

        return Results.Ok(new CalendarioResponse(
            hoje,
            [.. semanas.Select(s => SemanaResponse.De(BalancoDaSemana.De(s, metas, registros), Acompanhamentos.PlanoEscolhido(checkIns, s), hoje))],
            [.. registros.Where(r => semanais.Contains(r.MetaId) && r.Data >= primeiro && r.Data <= ultimo)
                .Select(r => new RegistroResponse(r.MetaId, r.Data, (int)r.Quantidade))],
            [.. paraFechar.Select(s => new ParaFecharResponse(s.Inicio, FechamentoDoMes.EhFechamento(s.Fim) ? s.Fim : null, fechadas.Contains(s.Inicio)))],
            SemValor(metas, await acompanhamentos.DoDinheiroAsync(usuarioId, metas, ct), hoje)));
    }

    private static List<MesSemValorResponse> SemValor(List<Meta> metas, List<Registro> guardado, DateOnly hoje)
    {
        var informados = guardado.Select(r => (r.MetaId, r.Data)).ToHashSet();
        return [.. from meta in metas
            where meta.Tipo!.Acompanhamento == Acompanhamento.Dinheiro
            from fechamento in Fechamentos(meta, hoje)
            where !CheckIn.PodeFechar(Semana.De(fechamento), hoje) && !informados.Contains((meta.Id, fechamento))
            orderby fechamento
            select new MesSemValorResponse(meta.Id, meta.Titulo, fechamento)];
    }

    /// <summary>Os fechamentos da meta que já passaram, do mais antigo para o mais novo.</summary>
    internal static IEnumerable<DateOnly> Fechamentos(Meta meta, DateOnly hoje)
    {
        var inicio = meta.Planos.Min(p => p.VigenteDesde);
        for (var mes = new DateOnly(inicio.Year, inicio.Month, 1); FechamentoDoMes.De(mes) is var fechamento && fechamento <= hoje; mes = mes.AddMonths(1))
            if (meta.PlanoDoMes(fechamento) is not null)
                yield return fechamento;
    }
}
