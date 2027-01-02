using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using UmPassim.Api.Autenticacao;
using UmPassim.Api.Comum;
using UmPassim.Api.Metas;
using UmPassim.Api.Semanas;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;
using UmPassim.Domain.Replanejamento;
using UmPassim.Domain.Ritmos;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Ritmos;

public static class ReplanejamentoEndpoints
{
    /// <param name="Cabe">Quanto cabe por mês ou por semana. Nulo pede uma sugestão.</param>
    public sealed record CabeRequest(decimal? Cabe);

    /// <param name="Versao">A do plano que a pessoa viu. Se outro já entrou no lugar, nada muda.</param>
    public sealed record EscolhaRequest(int? Versao, TipoDeSaida? Saida, decimal? Cabe);

    /// <param name="Normal">Só nas metas semanais, como o mínimo. Nulo ao guardar no Radar.</param>
    /// <param name="AcimaDoQueCabe">Quanto a parcela passa do que a pessoa disse que cabe.</param>
    public sealed record SaidaResponse(
        TipoDeSaida Tipo, int? Normal = null, int? Minimo = null, decimal? ValorDesejado = null, decimal? PorMes = null, decimal? AcimaDoQueCabe = null,
        int? Meses = null, DateOnly? Prazo = null);

    /// <param name="Inicio">Quando o plano novo começa.</param>
    /// <param name="Combinado">O ritmo ou a parcela do plano de hoje.</param>
    /// <param name="Falta">No dinheiro, o que falta guardar ou o saldo da dívida.</param>
    public sealed record PropostaResponse(
        int Versao, DateOnly Inicio, Unidade? Unidade, bool Divida, int Periodos, decimal Realizado, decimal Media, decimal Combinado,
        decimal? Guardado, decimal? Falta, decimal Cabe, IReadOnlyList<SaidaResponse> Saidas);

    public static void MapReplanejamento(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/goals/{id:guid}").WithTags("Ritmo");
        grupo.MapPost("/replan/preview", Propor);
        grupo.MapPost("/plans", Escolher);
    }

    /// <summary>As saídas para quanto cabe. Não grava nada; vai por POST para o valor não aparecer em endereço nem em log.</summary>
    private static async Task<IResult> Propor(
        Guid id, CabeRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await AcharAsync(banco, usuarioId, id, ct) is not { } meta)
            return NaoAchamos();
        if (Conferir(meta, req.Cabe) is { Valida: false } validacao)
            return validacao.Resultado();

        var (registros, ritmo, hoje) = await HistoricoAsync(usuarioId, meta, agenda, acompanhamentos, ct);
        var plano = meta.PlanoVigente!;
        if (meta.Tipo!.Acompanhamento == Acompanhamento.Semanal)
        {
            var semanal = Proposta.Semanal(meta, ritmo, (int?)req.Cabe, hoje);
            return Results.Ok(new PropostaResponse(
                plano.Versao, semanal.Inicio, meta.Tipo.Unidade, false, ritmo.Periodos, ritmo.Realizado, Math.Round(ritmo.Media, 1), semanal.Atual.Normal,
                null, null, semanal.Cabe, [.. semanal.Saidas.Select(s => new SaidaResponse(s.Tipo, s.Ritmo?.Normal, s.Ritmo?.Minimo))]));
        }

        var dinheiro = Proposta.DeDinheiro(meta, registros, ritmo, req.Cabe, hoje);
        return Results.Ok(new PropostaResponse(
            plano.Versao, dinheiro.Inicio, null, meta.Subcategoria == Subcategoria.QuitarDivida, ritmo.Periodos, ritmo.Realizado, Math.Round(ritmo.Media), plano.Parcela!.Value,
            dinheiro.Guardado, dinheiro.Falta, dinheiro.Cabe,
            [.. dinheiro.Saidas.Select(s => new SaidaResponse(
                s.Tipo, ValorDesejado: s.ValorDesejado, PorMes: s.PorMes, AcimaDoQueCabe: Math.Max(0, s.PorMes - dinheiro.Cabe), Meses: s.Meses, Prazo: s.Prazo))]));
    }

    /// <summary>Grava a saída escolhida. As contas são refeitas aqui: o que vale é o que a Api calcula, não o que a tela mandou.</summary>
    private static async Task<IResult> Escolher(
        Guid id, EscolhaRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        await using var transacao = await banco.Database.BeginTransactionAsync(ct);
        await agenda.TravarAsync(usuarioId, ct);
        if (await AcharAsync(banco, usuarioId, id, ct) is not { } meta)
            return NaoAchamos();
        var validacao = Conferir(meta, req.Cabe).Obrigatorio("versao", req.Versao).Obrigatorio("saida", req.Saida);
        if (!validacao.Valida)
            return validacao.Resultado();
        if (meta.Situacao != SituacaoDaMeta.Ativa || meta.PlanoVigente!.Versao != req.Versao)
            return Problemas.Conflito("plano_mudou", "O plano desta meta já mudou. Confira como ele ficou.");

        var (registros, ritmo, hoje) = await HistoricoAsync(usuarioId, meta, agenda, acompanhamentos, ct);
        if (meta.Tipo!.Acompanhamento == Acompanhamento.Semanal)
        {
            if (Proposta.Semanal(meta, ritmo, (int?)req.Cabe, hoje).Saidas.SingleOrDefault(s => s.Tipo == req.Saida) is not { } saida)
                return SemEstaSaida();
            if (saida.Tipo == TipoDeSaida.GuardarNoRadar)
                LimiteDeMetas.ExigirEspacoNoRadar(await banco.Metas.CountAsync(m => m.UsuarioId == usuarioId && m.Situacao == SituacaoDaMeta.Radar, ct));
            meta.Replanejar(saida, hoje);
        }
        else
        {
            if (Proposta.DeDinheiro(meta, registros, ritmo, req.Cabe, hoje).Saidas.SingleOrDefault(s => s.Tipo == req.Saida) is not { } saida)
                return SemEstaSaida();
            meta.Replanejar(saida, hoje);
        }

        await banco.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
        return Results.Ok(MetaResponse.De(meta));
    }

    private static Validacao Conferir(Meta meta, decimal? cabe)
    {
        var validacao = new Validacao();
        if (cabe is not { } valor)
            return validacao;
        if (meta.Tipo?.Acompanhamento == Acompanhamento.Semanal)
            return valor < 1 || valor > meta.Tipo.MaximoPorSemana || valor != decimal.Truncate(valor)
                ? validacao.Erro("cabe", $"O ritmo vai de 1 a {meta.Tipo.MaximoPorSemana} por semana.")
                : validacao;
        return valor is < 1 or > Pendencias.MaiorValor ? validacao.Erro("cabe", "Informe quanto cabe por mês.") : validacao;
    }

    private static async Task<(List<Registro> Registros, RitmoDaMeta Ritmo, DateOnly Hoje)> HistoricoAsync(
        Guid usuarioId, Meta meta, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        if (meta.Situacao != SituacaoDaMeta.Ativa || meta.Tipo!.Acompanhamento == Acompanhamento.Medicao)
            throw new Domain.Comum.RegraDeNegocioException("meta_sem_replanejamento", "Só uma meta semanal ou de dinheiro em andamento pode mudar de plano.");

        var hoje = await agenda.HojeAsync(usuarioId, ct);
        var registros = await acompanhamentos.RegistrosAsync(usuarioId, DateOnly.MinValue, hoje, ct);
        return (registros, RitmoEndpoints.De(meta, registros, await acompanhamentos.FechadasAsync(usuarioId, meta.ComecouEm!.Value, hoje, ct), hoje)!, hoje);
    }

    private static Task<Meta?> AcharAsync(UmPassimDbContext banco, Guid usuarioId, Guid id, CancellationToken ct) =>
        MetasEndpoints.Completas(banco, usuarioId).SingleOrDefaultAsync(m => m.Id == id, ct);

    private static IResult SemEstaSaida() => Problemas.Regra("saida_indisponivel", "Esta saída não serve para o valor que você informou.");

    private static IResult NaoAchamos() => Problemas.NaoEncontrado("Não achamos esta meta.");
}
