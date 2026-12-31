using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Ritmos;

/// <summary>Quantidades combinadas para a semana normal e para a semana mínima.</summary>
public sealed record RitmoSemanal
{
    public RitmoSemanal(int normal, int minimo)
    {
        if (minimo < 1 || minimo > normal)
            throw new RegraDeNegocioException("ritmo_invalido", "O mínimo vai de 1 até o ritmo normal.");

        (Normal, Minimo) = (normal, minimo);
    }

    public int Normal { get; }

    public int Minimo { get; }
}
