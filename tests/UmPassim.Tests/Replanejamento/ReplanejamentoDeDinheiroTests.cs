using UmPassim.Domain.Comum;
using UmPassim.Domain.Parcelas;
using UmPassim.Domain.Replanejamento;
using static UmPassim.Domain.Replanejamento.TipoDeSaida;

namespace UmPassim.Tests.Replanejamento;

public class ReplanejamentoDeDinheiroTests
{
    private static readonly DateOnly Marco = new(2027, 3, 28);
    private static readonly DateOnly Dezembro = new(2027, 12, 31);

    [Fact]
    public void Exemplo_com_dois_mil_por_mes() =>
        Assert.Equal<SaidaDeDinheiro>(
            [
                new(ChegarMaisTarde, 40000, 2000, 17, new(2028, 8, 31)),
                new(DiminuirValor, 24000, 2000, 9, Dezembro),
                new(ManterValorEData, 40000, 3778, 9, Dezembro)
            ],
            ReplanejamentoDeDinheiro.Juntar(40000, 6000, 2000, Marco, Dezembro));

    [Fact]
    public void Exemplo_com_3334_chega_em_fevereiro_de_2028() =>
        Assert.Equal(
            new SaidaDeDinheiro(ChegarMaisTarde, 40000, 3091, 11, new(2028, 2, 29)),
            ReplanejamentoDeDinheiro.Juntar(40000, 6000, 3334, Marco, Dezembro)[0]);

    [Theory]
    [InlineData(3778)]
    [InlineData(3800)]
    public void Se_o_que_cabe_cobre_a_parcela_so_aparece_manter(int cabe) =>
        Assert.Equal<SaidaDeDinheiro>(
            [new(ManterValorEData, 40000, 3778, 9, Dezembro)],
            ReplanejamentoDeDinheiro.Juntar(40000, 6000, cabe, Marco, Dezembro));

    [Fact]
    public void Com_o_prazo_vencido_so_da_para_chegar_mais_tarde() =>
        Assert.Equal<SaidaDeDinheiro>(
            [new(ChegarMaisTarde, 40000, 2000, 5, new(2028, 5, 31))],
            ReplanejamentoDeDinheiro.Juntar(40000, 30000, 2000, new(2027, 12, 26), Dezembro));

    [Theory]
    [InlineData(95, true)] // 34.000 ÷ 95 = 358 meses
    [InlineData(94, false)] // 362 meses
    public void Chegar_mais_tarde_vai_ate_trinta_anos(int cabe, bool oferece) =>
        Assert.Equal(oferece, ReplanejamentoDeDinheiro.Juntar(40000, 6000, cabe, Marco, Dezembro).Any(saida => saida.Tipo == ChegarMaisTarde));

    [Fact]
    public void Prazo_fora_do_calendario_nao_e_oferecido() =>
        Assert.DoesNotContain(
            ReplanejamentoDeDinheiro.Juntar(1_000_000_000, 0, 1, Marco, Dezembro), saida => saida.Tipo == ChegarMaisTarde);

    [Fact]
    public void Divida_com_juros_demora_o_tempo_real_e_nao_tem_valor_a_diminuir()
    {
        // 12.000 a 2,5% com 819 por mês: 19 meses (sem os juros pareceriam 15).
        var saidas = ReplanejamentoDeDinheiro.Quitar(12000, 2.5m, 819, Marco, Dezembro);

        Assert.Equal([ChegarMaisTarde, ManterValorEData], saidas.Select(saida => saida.Tipo));
        Assert.Equal(19, saidas[0].Meses);
        Assert.Equal(new DateOnly(2028, 10, 31), saidas[0].Prazo);
        Assert.Equal(0, Divida.Saldo(12000, 2.5m, Enumerable.Repeat(819m, 19)));
        Assert.True(Divida.Saldo(12000, 2.5m, Enumerable.Repeat(819m, 18)) > 0);
    }

    [Fact]
    public void Divida_sem_juros_divide_o_saldo_pelo_que_cabe() =>
        Assert.Equal(15, ReplanejamentoDeDinheiro.Quitar(12000, null, 819, Marco, Dezembro)[0].Meses);

    [Theory]
    [InlineData(300)] // só os juros do mês
    [InlineData(200)]
    public void Valor_que_nao_cobre_os_juros_nao_oferece_chegar_mais_tarde(int cabe) =>
        Assert.Equal([ManterValorEData],
            ReplanejamentoDeDinheiro.Quitar(12000, 2.5m, cabe, Marco, Dezembro).Select(saida => saida.Tipo));

    [Fact]
    public void Divida_que_cabe_ate_o_prazo_so_mantem() =>
        Assert.Equal([ManterValorEData],
            ReplanejamentoDeDinheiro.Quitar(12000, 2.5m, 1600, Marco, Dezembro).Select(saida => saida.Tipo));

    [Fact]
    public void Entradas_invalidas_sao_recusadas()
    {
        Assert.Equal("valor_invalido", Assert.Throws<RegraDeNegocioException>(() =>
            ReplanejamentoDeDinheiro.Juntar(40000, 6000, 0, Marco, Dezembro)).Codigo);
        Assert.Equal("meta_ja_alcancada", Assert.Throws<RegraDeNegocioException>(() =>
            ReplanejamentoDeDinheiro.Juntar(40000, 40000, 100, Marco, Dezembro)).Codigo);
    }
}
