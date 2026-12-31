using UmPassim.Domain.Calendario;
using UmPassim.Domain.Comum;
using static UmPassim.Tests.Valores;

namespace UmPassim.Tests.Calendario;

public class PrazoTests
{
    [Theory]
    [InlineData("2026-11-30", 2026)]
    [InlineData("2026-12-01", 2027)]
    [InlineData("2027-01-01", 2027)]
    public void Em_dezembro_o_ciclo_novo_e_o_do_ano_seguinte(string hoje, int ano) =>
        Assert.Equal(ano, Prazo.AnoDoCicloNovo(Data(hoje)));

    [Fact]
    public void Prazo_sugerido_e_o_ultimo_dia_do_ano_do_ciclo() =>
        Assert.Equal(new DateOnly(2027, 12, 31), Prazo.Sugerido(2027));

    [Theory]
    [InlineData("2027-01-01", "2027-12-31", 12)] // exemplo da especificação
    [InlineData("2026-12-31", "2027-12-31", 12)] // criada antes do ciclo
    [InlineData("2027-03-20", "2027-12-31", 10)] // o mês da criação conta
    [InlineData("2027-01-01", "2028-06-30", 18)]
    [InlineData("2027-05-10", "2027-05-31", 1)]
    public void Meses_contam_o_inicio_e_o_prazo(string criacao, string prazo, int meses) =>
        Assert.Equal(meses, Prazo.Meses(Data(criacao), new DateOnly(2027, 1, 1), Data(prazo)));

    [Fact]
    public void Prazo_antes_do_inicio_do_ciclo_e_recusado()
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() =>
            Prazo.Meses(new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 1), new DateOnly(2026, 12, 31)));

        Assert.Equal("prazo_antes_do_inicio", erro.Codigo);
    }

    [Theory]
    [InlineData("2027-03-28", "2027-12-31", 9)]
    [InlineData("2027-01-31", "2027-12-31", 11)]
    [InlineData("2027-12-26", "2027-12-31", 0)]
    [InlineData("2028-02-27", "2027-12-31", 0)]
    public void Meses_restantes_comecam_depois_do_ultimo_fechamento(string fechamento, string prazo, int meses) =>
        Assert.Equal(meses, Prazo.MesesRestantes(Data(fechamento), Data(prazo)));
}
