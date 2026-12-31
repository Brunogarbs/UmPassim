using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Parcelas;

/// <summary>
/// Parcela mensal. A cada fechamento, a sugestão é refeita com a mesma conta:
/// o total guardado (ou o saldo da dívida) de hoje e os meses que restam.
/// </summary>
public static class CalculoDeParcela
{
    public static ParcelaMensal Juntar(decimal desejado, decimal guardado, int meses, int percentualApertado = 70)
    {
        ValidarValor(desejado);
        ValidarValor(guardado);
        ValidarMeses(meses);

        return ParcelaMensal.De(Math.Ceiling(Math.Max(0, desejado - guardado) / meses), percentualApertado);
    }

    /// <param name="saldo">Quanto a pessoa deve agora (ver <see cref="Divida.Saldo"/>).</param>
    /// <param name="jurosAoMes">Em por cento: 2,5 é 2,5% ao mês. Nulo ou zero é dívida sem juros.</param>
    public static ParcelaMensal Quitar(decimal saldo, decimal? jurosAoMes, int meses, int percentualApertado = 70)
    {
        ValidarValor(saldo);
        ValidarMeses(meses);

        var taxa = Divida.Taxa(jurosAoMes);
        var parcela = taxa == 0 ? saldo / meses : Price(saldo, taxa, meses);

        return ParcelaMensal.De(Math.Ceiling(parcela), percentualApertado);
    }

    // Divide em vez de elevar (1 + taxa)^meses, que estouraria o decimal em prazos longos.
    private static decimal Price(decimal saldo, decimal taxa, int meses)
    {
        var desconto = 1m;
        for (var mes = 0; mes < meses && desconto > 0; mes++)
            desconto /= 1 + taxa;

        // O arredondamento tira o resíduo da divisão, que faria o teto subir um real à toa.
        return Math.Round(saldo * taxa / (1 - desconto), 8);
    }

    private static void ValidarValor(decimal valor)
    {
        if (valor < 0)
            throw new RegraDeNegocioException("valor_invalido", "O valor não pode ser negativo.");
    }

    private static void ValidarMeses(int meses)
    {
        if (meses < 1)
            throw new RegraDeNegocioException("prazo_encerrado", "Não há mais meses até o prazo.");
    }
}
