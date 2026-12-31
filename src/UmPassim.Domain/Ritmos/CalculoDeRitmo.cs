using UmPassim.Domain.Comum;
using UmPassim.Domain.Parcelas;

namespace UmPassim.Domain.Ritmos;

/// <summary>Compara o realizado com o esperado, sempre desde o início do plano vigente.</summary>
public static class CalculoDeRitmo
{
    private const int SemanasComecando = 2;
    private const decimal LimiteNoRitmo = 0.90m;
    private const decimal LimiteAtencao = 0.70m;

    /// <param name="realizado">Soma das semanas fechadas do plano vigente.</param>
    public static Ritmo Semanal(int realizado, RitmoSemanal plano, int semanasFechadas)
    {
        if (realizado < 0 || semanasFechadas < 0)
            throw new RegraDeNegocioException("quantidade_invalida", "A quantidade não pode ser negativa.");

        var indice = Indice(realizado, (decimal)plano.Normal * semanasFechadas);

        return new(indice, semanasFechadas < SemanasComecando ? SituacaoDoRitmo.Comecando : Situacao(indice));
    }

    /// <param name="guardadoPorMes">Um valor por mês fechado do plano vigente; zero quando nada foi guardado.</param>
    public static Ritmo Mensal(IReadOnlyCollection<decimal> guardadoPorMes, ParcelaMensal plano)
    {
        if (guardadoPorMes.Any(valor => valor < 0))
            throw new RegraDeNegocioException("valor_invalido", "O valor não pode ser negativo.");
        if (guardadoPorMes.Count == 0)
            return new(null, SituacaoDoRitmo.Comecando);

        var indice = Indice(guardadoPorMes.Sum(), plano.Normal * guardadoPorMes.Count);
        var situacao = Situacao(indice);

        // Quem cumpriu o mês apertado combinado, todos os meses, não recebe pedido para rever.
        if (situacao == SituacaoDoRitmo.Rever && guardadoPorMes.All(valor => valor >= plano.Apertado))
            situacao = SituacaoDoRitmo.Atencao;

        return new(indice, situacao);
    }

    private static decimal? Indice(decimal realizado, decimal esperado) => esperado == 0 ? null : realizado / esperado;

    private static SituacaoDoRitmo Situacao(decimal? indice) => indice switch
    {
        null or >= LimiteNoRitmo => SituacaoDoRitmo.NoRitmo,
        >= LimiteAtencao => SituacaoDoRitmo.Atencao,
        _ => SituacaoDoRitmo.Rever
    };
}
