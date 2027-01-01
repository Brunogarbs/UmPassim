namespace UmPassim.Domain.Metas;

/// <summary>As respostas da pessoa ao montar o plano. Cada tipo de meta usa só as suas.</summary>
/// <param name="ValorInicial">Quanto já tem. Não existe em dívida.</param>
/// <param name="JurosAoMes">Em por cento, só em dívida.</param>
/// <param name="Total">Livros a ler ou aulas do curso.</param>
public sealed record DadosDaMeta(
    Area Area,
    Subcategoria? Subcategoria = null,
    DateOnly? Prazo = null,
    string? OndeQuerChegar = null,
    string? Esporte = null,
    ObjetivoNoEsporte? ObjetivoNoEsporte = null,
    int? RitmoNormal = null,
    int? RitmoMinimo = null,
    decimal? ValorDesejado = null,
    decimal? ValorInicial = null,
    decimal? JurosAoMes = null,
    int PercentualApertado = 70,
    IReadOnlyList<DadosDaMedida>? Medidas = null,
    int? Total = null);

public sealed record DadosDaMedida(Medida Medida, decimal? Hoje, decimal? Desejado);
