using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Metas;

/// <summary>Como uma meta é acompanhada, de acordo com a área e a subcategoria (tabela da seção 1 da especificação).</summary>
/// <param name="Unidade">Só das metas semanais.</param>
/// <param name="MinutosPorUnidade">Estimativa para somar quanto o plano ocupa da semana.</param>
public sealed record TipoDeMeta(Acompanhamento Acompanhamento, Unidade? Unidade = null, int MinutosPorUnidade = 0)
{
    private static readonly TipoDeMeta Dinheiro = new(Acompanhamento.Dinheiro);
    private static readonly TipoDeMeta Medicao = new(Acompanhamento.Medicao);
    private static readonly TipoDeMeta Treino = new(Acompanhamento.Semanal, Metas.Unidade.Treino, 60);
    private static readonly TipoDeMeta Hora = new(Acompanhamento.Semanal, Metas.Unidade.Hora, 60);
    private static readonly TipoDeMeta Vez = new(Acompanhamento.Semanal, Metas.Unidade.Vez, 60);

    private static readonly Dictionary<Subcategoria, (Area Area, TipoDeMeta Tipo)> PorSubcategoria = new()
    {
        [Subcategoria.JuntarDinheiro] = (Area.Financas, Dinheiro),
        [Subcategoria.Investir] = (Area.Financas, Dinheiro),
        [Subcategoria.QuitarDivida] = (Area.Financas, Dinheiro),
        [Subcategoria.Treino] = (Area.Corpo, Treino),
        [Subcategoria.Esporte] = (Area.Corpo, Treino),
        [Subcategoria.Peso] = (Area.Corpo, Medicao),
        [Subcategoria.Medidas] = (Area.Corpo, Medicao),
        [Subcategoria.Leitura] = (Area.EstudoECrescimento, new(Acompanhamento.Semanal, Metas.Unidade.Dia, 20)),
        [Subcategoria.Curso] = (Area.EstudoECrescimento, new(Acompanhamento.Semanal, Metas.Unidade.Aula, 45)),
        [Subcategoria.Idioma] = (Area.EstudoECrescimento, Hora),
        [Subcategoria.Faculdade] = (Area.EstudoECrescimento, Hora),
        [Subcategoria.ProvaOuConcurso] = (Area.EstudoECrescimento, Hora),
        [Subcategoria.AprenderHabilidade] = (Area.Carreira, Hora),
        [Subcategoria.CrescerOndeEstou] = (Area.Carreira, Hora),
        [Subcategoria.NegocioProprio] = (Area.Carreira, Hora),
        [Subcategoria.CertificadoOuRegistro] = (Area.Carreira, Hora),
        [Subcategoria.NovoEmprego] = (Area.Carreira, new(Acompanhamento.Semanal, Metas.Unidade.Candidatura, 30)),
    };

    /// <summary>Mente, Relacionamentos, Casa e Lazer não têm subcategoria.</summary>
    public static bool TemSubcategoria(Area area) => PorSubcategoria.Values.Any(s => s.Area == area);

    public static bool Combina(Area area, Subcategoria? subcategoria) =>
        Enum.IsDefined(area) && (subcategoria is { } sub ? PorSubcategoria.TryGetValue(sub, out var achada) && achada.Area == area : !TemSubcategoria(area));

    public static TipoDeMeta De(Area area, Subcategoria? subcategoria)
    {
        if (!Combina(area, subcategoria))
            throw new RegraDeNegocioException("subcategoria_invalida", "Escolha um tipo de meta desta área.");

        return subcategoria is { } sub ? PorSubcategoria[sub].Tipo : Vez;
    }

    /// <summary>Treino e leitura são sim ou não no dia; o resto aceita quantidade.</summary>
    public int MaximoPorDia => Unidade switch
    {
        Metas.Unidade.Treino or Metas.Unidade.Dia => 1,
        Metas.Unidade.Hora => 24,
        _ => 40,
    };

    /// <summary>O que é sim ou não no dia não passa de 7.</summary>
    public int MaximoPorSemana => MaximoPorDia == 1 ? 7 : 40;
}
