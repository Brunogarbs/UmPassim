using UmPassim.Domain.Metas;
using UmPassim.Domain.Parcelas;

namespace UmPassim.Api.Metas;

public sealed record IndicadorResponse(Medida Medida, string Unidade, decimal ValorInicial, decimal ValorDesejado);

public sealed record PlanoResponse(
    DateOnly VigenteDesde, DateOnly Prazo, Unidade? Unidade, int? RitmoNormal, int? RitmoMinimo,
    decimal? ValorDesejado, decimal? ValorInicial, decimal? JurosAoMes, decimal? Parcela, decimal? ParcelaApertada);

public sealed record MetaResponse(
    Guid Id, Area Area, Subcategoria? Subcategoria, string Titulo, string? Porque, string? OndeQuerChegar, string? Esporte,
    ObjetivoNoEsporte? ObjetivoNoEsporte, SituacaoDaMeta Situacao, bool FaltaDizerAondeChegar,
    PlanoResponse? Plano, IReadOnlyList<IndicadorResponse> Indicadores)
{
    public static MetaResponse De(Meta m) => new(
        m.Id, m.Area, m.Subcategoria, m.Titulo, m.Porque, m.OndeQuerChegar, m.Esporte, m.ObjetivoNoEsporte, m.Situacao, m.FaltaDizerAondeChegar,
        m.PlanoVigente is { } p ? Montar(p, TipoDeMeta.De(m.Area, m.Subcategoria)) : null,
        [.. m.Indicadores.OrderBy(i => i.Medida).Select(i => new IndicadorResponse(i.Medida, i.Medida.Unidade(), i.ValorInicial, i.ValorDesejado))]);

    private static PlanoResponse Montar(Plano p, TipoDeMeta tipo) => new(
        p.VigenteDesde, p.Prazo, tipo.Unidade, p.RitmoNormal, p.RitmoMinimo, p.ValorDesejado, p.ValorInicial, p.JurosAoMes, p.Parcela,
        p.Parcela is { } parcela ? ParcelaMensal.De(parcela, p.PercentualApertado!.Value).Apertado : null);
}
