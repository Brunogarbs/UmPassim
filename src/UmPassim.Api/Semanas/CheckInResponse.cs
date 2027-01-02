using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Pulos;
using UmPassim.Domain.Registros;

namespace UmPassim.Api.Semanas;

/// <param name="Feito">Nas semanas que terminaram neste mês.</param>
public sealed record NoMesResponse(int Feito, int Normal);

/// <param name="NoMes">Só quando o mês fecha junto.</param>
public sealed record MetaNoCheckInResponse(
    Guid Id, string Titulo, string? Porque, Unidade Unidade, int Feito, int Normal, int Minimo, bool AbaixoDoMinimo, NoMesResponse? NoMes);

/// <param name="Normal">Refeito com o que já foi guardado nos meses anteriores.</param>
/// <param name="Conta">Nula até a pessoa dizer quanto guardou.</param>
public sealed record DinheiroNoCheckInResponse(Guid Id, string Titulo, bool Divida, decimal Normal, decimal Apertado, decimal? Valor, ContaDoMes? Conta);

/// <param name="Diferenca">Em relação a quanto era no começo da meta.</param>
/// <param name="RitmoRapido">Chegar no prazo pediria mudar o peso depressa demais.</param>
public sealed record MedidaNoCheckInResponse(
    Guid MetaId, string Titulo, Medida Medida, string Unidade, decimal ValorInicial, decimal ValorDesejado, decimal? Valor, decimal? Diferenca, bool RitmoRapido);

public sealed record MetaNaProximaResponse(string Titulo, Unidade Unidade, int Normal, int Minimo);

public sealed record ProximaSemanaResponse(IReadOnlyList<MetaNaProximaResponse> Metas, int MinutosNormal, int MinutosMinimo);

public sealed record FechamentoResponse(IReadOnlyList<Motivo> Motivos, PlanoDaSemana ProximaSemana);

/// <param name="Mes">O dia em que o mês fecha, quando é nesta semana.</param>
/// <param name="PulosDoMes">As semanas do mês que já correram, até esta.</param>
/// <param name="ProximaSemana">Nula quando nenhuma meta semanal corre nela.</param>
/// <param name="Fechamento">Nulo até o check-in ser feito.</param>
public sealed record CheckInResponse(
    DateOnly Inicio, DateOnly Fim, DateOnly? Mes, Pulo? Pulo, IReadOnlyList<Pulo> PulosDoMes, IReadOnlyList<MetaNoCheckInResponse> Metas,
    IReadOnlyList<DinheiroNoCheckInResponse> Dinheiro, IReadOnlyList<MedidaNoCheckInResponse> Medidas,
    ProximaSemanaResponse? ProximaSemana, FechamentoResponse? Fechamento);
