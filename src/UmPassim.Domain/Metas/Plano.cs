using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Metas;

/// <summary>Uma versão do combinado de uma meta. Replanejar cria outra; as antigas nunca mudam.</summary>
public sealed class Plano : Entidade
{
    private Plano() { }

    internal Plano(int versao, DateOnly vigenteDesde, DadosDaMeta dados, TipoDeMeta tipo, int meses)
    {
        Versao = versao;
        VigenteDesde = vigenteDesde;
        Prazo = dados.Prazo!.Value;

        if (tipo.Acompanhamento == Acompanhamento.Semanal)
            (RitmoNormal, RitmoMinimo) = (dados.RitmoNormal, dados.RitmoMinimo);

        if (tipo.Acompanhamento == Acompanhamento.Dinheiro)
        {
            var divida = dados.Subcategoria == Subcategoria.QuitarDivida;
            ValorDesejado = dados.ValorDesejado;
            ValorInicial = divida ? null : dados.ValorInicial ?? 0;
            JurosAoMes = divida && dados.JurosAoMes > 0 ? dados.JurosAoMes : null;
            PercentualApertado = dados.PercentualApertado;
            Parcela = CalculoDaPrevia.Parcela(dados, meses).Normal;
        }
    }

    public int Versao { get; private set; }

    public DateOnly VigenteDesde { get; private set; }

    public DateOnly Prazo { get; private set; }

    public int? RitmoNormal { get; private set; }

    public int? RitmoMinimo { get; private set; }

    public decimal? ValorDesejado { get; private set; }

    public decimal? ValorInicial { get; private set; }

    /// <summary>Quanto separar no mês normal.</summary>
    public decimal? Parcela { get; private set; }

    public int? PercentualApertado { get; private set; }

    public decimal? JurosAoMes { get; private set; }

    /// <summary>Por que o plano mudou. Nulo no primeiro.</summary>
    public string? Motivo { get; private set; }
}
