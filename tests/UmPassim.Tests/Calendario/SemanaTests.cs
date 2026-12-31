using UmPassim.Domain.Calendario;
using static UmPassim.Tests.Valores;

namespace UmPassim.Tests.Calendario;

public class SemanaTests
{
    [Theory]
    [InlineData("2027-01-04", "2027-01-04")]
    [InlineData("2027-01-07", "2027-01-04")]
    [InlineData("2027-01-10", "2027-01-04")]
    [InlineData("2027-01-01", "2026-12-28")]
    public void Semana_vai_de_segunda_a_domingo(string data, string segunda)
    {
        var semana = Semana.De(Data(data));

        Assert.Equal(Data(segunda), semana.Inicio);
        Assert.Equal(DayOfWeek.Sunday, semana.Fim.DayOfWeek);
        Assert.Equal(Data(segunda).AddDays(6), semana.Fim);
    }

    [Theory]
    [InlineData("2026-12-31", "2027-01-01", "2027-01-04")] // exemplo da especificação
    [InlineData("2026-12-10", "2027-01-01", "2027-01-04")] // nunca antes do ciclo
    [InlineData("2027-03-10", "2027-01-01", "2027-03-15")] // no meio do ano
    [InlineData("2027-03-14", "2027-01-01", "2027-03-15")] // domingo
    [InlineData("2027-03-15", "2027-01-01", "2027-03-22")] // segunda começa na seguinte
    [InlineData("2028-12-20", "2029-01-01", "2029-01-01")] // ciclo que já começa numa segunda
    public void Primeira_semana_e_a_da_segunda_depois_da_criacao(string criacao, string ciclo, string esperada) =>
        Assert.Equal(Data(esperada), Semana.Primeira(Data(criacao), Data(ciclo)).Inicio);
}
