namespace UmPassim.Domain.Metas;

/// <summary>As contas de um plano ainda não gravado. O que falta responder vem nas pendências, e a conta dele fica nula.</summary>
/// <param name="FaltaDizerAondeChegar">Não impede a meta, só vira lembrete.</param>
public sealed record Previa(
    DateOnly? PrazoMinimo,
    int? Meses,
    int? Semanas,
    PreviaDeDinheiro? Dinheiro,
    PreviaSemanal? Semanal,
    IReadOnlyList<PreviaDeMedida> Medidas,
    bool FaltaDizerAondeChegar,
    IReadOnlyList<Pendencia> Pendencias);

/// <param name="ExtraPorMesApertado">Quanto cada mês apertado acrescenta aos outros. Nulo com um mês só ou em dívida.</param>
/// <param name="TotalPago">Só em dívida.</param>
/// <param name="TotalDeJuros">Só em dívida com juros.</param>
public sealed record PreviaDeDinheiro(
    decimal Falta, decimal Normal, decimal Apertado, decimal? ExtraPorMesApertado, decimal? TotalPago, decimal? TotalDeJuros);

/// <param name="LivrosPorMes">Só na leitura.</param>
/// <param name="MinutosPorLivro">Só na leitura, no ritmo normal.</param>
/// <param name="SemanasParaTerminar">Só no curso, no ritmo normal.</param>
/// <param name="AulasPorSemanaNecessarias">Só no curso que não termina até o prazo no ritmo normal.</param>
public sealed record PreviaSemanal(
    Unidade Unidade,
    int MinutosPorUnidade,
    int MinutosNormal,
    int MinutosMinimo,
    int? TotalNormal,
    int? TotalMinimo,
    decimal? LivrosPorMes = null,
    int? MinutosPorLivro = null,
    int? SemanasParaTerminar = null,
    int? AulasPorSemanaNecessarias = null);

/// <param name="Diferenca">Negativa quando é para diminuir.</param>
/// <param name="RitmoRapido">Peso mudando mais de 0,9 kg por semana.</param>
public sealed record PreviaDeMedida(Medida Medida, decimal Diferenca, decimal PorMes, bool RitmoRapido);
