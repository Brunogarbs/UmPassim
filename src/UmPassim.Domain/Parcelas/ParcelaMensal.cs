using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Parcelas;

/// <summary>Quanto separar no mês normal e no mês apertado, em reais inteiros.</summary>
public sealed record ParcelaMensal
{
    private ParcelaMensal(decimal normal, decimal apertado) => (Normal, Apertado) = (normal, apertado);

    public decimal Normal { get; }

    public decimal Apertado { get; }

    public static ParcelaMensal De(decimal normal, int percentualApertado = 70)
    {
        if (normal < 0)
            throw new RegraDeNegocioException("valor_invalido", "O valor não pode ser negativo.");
        if (percentualApertado is not (60 or 70))
            throw new RegraDeNegocioException("percentual_apertado_invalido", "O mês apertado é de 60% ou 70% do normal.");

        return new(normal, Math.Round(normal * percentualApertado / 100, MidpointRounding.AwayFromZero));
    }
}
