using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Metas;

/// <summary>Um número que a meta quer levar de um valor a outro: peso, medidas, livros ou aulas.</summary>
public sealed class Indicador : Entidade
{
    private readonly List<Medicao> _medicoes = [];

    private Indicador() { }

    internal Indicador(Medida medida, decimal valorInicial, decimal valorDesejado) =>
        (Medida, ValorInicial, ValorDesejado) = (medida, valorInicial, valorDesejado);

    public Medida Medida { get; private set; }

    public decimal ValorInicial { get; private set; }

    public decimal ValorDesejado { get; private set; }

    public IReadOnlyList<Medicao> Medicoes => _medicoes;

    public decimal? ValorEm(DateOnly data) => _medicoes.SingleOrDefault(m => m.Data == data)?.Valor;

    /// <summary>Uma medição por dia: medir de novo corrige a anterior. Nulo apaga.</summary>
    public void Medir(DateOnly data, decimal? valor)
    {
        if (!Medida.EhDoCorpo())
            throw new RegraDeNegocioException("meta_sem_medicao", "Este indicador não é medido no check-in.");
        if (valor is { } medido && !Medidas.Aceita(medido))
            throw new RegraDeNegocioException("medida_invalida", "Confira a medida.");

        _medicoes.RemoveAll(m => m.Data == data && m.Valor != valor);
        if (valor is { } novo && ValorEm(data) is null)
            _medicoes.Add(new(data, novo));
    }
}
