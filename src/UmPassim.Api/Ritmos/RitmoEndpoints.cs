using System.Security.Claims;
using UmPassim.Api.Autenticacao;
using UmPassim.Api.Metas;
using UmPassim.Api.Semanas;
using UmPassim.Domain.Calendario;
using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Pulos;
using UmPassim.Domain.Registros;
using UmPassim.Domain.Ritmos;

namespace UmPassim.Api.Ritmos;

public static class RitmoEndpoints
{
    /// <summary>Quantas semanas a trilha mostra.</summary>
    private const int SemanasNaTrilha = 12;

    /// <param name="Atual">A última medição ou, sem nenhuma, o valor do começo.</param>
    /// <param name="Distancia">Quanto falta mudar. Zero quando chegou.</param>
    public sealed record MedidaNoRitmoResponse(Medida Medida, string Unidade, decimal ValorInicial, decimal ValorDesejado, decimal Atual, decimal Distancia);

    /// <param name="Situacao">Nula nas metas de medição, que não têm índice.</param>
    /// <param name="Indice">Realizado ÷ esperado. Nulo antes do primeiro período fechado.</param>
    /// <param name="Periodos">Semanas fechadas ou meses informados do plano vigente.</param>
    /// <param name="Inicio">Quando o plano vigente começa. Pode ser no futuro, logo depois de replanejar.</param>
    /// <param name="PedeRevisao">A tela convida a rever o plano.</param>
    /// <param name="MesSemValor">O mês mais antigo que fechou sem a pessoa dizer quanto foi.</param>
    public sealed record MetaNoRitmoResponse(
        Guid Id, string Titulo, Unidade? Unidade, bool Divida, SituacaoDoRitmo? Situacao, decimal? Indice, decimal Realizado, decimal Esperado, int Periodos,
        DateOnly Inicio, DateOnly Prazo, bool PrazoVencido, bool Alcancada, bool PedeRevisao, DateOnly? MesSemValor, IReadOnlyList<MedidaNoRitmoResponse> Medidas);

    /// <param name="Sequencia">Semanas fechadas seguidas com pulo alto ou baixo.</param>
    /// <param name="Pulos">As últimas semanas fechadas, da mais antiga para a mais nova.</param>
    public sealed record RitmoResponse(DateOnly Hoje, int Sequencia, IReadOnlyList<Pulo> Pulos, IReadOnlyList<MetaNoRitmoResponse> Metas);

    public static void MapRitmo(this IEndpointRouteBuilder app) => app.MapGet("/pace", Ver).WithTags("Ritmo");

    private static async Task<IResult> Ver(ClaimsPrincipal principal, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var hoje = await agenda.HojeAsync(usuarioId, ct);
        var metas = await acompanhamentos.MetasAsync(usuarioId, ct);
        var semanais = metas.Where(m => m.Tipo!.Acompanhamento == Acompanhamento.Semanal).ToList();
        var desde = semanais.Min(m => m.ComecouEm) ?? hoje;
        var registros = await acompanhamentos.RegistrosAsync(usuarioId, DateOnly.MinValue, hoje, ct);
        var fechadas = await acompanhamentos.FechadasAsync(usuarioId, desde, hoje, ct);

        // Semana sem nenhuma meta semanal não tem pulo: é pulada, sem quebrar a sequência.
        var porSemana = registros.ToLookup(r => Semana.De(r.Data).Inicio);
        var pulos = fechadas.Select(s => BalancoDaSemana.De(s, semanais, porSemana[s.Inicio]).Pulo).OfType<Pulo>().ToList();

        return Results.Ok(new RitmoResponse(
            hoje,
            CalculoDoPulo.Sequencia(pulos),
            [.. pulos.TakeLast(SemanasNaTrilha)],
            [.. metas.Where(m => m.Situacao == SituacaoDaMeta.Ativa).Select(m => Montar(m, registros, fechadas, hoje))]));
    }

    private static MetaNoRitmoResponse Montar(Meta meta, List<Registro> registros, List<Semana> fechadas, DateOnly hoje)
    {
        var plano = meta.PlanoVigente!;
        var ritmo = De(meta, registros, fechadas, hoje);
        return new(
            meta.Id, meta.Titulo, meta.Tipo!.Unidade, meta.Subcategoria == Subcategoria.QuitarDivida,
            ritmo?.Ritmo.Situacao, ritmo?.Ritmo.Indice, ritmo?.Realizado ?? 0, ritmo?.Esperado ?? 0, ritmo?.Periodos ?? 0,
            plano.VigenteDesde, plano.Prazo, plano.Prazo < hoje, ritmo?.Alcancada ?? false, ritmo?.PedeRevisao ?? false,
            ritmo?.MesesSemValor is [var mes, ..] ? mes : null,
            meta.Tipo.Acompanhamento == Acompanhamento.Medicao
                ? [.. meta.Indicadores.OrderBy(i => i.Medida).Select(i => new MedidaNoRitmoResponse(
                    i.Medida, i.Medida.Unidade(), i.ValorInicial, i.ValorDesejado, i.Ultima?.Valor ?? i.ValorInicial, i.Distancia))]
                : []);
    }

    /// <summary>Nulo nas metas de medição.</summary>
    internal static RitmoDaMeta? De(Meta meta, IReadOnlyCollection<Registro> registros, IEnumerable<Semana> fechadas, DateOnly hoje) => meta.Tipo!.Acompanhamento switch
    {
        Acompanhamento.Semanal => RitmoDaMeta.Semanal(meta, registros, fechadas, hoje),
        Acompanhamento.Dinheiro => RitmoDaMeta.DeDinheiro(meta, registros, hoje),
        _ => null,
    };
}
