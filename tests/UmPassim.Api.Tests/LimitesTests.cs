using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UmPassim.Api.Comum;

namespace UmPassim.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class LimitesTests(ApiFixture api)
{
    [Fact]
    public async Task Cada_pessoa_tem_o_proprio_limite_em_todas_as_rotas()
    {
        await using var fabrica = api.Fabrica.WithWebHostBuilder(host => host.UseSetting("LimiteDeRequisicoes:GeralPorMinuto", "3"));
        using var ana = Entrar(fabrica.CreateClient(), await Usuarios.CriarAsync(api));
        using var beto = Entrar(fabrica.CreateClient(), await Usuarios.CriarAsync(api));
        using var semLogin = fabrica.CreateClient();

        for (var i = 0; i < 3; i++)
            await (await ana.GetAsync("/me")).Json(HttpStatusCode.OK);
        var barrada = await ana.GetAsync("/me");
        Assert.Equal("muitas_requisicoes", await barrada.Codigo(HttpStatusCode.TooManyRequests));
        Assert.True(barrada.Headers.RetryAfter!.Delta > TimeSpan.Zero);

        // Mesmo IP, outra pessoa: não paga pelo excesso da primeira.
        await (await beto.GetAsync("/me")).Json(HttpStatusCode.OK);

        // Sem login conta por IP, inclusive em rota que seria recusada.
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await semLogin.GetAsync("/me")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await semLogin.GetAsync("/me")).StatusCode);
        // A hospedagem pergunta a toda hora se a Api está de pé: nunca pode ser barrada.
        Assert.Equal(HttpStatusCode.OK, (await semLogin.GetAsync("/health/live")).StatusCode);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/me")]
    [InlineData("/nao-existe")]
    public async Task Toda_resposta_leva_os_cabecalhos_de_seguranca(string rota)
    {
        var resposta = await api.NovoCliente().GetAsync(rota);

        Assert.Equal("nosniff", Assert.Single(resposta.Headers.GetValues("X-Content-Type-Options")));
        Assert.StartsWith("max-age=", Assert.Single(resposta.Headers.GetValues("Strict-Transport-Security")));
    }

    /// <summary>O limite do corpo é do Kestrel, que o servidor de testes em memória não tem: aqui a Api sobe de verdade.</summary>
    [Fact]
    public async Task Envio_grande_demais_e_recusado()
    {
        await using var fabrica = new FabricaComKestrel(api);
        using var http = new HttpClient { BaseAddress = fabrica.Endereco() };
        // Pergunta antes de mandar o corpo; sem isso o servidor corta a conexão no meio e a resposta pode se perder.
        http.DefaultRequestHeaders.ExpectContinue = true;

        Task<HttpResponseMessage> Enviar(int bytes) => http.PostAsync("/auth/forgot-password",
            new StringContent("{\"email\":\"\",\"x\":\"" + new string('a', bytes) + "\"}", Encoding.UTF8, "application/json"));

        await (await Enviar(LimitesDeUso.MaiorCorpo / 2)).Json(HttpStatusCode.Accepted);
        Assert.Equal("envio_muito_grande", await (await Enviar(LimitesDeUso.MaiorCorpo + 1)).Codigo(HttpStatusCode.RequestEntityTooLarge));
    }

    private static HttpClient Entrar(HttpClient http, UsuarioDeTeste usuario)
    {
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", usuario.Http.DefaultRequestHeaders.Authorization!.Parameter);
        return http;
    }
}

/// <summary>A mesma Api dos outros testes, escutando numa porta de verdade (além do servidor em memória que a fábrica exige).</summary>
public sealed class FabricaComKestrel(ApiFixture api) : WebApplicationFactory<Program>
{
    private IHost? _deVerdade;

    public Uri Endereco()
    {
        _ = Services; // cria os dois servidores
        return new Uri(_deVerdade!.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => api.Configurar(builder);

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var emMemoria = builder.Build();
        builder.ConfigureWebHost(host => host.UseKestrel().UseUrls("http://127.0.0.1:0"));
        _deVerdade = builder.Build();
        _deVerdade.Start();
        emMemoria.Start();
        return emMemoria;
    }

    public override async ValueTask DisposeAsync()
    {
        if (_deVerdade is not null)
        {
            await _deVerdade.StopAsync();
            _deVerdade.Dispose();
        }
        await base.DisposeAsync();
    }
}
