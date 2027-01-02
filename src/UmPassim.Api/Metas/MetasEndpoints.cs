using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using UmPassim.Api.Autenticacao;
using UmPassim.Api.Comum;
using UmPassim.Domain.Calendario;
using UmPassim.Domain.Ciclos;
using UmPassim.Domain.Metas;
using UmPassim.Infra.Persistencia;
using static UmPassim.Api.Metas.CiclosEndpoints;

namespace UmPassim.Api.Metas;

public static class MetasEndpoints
{
    /// <param name="Id">Criado no aparelho, para repetir o pedido não duplicar a meta.</param>
    /// <param name="Plano">Nulo manda a meta para o Radar.</param>
    public sealed record NovaMetaRequest(Guid? Id, Area? Area, string? Titulo, string? Porque, PlanoRequest? Plano);

    public sealed record CriarMetasRequest(IReadOnlyList<NovaMetaRequest?>? Metas);

    public sealed record PreviaRequest(IReadOnlyList<PlanoRequest?>? Metas);

    public sealed record CorrigirMetaRequest(string? Titulo, string? Porque, string? OndeQuerChegar, string? Esporte);

    public sealed record SemanaResponse(DateOnly Inicio, DateOnly Fim);

    /// <param name="PrimeiraSemana">A de uma meta criada hoje.</param>
    public sealed record MetasResponse(
        DateOnly Hoje, CicloResponse Ciclo, SemanaResponse PrimeiraSemana, int MaximoDeAtivas, int Vagas, IReadOnlyList<MetaResponse> Metas);

    /// <param name="MinutosNormal">Quanto a semana cheia ocupa, já com as metas ativas.</param>
    public sealed record PreviaResponse(IReadOnlyList<Previa> Metas, int MinutosNormal, int MinutosMinimo);

    private const int MaximoPorPedido = LimiteDeMetas.Ativas + LimiteDeMetas.NoRadar;

    public static void MapMetas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/goals").WithTags("Metas");
        grupo.MapGet("/", Listar);
        grupo.MapPost("/", Criar);
        grupo.MapPost("/preview", Calcular);
        grupo.MapPut("/{id:guid}", Corrigir);
        grupo.MapPost("/{id:guid}/activate", Ativar);
    }

    private static async Task<IResult> Listar(ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var hoje = await agenda.HojeAsync(usuarioId, ct);
        var iniciado = await agenda.CicloAsync(usuarioId, hoje, ct);
        var ciclo = iniciado ?? Ciclo.Novo(usuarioId, hoje);
        var semana = Semana.Primeira(hoje, ciclo.Inicio);
        var metas = await Completas(banco, usuarioId).AsNoTracking().OrderBy(m => m.Id).ToListAsync(ct);

        return Results.Ok(new MetasResponse(
            hoje,
            CicloResponse.De(ciclo, iniciado is not null),
            new(semana.Inicio, semana.Fim),
            LimiteDeMetas.Ativas,
            Math.Max(0, LimiteDeMetas.Ativas - metas.Count(m => m.Situacao == SituacaoDaMeta.Ativa)),
            [.. metas.OrderBy(m => m.Area).Select(MetaResponse.De)]));
    }

    /// <summary>As contas da tela enquanto a pessoa monta o plano. Não grava nada.</summary>
    private static async Task<IResult> Calcular(PreviaRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, CancellationToken ct)
    {
        var validacao = new Validacao();
        if (req.Metas is not { Count: >= 1 and <= LimiteDeMetas.Ativas } planos || planos.Any(p => p is null))
            return validacao.Erro("metas", $"Envie de 1 a {LimiteDeMetas.Ativas} metas.").Resultado();
        for (var i = 0; i < planos.Count; i++)
            planos[i]!.Validar(validacao, $"metas[{i}].");
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuarioId = principal.UsuarioId();
        var hoje = await agenda.HojeAsync(usuarioId, ct);
        var ciclo = await agenda.CicloAsync(usuarioId, hoje, ct) ?? Ciclo.Novo(usuarioId, hoje);
        var previas = planos.Select(p => CalculoDaPrevia.De(p!.ParaDados(), hoje, ciclo.Inicio)).ToList();

        var ativas = await Completas(banco, usuarioId).AsNoTracking().Where(m => m.Situacao == SituacaoDaMeta.Ativa).ToListAsync(ct);
        int JaOcupados(Func<Plano, int?> ritmo) => ativas.Sum(m => (ritmo(m.PlanoVigente!) ?? 0) * TipoDeMeta.De(m.Area, m.Subcategoria).MinutosPorUnidade);

        return Results.Ok(new PreviaResponse(
            previas,
            JaOcupados(p => p.RitmoNormal) + previas.Sum(p => p.Semanal?.MinutosNormal ?? 0),
            JaOcupados(p => p.RitmoMinimo) + previas.Sum(p => p.Semanal?.MinutosMinimo ?? 0)));
    }

    /// <summary>Cria as metas de uma vez: ou entram todas, ou nenhuma.</summary>
    private static async Task<IResult> Criar(CriarMetasRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, CancellationToken ct)
    {
        var validacao = new Validacao();
        if (req.Metas is not { Count: >= 1 and <= MaximoPorPedido } pedidas || pedidas.Any(m => m is null))
            return validacao.Erro("metas", $"Envie de 1 a {MaximoPorPedido} metas.").Resultado();
        for (var i = 0; i < pedidas.Count; i++)
        {
            var pedida = pedidas[i]!;
            validacao
                .Obrigatorio($"metas[{i}].id", pedida.Id)
                .Obrigatorio($"metas[{i}].area", pedida.Area)
                .Texto($"metas[{i}].titulo", pedida.Titulo, Meta.TamanhoDoTitulo)
                .TextoOpcional($"metas[{i}].porque", pedida.Porque, Meta.TamanhoDoPorque);
            pedida.Plano?.Validar(validacao, $"metas[{i}].");
        }
        if (pedidas.Select(p => p!.Id).Distinct().Count() != pedidas.Count)
            validacao.Erro("metas", "Há metas repetidas no pedido.");
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuarioId = principal.UsuarioId();
        await using var transacao = await banco.Database.BeginTransactionAsync(ct);
        await agenda.TravarAsync(usuarioId, ct);

        var ids = pedidas.Select(p => p!.Id!.Value).ToList();
        var jaCriadas = await Completas(banco, usuarioId).Where(m => ids.Contains(m.Id)).ToListAsync(ct);
        if (jaCriadas.Count == ids.Count)
            return Results.Ok(jaCriadas.OrderBy(m => ids.IndexOf(m.Id)).Select(MetaResponse.De));

        var hoje = await agenda.HojeAsync(usuarioId, ct);
        if (await agenda.CicloAsync(usuarioId, hoje, ct) is not { } ciclo)
            return SemCiclo();

        for (var i = 0; i < pedidas.Count; i++)
            if (pedidas[i]!.Plano is { } plano)
                Apontar(validacao, plano, hoje, ciclo, $"metas[{i}].");
        if (!validacao.Valida)
            return validacao.Resultado();

        var (ativas, noRadar) = (await ContarAsync(banco, usuarioId, SituacaoDaMeta.Ativa, ct), await ContarAsync(banco, usuarioId, SituacaoDaMeta.Radar, ct));
        var novas = new List<Meta>();
        foreach (var pedida in pedidas)
        {
            var meta = new Meta(ciclo, pedida!.Area!.Value, pedida.Titulo!, pedida.Porque, hoje, pedida.Id);
            if (pedida.Plano is { } plano)
            {
                LimiteDeMetas.ExigirVaga(ativas++);
                meta.Ativar(plano.ParaDados(), ciclo, hoje);
            }
            else
                LimiteDeMetas.ExigirEspacoNoRadar(noRadar++);
            novas.Add(meta);
        }

        banco.Metas.AddRange(novas);
        await banco.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
        return Results.Created((string?)null, novas.Select(MetaResponse.De));
    }

    /// <summary>Corrige os textos. Prazo, valor e ritmo só mudam replanejando, para o histórico ficar de pé.</summary>
    private static async Task<IResult> Corrigir(Guid id, CorrigirMetaRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, CancellationToken ct)
    {
        var validacao = new Validacao()
            .Texto("titulo", req.Titulo, Meta.TamanhoDoTitulo)
            .TextoOpcional("porque", req.Porque, Meta.TamanhoDoPorque)
            .TextoOpcional("ondeQuerChegar", req.OndeQuerChegar, Meta.TamanhoDaChegada)
            .TextoOpcional("esporte", req.Esporte, Meta.TamanhoDoEsporte);
        if (!validacao.Valida)
            return validacao.Resultado();

        if (await Completas(banco, principal.UsuarioId()).SingleOrDefaultAsync(m => m.Id == id, ct) is not { } meta)
            return Problemas.NaoEncontrado("Não achamos esta meta.");

        meta.CorrigirTextos(req.Titulo!, req.Porque, req.OndeQuerChegar, req.Esporte);
        await banco.SaveChangesAsync(ct);
        return Results.Ok(MetaResponse.De(meta));
    }

    private static async Task<IResult> Ativar(Guid id, PlanoRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, CancellationToken ct)
    {
        var validacao = new Validacao();
        req.Validar(validacao);
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuarioId = principal.UsuarioId();
        await using var transacao = await banco.Database.BeginTransactionAsync(ct);
        await agenda.TravarAsync(usuarioId, ct);

        if (await Completas(banco, usuarioId).SingleOrDefaultAsync(m => m.Id == id, ct) is not { } meta)
            return Problemas.NaoEncontrado("Não achamos esta meta.");
        var hoje = await agenda.HojeAsync(usuarioId, ct);
        if (await agenda.CicloAsync(usuarioId, hoje, ct) is not { } ciclo)
            return SemCiclo();
        Apontar(validacao, req, hoje, ciclo);
        if (!validacao.Valida)
            return validacao.Resultado();

        if (meta.Situacao == SituacaoDaMeta.Radar)
            LimiteDeMetas.ExigirVaga(await ContarAsync(banco, usuarioId, SituacaoDaMeta.Ativa, ct));
        meta.Ativar(req.ParaDados(), ciclo, hoje);
        await banco.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
        return Results.Ok(MetaResponse.De(meta));
    }

    /// <summary>Toda consulta de metas parte daqui: só as da pessoa, com plano e indicadores.</summary>
    internal static IQueryable<Meta> Completas(UmPassimDbContext banco, Guid usuarioId) =>
        banco.Metas.Include(m => m.Planos).Include(m => m.Indicadores).AsSplitQuery().Where(m => m.UsuarioId == usuarioId);

    private static Task<int> ContarAsync(UmPassimDbContext banco, Guid usuarioId, SituacaoDaMeta situacao, CancellationToken ct) =>
        banco.Metas.CountAsync(m => m.UsuarioId == usuarioId && m.Situacao == situacao, ct);

    private static void Apontar(Validacao validacao, PlanoRequest plano, DateOnly hoje, Ciclo ciclo, string prefixo = "")
    {
        foreach (var pendencia in Pendencias.De(plano.ParaDados(), hoje, ciclo.Inicio))
            validacao.Erro(prefixo + pendencia.Campo, pendencia.Mensagem);
    }

    private static IResult SemCiclo() => Problemas.Regra("sem_ciclo", "Comece um ciclo antes de criar metas.");
}
