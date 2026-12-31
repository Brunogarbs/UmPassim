using UmPassim.Domain.Comum;
using UmPassim.Domain.Parcelas;
using static UmPassim.Tests.Valores;

namespace UmPassim.Tests.Parcelas;

public class CalculoDeParcelaTests
{
    [Theory]
    [InlineData("40000", "0", 12, 70, "3334", "2334")]
    [InlineData("40000", "0", 12, 60, "3334", "2000")]
    [InlineData("40000", "5000", 18, 60, "1945", "1167")]
    public void Exemplos_de_juntar_dinheiro(
        string desejado, string guardado, int meses, int percentual, string normal, string apertado)
    {
        var parcela = CalculoDeParcela.Juntar(Dec(desejado), Dec(guardado), meses, percentual);

        Assert.Equal(Dec(normal), parcela.Normal);
        Assert.Equal(Dec(apertado), parcela.Apertado);
    }

    [Theory]
    [InlineData("2334", "3425")]
    [InlineData("3334", "3334")]
    public void Parcela_e_refeita_no_fechamento_de_janeiro(string guardado, string normal) =>
        Assert.Equal(Dec(normal), CalculoDeParcela.Juntar(40000, Dec(guardado), 11).Normal);

    [Theory]
    [InlineData(null, "1000", "700")]
    [InlineData("0", "1000", "700")]
    [InlineData("2.5", "1170", "819")]
    public void Exemplos_de_divida(string? juros, string normal, string apertado)
    {
        var parcela = CalculoDeParcela.Quitar(12000, juros is null ? null : Dec(juros), 12);

        Assert.Equal(Dec(normal), parcela.Normal);
        Assert.Equal(Dec(apertado), parcela.Apertado);
    }

    [Fact]
    public void Mes_apertado_e_setenta_por_cento_do_normal() =>
        Assert.Equal(700, ParcelaMensal.De(1000).Apertado);

    [Fact]
    public void Meio_real_do_mes_apertado_arredonda_para_cima() =>
        Assert.Equal(1362, ParcelaMensal.De(1945).Apertado); // 1.361,50

    [Theory]
    [InlineData("40000")]
    [InlineData("45000")]
    public void Quem_ja_tem_o_valor_nao_tem_parcela(string guardado) =>
        Assert.Equal(0, CalculoDeParcela.Juntar(40000, Dec(guardado), 12).Normal);

    [Fact]
    public void Divida_com_juros_refeita_no_fechamento_mantem_a_parcela()
    {
        var saldo = Divida.Saldo(12000, 2.5m, [1170]);

        Assert.Equal(11130, saldo);
        Assert.Equal(1170, CalculoDeParcela.Quitar(saldo, 2.5m, 11).Normal);
    }

    [Theory]
    [InlineData("0", 12)]
    [InlineData("2.5", 12)]
    [InlineData("0.01", 60)]
    [InlineData("14", 36)]
    public void Pagar_a_parcela_todo_mes_quita_a_divida_no_prazo(string juros, int meses)
    {
        var parcela = CalculoDeParcela.Quitar(12000, Dec(juros), meses).Normal;

        Assert.Equal(0, Divida.Saldo(12000, Dec(juros), Enumerable.Repeat(parcela, meses)));
        Assert.True(Divida.Saldo(12000, Dec(juros), Enumerable.Repeat(parcela - 1, meses)) > 0);
    }

    [Fact]
    public void Parcela_exata_com_juros_nao_sobe_um_real_pelo_arredondamento() =>
        Assert.Equal(1100, CalculoDeParcela.Quitar(1000, 10, 1).Normal);

    [Fact]
    public void Prazo_longo_com_juros_altos_nao_estoura() =>
        Assert.Equal(12000, CalculoDeParcela.Quitar(12000, 100, 1200).Normal);

    [Fact]
    public void Mes_sem_pagamento_soma_os_juros_ao_saldo() =>
        Assert.Equal(1210, Divida.Saldo(1000, 10, [0, 0]));

    [Fact]
    public void Valores_invalidos_sao_recusados()
    {
        Recusa("prazo_encerrado", () => CalculoDeParcela.Juntar(40000, 0, 0));
        Recusa("prazo_encerrado", () => CalculoDeParcela.Quitar(12000, null, 0));
        Recusa("valor_invalido", () => CalculoDeParcela.Juntar(-1, 0, 12));
        Recusa("valor_invalido", () => CalculoDeParcela.Juntar(1, -1, 12));
        Recusa("valor_invalido", () => Divida.Saldo(1000, null, [-1]));
        Recusa("juros_invalidos", () => CalculoDeParcela.Quitar(12000, -1, 12));
        Recusa("percentual_apertado_invalido", () => CalculoDeParcela.Juntar(40000, 0, 12, 50));
    }

    private static void Recusa(string codigo, Func<object> acao) =>
        Assert.Equal(codigo, Assert.Throws<RegraDeNegocioException>(acao).Codigo);
}
