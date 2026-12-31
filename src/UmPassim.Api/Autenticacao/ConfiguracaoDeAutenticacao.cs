using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Autenticacao;

public static class ConfiguracaoDeAutenticacao
{
    public static IServiceCollection AddAutenticacaoJwt(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OpcoesJwt>()
            .Bind(configuration.GetSection(OpcoesJwt.Secao))
            .Validate(o => Encoding.UTF8.GetByteCount(o.Chave) >= OpcoesJwt.TamanhoMinimoDaChaveEmBytes,
                $"Jwt:Chave precisa ter ao menos {OpcoesJwt.TamanhoMinimoDaChaveEmBytes} bytes (em produção, use a variável Jwt__Chave).")
            .Validate(o => o.ExpiracaoEmMinutos > 0, "Jwt:ExpiracaoEmMinutos deve ser positivo.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcoesJwt>>((options, opcoesJwt) =>
            {
                var jwt = opcoesJwt.Value;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Emissor,
                    ValidAudience = jwt.Audiencia,
                    IssuerSigningKey = jwt.ChaveDeAssinatura(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = JwtRegisteredClaimNames.Name,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };
                options.Events = new JwtBearerEvents { OnTokenValidated = RecusarSessaoEncerradaAsync };
            });

        // Tudo exige login, a não ser que a rota diga AllowAnonymous.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddSingleton<GeradorDeToken>();
        services.AddSingleton<IntervaloEntreEmails>();
        services.AddScoped<EmailsDeConta>();

        return services;
    }

    /// <summary>
    /// O token vale por dias; sem isto, quem excluiu a conta, ou alguém com a sessão roubada depois de a senha ser
    /// trocada, continuaria entrando até ele vencer.
    /// </summary>
    private static async Task RecusarSessaoEncerradaAsync(TokenValidatedContext contexto)
    {
        var db = contexto.HttpContext.RequestServices.GetRequiredService<UmPassimDbContext>();
        var usuarioId = contexto.Principal!.UsuarioId();
        var conta = await db.Users.Where(u => u.Id == usuarioId)
            .Select(u => new { u.SecurityStamp }).SingleOrDefaultAsync(contexto.HttpContext.RequestAborted);
        if (conta is null || contexto.Principal!.FindFirstValue(GeradorDeToken.Versao) != GeradorDeToken.VersaoDe(conta.SecurityStamp))
            contexto.Fail("Conta excluída ou sessão anterior à troca da senha.");
    }
}
