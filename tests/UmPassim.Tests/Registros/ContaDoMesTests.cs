using UmPassim.Domain.Registros;
using static UmPassim.Tests.Registros.MetasDeTeste;
using static UmPassim.Tests.Valores;

namespace UmPassim.Tests.Registros;

public class ContaDoMesTests
{
    private static readonly DateOnly Janeiro = new(2027, 1, 31);
    private static readonly DateOnly Fevereiro = new(2027, 2, 28);
    private static readonly DateOnly Hoje = new(2027, 12, 31);

    [Theory]
    [InlineData("2334", "37666", "3425", "91")]
    [InlineData("3334", "36666", "3334", "0")]
    [InlineData("0", "40000", "3637", "303")]
    public void Parcela_e_refeita_a_cada_fechamento(string guardou, string falta, string parcela, string aMais) =>
        Assert.Equal(new(Dec(falta), 11, Dec(parcela), Dec(aMais)), ContaDoMes.De(Juntar(), [], Janeiro, Dec(guardou)));

    [Fact]
    public void Sugestao_do_mes_considera_os_anteriores()
    {
        var meta = Juntar();

        Assert.Equal(3334, ContaDoMes.Sugerida(meta, [], Janeiro).Normal);
        var fevereiro = ContaDoMes.Sugerida(meta, [new(meta, Janeiro, 2334, Hoje)], Fevereiro);
        Assert.Equal((3425m, 2398m), (fevereiro.Normal, fevereiro.Apertado));
    }

    [Fact]
    public void O_valor_novo_vale_no_lugar_do_gravado()
    {
        var meta = Juntar();
        Registro[] registros = [new(meta, Janeiro, 1000, Hoje), new(meta, Fevereiro, 1000, Hoje)];

        Assert.Equal(36000, ContaDoMes.De(meta, registros, Fevereiro, 3000).Falta);
        // Corrigir janeiro não soma o que veio depois.
        Assert.Equal(37000, ContaDoMes.De(meta, registros, Janeiro, 3000).Falta);
    }

    [Fact]
    public void Divida_soma_os_juros_antes_de_descontar_o_pago()
    {
        var conta = ContaDoMes.De(Divida(12000, 2.5m), [], Janeiro, 0);

        Assert.Equal((12300m, 11), (conta.Falta, conta.MesesRestantes));
        Assert.True(conta.AMaisQueOPlano > 0);
    }

    [Fact]
    public void No_ultimo_mes_nao_ha_parcela_seguinte() =>
        Assert.Equal(new(30000, 0, null, 0), ContaDoMes.De(Juntar(prazo: new(2027, 1, 31)), [], Janeiro, 10000));
}
