using UmPassim.Domain.Ritmos;

namespace UmPassim.Domain.Replanejamento;

/// <param name="Ritmo">Ritmo do plano novo. Nulo em <see cref="TipoDeSaida.GuardarNoRadar"/>, que não cria plano.</param>
public sealed record SaidaSemanal(TipoDeSaida Tipo, RitmoSemanal? Ritmo);
