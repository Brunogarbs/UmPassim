namespace UmPassim.Domain.Replanejamento;

/// <param name="ValorDesejado">Total a juntar; na dívida, o saldo a quitar.</param>
/// <param name="Meses">Meses a partir do próximo.</param>
public sealed record SaidaDeDinheiro(TipoDeSaida Tipo, decimal ValorDesejado, decimal PorMes, int Meses, DateOnly Prazo);
