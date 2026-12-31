using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Parcelas;

public static class Divida
{
    /// <summary>Quanto ainda se deve: a cada mês fechado entram os juros e sai o que foi pago (zero se nada foi).</summary>
    public static decimal Saldo(decimal devido, decimal? jurosAoMes, IEnumerable<decimal> pagoPorMes)
    {
        if (devido < 0)
            throw new RegraDeNegocioException("valor_invalido", "O valor não pode ser negativo.");

        var taxa = Taxa(jurosAoMes);
        var saldo = devido;
        foreach (var pago in pagoPorMes)
        {
            if (pago < 0)
                throw new RegraDeNegocioException("valor_invalido", "O valor não pode ser negativo.");

            saldo = Math.Max(0, saldo * (1 + taxa) - pago);
        }

        return saldo;
    }

    internal static decimal Taxa(decimal? jurosAoMes) => (jurosAoMes ?? 0) switch
    {
        < 0 or > 100 => throw new RegraDeNegocioException("juros_invalidos", "Os juros ao mês vão de 0% a 100%."),
        var juros => juros / 100
    };
}
