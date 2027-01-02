using UmPassim.Domain.Calendario;
using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Comum;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;
using UmPassim.Domain.Replanejamento;
using UmPassim.Domain.Ritmos;
using static UmPassim.Tests.Registros.MetasDeTeste;

namespace UmPassim.Tests.Replanejamento;

public class PropostaTests
{
    private static readonly DateOnly Segunda = new(2027, 1, 4);
    private static readonly DateOnly Marco = new(2027, 3, 28);

    private static DateOnly[] Meses => [new(2027, 1, 31), new(2027, 2, 28), Marco];

    private static Registro[] DoisMilPorMes(Meta meta) => [.. Meses.Select(m => new Registro(meta, m, 2000, Marco))];

    private static RitmoDaMeta Ritmo(Meta meta, IEnumerable<Registro> registros, DateOnly hoje) =>
        RitmoDaMeta.Semanal(meta, registros, CheckIn.Fechadas(Segunda, hoje, new HashSet<DateOnly> { Semana.De(hoje).Inicio, Semana.De(hoje).Inicio.AddDays(-7) }), hoje);

    private static Registro[] QuatorzeHoras(Meta meta) => [.. Enumerable.Range(0, 7).Select(i => new Registro(meta, Segunda.AddDays(7 * i), 2, Marco))];

    [Fact]
    public void Ingles_com_14_de_36_horas_pede_revisao_e_sugere_uma_hora()
    {
        var meta = Idioma();
        var ritmo = Ritmo(meta, QuatorzeHoras(meta), Marco);

        Assert.Equal((14m, 36m, 12, true), (ritmo.Realizado, ritmo.Esperado, ritmo.Periodos, ritmo.PedeRevisao));
        var proposta = Proposta.Semanal(meta, ritmo, null, Marco);
        Assert.Equal((1, new DateOnly(2027, 3, 29)), (proposta.Cabe, proposta.Inicio));
    }

    [Fact]
    public void Semana_mais_leve_recomeca_a_contagem_e_guarda_o_plano_antigo()
    {
        var meta = Idioma();
        var registros = QuatorzeHoras(meta);
        meta.Replanejar(Proposta.Semanal(meta, Ritmo(meta, registros, Marco), 1, Marco).Saidas[0], Marco);

        Assert.Equal([1, 2], meta.Planos.Select(p => p.Versao));
        Assert.Equal((1, 1, TipoDeSaida.SemanaMaisLeve), (meta.PlanoVigente!.RitmoNormal, meta.PlanoVigente.RitmoMinimo, meta.PlanoVigente.Motivo));
        Assert.Equal(3, meta.PlanoDaSemana(Semana.De(Marco))!.RitmoNormal);
        Assert.Equal(1, meta.PlanoDaSemana(Semana.De(Marco.AddDays(1)))!.RitmoNormal);
        var ritmo = Ritmo(meta, registros, Marco);
        Assert.Equal((0, SituacaoDoRitmo.Comecando), (ritmo.Periodos, ritmo.Ritmo.Situacao));
    }

    [Fact]
    public void Guardada_no_Radar_conserva_as_semanas_e_volta_com_um_plano_novo()
    {
        var (meta, quarta) = (Idioma(), new DateOnly(2027, 3, 24));
        meta.Replanejar(new SaidaSemanal(TipoDeSaida.GuardarNoRadar, null), quarta);

        Assert.Equal(SituacaoDaMeta.Radar, meta.Situacao);
        Assert.NotNull(meta.PlanoDaSemana(Semana.De(quarta)));
        Assert.Null(meta.PlanoDaSemana(Semana.De(Marco.AddDays(1))));

        var ciclo = new Domain.Ciclos.Ciclo(meta.UsuarioId, 2027);
        var dados = new DadosDaMeta(Area.EstudoECrescimento, Subcategoria.Idioma, new(2027, 12, 31), RitmoNormal: 2, RitmoMinimo: 1);
        Assert.Equal("tipo_da_meta", Assert.Throws<RegraDeNegocioException>(() => meta.Ativar(dados with { Subcategoria = Subcategoria.Faculdade }, ciclo, new(2027, 5, 5))).Codigo);
        meta.Ativar(dados, ciclo, new(2027, 5, 5));
        Assert.Equal((2, new DateOnly(2027, 5, 10)), (meta.PlanoVigente!.Versao, meta.PlanoVigente.VigenteDesde));
        Assert.Equal((new DateOnly?(Segunda), 3), (meta.ComecouEm, meta.PlanoDaSemana(Semana.De(quarta))!.RitmoNormal!.Value));
        Assert.Null(meta.PlanoDaSemana(Semana.De(new(2027, 4, 7))));
    }

    [Fact]
    public void Leitura_que_volta_do_Radar_muda_o_total_sem_repetir_o_indicador()
    {
        var dados = new DadosDaMeta(Area.EstudoECrescimento, Subcategoria.Leitura, new(2027, 12, 31), RitmoNormal: 5, RitmoMinimo: 2, Total: 12);
        var meta = Criar(dados);
        meta.Replanejar(new SaidaSemanal(TipoDeSaida.GuardarNoRadar, null), Marco);
        meta.Ativar(dados with { Total = 8 }, new(meta.UsuarioId, 2027), Marco);

        Assert.Equal(8, Assert.Single(meta.Indicadores).ValorDesejado);
    }

    [Fact]
    public void Meta_semanal_com_prazo_vencido_ganha_ate_o_fim_do_ano()
    {
        var meta = Criar(new(Area.Corpo, Subcategoria.Treino, new(2027, 3, 14), RitmoNormal: 4, RitmoMinimo: 3));
        Assert.True(Ritmo(meta, [], Marco).PedeRevisao);

        meta.Replanejar(Proposta.Semanal(meta, Ritmo(meta, [], Marco), null, Marco).Saidas.Single(s => s.Tipo == TipoDeSaida.ManterPlano), Marco);

        Assert.Equal(new DateOnly(2027, 12, 31), meta.PlanoVigente!.Prazo);
    }

    [Fact]
    public void Reserva_com_seis_mil_em_tres_meses_tem_as_saidas_do_exemplo()
    {
        var meta = Juntar();
        var registros = DoisMilPorMes(meta);
        var ritmo = RitmoDaMeta.DeDinheiro(meta, registros, Marco);

        Assert.Equal((6000m, 10002m, SituacaoDoRitmo.Rever), (ritmo.Realizado, ritmo.Esperado, ritmo.Ritmo.Situacao));
        var proposta = Proposta.DeDinheiro(meta, registros, ritmo, null, Marco);
        Assert.Equal((2000m, 6000m, 34000m, new DateOnly(2027, 4, 1)), (proposta.Cabe, proposta.Guardado, proposta.Falta, proposta.Inicio));
        Assert.Equal([17, 9, 9], proposta.Saidas.Select(s => s.Meses));
    }

    [Theory]
    [InlineData(0, 40000, 2028)]
    [InlineData(1, 24000, 2027)]
    public void Dinheiro_replanejado_continua_de_onde_estava(int saida, int desejado, int ano)
    {
        var meta = Juntar();
        var registros = DoisMilPorMes(meta);
        meta.Replanejar(Proposta.DeDinheiro(meta, registros, RitmoDaMeta.DeDinheiro(meta, registros, Marco), 2000, Marco).Saidas[saida], Marco);

        Assert.Equal((desejado, 2000m, ano), (meta.PlanoVigente!.ValorDesejado, meta.PlanoVigente.Parcela, meta.PlanoVigente.Prazo.Year));
        Assert.Equal(3334, meta.PlanoDoMes(Marco)!.Parcela);
        Assert.Equal(SituacaoDoRitmo.Comecando, RitmoDaMeta.DeDinheiro(meta, registros, Marco).Ritmo.Situacao);
        var abril = new DateOnly(2027, 4, 25);
        Assert.Equal(2000, ContaDoMes.Sugerida(meta, registros, abril).Normal);
        Assert.Equal(desejado - 8000, ContaDoMes.De(meta, registros, abril, 2000).Falta);
    }

    [Fact]
    public void Divida_replanejada_segue_do_saldo_com_juros()
    {
        var meta = Divida(12000, 2.5m);
        Registro[] registros = [.. Meses.Select(m => new Registro(meta, m, 500, Marco))];
        var proposta = Proposta.DeDinheiro(meta, registros, RitmoDaMeta.DeDinheiro(meta, registros, Marco), 819, Marco);
        Assert.Null(proposta.Guardado);
        meta.Replanejar(proposta.Saidas[0], Marco);

        Assert.Equal(12000, meta.PlanoVigente!.ValorDesejado);
        Assert.Equal(Math.Round(proposta.Falta * 1.025m - 819, 2, MidpointRounding.AwayFromZero), ContaDoMes.De(meta, registros, new(2027, 4, 25), 819).Falta, 1);
    }

    [Fact]
    public void Mes_sem_valor_fica_fora_do_ritmo_e_e_pedido_antes_de_replanejar()
    {
        var meta = Juntar();
        Registro[] registros = [new(meta, Meses[0], 3334, Marco)];
        var ritmo = RitmoDaMeta.DeDinheiro(meta, registros, Marco);

        Assert.Equal((1, SituacaoDoRitmo.NoRitmo), (ritmo.Periodos, ritmo.Ritmo.Situacao));
        Assert.Equal(Meses[1..], ritmo.MesesSemValor);
        Assert.Equal("mes_sem_valor", Assert.Throws<RegraDeNegocioException>(() => Proposta.DeDinheiro(meta, registros, ritmo, 1000, Marco)).Codigo);
    }

    [Fact]
    public void Quem_chegou_ao_valor_nao_recebe_convite()
    {
        var meta = Juntar(3000);
        Registro[] registros = [new(meta, Meses[0], 3000, Marco), new(meta, Meses[1], 0, Marco), new(meta, Meses[2], 0, Marco)];
        var ritmo = RitmoDaMeta.DeDinheiro(meta, registros, new(2028, 2, 1));

        Assert.Equal((true, true, false, SituacaoDoRitmo.NoRitmo), (ritmo.Alcancada, ritmo.PrazoVencido, ritmo.PedeRevisao, ritmo.Ritmo.Situacao));
    }

    [Fact]
    public void Com_o_prazo_vencido_o_dinheiro_recomeca_no_mes_seguinte_ao_ultimo_fechado()
    {
        var meta = Juntar(10000, new(2027, 2, 28));
        Registro[] registros = [new(meta, Meses[0], 1000, Marco), new(meta, Meses[1], 1000, Marco)];
        var hoje = new DateOnly(2027, 5, 10);
        var proposta = Proposta.DeDinheiro(meta, registros, RitmoDaMeta.DeDinheiro(meta, registros, hoje), 1000, hoje);

        var saida = Assert.Single(proposta.Saidas);
        Assert.Equal((TipoDeSaida.ChegarMaisTarde, 8, new DateOnly(2027, 12, 31), new DateOnly(2027, 5, 1)), (saida.Tipo, saida.Meses, saida.Prazo, proposta.Inicio));
        meta.Replanejar(saida, hoje);
        Assert.Null(meta.PlanoDoMes(Marco));
        Assert.NotNull(meta.PlanoDoMes(new(2027, 5, 30)));
    }

    [Fact]
    public void Peso_nao_tem_replanejamento_e_mostra_a_distancia()
    {
        var meta = Peso();
        Assert.Equal("meta_sem_replanejamento", Assert.Throws<RegraDeNegocioException>(() => meta.Replanejar(new SaidaSemanal(TipoDeSaida.GuardarNoRadar, null), Marco)).Codigo);

        var peso = meta.Indicadores[0];
        Assert.Equal(6.5m, peso.Distancia);
        peso.Medir(Meses[0], 80);
        Assert.Equal(4, peso.Distancia);
        peso.Medir(Meses[1], 75);
        Assert.Equal(0, peso.Distancia);
    }

    [Fact]
    public void Semana_fica_fechada_com_o_check_in_ou_quando_o_periodo_dele_acaba()
    {
        var quarta = new DateOnly(2027, 1, 20);
        Assert.Equal([Segunda], CheckIn.Fechadas(Segunda, quarta, new HashSet<DateOnly>()).Select(s => s.Inicio));
        Assert.Equal([Segunda, Segunda.AddDays(7)], CheckIn.Fechadas(Segunda, quarta, new HashSet<DateOnly> { Segunda.AddDays(7) }).Select(s => s.Inicio));
    }
}
