namespace UmPassim.Domain.Calendario;

/// <summary>O mês fecha no último domingo dele.</summary>
public static class FechamentoDoMes
{
    public static DateOnly De(int ano, int mes)
    {
        var ultimoDia = new DateOnly(ano, mes, DateTime.DaysInMonth(ano, mes));
        return ultimoDia.AddDays(-(int)ultimoDia.DayOfWeek);
    }

    public static DateOnly De(DateOnly data) => De(data.Year, data.Month);

    public static bool EhFechamento(DateOnly data) => data == De(data.Year, data.Month);
}
