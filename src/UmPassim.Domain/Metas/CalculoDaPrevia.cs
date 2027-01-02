using UmPassim.Domain.Calendario;
using UmPassim.Domain.Parcelas;

namespace UmPassim.Domain.Metas;

public static class CalculoDaPrevia
{
    private const decimal MaiorMudancaDePesoPorSemana = 0.9m;

    public static Previa De(DadosDaMeta dados, DateOnly criacao, DateOnly inicioDoCiclo)
    {
        var pendencias = Pendencias.De(dados, criacao, inicioDoCiclo);
        if (!TipoDeMeta.Combina(dados.Area, dados.Subcategoria))
            return new(null, null, null, null, null, [], false, pendencias);

        var tipo = TipoDeMeta.De(dados.Area, dados.Subcategoria);
        var inicio = InicioDoPlano.De(tipo.Acompanhamento, criacao, inicioDoCiclo);
        bool Serve(string campo) => pendencias.All(p => p.Campo != campo && !p.Campo.StartsWith(campo + ".", StringComparison.Ordinal));

        int? meses = Serve("prazo") ? Prazo.Meses(criacao, inicioDoCiclo, dados.Prazo!.Value) : null;
        int? semanas = Serve("prazo") ? Semanas(Semana.Primeira(criacao, inicioDoCiclo).Inicio, dados.Prazo!.Value) : null;

        return new(
            inicio,
            meses,
            semanas,
            tipo.Acompanhamento == Acompanhamento.Dinheiro && pendencias.Count == 0 ? DoDinheiro(dados, meses!.Value) : null,
            tipo.Acompanhamento == Acompanhamento.Semanal && Serve("ritmoNormal") && Serve("ritmoMinimo")
                ? DaSemana(dados, tipo, meses, semanas, Serve("total"))
                : null,
            tipo.Acompanhamento == Acompanhamento.Medicao && meses is not null && Serve("medidas.") && Serve("medidas")
                ? [.. dados.Medidas!.Select(m => DaMedida(m, meses.Value, semanas!.Value))]
                : [],
            FaltaDizerAondeChegar(dados),
            pendencias);
    }

    /// <summary>Semanas que começam até o prazo, no mínimo uma.</summary>
    public static int Semanas(DateOnly primeiraSegunda, DateOnly prazo) =>
        Math.Max(1, (prazo.DayNumber - primeiraSegunda.DayNumber) / 7 + 1);

    public static bool FaltaDizerAondeChegar(DadosDaMeta dados) => dados.Subcategoria switch
    {
        Subcategoria.JuntarDinheiro or Subcategoria.Investir or Subcategoria.QuitarDivida or Subcategoria.Treino
            or Subcategoria.Peso or Subcategoria.Medidas or Subcategoria.Leitura or Subcategoria.Curso => false,
        Subcategoria.Esporte => string.IsNullOrWhiteSpace(dados.Esporte)
            || dados.ObjetivoNoEsporte is ObjetivoNoEsporte.AlcancarMarca or ObjetivoNoEsporte.ParticiparDeEvento && string.IsNullOrWhiteSpace(dados.OndeQuerChegar),
        _ => string.IsNullOrWhiteSpace(dados.OndeQuerChegar),
    };

    private static PreviaDeDinheiro DoDinheiro(DadosDaMeta dados, int meses)
    {
        var desejado = dados.ValorDesejado!.Value;
        var parcela = Parcela(dados, meses);
        if (dados.Subcategoria == Subcategoria.QuitarDivida)
        {
            var total = parcela.Normal * meses;
            return new(desejado, parcela.Normal, parcela.Apertado, null, total, dados.JurosAoMes > 0 ? Math.Max(0, total - desejado) : null);
        }
        return new(
            desejado - (dados.ValorInicial ?? 0),
            parcela.Normal,
            parcela.Apertado,
            meses > 1 ? Math.Round((parcela.Normal - parcela.Apertado) / (meses - 1), MidpointRounding.AwayFromZero) : null,
            null,
            null);
    }

    public static ParcelaMensal Parcela(DadosDaMeta dados, int meses) =>
        dados.Subcategoria == Subcategoria.QuitarDivida
            ? CalculoDeParcela.Quitar(dados.ValorDesejado!.Value, dados.JurosAoMes, meses, dados.PercentualApertado)
            : CalculoDeParcela.Juntar(dados.ValorDesejado!.Value, dados.ValorInicial ?? 0, meses, dados.PercentualApertado);

    private static PreviaSemanal DaSemana(DadosDaMeta dados, TipoDeMeta tipo, int? meses, int? semanas, bool temTotal)
    {
        var (normal, minimo) = (dados.RitmoNormal!.Value, dados.RitmoMinimo!.Value);
        var previa = new PreviaSemanal(
            tipo.Unidade!.Value, tipo.MinutosPorUnidade, normal * tipo.MinutosPorUnidade, minimo * tipo.MinutosPorUnidade, normal * semanas, minimo * semanas);
        if (!temTotal || meses is null || semanas is null)
            return previa;

        switch (dados.Subcategoria)
        {
            case Subcategoria.Leitura:
                return previa with
                {
                    LivrosPorMes = Math.Round((decimal)dados.Total!.Value / meses.Value, 1, MidpointRounding.AwayFromZero),
                    MinutosPorLivro = previa.MinutosNormal * semanas.Value / dados.Total.Value,
                };
            case Subcategoria.Curso:
                var paraTerminar = TetoDaDivisao(dados.Total!.Value, normal);
                return previa with
                {
                    SemanasParaTerminar = paraTerminar,
                    AulasPorSemanaNecessarias = paraTerminar > semanas ? TetoDaDivisao(dados.Total.Value, semanas.Value) : null,
                };
            default:
                return previa;
        }
    }

    private static PreviaDeMedida DaMedida(DadosDaMedida medida, int meses, int semanas)
    {
        var diferenca = medida.Desejado!.Value - medida.Hoje!.Value;
        return new(
            medida.Medida,
            diferenca,
            Math.Round(Math.Abs(diferenca) / meses, 1, MidpointRounding.AwayFromZero),
            EhRitmoRapido(medida.Medida, diferenca, semanas));
    }

    /// <summary>Peso mudando mais de 0,9 kg por semana pede cuidado.</summary>
    public static bool EhRitmoRapido(Medida medida, decimal diferenca, int semanas) =>
        medida == Medida.Peso && semanas > 0 && Math.Abs(diferenca) / semanas > MaiorMudancaDePesoPorSemana;

    private static int TetoDaDivisao(int total, int por) => (total + por - 1) / por;
}
