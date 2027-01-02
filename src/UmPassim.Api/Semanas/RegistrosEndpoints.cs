using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using UmPassim.Api.Autenticacao;
using UmPassim.Api.Comum;
using UmPassim.Api.Metas;
using UmPassim.Domain.Calendario;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Semanas;

public static class RegistrosEndpoints
{
    public sealed record QuantidadeRequest(decimal? Quantidade);

    /// <param name="Valor">Nulo quando a pessoa ainda não disse quanto guardou.</param>
    public sealed record MesResponse(DateOnly Fechamento, decimal? Valor);

    public static void MapRegistros(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/goals/{id:guid}").WithTags("Semana");
        grupo.MapPut("/entries/{data}", Gravar);
        grupo.MapPost("/entries/{data}/preview", Calcular);
        grupo.MapGet("/months", Meses);
    }

    /// <summary>
    /// Grava a quantidade do dia, ou o valor do mês que fecha nele. Na meta semanal, zero apaga e a resposta é a semana.
    /// No dinheiro, zero fica gravado: dizer que não deu é diferente de não ter dito.
    /// </summary>
    private static async Task<IResult> Gravar(
        Guid id, DateOnly data, QuantidadeRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        var validacao = new Validacao().Obrigatorio("quantidade", req.Quantidade);
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuarioId = principal.UsuarioId();
        await using var transacao = await banco.Database.BeginTransactionAsync(ct);
        await agenda.TravarAsync(usuarioId, ct);
        if (await AcharAsync(banco, usuarioId, id, ct) is not { } meta)
            return NaoAchamos();

        var hoje = await agenda.HojeAsync(usuarioId, ct);
        await GravarAsync(banco, meta, data, req.Quantidade!.Value, hoje, ct);
        await banco.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);

        return meta.Tipo!.Acompanhamento == Acompanhamento.Semanal
            ? Results.Ok(await acompanhamentos.SemanaAsync(usuarioId, Semana.De(data), hoje, ct))
            : Results.NoContent();
    }

    internal static async Task GravarAsync(UmPassimDbContext banco, Meta meta, DateOnly data, decimal quantidade, DateOnly hoje, CancellationToken ct)
    {
        Registro.Conferir(meta, data, quantidade, hoje);
        var existente = await banco.Registros.SingleOrDefaultAsync(r => r.MetaId == meta.Id && r.Data == data, ct);
        if (quantidade == 0 && meta.Tipo!.Acompanhamento == Acompanhamento.Semanal)
        {
            if (existente is not null)
                banco.Registros.Remove(existente);
        }
        else if (existente is not null)
            existente.Corrigir(meta, quantidade, hoje);
        else
            banco.Registros.Add(new(meta, data, quantidade, hoje));
    }

    /// <summary>A conta do mês com um valor ainda não gravado. Vai por POST para o valor não aparecer em endereço nem em log.</summary>
    private static async Task<IResult> Calcular(
        Guid id, DateOnly data, QuantidadeRequest req, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        var validacao = new Validacao().Obrigatorio("quantidade", req.Quantidade);
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuarioId = principal.UsuarioId();
        if (await AcharAsync(banco, usuarioId, id, ct) is not { } meta)
            return NaoAchamos();
        if (meta.Tipo?.Acompanhamento != Acompanhamento.Dinheiro)
            return Problemas.Regra("meta_sem_conta", "Só as metas de dinheiro têm esta conta.");
        Registro.Conferir(meta, data, req.Quantidade!.Value, await agenda.HojeAsync(usuarioId, ct));

        return Results.Ok(ContaDoMes.De(meta, await acompanhamentos.DoDinheiroAsync(usuarioId, [meta], ct), data, req.Quantidade.Value));
    }

    /// <summary>Quanto a pessoa guardou em cada mês fechado, do mais novo para o mais antigo. Vazio nas outras metas.</summary>
    private static async Task<IResult> Meses(
        Guid id, ClaimsPrincipal principal, UmPassimDbContext banco, Agenda agenda, Acompanhamentos acompanhamentos, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await AcharAsync(banco, usuarioId, id, ct) is not { } meta)
            return NaoAchamos();
        if (meta.Tipo?.Acompanhamento != Acompanhamento.Dinheiro)
            return Results.Ok(Array.Empty<MesResponse>());

        var guardado = (await acompanhamentos.DoDinheiroAsync(usuarioId, [meta], ct)).ToDictionary(r => r.Data, r => r.Quantidade);
        return Results.Ok(CalendarioEndpoints.Fechamentos(meta, await agenda.HojeAsync(usuarioId, ct)).Reverse()
            .Select(f => new MesResponse(f, guardado.TryGetValue(f, out var valor) ? valor : null)));
    }

    private static Task<Meta?> AcharAsync(UmPassimDbContext banco, Guid usuarioId, Guid id, CancellationToken ct) =>
        MetasEndpoints.Completas(banco, usuarioId).SingleOrDefaultAsync(m => m.Id == id, ct);

    private static IResult NaoAchamos() => Problemas.NaoEncontrado("Não achamos esta meta.");
}
