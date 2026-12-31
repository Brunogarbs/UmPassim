using UmPassim.Domain.Comum;
using UmPassim.Domain.Replanejamento;
using UmPassim.Domain.Ritmos;
using static UmPassim.Domain.Replanejamento.TipoDeSaida;

namespace UmPassim.Tests.Replanejamento;

public class ReplanejamentoSemanalTests
{
    [Theory]
    [InlineData(3, 3)] // o mínimo continua
    [InlineData(2, 2)] // o mínimo desce junto
    [InlineData(1, 1)]
    public void Semana_mais_leve_ajusta_o_minimo_ao_novo_normal(int cabe, int minimo) =>
        Assert.Equal<SaidaSemanal>(
            [
                new(SemanaMaisLeve, new(cabe, minimo)),
                new(ManterPlano, new(4, 3)),
                new(GuardarNoRadar, null)
            ],
            ReplanejamentoSemanal.Saidas(new RitmoSemanal(4, 3), cabe));

    [Theory]
    [InlineData(4, 4)]
    [InlineData(4, 5)]
    [InlineData(1, 1)]
    public void Semana_mais_leve_precisa_ser_menor_que_a_atual(int normal, int cabe) =>
        Assert.Equal([ManterPlano, GuardarNoRadar],
            ReplanejamentoSemanal.Saidas(new RitmoSemanal(normal, 1), cabe).Select(saida => saida.Tipo));

    [Fact]
    public void Ritmo_zero_e_recusado() =>
        Assert.Throws<RegraDeNegocioException>(() => ReplanejamentoSemanal.Saidas(new RitmoSemanal(4, 3), 0));
}
