using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using UmPassim.Api.Comum;
using UmPassim.Infra.Identidade;

namespace UmPassim.Api.Autenticacao;

public static class ContaEndpoints
{
    public sealed record ExcluirContaRequest(string? Senha);

    public static void MapConta(this IEndpointRouteBuilder app) =>
        app.MapPost("/me/delete", Excluir)
            .RequireRateLimiting(LimitesDeUso.PoliticaDaAutenticacao)
            .WithTags("Autenticação");

    /// <summary>
    /// Exclui a conta de vez (LGPD): nada aqui pertence a outra pessoa, então não sobra linha anonimizada. O que for
    /// do usuário precisa sair em cascata com ele.
    /// </summary>
    private static async Task<IResult> Excluir(ExcluirContaRequest req, ClaimsPrincipal principal, UserManager<Usuario> usuarios)
    {
        var validacao = new Validacao().Texto("senha", req.Senha, 128);
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuario = await usuarios.FindByIdAsync(principal.UsuarioId().ToString());
        if (usuario is null)
            return Results.Unauthorized();
        if (await SenhaDaConta.ConferirAsync(usuarios, usuario, req.Senha!) is { } recusa)
            return recusa;

        var resultado = await usuarios.DeleteAsync(usuario);
        if (!resultado.Succeeded)
            throw new InvalidOperationException("Falha ao excluir a conta: " + string.Join(", ", resultado.Errors.Select(e => e.Code)));

        return Results.NoContent();
    }
}
