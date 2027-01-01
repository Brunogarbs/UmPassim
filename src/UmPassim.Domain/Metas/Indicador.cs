using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Metas;

/// <summary>Um número que a meta quer levar de um valor a outro: peso, medidas, livros ou aulas.</summary>
public sealed class Indicador : Entidade
{
    private Indicador() { }

    internal Indicador(Medida medida, decimal valorInicial, decimal valorDesejado) =>
        (Medida, ValorInicial, ValorDesejado) = (medida, valorInicial, valorDesejado);

    public Medida Medida { get; private set; }

    public decimal ValorInicial { get; private set; }

    public decimal ValorDesejado { get; private set; }
}
