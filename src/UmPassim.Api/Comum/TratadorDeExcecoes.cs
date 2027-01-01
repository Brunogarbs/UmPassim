using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UmPassim.Domain.Comum;

namespace UmPassim.Api.Comum;

/// <summary>Traduz exceções esperadas em ProblemDetails; o resto vira 500 genérico.</summary>
public sealed class TratadorDeExcecoes(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excecao, CancellationToken ct)
    {
        (int Status, string Codigo, string Detalhe)? mapeado = excecao switch
        {
            // Corpo malformado (JSON inválido, texto fora de UTF-8, tipo errado): erro do cliente, não 500.
            BadHttpRequestException requisicao =>
                (requisicao.StatusCode, "requisicao_invalida", "A requisição está malformada: confira o JSON e os tipos dos campos."),

            RegraDeNegocioException regra =>
                (StatusCodes.Status422UnprocessableEntity, regra.Codigo, regra.Message),

            DbUpdateConcurrencyException or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                (StatusCodes.Status409Conflict, "conflito", "Outra operação alterou estes dados ao mesmo tempo. Tente novamente."),

            _ => null,
        };

        if (mapeado is not { } erro)
            return false;

        contexto.Response.StatusCode = erro.Status;
        var problema = new Microsoft.AspNetCore.Mvc.ProblemDetails { Status = erro.Status, Detail = erro.Detalhe };
        problema.Extensions["codigo"] = erro.Codigo;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = problema,
            Exception = excecao,
        });
    }
}
