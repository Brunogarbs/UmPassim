using UmPassim.Domain.Calendario;
using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Comum;
using static UmPassim.Tests.Valores;

namespace UmPassim.Tests.CheckIns;

public class CheckInTests
{
    private static readonly Semana PrimeiraDoAno = Semana.De(new(2027, 1, 4));

    [Theory]
    [InlineData("2027-01-09", false)]
    [InlineData("2027-01-10", true)]
    [InlineData("2027-01-13", true)]
    [InlineData("2027-01-17", true)]
    [InlineData("2027-01-18", false)]
    public void Semana_se_fecha_do_domingo_dela_ate_o_domingo_seguinte(string hoje, bool pode) =>
        Assert.Equal(pode, CheckIn.PodeFechar(PrimeiraDoAno, Data(hoje)));

    [Theory]
    [InlineData("2027-01-16", "2027-01-04")]
    [InlineData("2027-01-17", "2027-01-04,2027-01-11")]
    [InlineData("2027-01-18", "2027-01-11")]
    public void No_domingo_da_para_fechar_a_semana_e_a_anterior(string hoje, string semanas) =>
        Assert.Equal(semanas.Split(',').Select(Data), CheckIn.ParaFechar(Data(hoje)).Select(s => s.Inicio));

    [Fact]
    public void Guarda_motivos_sem_repetir_e_a_proxima_semana()
    {
        var checkIn = new CheckIn(Guid.NewGuid(), PrimeiraDoAno, new(2027, 1, 10), [Motivo.Viagem, Motivo.Cansaco, Motivo.Viagem], PlanoDaSemana.Minima);

        Assert.Equal([Motivo.Cansaco, Motivo.Viagem], checkIn.Motivos);
        Assert.Equal((new DateOnly(2027, 1, 4), PlanoDaSemana.Minima), (checkIn.Semana, checkIn.ProximaSemana));
    }

    [Fact]
    public void Depois_do_prazo_nao_se_refaz()
    {
        var checkIn = new CheckIn(Guid.NewGuid(), PrimeiraDoAno, new(2027, 1, 10), [], PlanoDaSemana.Normal);

        var erro = Assert.Throws<RegraDeNegocioException>(() => checkIn.Refazer(new(2027, 1, 18), [], PlanoDaSemana.Minima));
        Assert.Equal("fora_do_check_in", erro.Codigo);
    }
}
