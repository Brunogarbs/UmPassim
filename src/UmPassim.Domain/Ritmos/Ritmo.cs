namespace UmPassim.Domain.Ritmos;

/// <param name="Indice">Realizado ÷ esperado, sem arredondar. Nulo quando ainda não se esperava nada.</param>
public sealed record Ritmo(decimal? Indice, SituacaoDoRitmo Situacao);
