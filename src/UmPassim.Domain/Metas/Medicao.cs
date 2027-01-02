using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Metas;

/// <summary>Quanto um indicador marcou num dia.</summary>
public sealed class Medicao : Entidade
{
    private Medicao() { }

    internal Medicao(DateOnly data, decimal valor) => (Data, Valor) = (data, valor);

    public DateOnly Data { get; private set; }

    public decimal Valor { get; private set; }
}
