using UmPassim.Domain.Comum;
using UmPassim.Domain.Parcelas;
using UmPassim.Domain.Ritmos;

namespace UmPassim.Tests.Ritmos;

public class CalculoDeRitmoTests
{
    [Theory]
    [InlineData(44, 4, 3, SituacaoDoRitmo.NoRitmo)]  // 44 de 48 treinos
    [InlineData(47, 5, 2, SituacaoDoRitmo.Atencao)]  // 47 de 60 dias
    [InlineData(14, 3, 1, SituacaoDoRitmo.Rever)]    // 14 de 36 horas
    public void Exemplos_semanais_em_doze_semanas(int feito, int normal, int minimo, SituacaoDoRitmo situacao) =>
        Assert.Equal(situacao, CalculoDeRitmo.Semanal(feito, new(normal, minimo), 12).Situacao);

    [Fact]
    public void Seis_mil_de_dez_mil_e_dois_pede_para_rever() =>
        Assert.Equal(SituacaoDoRitmo.Rever, CalculoDeRitmo.Mensal([2000, 2000, 2000], ParcelaMensal.De(3334)).Situacao);

    [Theory]
    [InlineData(900, SituacaoDoRitmo.NoRitmo)]
    [InlineData(899, SituacaoDoRitmo.Atencao)] // 0,899 não vira 0,90
    [InlineData(700, SituacaoDoRitmo.Atencao)]
    [InlineData(699, SituacaoDoRitmo.Rever)]
    public void Indice_e_comparado_sem_arredondar(int feito, SituacaoDoRitmo situacao) =>
        Assert.Equal(situacao, CalculoDeRitmo.Semanal(feito, new(10, 1), 100).Situacao);

    [Theory]
    [InlineData(0, SituacaoDoRitmo.Comecando)]
    [InlineData(1, SituacaoDoRitmo.Comecando)]
    [InlineData(2, SituacaoDoRitmo.Rever)]
    public void Duas_primeiras_semanas_sao_de_comeco(int semanasFechadas, SituacaoDoRitmo situacao) =>
        Assert.Equal(situacao, CalculoDeRitmo.Semanal(0, new(4, 3), semanasFechadas).Situacao);

    [Fact]
    public void Dinheiro_antes_do_primeiro_fechamento_esta_comecando() =>
        Assert.Equal(new Ritmo(null, SituacaoDoRitmo.Comecando), CalculoDeRitmo.Mensal([], ParcelaMensal.De(3334)));

    [Fact]
    public void Quem_guarda_o_mes_apertado_nao_precisa_rever()
    {
        Assert.Equal(SituacaoDoRitmo.Atencao, CalculoDeRitmo.Mensal([2000], ParcelaMensal.De(3334, 60)).Situacao);
        Assert.Equal(SituacaoDoRitmo.Atencao, CalculoDeRitmo.Mensal([701], ParcelaMensal.De(1002)).Situacao);
    }

    [Fact]
    public void Um_mes_abaixo_do_apertado_ja_pode_pedir_para_rever() =>
        Assert.Equal(SituacaoDoRitmo.Rever, CalculoDeRitmo.Mensal([2000, 1999], ParcelaMensal.De(3334, 60)).Situacao);

    [Fact]
    public void Mes_sem_guardar_conta_no_esperado() =>
        Assert.Equal(new Ritmo(0.5m, SituacaoDoRitmo.Rever), CalculoDeRitmo.Mensal([1000, 0], ParcelaMensal.De(1000)));

    [Fact]
    public void Sem_parcela_a_guardar_a_meta_esta_no_ritmo() =>
        Assert.Equal(new Ritmo(null, SituacaoDoRitmo.NoRitmo), CalculoDeRitmo.Mensal([0], ParcelaMensal.De(0)));

    [Theory]
    [InlineData(4, 0)]
    [InlineData(4, 5)]
    public void Minimo_vai_de_um_ate_o_normal(int normal, int minimo) =>
        Assert.Equal("ritmo_invalido",
            Assert.Throws<RegraDeNegocioException>(() => new RitmoSemanal(normal, minimo)).Codigo);

    [Fact]
    public void Quantidades_negativas_sao_recusadas()
    {
        Assert.Throws<RegraDeNegocioException>(() => CalculoDeRitmo.Semanal(-1, new(4, 3), 2));
        Assert.Throws<RegraDeNegocioException>(() => CalculoDeRitmo.Mensal([-1], ParcelaMensal.De(1000)));
    }
}
