using UmPassim.Domain.Calendario;

namespace UmPassim.Domain.Metas;

/// <summary>O que impede um plano de ser montado. "Aonde quer chegar" não impede: vira só um lembrete.</summary>
public static class Pendencias
{
    public const decimal MaiorValor = 999_999_999;
    private const int PrazoMaximoEmAnos = 30;

    public static IReadOnlyList<Pendencia> De(DadosDaMeta dados, DateOnly criacao, DateOnly inicioDoCiclo)
    {
        if (!TipoDeMeta.Combina(dados.Area, dados.Subcategoria))
            return [new("subcategoria", "Escolha o tipo da meta.")];

        var tipo = TipoDeMeta.De(dados.Area, dados.Subcategoria);
        var pendencias = new List<Pendencia>();
        DoPrazo(dados, InicioDoPlano.De(tipo.Acompanhamento, criacao, inicioDoCiclo), pendencias);

        switch (tipo.Acompanhamento)
        {
            case Acompanhamento.Dinheiro:
                DoDinheiro(dados, pendencias);
                break;
            case Acompanhamento.Medicao:
                DasMedidas(dados, pendencias);
                break;
            default:
                DoRitmo(dados, tipo, pendencias);
                break;
        }
        return pendencias;
    }

    private static void DoPrazo(DadosDaMeta dados, DateOnly inicio, List<Pendencia> pendencias)
    {
        if (dados.Prazo is not { } prazo)
            pendencias.Add(new("prazo", "Escolha uma data."));
        else if (prazo < inicio)
            pendencias.Add(new("prazo", $"Escolha uma data a partir de {inicio:dd/MM/yyyy}."));
        else if (prazo > inicio.AddYears(PrazoMaximoEmAnos))
            pendencias.Add(new("prazo", $"Escolha uma data até {inicio.AddYears(PrazoMaximoEmAnos):dd/MM/yyyy}."));
    }

    private static void DoDinheiro(DadosDaMeta dados, List<Pendencia> pendencias)
    {
        if (dados.ValorDesejado is not > 0)
            pendencias.Add(new("valorDesejado", "Preencha o valor e a gente faz a conta."));
        else if (dados.ValorDesejado > MaiorValor)
            pendencias.Add(new("valorDesejado", "Este valor é grande demais para o app."));

        if (dados.Subcategoria == Subcategoria.QuitarDivida)
        {
            if (dados.JurosAoMes is < 0 or > 100)
                pendencias.Add(new("jurosAoMes", "Os juros vão de 0 a 100% ao mês."));
        }
        else if (dados.ValorInicial < 0)
            pendencias.Add(new("valorInicial", "O valor não pode ser negativo."));
        else if (dados.ValorDesejado > 0 && dados.ValorInicial >= dados.ValorDesejado)
            pendencias.Add(new("valorInicial", "Você já tem esse valor. Que tal um número maior na meta?"));

        if (dados.PercentualApertado is not (60 or 70))
            pendencias.Add(new("percentualApertado", "O mês apertado é de 60% ou 70% do normal."));
    }

    private static void DasMedidas(DadosDaMeta dados, List<Pendencia> pendencias)
    {
        var medidas = dados.Medidas ?? [];
        var servem = medidas.All(m => dados.Subcategoria == Subcategoria.Peso ? m.Medida == Medida.Peso : m.Medida != Medida.Peso && m.Medida.EhDoCorpo())
            && medidas.Select(m => m.Medida).Distinct().Count() == medidas.Count;
        if (medidas.Count == 0 || !servem)
        {
            pendencias.Add(new("medidas", dados.Subcategoria == Subcategoria.Peso ? "Preencha o peso de hoje e o que você quer." : "Escolha uma ou mais medidas."));
            return;
        }

        foreach (var medida in medidas)
        {
            if (medida.Hoje is not (> 0 and <= 1000))
                pendencias.Add(new($"medidas.{medida.Medida}.hoje", "Preencha quanto é hoje."));
            if (medida.Desejado is not (> 0 and <= 1000))
                pendencias.Add(new($"medidas.{medida.Medida}.desejado", "Preencha aonde quer chegar."));
        }
    }

    private static void DoRitmo(DadosDaMeta dados, TipoDeMeta tipo, List<Pendencia> pendencias)
    {
        if (dados.RitmoNormal is not { } normal || normal < 1 || normal > tipo.MaximoPorSemana)
            pendencias.Add(new("ritmoNormal", $"O ritmo normal vai de 1 a {tipo.MaximoPorSemana} por semana."));
        else if (dados.RitmoMinimo is not { } minimo || minimo < 1 || minimo > normal)
            pendencias.Add(new("ritmoMinimo", "O mínimo vai de 1 até o ritmo normal."));

        if (dados.Subcategoria is Subcategoria.Leitura or Subcategoria.Curso && dados.Total is not (>= 1 and <= 9999))
            pendencias.Add(new("total", dados.Subcategoria == Subcategoria.Leitura ? "Diga quantos livros quer ler." : "Diga quantas aulas tem o curso."));
    }
}
