using UmPassim.Domain.Comum;
using UmPassim.Domain.Replanejamento;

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

    /// <summary>A versão seguinte: começa igual à anterior, com prazo e motivo próprios.</summary>
    private Plano(Plano anterior, DateOnly vigenteDesde, DateOnly prazo, TipoDeSaida motivo)
    {
        (Versao, VigenteDesde, Prazo, Motivo) = (anterior.Versao + 1, vigenteDesde, prazo, motivo);
        (RitmoNormal, RitmoMinimo) = (anterior.RitmoNormal, anterior.RitmoMinimo);
        (ValorDesejado, ValorInicial, Parcela) = (anterior.ValorDesejado, anterior.ValorInicial, anterior.Parcela);
        (PercentualApertado, JurosAoMes) = (anterior.PercentualApertado, anterior.JurosAoMes);
    }

    internal Plano Seguinte(SaidaSemanal saida, DateOnly vigenteDesde, DateOnly prazo) =>
        new(this, vigenteDesde, prazo, saida.Tipo) { RitmoNormal = saida.Ritmo!.Normal, RitmoMinimo = saida.Ritmo.Minimo };

    /// <summary>O valor de partida não muda: o que já foi guardado continua nos registros.</summary>
    internal Plano Seguinte(SaidaDeDinheiro saida, DateOnly vigenteDesde) =>
        new(this, vigenteDesde, saida.Prazo, saida.Tipo)
        {
            Parcela = saida.PorMes,
            ValorDesejado = saida.Tipo == TipoDeSaida.DiminuirValor ? saida.ValorDesejado : ValorDesejado,
        };

    internal void Encerrar(DateOnly em) => EncerradoEm = em;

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
    public TipoDeSaida? Motivo { get; private set; }

    /// <summary>A segunda-feira em que a meta deixou de correr, quando foi guardada no Radar.</summary>
    public DateOnly? EncerradoEm { get; private set; }
}
