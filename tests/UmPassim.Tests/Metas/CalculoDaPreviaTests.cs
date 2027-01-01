using UmPassim.Domain.Metas;

namespace UmPassim.Tests.Metas;

public class CalculoDaPreviaTests
{
    private static readonly DateOnly AnoNovo = new(2027, 1, 1);
    private static readonly DateOnly FimDoAno = new(2027, 12, 31);

    private static Previa Calcular(DadosDaMeta dados) => CalculoDaPrevia.De(dados, AnoNovo, AnoNovo);

    private static DadosDaMeta Dinheiro(Subcategoria subcategoria, decimal valor) => new(Area.Financas, subcategoria, FimDoAno, ValorDesejado: valor);

    private static DadosDaMeta Semanal(Area area, Subcategoria? subcategoria, int normal = 3, int minimo = 1) =>
        new(area, subcategoria, FimDoAno, RitmoNormal: normal, RitmoMinimo: minimo);

    private static string Campo(DadosDaMeta dados) => Assert.Single(Calcular(dados).Pendencias).Campo;

    [Fact]
    public void Juntar_mostra_o_mes_normal_o_apertado_e_quanto_ele_pesa_nos_outros()
    {
        var previa = Calcular(Dinheiro(Subcategoria.JuntarDinheiro, 40000));

        Assert.Equal(12, previa.Meses);
        // 3334 - 2334 = 1000, divididos pelos outros 11 meses.
        Assert.Equal(new(40000, 3334, 2334, 91, null, null), previa.Dinheiro);
        Assert.Empty(previa.Pendencias);
    }

    [Fact]
    public void Divida_com_juros_mostra_o_total_e_os_juros()
    {
        var previa = Calcular(Dinheiro(Subcategoria.QuitarDivida, 6000) with { JurosAoMes = 5 }).Dinheiro!;

        Assert.Equal(677, previa.Normal);
        Assert.Equal(677 * 12, previa.TotalPago);
        Assert.Equal(677 * 12 - 6000, previa.TotalDeJuros);
        Assert.Null(previa.ExtraPorMesApertado);
    }

    [Fact]
    public void Divida_ignora_quanto_a_pessoa_ja_tem() =>
        Assert.Equal(500, Calcular(Dinheiro(Subcategoria.QuitarDivida, 6000) with { ValorInicial = 5000 }).Dinheiro!.Normal);

    [Fact]
    public void Quem_ja_tem_o_valor_e_convidado_a_aumentar() =>
        Assert.Equal("valorInicial", Campo(Dinheiro(Subcategoria.Investir, 1000) with { ValorInicial = 1000 }));

    [Fact]
    public void Sem_valor_a_conta_espera()
    {
        var previa = Calcular(new(Area.Financas, Subcategoria.JuntarDinheiro, FimDoAno));

        Assert.Null(previa.Dinheiro);
        Assert.Equal("valorDesejado", Assert.Single(previa.Pendencias).Campo);
    }

    [Fact]
    public void Ano_inteiro_tem_52_semanas()
    {
        var previa = Calcular(Semanal(Area.Corpo, Subcategoria.Treino, 4, 3));

        Assert.Equal(new DateOnly(2027, 1, 4), previa.PrazoMinimo);
        Assert.Equal(52, previa.Semanas);
        Assert.Equal((208, 156), (previa.Semanal!.TotalNormal, previa.Semanal.TotalMinimo));
        Assert.Equal((240, 180), (previa.Semanal.MinutosNormal, previa.Semanal.MinutosMinimo));
    }

    [Fact]
    public void Leitura_mostra_livros_por_mes_e_tempo_por_livro()
    {
        var previa = Calcular(Semanal(Area.EstudoECrescimento, Subcategoria.Leitura, 5, 2) with { Total = 12 }).Semanal!;

        Assert.Equal(1, previa.LivrosPorMes);
        // 5 dias x 20 minutos x 52 semanas / 12 livros.
        Assert.Equal(433, previa.MinutosPorLivro);
    }

    [Theory]
    [InlineData(30, 10, null)]
    [InlineData(400, 134, 8)]
    public void Curso_mostra_quando_termina_ou_quantas_aulas_faltam_por_semana(int aulas, int semanas, int? necessarias)
    {
        var previa = Calcular(Semanal(Area.EstudoECrescimento, Subcategoria.Curso) with { Total = aulas }).Semanal!;

        Assert.Equal(semanas, previa.SemanasParaTerminar);
        Assert.Equal(necessarias, previa.AulasPorSemanaNecessarias);
    }

    [Theory]
    [InlineData("80", "70", false)]
    [InlineData("150", "100", true)]
    public void Peso_avisa_quando_o_ritmo_passa_de_900_gramas_por_semana(string hoje, string desejado, bool rapido)
    {
        var (de, ate) = (Valores.Dec(hoje), Valores.Dec(desejado));
        var previa = Calcular(new(Area.Corpo, Subcategoria.Peso, FimDoAno, Medidas: [new(Medida.Peso, de, ate)]));

        var medida = Assert.Single(previa.Medidas);
        Assert.Equal(ate - de, medida.Diferenca);
        Assert.Equal(rapido, medida.RitmoRapido);
    }

    [Fact]
    public void Cada_medida_precisa_de_hoje_e_desejado()
    {
        var previa = Calcular(new(Area.Corpo, Subcategoria.Medidas, FimDoAno, Medidas: [new(Medida.Cintura, 90, 80), new(Medida.Braco, null, 35)]));

        Assert.Equal("medidas.Braco.hoje", Assert.Single(previa.Pendencias).Campo);
        Assert.Empty(previa.Medidas);
    }

    public static TheoryData<Subcategoria, Medida[]> MedidasQueNaoServem => new()
    {
        { Subcategoria.Peso, [] },
        { Subcategoria.Peso, [Medida.Cintura] },
        { Subcategoria.Medidas, [Medida.Peso] },
        { Subcategoria.Medidas, [Medida.Livros] },
        { Subcategoria.Medidas, [Medida.Cintura, Medida.Cintura] },
    };

    [Theory]
    [MemberData(nameof(MedidasQueNaoServem))]
    public void Medida_que_nao_e_do_tipo_e_recusada(Subcategoria subcategoria, Medida[] medidas) =>
        Assert.Equal("medidas", Campo(new(Area.Corpo, subcategoria, FimDoAno, Medidas: [.. medidas.Select(m => new DadosDaMedida(m, 90, 80))])));

    [Theory]
    [InlineData(0, 1, "ritmoNormal")]
    [InlineData(41, 1, "ritmoNormal")]
    [InlineData(3, 0, "ritmoMinimo")]
    [InlineData(3, 4, "ritmoMinimo")]
    public void Minimo_vai_de_um_ate_o_normal(int normal, int minimo, string campo) =>
        Assert.Equal(campo, Campo(Semanal(Area.Corpo, Subcategoria.Treino, normal, minimo)));

    [Fact]
    public void Leitura_nao_passa_de_sete_dias() =>
        Assert.Equal("ritmoNormal", Campo(Semanal(Area.EstudoECrescimento, Subcategoria.Leitura, 8) with { Total = 12 }));

    [Theory]
    [InlineData(Subcategoria.Leitura)]
    [InlineData(Subcategoria.Curso)]
    public void Leitura_e_curso_pedem_o_total(Subcategoria subcategoria) =>
        Assert.Equal("total", Campo(Semanal(Area.EstudoECrescimento, subcategoria)));

    [Theory]
    [InlineData("2027-01-03")]
    [InlineData("2058-01-01")]
    public void Prazo_fica_entre_a_primeira_semana_e_trinta_anos(string prazo) =>
        Assert.Equal("prazo", Campo(Semanal(Area.Casa, null) with { Prazo = Valores.Data(prazo) }));

    [Fact]
    public void Meta_mensal_pode_vencer_no_primeiro_dia() =>
        Assert.Equal(1, Calcular(Dinheiro(Subcategoria.JuntarDinheiro, 100) with { Prazo = AnoNovo }).Meses);

    [Theory]
    [InlineData(null, null, true)]
    [InlineData(ObjetivoNoEsporte.Praticar, "corrida", false)]
    [InlineData(ObjetivoNoEsporte.AlcancarMarca, "corrida", true)]
    public void Esporte_lembra_do_que_falta_sem_impedir(ObjetivoNoEsporte? objetivo, string? esporte, bool falta)
    {
        var previa = Calcular(Semanal(Area.Corpo, Subcategoria.Esporte) with { ObjetivoNoEsporte = objetivo, Esporte = esporte });

        Assert.Equal(falta, previa.FaltaDizerAondeChegar);
        Assert.Empty(previa.Pendencias);
    }

    [Fact]
    public void Aonde_quer_chegar_e_so_um_lembrete()
    {
        Assert.True(Calcular(Semanal(Area.Mente, null)).FaltaDizerAondeChegar);
        Assert.False(Calcular(Semanal(Area.Mente, null) with { OndeQuerChegar = "Dormir 8 horas" }).FaltaDizerAondeChegar);
        Assert.False(Calcular(Semanal(Area.Corpo, Subcategoria.Treino)).FaltaDizerAondeChegar);
    }

    [Fact]
    public void Sem_subcategoria_so_pede_o_tipo() =>
        Assert.Equal("subcategoria", Campo(new(Area.Corpo)));
}
