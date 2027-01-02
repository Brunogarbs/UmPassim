using System.Security.Claims;
using UmPassim.Api.Autenticacao;
using UmPassim.Api.Comum;
using UmPassim.Api.Metas;
using UmPassim.Domain.Calendario;
using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Semanas;

public static class CheckInsEndpoints
{
    public sealed record GuardadoRequest(Guid? MetaId, decimal? Valor);

    /// <param name="Valor">Nulo quando a pessoa não mediu.</param>
    public sealed record MedicaoRequest(Guid? MetaId, Medida? Medida, decimal? Valor);

    /// <param name="Semana">A segunda-feira da semana.</param>
    /// <param name="Guardado">Um valor por meta de dinheiro, quando o mês fecha junto.</param>
    public sealed record CheckInRequest(
        DateOnly? Semana, IReadOnlyList<Motivo>? Motivos, PlanoDaSemana? ProximaSemana, IReadOnlyList<GuardadoRequest?>? Guardado, IReadOnlyList<MedicaoRequest?>? Medicoes);

    private const int MaximoDeItens = 50;

    public static void MapCheckIns(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/check-ins").WithTags("Semana");
        grupo.MapGet("/{semana}", Ver);
        grupo.MapPost("/", Fechar);
    }

    /// <summary>O que o check-in da semana pergunta e, depois de feito, o resultado dela.</summary>
    private static async Task<IResult> Ver(DateOnly semana, ClaimsPrincipal principal, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        if (semana.DayOfWeek != DayOfWeek.Monday)
            return SemSegunda();
        var usuarioId = principal.UsuarioId();
        if (!CheckIn.PodeFechar(Semana.De(semana), await agenda.HojeAsync(usuarioId, ct)))
            return ForaDoCheckIn();
        return Results.Ok(await MontarAsync(usuarioId, Semana.De(semana), await acompanhamentos.MetasAsync(usuarioId, ct), acompanhamentos, ct));
    }

    /// <summary>Fecha a semana e, se for o caso, o mês. Enquanto der para fechar, repetir refaz o check-in.</summary>
    private static async Task<IResult> Fechar(
        CheckInRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        var validacao = new Validacao().Obrigatorio("semana", req.Semana);
        if (req.Semana is { DayOfWeek: not DayOfWeek.Monday })
            validacao.Erro("semana", "Uma semana começa na segunda-feira.");
        var (guardado, medicoes) = (req.Guardado ?? [], req.Medicoes ?? []);
        if (guardado.Count > MaximoDeItens || guardado.Any(g => g?.MetaId is null || g.Valor is null) || guardado.DistinctBy(g => g?.MetaId).Count() != guardado.Count)
            validacao.Erro("guardado", "Diga quanto guardou em cada meta.");
        if (medicoes.Count > MaximoDeItens || medicoes.Any(m => m?.MetaId is null || m.Medida is null) || medicoes.DistinctBy(m => (m?.MetaId, m?.Medida)).Count() != medicoes.Count)
            validacao.Erro("medicoes", "Confira as medidas.");
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuarioId = principal.UsuarioId();
        var semana = Semana.De(req.Semana!.Value);
        await using var transacao = await banco.Database.BeginTransactionAsync(ct);
        await agenda.TravarAsync(usuarioId, ct);

        var hoje = await agenda.HojeAsync(usuarioId, ct);
        if (!CheckIn.PodeFechar(semana, hoje))
            return ForaDoCheckIn();
        var metas = await acompanhamentos.MetasAsync(usuarioId, ct);
        if (!Acompanhamentos.TemOQueFechar(semana, metas))
            return Problemas.Regra("semana_sem_metas", "Nenhuma meta corria nesta semana.");

        if (FechamentoDoMes.EhFechamento(semana.Fim))
        {
            foreach (var meta in Acompanhamentos.DoMes(metas, semana.Fim, Acompanhamento.Dinheiro))
            {
                if (guardado.SingleOrDefault(g => g!.MetaId == meta.Id) is not { } informado)
                    return validacao.Erro("guardado", $"Diga quanto guardou em {meta.Titulo}.").Resultado();
                await RegistrosEndpoints.GravarAsync(banco, meta, semana.Fim, informado.Valor!.Value, hoje, ct);
            }
            foreach (var meta in Acompanhamentos.DoMes(metas, semana.Fim, Acompanhamento.Medicao))
                foreach (var indicador in meta.Indicadores)
                    indicador.Medir(semana.Fim, medicoes.SingleOrDefault(m => m!.MetaId == meta.Id && m.Medida == indicador.Medida)?.Valor);
        }

        // O motivo só faz sentido se algo ficou abaixo do mínimo.
        var balanco = BalancoDaSemana.De(semana, metas, await acompanhamentos.RegistrosAsync(usuarioId, semana.Inicio, semana.Fim, ct));
        var motivos = balanco.Metas.Any(m => m.AbaixoDoMinimo) ? req.Motivos ?? [] : [];
        var proxima = req.ProximaSemana ?? PlanoDaSemana.Normal;
        if ((await acompanhamentos.CheckInsAsync(usuarioId, semana.Inicio, semana.Inicio, ct)).SingleOrDefault() is { } feito)
            feito.Refazer(hoje, motivos, proxima);
        else
            banco.CheckIns.Add(new(usuarioId, semana, hoje, motivos, proxima));

        await banco.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
        return Results.Ok(await MontarAsync(usuarioId, semana, metas, acompanhamentos, ct));
    }

    private static async Task<CheckInResponse> MontarAsync(Guid usuarioId, Semana semana, List<Meta> metas, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        var fechamento = semana.Fim;
        var fechaOMes = FechamentoDoMes.EhFechamento(fechamento);
        var doMes = SemanasDoMes(semana).ToList();
        var registros = await acompanhamentos.RegistrosAsync(usuarioId, doMes[0].Inicio, semana.Fim, ct);
        var balancos = doMes.Select(s => BalancoDaSemana.De(s, metas, registros)).ToList();
        var guardado = fechaOMes ? await acompanhamentos.DoDinheiroAsync(usuarioId, metas, ct) : [];
        var proxima = BalancoDaSemana.De(Semana.De(semana.Inicio.AddDays(7)), metas, []).Metas;
        var feito = (await acompanhamentos.CheckInsAsync(usuarioId, semana.Inicio, semana.Inicio, ct)).SingleOrDefault();

        return new(
            semana.Inicio,
            semana.Fim,
            fechaOMes ? fechamento : null,
            balancos[^1].Pulo,
            [.. balancos.Select(b => b.Pulo).OfType<Domain.Pulos.Pulo>()],
            [.. balancos[^1].Metas.Select(m => new MetaNoCheckInResponse(
                m.Meta.Id, m.Meta.Titulo, m.Meta.Porque, m.Meta.Tipo!.Unidade!.Value, m.Feito, m.Ritmo.Normal, m.Ritmo.Minimo, m.AbaixoDoMinimo,
                fechaOMes ? NoMes(m.Meta, balancos) : null))],
            fechaOMes ? [.. Acompanhamentos.DoMes(metas, fechamento, Acompanhamento.Dinheiro).Select(m => Dinheiro(m, guardado, fechamento))] : [],
            fechaOMes ? [.. Acompanhamentos.DoMes(metas, fechamento, Acompanhamento.Medicao).SelectMany(m => Medidas(m, fechamento))] : [],
            proxima.Count == 0 ? null : new(
                [.. proxima.Select(m => new MetaNaProximaResponse(m.Meta.Titulo, m.Meta.Tipo!.Unidade!.Value, m.Ritmo.Normal, m.Ritmo.Minimo))],
                proxima.Sum(m => m.Ritmo.Normal * m.Meta.Tipo!.MinutosPorUnidade),
                proxima.Sum(m => m.Ritmo.Minimo * m.Meta.Tipo!.MinutosPorUnidade)),
            feito is null ? null : new(feito.Motivos, feito.ProximaSemana));
    }

    /// <summary>A semana é do mês em que ela termina, como o fechamento.</summary>
    private static IEnumerable<Semana> SemanasDoMes(Semana ate)
    {
        var primeira = Semana.De(new DateOnly(ate.Fim.Year, ate.Fim.Month, 1));
        for (var semana = primeira; semana.Inicio <= ate.Inicio; semana = Semana.De(semana.Inicio.AddDays(7)))
            yield return semana;
    }

    private static NoMesResponse NoMes(Meta meta, IEnumerable<BalancoDaSemana> balancos)
    {
        var dela = balancos.SelectMany(b => b.Metas).Where(m => m.Meta.Id == meta.Id).ToList();
        return new(dela.Sum(m => m.Feito), dela.Sum(m => m.Ritmo.Normal));
    }

    private static DinheiroNoCheckInResponse Dinheiro(Meta meta, List<Registro> guardado, DateOnly fechamento)
    {
        var sugerida = ContaDoMes.Sugerida(meta, guardado, fechamento);
        var valor = guardado.SingleOrDefault(r => r.MetaId == meta.Id && r.Data == fechamento)?.Quantidade;
        return new(
            meta.Id, meta.Titulo, meta.Subcategoria == Subcategoria.QuitarDivida, sugerida.Normal, sugerida.Apertado, valor,
            valor is { } informado ? ContaDoMes.De(meta, guardado, fechamento, informado) : null);
    }

    private static IEnumerable<MedidaNoCheckInResponse> Medidas(Meta meta, DateOnly fechamento)
    {
        var semanasAteOPrazo = (meta.PlanoDoMes(fechamento)!.Prazo.DayNumber - fechamento.DayNumber) / 7;
        return meta.Indicadores.OrderBy(i => i.Medida).Select(i =>
        {
            var valor = i.ValorEm(fechamento);
            return new MedidaNoCheckInResponse(
                meta.Id, meta.Titulo, i.Medida, i.Medida.Unidade(), i.ValorInicial, i.ValorDesejado, valor, valor - i.ValorInicial,
                valor is { } medido && CalculoDaPrevia.EhRitmoRapido(i.Medida, i.ValorDesejado - medido, semanasAteOPrazo));
        });
    }

    private static IResult SemSegunda() => new Validacao().Erro("semana", "Uma semana começa na segunda-feira.").Resultado();

    private static IResult ForaDoCheckIn() => Problemas.Regra("fora_do_check_in", "Uma semana se fecha do domingo dela até o domingo seguinte.");
}
