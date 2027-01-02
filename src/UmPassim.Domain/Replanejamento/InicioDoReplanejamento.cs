using UmPassim.Domain.Calendario;
using UmPassim.Domain.Metas;

namespace UmPassim.Domain.Replanejamento;

/// <summary>Quando um plano novo passa a valer. Nunca antes do atual, que pode ainda nem ter começado.</summary>
public static class InicioDoReplanejamento
{
    /// <summary>A próxima segunda-feira.</summary>
    public static DateOnly DaSemana(Plano atual, DateOnly hoje) => Depois(Semana.De(hoje).Inicio.AddDays(7), atual.VigenteDesde);

    /// <summary>O primeiro dia do mês seguinte ao último que fechou.</summary>
    public static DateOnly DoMes(Plano atual, DateOnly hoje) => Depois(PrimeiroDoMes(UltimoFechamento(atual, hoje).AddMonths(1)), atual.VigenteDesde);

    /// <summary>O último mês que já fechou ou, se o plano ainda não passou por nenhum, o mês anterior ao começo dele.</summary>
    internal static DateOnly UltimoFechamento(Plano atual, DateOnly hoje)
    {
        var desteMes = FechamentoDoMes.De(hoje);
        var ultimo = desteMes <= hoje ? desteMes : FechamentoDoMes.De(hoje.AddMonths(-1));
        return Depois(ultimo, FechamentoDoMes.De(atual.VigenteDesde.AddMonths(-1)));
    }

    private static DateOnly PrimeiroDoMes(DateOnly data) => new(data.Year, data.Month, 1);

    private static DateOnly Depois(DateOnly a, DateOnly b) => a > b ? a : b;
}
