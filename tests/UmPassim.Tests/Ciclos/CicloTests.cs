using UmPassim.Domain.Ciclos;

namespace UmPassim.Tests.Ciclos;

public class CicloTests
{
    [Theory]
    [InlineData("2026-12-01", 2027)]
    [InlineData("2027-01-01", 2027)]
    [InlineData("2027-11-30", 2027)]
    public void Em_dezembro_o_ciclo_novo_e_o_do_ano_seguinte(string hoje, int ano)
    {
        var ciclo = Ciclo.Novo(Guid.NewGuid(), Valores.Data(hoje));

        Assert.Equal(new DateOnly(ano, 1, 1), ciclo.Inicio);
        Assert.Equal(new DateOnly(ano, 12, 31), ciclo.Fim);
        Assert.Equal(ano.ToString(), ciclo.Titulo);
    }
}
