using UmPassim.Domain.Comum;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;
using static UmPassim.Tests.Registros.MetasDeTeste;
using static UmPassim.Tests.Valores;

namespace UmPassim.Tests.Registros;

public class RegistroTests
{
    private static readonly DateOnly Hoje = new(2027, 2, 10);

    private static string Codigo(Meta meta, string data, decimal quantidade) =>
        Assert.Throws<RegraDeNegocioException>(() => new Registro(meta, Data(data), quantidade, Hoje)).Codigo;

    [Fact]
    public void Dia_futuro_fica_bloqueado_e_dia_passado_pode_ser_corrigido()
    {
        Assert.Equal("dia_futuro", Codigo(Treino(), "2027-02-11", 1));

        var registro = new Registro(Idioma(), new(2027, 1, 5), 2, Hoje);
        registro.Corrigir(Idioma(), 3, Hoje);
        Assert.Equal(3, registro.Quantidade);
    }

    [Fact]
    public void Antes_da_primeira_semana_nao_se_marca() => Assert.Equal("dia_fora_do_plano", Codigo(Treino(), "2027-01-03", 1));

    [Theory]
    [InlineData("2")]
    [InlineData("-1")]
    [InlineData("0.5")]
    public void Treino_e_sim_ou_nao_no_dia(string quantidade) => Assert.Equal("quantidade_invalida", Codigo(Treino(), "2027-01-04", Dec(quantidade)));

    [Fact]
    public void Hora_aceita_quantidade_ate_o_tamanho_do_dia()
    {
        Assert.Equal(24, new Registro(Idioma(), new(2027, 1, 4), 24, Hoje).Quantidade);
        Assert.Equal("quantidade_invalida", Codigo(Idioma(), "2027-01-04", 25));
    }

    [Fact]
    public void Dinheiro_se_registra_so_no_fechamento_do_mes()
    {
        Assert.Equal(2334, new Registro(Juntar(), new(2027, 1, 31), 2334, Hoje).Quantidade);
        Assert.Equal("mes_fora_do_plano", Codigo(Juntar(), "2027-01-30", 2334));
        Assert.Equal("quantidade_invalida", Codigo(Juntar(), "2027-01-31", -1));
    }

    [Fact]
    public void O_mes_da_criacao_conta_mesmo_depois_do_ultimo_domingo()
    {
        var meta = Juntar(criacao: new(2027, 3, 29));

        Assert.NotNull(meta.PlanoDoMes(new(2027, 3, 28)));
        Assert.Null(meta.PlanoDoMes(new(2027, 2, 28)));
    }

    [Fact]
    public void Peso_se_mede_no_check_in_e_nao_no_dia() => Assert.Equal("meta_sem_registro", Codigo(Peso(), "2027-01-31", 80));

    [Fact]
    public void Medir_de_novo_no_mesmo_dia_corrige()
    {
        var peso = Assert.Single(Peso().Indicadores);
        var dia = new DateOnly(2027, 1, 31);

        peso.Medir(dia, 81);
        peso.Medir(dia, 80.5m);
        Assert.Equal(80.5m, Assert.Single(peso.Medicoes).Valor);

        peso.Medir(dia, null);
        Assert.Empty(peso.Medicoes);
        Assert.Throws<RegraDeNegocioException>(() => peso.Medir(dia, 0));
    }
}
