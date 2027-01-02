using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using UmPassim.Api.Autenticacao;
using UmPassim.Api.Comum;
using UmPassim.Api.Metas;
using UmPassim.Api.Ritmos;
using UmPassim.Api.Semanas;
using UmPassim.Infra;
using UmPassim.Infra.Persistencia;

var builder = WebApplication.CreateBuilder(args);

// "dotnet UmPassim.Api.dll --migrar": atualiza o banco e sai. Roda a cada publicação, antes da versão nova entrar no ar.
if (args.Contains("--migrar"))
{
    await MigracaoDoBanco.ExecutarAsync(builder.Configuration);
    return;
}
if (builder.Configuration.GetValue<bool>(MigracaoDoBanco.MigrarAoIniciar))
    await MigracaoDoBanco.ExecutarAsync(builder.Configuration);

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<EsquemaBearerNoOpenApi>());
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = LimitesDeUso.ExplicarEnvioGrande);
builder.Services.AddExceptionHandler<TratadorDeExcecoes>();
// Erros de leitura do corpo viram exceção em todos os ambientes, e o TratadorDeExcecoes responde 400 com "codigo".
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddInfra(builder.Configuration);
builder.Services.AddAutenticacaoJwt(builder.Configuration);
builder.Services.AddLimitesDeUso();
builder.Services.AddScoped<Agenda>();
builder.Services.AddScoped<Acompanhamentos>();
builder.Services.Configure<OpcoesDoApp>(builder.Configuration.GetSection(OpcoesDoApp.Secao));
builder.Services.AddHealthChecks().AddDbContextCheck<UmPassimDbContext>("postgres");

var app = builder.Build();

app.UseCabecalhosDeSeguranca();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseAuthentication();
// Antes da autorização, para contar também quem insiste sem login; depois da autenticação, para contar por pessoa.
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    // Documentação interativa em /scalar (só em desenvolvimento).
    app.MapScalarApiReference(options => options
            .WithTitle("UmPassim API")
            .AddPreferredSecuritySchemes(EsquemaBearerNoOpenApi.Nome))
        .AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
// Só diz que o processo está de pé, sem tocar no banco: a hospedagem pergunta a toda hora e o impediria de descansar.
app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).AllowAnonymous().DisableRateLimiting();
app.MapAutenticacao();
app.MapConta();
app.MapCiclos();
app.MapMetas();
app.MapCalendario();
app.MapRegistros();
app.MapCheckIns();
app.MapRitmo();
app.MapReplanejamento();

app.Run();

/// <summary>Exposto para os testes de ponta a ponta (WebApplicationFactory).</summary>
public partial class Program;
