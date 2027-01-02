using UmPassim.Domain.Calendario;
using UmPassim.Domain.Ciclos;
using UmPassim.Domain.Comum;
using UmPassim.Domain.Replanejamento;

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

    /// <summary>Quando a meta começou a correr pela primeira vez, ou nulo se nunca teve plano.</summary>
    public DateOnly? ComecouEm => _planos.MinBy(p => p.Versao)?.VigenteDesde;

    /// <summary>
    /// O combinado que valia naquela semana, ou nulo se a meta não é semanal ou não corria nela.
    /// Guardada no Radar, a meta conserva as semanas que já correram.
    /// </summary>
    public Plano? PlanoDaSemana(Semana semana) =>
        Tipo?.Acompanhamento == Acompanhamento.Semanal
        && _planos.Where(p => p.VigenteDesde <= semana.Inicio).MaxBy(p => p.Versao) is { } plano
        && plano.Prazo >= semana.Inicio && (plano.EncerradoEm is not { } fim || semana.Inicio < fim)
            ? plano
            : null;

    /// <summary>O combinado que vale no mês, do mês em que a meta começou ao do prazo. Nulo se a meta é semanal ou não corria nele.</summary>
    public Plano? PlanoDoMes(DateOnly fechamento) =>
        Situacao == SituacaoDaMeta.Ativa && Tipo?.Acompanhamento is Acompanhamento.Dinheiro or Acompanhamento.Medicao
        && _planos.Where(p => Mes(p.VigenteDesde) <= Mes(fechamento)).MaxBy(p => p.Versao) is { } plano
        && Mes(plano.Prazo) >= Mes(fechamento)
            ? plano
            : null;

    /// <summary>Os fechamentos da meta mensal que já passaram, do mais antigo para o mais novo.</summary>
    public IEnumerable<DateOnly> Fechamentos(DateOnly hoje)
    {
        if (ComecouEm is not { } inicio)
            yield break;
        for (var mes = Mes(inicio); FechamentoDoMes.De(mes) is var fechamento && fechamento <= hoje; mes = mes.AddMonths(1))
            if (PlanoDoMes(fechamento) is not null)
                yield return fechamento;
    }

    /// <summary>Tira do Radar com um plano novo; se a meta já correu antes, o histórico dela continua. O limite de ativas é conferido antes, por quem conhece as outras metas.</summary>
    public void Ativar(DadosDaMeta dados, Ciclo ciclo, DateOnly hoje)
    {
        if (Situacao != SituacaoDaMeta.Radar)
            throw new RegraDeNegocioException("meta_fora_do_radar", "Esta meta já saiu do Radar.");
        if (_planos.Count > 0 && (dados.Area, dados.Subcategoria) != (Area, Subcategoria))
            throw new RegraDeNegocioException("tipo_da_meta", "Esta meta já tem histórico, e o tipo dela não muda. Para outro tipo, crie uma meta nova.");
        if (Pendencias.De(dados, hoje, ciclo.Inicio) is [var pendencia, ..])
            throw new RegraDeNegocioException("plano_incompleto", pendencia.Mensagem);

        var tipo = TipoDeMeta.De(dados.Area, dados.Subcategoria);
        CicloId = ciclo.Id;
        Area = dados.Area;
        Subcategoria = dados.Subcategoria;
        if (Subcategoria == Metas.Subcategoria.Esporte)
            ObjetivoNoEsporte = dados.ObjetivoNoEsporte ?? Metas.ObjetivoNoEsporte.Praticar;
        CorrigirTextos(Titulo, Porque, dados.OndeQuerChegar, dados.Esporte);

        _planos.Add(new((PlanoVigente?.Versao ?? 0) + 1, InicioDoPlano.De(tipo.Acompanhamento, hoje, ciclo.Inicio), dados, tipo, Prazo.Meses(hoje, ciclo.Inicio, dados.Prazo!.Value)));
        foreach (var novo in IndicadoresDe(dados))
            if (_indicadores.SingleOrDefault(i => i.Medida == novo.Medida) is { } existente)
                existente.MudarDesejado(novo.ValorDesejado);
            else
                _indicadores.Add(novo);
        Situacao = SituacaoDaMeta.Ativa;
    }

    /// <summary>O plano novo começa na próxima segunda. Guardar no Radar libera a vaga já, e a meta sai do calendário na mesma segunda.</summary>
    public void Replanejar(SaidaSemanal saida, DateOnly hoje)
    {
        var atual = PlanoEmAndamento(Acompanhamento.Semanal);
        var inicio = InicioDoReplanejamento.DaSemana(atual, hoje);
        if (saida.Tipo == TipoDeSaida.GuardarNoRadar)
        {
            atual.Encerrar(inicio);
            Situacao = SituacaoDaMeta.Radar;
            return;
        }
        // Com o prazo vencido, a meta ganha até o fim do ano em que recomeça.
        _planos.Add(atual.Seguinte(saida, inicio, atual.Prazo >= inicio ? atual.Prazo : Prazo.Sugerido(inicio.Year)));
    }

    /// <summary>O plano novo começa no mês seguinte ao último que fechou.</summary>
    public void Replanejar(SaidaDeDinheiro saida, DateOnly hoje)
    {
        var atual = PlanoEmAndamento(Acompanhamento.Dinheiro);
        _planos.Add(atual.Seguinte(saida, InicioDoReplanejamento.DoMes(atual, hoje)));
    }

    internal Plano PlanoEmAndamento(Acompanhamento acompanhamento) =>
        Situacao == SituacaoDaMeta.Ativa && Tipo!.Acompanhamento == acompanhamento
            ? PlanoVigente!
            : throw new RegraDeNegocioException("meta_sem_replanejamento", "Só uma meta semanal ou de dinheiro em andamento pode mudar de plano.");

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
