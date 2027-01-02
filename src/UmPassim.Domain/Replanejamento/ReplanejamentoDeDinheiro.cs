using UmPassim.Domain.Calendario;
using UmPassim.Domain.Comum;
using UmPassim.Domain.Parcelas;

namespace UmPassim.Domain.Replanejamento;

/// <summary>
/// Saídas para quem informou quanto cabe por mês. Se o que cabe já cobre a parcela até o prazo,
/// só <see cref="TipoDeSaida.ManterValorEData"/> aparece. Com o prazo vencido, só dá para chegar mais tarde.
/// </summary>
public static class ReplanejamentoDeDinheiro
{
    /// <summary>O mesmo limite do prazo de uma meta: 30 anos.</summary>
    private const int MaximoDeMeses = 360;

    /// <param name="ultimoFechamento">Data do último mês fechado; o plano novo começa no mês seguinte.</param>
    public static IReadOnlyList<SaidaDeDinheiro> Juntar(
        decimal desejado, decimal guardado, decimal cabe, DateOnly ultimoFechamento, DateOnly prazo)
    {
        var falta = desejado - guardado;
        Validar(falta, cabe);

        var restantes = Prazo.MesesRestantes(ultimoFechamento, prazo);
        var manter = restantes == 0 ? null : Manter(
            desejado, CalculoDeParcela.Juntar(desejado, guardado, restantes), restantes, prazo);
        if (manter is not null && cabe >= manter.PorMes)
            return [manter];

        var saidas = new List<SaidaDeDinheiro>();
        if (ChegarMaisTarde(desejado, Math.Ceiling(falta / cabe), ultimoFechamento, meses => CalculoDeParcela.Juntar(desejado, guardado, meses)) is { } maisTarde)
            saidas.Add(maisTarde);
        if (manter is not null)
        {
            saidas.Add(new(TipoDeSaida.DiminuirValor, guardado + cabe * restantes, cabe, restantes, prazo));
            saidas.Add(manter);
        }

        return saidas;
    }

    /// <summary>
    /// Dívida não tem valor a diminuir, e chegar mais tarde só aparece se o que cabe cobre os juros do mês.
    /// </summary>
    /// <param name="saldo">Quanto a pessoa deve no último fechamento (ver <see cref="Divida.Saldo"/>).</param>
    public static IReadOnlyList<SaidaDeDinheiro> Quitar(
        decimal saldo, decimal? jurosAoMes, decimal cabe, DateOnly ultimoFechamento, DateOnly prazo)
    {
        Validar(saldo, cabe);

        var restantes = Prazo.MesesRestantes(ultimoFechamento, prazo);
        var manter = restantes == 0 ? null : Manter(
            saldo, CalculoDeParcela.Quitar(saldo, jurosAoMes, restantes), restantes, prazo);
        if (manter is not null && cabe >= manter.PorMes)
            return [manter];

        var saidas = new List<SaidaDeDinheiro>();
        if (MesesParaQuitar(saldo, Divida.Taxa(jurosAoMes), cabe) is { } quantos
            && ChegarMaisTarde(saldo, quantos, ultimoFechamento, meses => CalculoDeParcela.Quitar(saldo, jurosAoMes, meses)) is { } maisTarde)
            saidas.Add(maisTarde);
        if (manter is not null)
            saidas.Add(manter);

        return saidas;
    }

    private static SaidaDeDinheiro Manter(decimal valor, ParcelaMensal parcela, int meses, DateOnly prazo) =>
        new(TipoDeSaida.ManterValorEData, valor, parcela.Normal, meses, prazo);

    /// <summary>A parcela é refeita para os meses inteiros: quase sempre um pouco menos do que cabe.</summary>
    private static SaidaDeDinheiro? ChegarMaisTarde(decimal valor, decimal meses, DateOnly ultimoFechamento, Func<int, ParcelaMensal> parcela)
    {
        if (meses > MaximoDeMeses)
            return null;

        var ultimoMes = new DateOnly(ultimoFechamento.Year, ultimoFechamento.Month, 1).AddMonths((int)meses);
        var prazo = new DateOnly(ultimoMes.Year, ultimoMes.Month, DateTime.DaysInMonth(ultimoMes.Year, ultimoMes.Month));

        return new(TipoDeSaida.ChegarMaisTarde, valor, parcela((int)meses).Normal, (int)meses, prazo);
    }

    private static decimal? MesesParaQuitar(decimal saldo, decimal taxa, decimal cabe)
    {
        if (taxa == 0)
            return Math.Ceiling(saldo / cabe);
        if (cabe <= saldo * taxa)
            return null;

        var meses = 0;
        for (; saldo > 0 && meses <= MaximoDeMeses; meses++)
            saldo = saldo * (1 + taxa) - cabe;

        return meses;
    }

    private static void Validar(decimal falta, decimal cabe)
    {
        if (falta <= 0)
            throw new RegraDeNegocioException("meta_ja_alcancada", "Você já chegou ao valor desta meta.");
        if (cabe <= 0)
            throw new RegraDeNegocioException("valor_invalido", "Informe quanto cabe por mês.");
    }
}
