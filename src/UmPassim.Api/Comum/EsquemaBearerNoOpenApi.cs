using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace UmPassim.Api.Comum;

/// <summary>Declara o JWT no documento OpenAPI, para a tela de documentação (Scalar) aceitar o token.</summary>
internal sealed class EsquemaBearerNoOpenApi : IOpenApiDocumentTransformer
{
    public const string Nome = "Bearer";

    public Task TransformAsync(OpenApiDocument documento, OpenApiDocumentTransformerContext contexto, CancellationToken ct)
    {
        documento.Info.Title = "UmPassim API";
        documento.AddComponent(Nome, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Token devolvido por POST /auth/login.",
        });
        documento.Security ??= [];
        documento.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(Nome, documento)] = [] });
        return Task.CompletedTask;
    }
}
