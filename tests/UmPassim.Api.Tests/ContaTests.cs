using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class ContaTests(ApiFixture api)
{
    private static Task<HttpResponseMessage> ExcluirAsync(UsuarioDeTeste quem, string? senha = null) =>
        quem.Http.PostAsJsonAsync("/me/delete", new { senha = senha ?? quem.Senha });

    [Fact]
    public async Task Excluir_apaga_a_conta_e_libera_o_email()
    {
        var usuario = await Usuarios.CriarAsync(api);

        await (await ExcluirAsync(usuario)).Json(HttpStatusCode.NoContent);

        using var escopo = api.Fabrica.Services.CreateScope();
        Assert.False(await escopo.ServiceProvider.GetRequiredService<UmPassimDbContext>().Users.AnyAsync(u => u.Id == usuario.Id));

        // O token antigo para de valer e não dá mais para entrar.
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.Http.GetAsync("/me")).StatusCode);
        var login = await api.NovoCliente().PostAsJsonAsync("/auth/login", new { email = usuario.Email, senha = usuario.Senha });
        Assert.Equal("credenciais_invalidas", await login.Codigo(HttpStatusCode.Unauthorized));

        await (await Usuarios.RegistrarAsync(api.NovoCliente(), "Beto", usuario.Email)).Json(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Excluir_so_apaga_a_propria_conta()
    {
        var outra = await Usuarios.CriarAsync(api);

        await (await ExcluirAsync(await Usuarios.CriarAsync(api))).Json(HttpStatusCode.NoContent);

        await (await outra.Http.GetAsync("/me")).Json(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Senha_errada_nao_exclui()
    {
        var usuario = await Usuarios.CriarAsync(api);

        var resposta = await (await ExcluirAsync(usuario, "errada-123")).Json(HttpStatusCode.BadRequest);

        Assert.True(resposta.GetProperty("errors").TryGetProperty("senha", out _));
        await (await usuario.Http.GetAsync("/me")).Json(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Verificacao_de_vida_e_publica() =>
        Assert.Equal(HttpStatusCode.OK, (await api.NovoCliente().GetAsync("/health/live")).StatusCode);

    [Fact]
    public async Task Limite_por_ip_separa_os_usuarios_do_site_e_ignora_ip_inventado()
    {
        await using var fabrica = api.Fabrica.WithWebHostBuilder(host =>
        {
            host.UseSetting("LimiteDeRequisicoes:AutenticacaoPorMinuto", "2");
            host.UseSetting("App:SegredoDoFront", "segredo-de-teste");
        });
        using var http = fabrica.CreateClient();

        async Task<HttpStatusCode> Tentar(string ip, string segredo)
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Post, "/auth/forgot-password") { Content = JsonContent.Create(new { email = "" }) };
            pedido.Headers.Add("X-Cliente-Ip", ip);
            pedido.Headers.Add("X-Segredo-Do-Front", segredo);
            return (await http.SendAsync(pedido)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.Accepted, await Tentar("203.0.113.1", "segredo-de-teste"));
        Assert.Equal(HttpStatusCode.Accepted, await Tentar("203.0.113.1", "segredo-de-teste"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Tentar("203.0.113.1", "segredo-de-teste"));
        Assert.Equal(HttpStatusCode.Accepted, await Tentar("203.0.113.2", "segredo-de-teste"));

        // Com o segredo errado, trocar de IP não adianta.
        await Tentar("198.51.100.1", "errado");
        await Tentar("198.51.100.2", "errado");
        Assert.Equal(HttpStatusCode.TooManyRequests, await Tentar("198.51.100.3", "errado"));
    }

    [Fact]
    public async Task Dez_senhas_erradas_ao_excluir_bloqueiam_ate_a_senha_certa()
    {
        var usuario = await Usuarios.CriarAsync(api);

        for (var i = 0; i < 10; i++)
            Assert.True((await (await ExcluirAsync(usuario, "senha-errada-1")).Json(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("senha", out _));

        Assert.Equal("conta_bloqueada", await (await ExcluirAsync(usuario)).Codigo(HttpStatusCode.Locked));
        await (await usuario.Http.GetAsync("/me")).Json(HttpStatusCode.OK);
    }
}
