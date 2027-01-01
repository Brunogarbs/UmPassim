using UmPassim.Api.Comum;
using UmPassim.Domain.Metas;

namespace UmPassim.Api.Metas;

public sealed record MedidaRequest(Medida? Medida, decimal? Hoje, decimal? Desejado);

/// <summary>As respostas sobre uma meta, como vêm da tela. O que falta é a prévia quem aponta.</summary>
public sealed record PlanoRequest(
    Area? Area,
    Subcategoria? Subcategoria,
    DateOnly? Prazo,
    string? OndeQuerChegar,
    string? Esporte,
    ObjetivoNoEsporte? ObjetivoNoEsporte,
    int? RitmoNormal,
    int? RitmoMinimo,
    decimal? ValorDesejado,
    decimal? ValorInicial,
    decimal? JurosAoMes,
    int? PercentualApertado,
    IReadOnlyList<MedidaRequest>? Medidas,
    int? Total)
{
    private const int MaximoDeMedidas = 10;

    /// <summary>Só o formato. As regras são do domínio (ver <see cref="Pendencias"/>).</summary>
    public void Validar(Validacao validacao, string prefixo = "")
    {
        validacao
            .Obrigatorio(prefixo + "area", Area)
            .TextoOpcional(prefixo + "ondeQuerChegar", OndeQuerChegar, Meta.TamanhoDaChegada)
            .TextoOpcional(prefixo + "esporte", Esporte, Meta.TamanhoDoEsporte);
        if (Medidas is { } medidas && (medidas.Count > MaximoDeMedidas || medidas.Any(m => m?.Medida is null)))
            validacao.Erro(prefixo + "medidas", "Confira as medidas.");
    }

    public DadosDaMeta ParaDados() => new(
        Area!.Value, Subcategoria, Prazo, OndeQuerChegar, Esporte, ObjetivoNoEsporte, RitmoNormal, RitmoMinimo,
        ValorDesejado, ValorInicial, JurosAoMes, PercentualApertado ?? 70,
        Medidas?.Select(m => new DadosDaMedida(m.Medida!.Value, m.Hoje, m.Desejado)).ToList(), Total);
}
