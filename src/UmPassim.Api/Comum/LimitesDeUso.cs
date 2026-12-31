using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.IdentityModel.JsonWebTokens;

namespace UmPassim.Api.Comum;

/// <summary>
/// Quanto cada um pode pedir e enviar, para ninguém derrubar o servidor nem encher o banco gratuito.
/// Os números por minuto vêm da seção LimiteDeRequisicoes.
/// </summary>
public static class LimitesDeUso
{
    public const string PoliticaDaAutenticacao = "autenticacao";

    /// <summary>O app só recebe JSON pequeno, nunca arquivo.</summary>
    public const int MaiorCorpo = 256 * 1024;

    public static IServiceCollection AddLimitesDeUso(this IServiceCollection services)
    {
        services.Configure<KestrelServerOptions>(options => options.Limits.MaxRequestBodySize = MaiorCorpo);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (contexto, ct) =>
            {
                if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                    contexto.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(espera.TotalSeconds)).ToString();
                await Problemas.Erro(StatusCodes.Status429TooManyRequests, "muitas_requisicoes",
                    "Muitas tentativas em pouco tempo. Espere um minuto e tente de novo.").ExecuteAsync(contexto.HttpContext);
            };

            // Vale para todas as rotas, somado ao das políticas abaixo.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexto => PorMinuto(contexto, PessoaOuIp(contexto), "Geral", 300));
            options.AddPolicy(PoliticaDaAutenticacao, contexto => PorMinuto(contexto, IpDoCliente.Obter(contexto), "Autenticacao", 20));
        });
        return services;
    }

    /// <summary>O ASP.NET responde o 413 por conta própria, sem exceção que o TratadorDeExcecoes veja.</summary>
    public static void ExplicarEnvioGrande(ProblemDetailsContext contexto)
    {
        if (contexto.ProblemDetails.Status != StatusCodes.Status413PayloadTooLarge)
            return;
        contexto.ProblemDetails.Detail = "O que você enviou passa do tamanho máximo.";
        contexto.ProblemDetails.Extensions["codigo"] = "envio_muito_grande";
    }

    private static RateLimitPartition<string> PorMinuto(HttpContext contexto, string de, string nome, int padrao)
    {
        var limite = contexto.RequestServices.GetRequiredService<IConfiguration>().GetValue($"LimiteDeRequisicoes:{nome}PorMinuto", padrao);
        return RateLimitPartition.GetFixedWindowLimiter(de, _ => new FixedWindowRateLimiterOptions { PermitLimit = limite, Window = TimeSpan.FromMinutes(1) });
    }

    /// <summary>Quem entrou conta pela conta, porque várias pessoas dividem o mesmo IP (empresa, operadora de celular).</summary>
    private static string PessoaOuIp(HttpContext contexto) =>
        contexto.User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? IpDoCliente.Obter(contexto);
}
