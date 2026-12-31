using UmPassim.Domain.Ritmos;

namespace UmPassim.Domain.Pulos;

/// <summary>O que foi feito numa semana em uma meta semanal ativa.</summary>
public sealed record MetaDaSemana(int Feito, RitmoSemanal Plano)
{
    public bool ChegouAoNormal => Feito >= Plano.Normal;

    public bool ChegouAoMinimo => Feito >= Plano.Minimo;
}
