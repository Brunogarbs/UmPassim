using UmPassim.Domain.Calendario;
using static UmPassim.Tests.Valores;

namespace UmPassim.Tests.Calendario;

public class FechamentoDoMesTests
{
    [Theory]
    [InlineData(2027, 1, "2027-01-31")]
    [InlineData(2027, 3, "2027-03-28")]
    [InlineData(2027, 2, "2027-02-28")]
    [InlineData(2028, 2, "2028-02-27")]
    [InlineData(2027, 12, "2027-12-26")]
    public void Mes_fecha_no_ultimo_domingo(int ano, int mes, string esperado)
    {
        Assert.Equal(Data(esperado), FechamentoDoMes.De(ano, mes));
        Assert.True(FechamentoDoMes.EhFechamento(Data(esperado)));
        Assert.False(FechamentoDoMes.EhFechamento(Data(esperado).AddDays(-7)));
    }
}
