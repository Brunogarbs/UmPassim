using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.PostgreSql;
using UmPassim.Infra.Email;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Tests;

/// <summary>
/// Api real (WebApplicationFactory) sobre um Postgres descartável. O relógio do domínio é falso e
/// pode ser adiantado para testar prazos; e-mails são capturados em memória (para ler os links com token).
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    /// <summary>Começa no "agora" real: os tokens JWT são validados com o relógio do sistema.</summary>
    public FakeTimeProvider Relogio { get; } = new(DateTimeOffset.UtcNow);
    public EmailsCapturados Emails { get; } = new();
    public WebApplicationFactory<Program> Fabrica { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        Fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(Configurar);

        using var escopo = Fabrica.Services.CreateScope();
        await escopo.ServiceProvider.GetRequiredService<UmPassimDbContext>().Database.MigrateAsync();
    }

    public void Configurar(IWebHostBuilder host)
    {
        host.UseEnvironment("Testing");
        host.UseSetting("ConnectionStrings:UmPassim", _postgres.GetConnectionString());
        host.UseSetting("Jwt:Chave", "chave-de-teste-com-mais-de-32-bytes-0123456789");
        host.UseSetting("LimiteDeRequisicoes:GeralPorMinuto", "100000");
        host.UseSetting("LimiteDeRequisicoes:AutenticacaoPorMinuto", "100000");
        host.UseSetting("Email:SomenteLog", "true");
        host.UseSetting("App:UrlDoFront", "https://app.teste");
        host.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Relogio);
            services.AddSingleton<IEnviadorDeEmail>(Emails);
        });
    }

    public async Task DisposeAsync()
    {
        await Fabrica.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    /// <summary>
    /// A mesma Api e o mesmo banco com um relógio só do teste, que pode andar semanas. O token é validado pelo relógio do
    /// sistema, então aqui a validade dele não conta.
    /// </summary>
    public WebApplicationFactory<Program> ComRelogio(TimeProvider relogio) => Fabrica.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
    {
        services.AddSingleton(relogio);
        services.PostConfigureAll<JwtBearerOptions>(options => options.TokenValidationParameters.ValidateLifetime = false);
    }));

    public HttpClient NovoCliente() => Fabrica.CreateClient();
}

public sealed class EmailsCapturados : IEnviadorDeEmail
{
    private readonly ConcurrentQueue<MensagemDeEmail> _mensagens = new();

    public Task EnviarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken = default)
    {
        _mensagens.Enqueue(mensagem);
        return Task.CompletedTask;
    }

    public IReadOnlyList<MensagemDeEmail> Para(string email) =>
        _mensagens.Where(m => string.Equals(m.Para, email, StringComparison.OrdinalIgnoreCase)).ToList();
}

[CollectionDefinition(Nome)]
public sealed class ColecaoApi : ICollectionFixture<ApiFixture>
{
    public const string Nome = "api";
}
