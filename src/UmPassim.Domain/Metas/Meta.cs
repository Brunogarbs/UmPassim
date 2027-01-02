using UmPassim.Domain.Calendario;
using UmPassim.Domain.Ciclos;
using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Metas;

public sealed class Meta : Entidade
{
    public const int TamanhoDoTitulo = 80;
    public const int TamanhoDoPorque = 500;
    public const int TamanhoDaChegada = 100;
    public const int TamanhoDoEsporte = 40;

    private readonly List<Plano> _planos = [];
    private readonly List<Indicador> _indicadores = [];

    private Meta() { }

    /// <summary>Toda meta nasce no Radar, só com área e título; <see cref="Ativar"/> dá a ela um plano.</summary>
    /// <param name="id">Criado por quem pede, para repetir o pedido não criar outra meta.</param>
    public Meta(Ciclo ciclo, Area area, string titulo, string? porque, DateOnly incluidaEm, Guid? id = null)
    {
        if (id is { } escolhido)
            Id = escolhido;
        UsuarioId = ciclo.UsuarioId;
        CicloId = ciclo.Id;
        Area = area;
        Situacao = SituacaoDaMeta.Radar;
        IncluidaEm = incluidaEm;
        CorrigirTextos(titulo, porque, null, null);
    }

    public Guid UsuarioId { get; private set; }

    public Guid CicloId { get; private set; }

    public Area Area { get; private set; }

    public Subcategoria? Subcategoria { get; private set; }

    public string Titulo { get; private set; } = null!;

    public string? Porque { get; private set; }

    public string? OndeQuerChegar { get; private set; }

    public string? Esporte { get; private set; }

    public ObjetivoNoEsporte? ObjetivoNoEsporte { get; private set; }

    public SituacaoDaMeta Situacao { get; private set; }

    public DateOnly IncluidaEm { get; private set; }

    public IReadOnlyList<Plano> Planos => _planos;

    public IReadOnlyList<Indicador> Indicadores => _indicadores;

    public Plano? PlanoVigente => _planos.MaxBy(p => p.Versao);

    /// <summary>Nulo no Radar, onde a meta ainda pode não ter subcategoria.</summary>
    public TipoDeMeta? Tipo => _planos.Count == 0 ? null : TipoDeMeta.De(Area, Subcategoria);

    /// <summary>O combinado que valia naquela semana, ou nulo se a meta não é semanal ou não corria nela.</summary>
    public Plano? PlanoDaSemana(Semana semana) =>
        Situacao == SituacaoDaMeta.Ativa && Tipo?.Acompanhamento == Acompanhamento.Semanal
            ? _planos.Where(p => p.VigenteDesde <= semana.Inicio && p.Prazo >= semana.Inicio).MaxBy(p => p.Versao)
            : null;

    /// <summary>O combinado que vale no mês, do mês em que a meta começou ao do prazo. Nulo se a meta é semanal ou não corria nele.</summary>
    public Plano? PlanoDoMes(DateOnly fechamento) =>
        Situacao == SituacaoDaMeta.Ativa && Tipo?.Acompanhamento is Acompanhamento.Dinheiro or Acompanhamento.Medicao
            ? _planos.Where(p => Mes(p.VigenteDesde) <= Mes(fechamento) && Mes(p.Prazo) >= Mes(fechamento)).MaxBy(p => p.Versao)
            : null;

    /// <summary>Tira do Radar com o primeiro plano. O limite de ativas é conferido antes, por quem conhece as outras metas.</summary>
    public void Ativar(DadosDaMeta dados, Ciclo ciclo, DateOnly hoje)
    {
        if (Situacao != SituacaoDaMeta.Radar)
            throw new RegraDeNegocioException("meta_fora_do_radar", "Esta meta já saiu do Radar.");
        if (Pendencias.De(dados, hoje, ciclo.Inicio) is [var pendencia, ..])
            throw new RegraDeNegocioException("plano_incompleto", pendencia.Mensagem);

        var tipo = TipoDeMeta.De(dados.Area, dados.Subcategoria);
        CicloId = ciclo.Id;
        Area = dados.Area;
        Subcategoria = dados.Subcategoria;
        if (Subcategoria == Metas.Subcategoria.Esporte)
            ObjetivoNoEsporte = dados.ObjetivoNoEsporte ?? Metas.ObjetivoNoEsporte.Praticar;
        CorrigirTextos(Titulo, Porque, dados.OndeQuerChegar, dados.Esporte);

        _planos.Add(new(1, InicioDoPlano.De(tipo.Acompanhamento, hoje, ciclo.Inicio), dados, tipo, Prazo.Meses(hoje, ciclo.Inicio, dados.Prazo!.Value)));
        _indicadores.AddRange(IndicadoresDe(dados));
        Situacao = SituacaoDaMeta.Ativa;
    }

    public void CorrigirTextos(string titulo, string? porque, string? ondeQuerChegar, string? esporte)
    {
        Titulo = Limpar(titulo, TamanhoDoTitulo) ?? throw new RegraDeNegocioException("titulo_obrigatorio", "Dê um nome para a meta.");
        Porque = Limpar(porque, TamanhoDoPorque);
        OndeQuerChegar = ObjetivoNoEsporte == Metas.ObjetivoNoEsporte.Praticar ? null : Limpar(ondeQuerChegar, TamanhoDaChegada);
        Esporte = Subcategoria == Metas.Subcategoria.Esporte ? Limpar(esporte, TamanhoDoEsporte) : null;
    }

    public bool FaltaDizerAondeChegar => Situacao != SituacaoDaMeta.Radar
        && CalculoDaPrevia.FaltaDizerAondeChegar(new(Area, Subcategoria, OndeQuerChegar: OndeQuerChegar, Esporte: Esporte, ObjetivoNoEsporte: ObjetivoNoEsporte));

    private static IEnumerable<Indicador> IndicadoresDe(DadosDaMeta dados) => dados.Subcategoria switch
    {
        Metas.Subcategoria.Peso or Metas.Subcategoria.Medidas => dados.Medidas!.Select(m => new Indicador(m.Medida, m.Hoje!.Value, m.Desejado!.Value)),
        Metas.Subcategoria.Leitura => [new(Medida.Livros, 0, dados.Total!.Value)],
        Metas.Subcategoria.Curso => [new(Medida.Aulas, 0, dados.Total!.Value)],
        _ => [],
    };

    private static DateOnly Mes(DateOnly data) => new(data.Year, data.Month, 1);

    private static string? Limpar(string? texto, int tamanho)
    {
        var limpo = texto?.Trim();
        if (limpo?.Length > tamanho)
            throw new RegraDeNegocioException("texto_longo", $"O texto passa de {tamanho} caracteres.");
        return string.IsNullOrEmpty(limpo) ? null : limpo;
    }
}
