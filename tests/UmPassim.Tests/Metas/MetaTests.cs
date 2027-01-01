using UmPassim.Domain.Ciclos;
using UmPassim.Domain.Comum;
using UmPassim.Domain.Metas;

namespace UmPassim.Tests.Metas;

public class MetaTests
{
    private static readonly DateOnly Hoje = new(2027, 1, 1);
    private static readonly Ciclo Ciclo = new(Guid.NewGuid(), 2027);
    private static readonly DadosDaMeta Treino = new(Area.Corpo, Subcategoria.Treino, new(2027, 12, 31), RitmoNormal: 4, RitmoMinimo: 3);

    private static Meta NoRadar(string titulo = "Academia") => new(Ciclo, Area.Corpo, titulo, null, Hoje);

    private static string Codigo(Action acao) => Assert.Throws<RegraDeNegocioException>(acao).Codigo;

    [Fact]
    public void Nasce_no_radar_sem_plano()
    {
        var meta = NoRadar("  Academia  ");

        Assert.Equal(SituacaoDaMeta.Radar, meta.Situacao);
        Assert.Equal("Academia", meta.Titulo);
        Assert.Null(meta.PlanoVigente);
        Assert.Equal(Ciclo.UsuarioId, meta.UsuarioId);
    }

    [Fact]
    public void Ativar_cria_a_primeira_versao_do_plano()
    {
        var meta = NoRadar();
        meta.Ativar(Treino, Ciclo, Hoje);

        Assert.Equal(SituacaoDaMeta.Ativa, meta.Situacao);
        var plano = Assert.Single(meta.Planos);
        Assert.Equal((1, new DateOnly(2027, 1, 4), 4, 3), (plano.Versao, plano.VigenteDesde, plano.RitmoNormal, plano.RitmoMinimo));
        Assert.Null(plano.Parcela);
    }

    [Fact]
    public void Plano_de_dinheiro_guarda_a_parcela_e_comeca_no_mes_da_criacao()
    {
        var meta = new Meta(Ciclo, Area.Financas, "Reserva", null, Hoje);
        meta.Ativar(new(Area.Financas, Subcategoria.JuntarDinheiro, new(2027, 12, 31), ValorDesejado: 40000, RitmoNormal: 9), Ciclo, Hoje);

        var plano = meta.PlanoVigente!;
        Assert.Equal((3334m, 0m, 70, Hoje), (plano.Parcela, plano.ValorInicial, plano.PercentualApertado, plano.VigenteDesde));
        Assert.Null(plano.RitmoNormal);
    }

    [Fact]
    public void Divida_nao_tem_valor_inicial()
    {
        var meta = new Meta(Ciclo, Area.Financas, "Cartão", null, Hoje);
        meta.Ativar(new(Area.Financas, Subcategoria.QuitarDivida, new(2027, 12, 31), ValorDesejado: 6000, ValorInicial: 10, JurosAoMes: 5), Ciclo, Hoje);

        Assert.Null(meta.PlanoVigente!.ValorInicial);
        Assert.Equal(677, meta.PlanoVigente.Parcela);
    }

    [Fact]
    public void Leitura_vira_indicador_de_livros()
    {
        var meta = new Meta(Ciclo, Area.EstudoECrescimento, "Ler mais", null, Hoje);
        meta.Ativar(new(Area.EstudoECrescimento, Subcategoria.Leitura, new(2027, 12, 31), RitmoNormal: 5, RitmoMinimo: 2, Total: 12), Ciclo, Hoje);

        var indicador = Assert.Single(meta.Indicadores);
        Assert.Equal((Medida.Livros, 0m, 12m), (indicador.Medida, indicador.ValorInicial, indicador.ValorDesejado));
    }

    [Fact]
    public void So_ativa_uma_vez()
    {
        var meta = NoRadar();
        meta.Ativar(Treino, Ciclo, Hoje);

        Assert.Equal("meta_fora_do_radar", Codigo(() => meta.Ativar(Treino, Ciclo, Hoje)));
    }

    [Fact]
    public void Nao_ativa_com_plano_incompleto()
    {
        var meta = NoRadar();

        Assert.Equal("plano_incompleto", Codigo(() => meta.Ativar(Treino with { RitmoNormal = null }, Ciclo, Hoje)));
        Assert.Equal(SituacaoDaMeta.Radar, meta.Situacao);
    }

    [Fact]
    public void Corrigir_textos_nao_mexe_no_plano()
    {
        var meta = NoRadar();
        meta.Ativar(Treino, Ciclo, Hoje);
        var plano = meta.PlanoVigente;

        meta.CorrigirTextos("Musculação", " Ter energia ", "", "futebol");

        Assert.Equal(("Musculação", "Ter energia"), (meta.Titulo, meta.Porque));
        Assert.Null(meta.Esporte);
        Assert.Same(plano, meta.PlanoVigente);
    }

    [Fact]
    public void Quem_so_pratica_nao_tem_aonde_chegar()
    {
        var meta = NoRadar("Futebol");
        meta.Ativar(Treino with { Subcategoria = Subcategoria.Esporte, Esporte = "futebol", OndeQuerChegar = "sobra da tela" }, Ciclo, Hoje);

        Assert.Equal(ObjetivoNoEsporte.Praticar, meta.ObjetivoNoEsporte);
        Assert.Null(meta.OndeQuerChegar);
        Assert.False(meta.FaltaDizerAondeChegar);
    }

    [Theory]
    [InlineData("  ", "titulo_obrigatorio")]
    [InlineData(null, "titulo_obrigatorio")]
    public void Titulo_e_obrigatorio(string? titulo, string codigo) => Assert.Equal(codigo, Codigo(() => NoRadar(titulo!)));

    [Fact]
    public void Titulo_tem_tamanho_maximo() => Assert.Equal("texto_longo", Codigo(() => NoRadar(new('a', 81))));

    [Fact]
    public void Cabem_cinco_metas_ativas()
    {
        LimiteDeMetas.ExigirVaga(4);
        Assert.Equal("limite_de_metas", Codigo(() => LimiteDeMetas.ExigirVaga(5)));
    }

    [Fact]
    public void Radar_cabe_cinquenta()
    {
        LimiteDeMetas.ExigirEspacoNoRadar(49);
        Assert.Equal("radar_cheio", Codigo(() => LimiteDeMetas.ExigirEspacoNoRadar(50)));
    }
}
