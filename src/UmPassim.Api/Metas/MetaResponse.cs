using UmPassim.Domain.Metas;
using UmPassim.Domain.Parcelas;
using UmPassim.Domain.Replanejamento;

namespace UmPassim.Api.Metas;

public sealed record IndicadorResponse(Medida Medida, string Unidade, decimal ValorInicial, decimal ValorDesejado);

/// <param name="Motivo">A saída escolhida ao replanejar. Nulo no primeiro plano e no que volta do Radar.</param>
public sealed record PlanoResponse(
    int Versao, TipoDeSaida? Motivo, DateOnly VigenteDesde, DateOnly Prazo, Unidade? Unidade, int? RitmoNormal, int? RitmoMinimo,
    decimal? ValorDesejado, decimal? ValorInicial, decimal? JurosAoMes, decimal? Parcela, decimal? ParcelaApertada);

/// <param name="Plano">O mais novo, que pode ainda não ter começado. No Radar, o último que a meta teve.</param>
/// <param name="ComecouEm">Quando a meta correu pela primeira vez.</param>
/// <param name="PlanosAnteriores">Do mais novo para o mais antigo.</param>
public sealed record MetaResponse(
    Guid Id, Area Area, Subcategoria? Subcategoria, string Titulo, string? Porque, string? OndeQuerChegar, string? Esporte,
    ObjetivoNoEsporte? ObjetivoNoEsporte, SituacaoDaMeta Situacao, bool FaltaDizerAondeChegar,
    PlanoResponse? Plano, DateOnly? ComecouEm, IReadOnlyList<PlanoResponse> PlanosAnteriores, IReadOnlyList<IndicadorResponse> Indicadores)
{
    public static MetaResponse De(Meta m) => new(
        m.Id, m.Area, m.Subcategoria, m.Titulo, m.Porque, m.OndeQuerChegar, m.Esporte, m.ObjetivoNoEsporte, m.Situacao, m.FaltaDizerAondeChegar,
        m.PlanoVigente is { } p ? Montar(p, m.Tipo!) : null,
        m.ComecouEm,
        [.. m.Planos.OrderByDescending(p => p.Versao).Skip(1).Select(p => Montar(p, m.Tipo!))],
        [.. m.Indicadores.OrderBy(i => i.Medida).Select(i => new IndicadorResponse(i.Medida, i.Medida.Unidade(), i.ValorInicial, i.ValorDesejado))]);

    private static PlanoResponse Montar(Plano p, TipoDeMeta tipo) => new(
        p.Versao, p.Motivo, p.VigenteDesde, p.Prazo, tipo.Unidade, p.RitmoNormal, p.RitmoMinimo, p.ValorDesejado, p.ValorInicial, p.JurosAoMes, p.Parcela,
        p.Parcela is { } parcela ? ParcelaMensal.De(parcela, p.PercentualApertado!.Value).Apertado : null);
}
