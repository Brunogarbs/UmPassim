using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace UmPassim.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class AutenticacaoTests(ApiFixture api)
{
    private static string NovoEmail() => $"u{Guid.NewGuid():N}"[..11] + "@exemplo.com";

    [Fact]
    public async Task Cadastro_confirmacao_e_login_dao_acesso_ao_me()
    {
        var usuario = await Usuarios.CriarAsync(api, "Maria");

        var eu = await (await usuario.Http.GetAsync("/me")).Json(HttpStatusCode.OK);

        Assert.Equal(usuario.Id, eu.Id());
        Assert.Equal("Maria", eu.GetProperty("nome").GetString());
        Assert.Equal(usuario.Email, eu.GetProperty("email").GetString());
        Assert.Equal("America/Sao_Paulo", eu.GetProperty("fuso").GetString());
        Assert.Equal("Sunday", eu.GetProperty("diaDoCheckIn").GetString());
    }

    [Fact]
    public async Task Login_ignora_maiusculas_do_email()
    {
        var usuario = await Usuarios.CriarAsync(api);

        var resposta = await api.NovoCliente().PostAsJsonAsync("/auth/login", new { email = usuario.Email.ToUpperInvariant(), senha = usuario.Senha });

        var corpo = await resposta.Json(HttpStatusCode.OK);
        Assert.False(string.IsNullOrEmpty(corpo.GetProperty("token").GetString()));
        Assert.True(corpo.GetProperty("expiraEm").GetDateTimeOffset() > DateTimeOffset.UtcNow.AddDays(6));
    }

    [Fact]
    public async Task Login_antes_de_confirmar_o_email_e_recusado()
    {
        var http = api.NovoCliente();
        var email = NovoEmail();
        await (await Usuarios.RegistrarAsync(http, "Sem confirmar", email)).Json(HttpStatusCode.Created);

        var resposta = await http.PostAsJsonAsync("/auth/login", new { email, senha = Usuarios.SenhaPadrao });

        Assert.Equal("email_nao_confirmado", await resposta.Codigo(HttpStatusCode.Forbidden));
    }

    [Fact]
    public async Task Senha_errada_e_usuario_inexistente_tem_a_mesma_resposta()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();

        var senhaErrada = await http.PostAsJsonAsync("/auth/login", new { email = usuario.Email, senha = "errada-123" });
        var inexistente = await http.PostAsJsonAsync("/auth/login", new { email = NovoEmail(), senha = "errada-123" });

        Assert.Equal("credenciais_invalidas", await senhaErrada.Codigo(HttpStatusCode.Unauthorized));
        Assert.Equal("credenciais_invalidas", await inexistente.Codigo(HttpStatusCode.Unauthorized));
    }

    [Fact]
    public async Task Login_de_conta_inexistente_demora_tanto_quanto_o_de_senha_errada()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();
        async Task<double> MenorTempo(string email)
        {
            var tempos = new List<double>();
            for (var i = 0; i < 7; i++)
            {
                var inicio = System.Diagnostics.Stopwatch.GetTimestamp();
                await http.PostAsJsonAsync("/auth/login", new { email, senha = "errada-123" });
                tempos.Add(System.Diagnostics.Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
            }
            return tempos.Min();
        }

        var existente = await MenorTempo(usuario.Email);
        var inexistente = await MenorTempo(NovoEmail());

        // O cálculo da senha domina o tempo; sem ele a resposta sairia muitas vezes mais rápido.
        Assert.True(inexistente > existente / 2, $"inexistente {inexistente:0.0} ms, existente {existente:0.0} ms");
    }

    [Fact]
    public async Task Conta_e_bloqueada_apos_dez_senhas_erradas_sem_revelar_que_existe()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();

        async Task<string> Entrar(string email, string senha)
        {
            var json = await (await http.PostAsJsonAsync("/auth/login", new { email, senha })).Json(HttpStatusCode.Unauthorized);
            return json.GetProperty("codigo").GetString() + json.GetProperty("detail").GetString();
        }
        var inexistente = await Entrar(NovoEmail(), "errada-123");

        for (var i = 0; i < 9; i++)
            Assert.Equal(inexistente, await Entrar(usuario.Email, "errada-123"));
        // Nove erros ainda não bloqueiam, e acertar zera a conta.
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { email = usuario.Email, senha = usuario.Senha })).StatusCode);

        for (var i = 0; i < 10; i++)
            Assert.Equal(inexistente, await Entrar(usuario.Email, "errada-123"));
        // Bloqueada: nem a senha certa muda a resposta, senão daria para continuar testando senhas.
        Assert.Equal(inexistente, await Entrar(usuario.Email, usuario.Senha));

        // Quem recebe o e-mail não fica preso: redefinir a senha libera.
        var (usuarioId, token) = await PedirNovaSenhaAsync(api, http, usuario.Email);
        await (await http.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "nova-senha-456" })).Json(HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { email = usuario.Email, senha = "nova-senha-456" })).StatusCode);
    }

    [Fact]
    public async Task Email_repetido_vira_erro_de_campo_mesmo_com_outras_maiusculas()
    {
        var existente = await Usuarios.CriarAsync(api);

        var resposta = await Usuarios.RegistrarAsync(api.NovoCliente(), "Outra", existente.Email.ToUpperInvariant());

        var erros = (await resposta.Json(HttpStatusCode.BadRequest)).GetProperty("errors");
        Assert.Contains("já tem uma conta", erros.GetProperty("email")[0].GetString());
        Assert.Equal("email", Assert.Single(erros.EnumerateObject()).Name); // o nome interno do Identity não aparece
    }

    [Fact]
    public async Task Cadastros_simultaneos_com_o_mesmo_email_criam_um_so()
    {
        var email = NovoEmail();

        var respostas = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            Usuarios.RegistrarAsync(api.NovoCliente(), "Corrida", email)));

        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.Created);
        foreach (var recusada in respostas.Where(r => r.StatusCode != HttpStatusCode.Created))
            Assert.True((await recusada.Json(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("email", out _));
    }

    [Fact]
    public async Task Cadastro_com_campos_faltando_ou_senha_curta_e_400()
    {
        var http = api.NovoCliente();

        var faltando = await http.PostAsJsonAsync("/auth/register", new { nome = "Só nome" });
        var senhaCurta = await Usuarios.RegistrarAsync(http, "Curta", NovoEmail(), "123");

        var errosFaltando = (await faltando.Json(HttpStatusCode.BadRequest)).GetProperty("errors");
        Assert.True(errosFaltando.TryGetProperty("email", out _));
        Assert.True(errosFaltando.TryGetProperty("senha", out _));
        Assert.Contains("pelo menos 8", (await senhaCurta.Json(HttpStatusCode.BadRequest)).GetProperty("errors").GetProperty("senha")[0].GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("isto-nao-e-um-jwt")]
    [InlineData("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxIn0.c2VtLWFzc2luYXR1cmEtdmFsaWRh")]
    public async Task Rotas_protegidas_exigem_token_valido(string? token)
    {
        var http = api.NovoCliente();
        if (token is not null)
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/nao-existe")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task Rotas_publicas_nao_exigem_token()
    {
        var http = api.NovoCliente();

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health/live")).StatusCode);
    }

    [Fact]
    public async Task Esqueci_a_senha_e_redefinicao_trocam_a_senha()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();

        await (await http.PostAsJsonAsync("/auth/forgot-password", new { email = usuario.Email })).Json(HttpStatusCode.Accepted);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(usuario.Email).Last().Corpo);
        await (await http.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "nova-senha-456" })).Json(HttpStatusCode.NoContent);

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.PostAsJsonAsync("/auth/login", new { email = usuario.Email, senha = usuario.Senha })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { email = usuario.Email, senha = "nova-senha-456" })).StatusCode);

        // O mesmo link não serve duas vezes (o security stamp mudou).
        var deNovo = await http.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "outra-senha-789" });
        Assert.Equal("token_invalido", await deNovo.Codigo(HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Esqueci_a_senha_de_email_desconhecido_responde_igual_e_nao_envia_nada()
    {
        var email = NovoEmail();

        await (await api.NovoCliente().PostAsJsonAsync("/auth/forgot-password", new { email })).Json(HttpStatusCode.Accepted);

        Assert.Empty(api.Emails.Para(email));
    }

    [Fact]
    public async Task Confirmacao_com_token_adulterado_e_recusada()
    {
        var http = api.NovoCliente();
        var email = NovoEmail();
        await (await Usuarios.RegistrarAsync(http, "Teste", email)).Json(HttpStatusCode.Created);
        var (usuarioId, _) = Usuarios.LerLink(api.Emails.Para(email).Last().Corpo);

        var resposta = await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token = "dG9rZW4tZmFsc28", senha = Usuarios.SenhaPadrao });

        Assert.Equal("token_invalido", await resposta.Codigo(HttpStatusCode.BadRequest));
    }

    [Theory]
    [InlineData("Maria <b>Silva", "Olá, Maria!")]
    [InlineData("Ganhe-em-www.golpe.com agora", "Olá!")]
    public async Task Email_de_confirmacao_tem_botao_e_so_usa_o_que_parece_nome(string nome, string saudacao)
    {
        var email = NovoEmail();
        await (await Usuarios.RegistrarAsync(api.NovoCliente(), nome, email)).Json(HttpStatusCode.Created);

        var mensagem = Assert.Single(api.Emails.Para(email));
        var (usuarioId, token) = Usuarios.LerLink(mensagem.Corpo);

        Assert.StartsWith(saudacao, mensagem.Corpo);
        Assert.Contains("24 horas", mensagem.Corpo);
        Assert.Contains($"href=\"https://app.teste/confirmar-email?usuarioId={usuarioId}&amp;token={token}\"", mensagem.Html);
        Assert.Equal(2, mensagem.Html!.Split(token).Length); // só no botão: o endereço enorme não aparece para quem lê
        Assert.DoesNotContain("golpe", mensagem.Corpo + mensagem.Html);
        Assert.DoesNotContain("<b>", mensagem.Html);
    }

    [Fact]
    public async Task Reenviar_confirmacao_manda_novo_link_que_funciona()
    {
        var http = api.NovoCliente();
        var email = NovoEmail();
        await (await Usuarios.RegistrarAsync(http, "Teste", email)).Json(HttpStatusCode.Created);

        // Logo depois do cadastro responde igual, mas não manda outro.
        await (await http.PostAsJsonAsync("/auth/resend-confirmation", new { email })).Json(HttpStatusCode.Accepted);
        Assert.Single(api.Emails.Para(email));

        api.Relogio.Advance(TimeSpan.FromMinutes(1));
        await (await http.PostAsJsonAsync("/auth/resend-confirmation", new { email })).Json(HttpStatusCode.Accepted);

        Assert.Equal(2, api.Emails.Para(email).Count);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(email).Last().Corpo);
        await (await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = Usuarios.SenhaPadrao })).Json(HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { email, senha = Usuarios.SenhaPadrao })).StatusCode);
    }

    private static async Task<(Guid UsuarioId, string Token)> PedirNovaSenhaAsync(ApiFixture api, HttpClient http, string email)
    {
        await (await http.PostAsJsonAsync("/auth/forgot-password", new { email })).Json(HttpStatusCode.Accepted);
        var mensagem = api.Emails.Para(email).Last();
        Assert.Contains("/redefinir-senha?", mensagem.Corpo);
        return Usuarios.LerLink(mensagem.Corpo);
    }

    [Fact]
    public async Task Trocar_a_senha_derruba_as_sessoes_abertas()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();
        Assert.Equal(HttpStatusCode.OK, (await usuario.Http.GetAsync("/me")).StatusCode);

        var (usuarioId, token) = await PedirNovaSenhaAsync(api, http, usuario.Email);
        Assert.Equal(HttpStatusCode.OK, (await usuario.Http.GetAsync("/me")).StatusCode); // só pedir não derruba ninguém
        await (await http.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "nova-senha-456" })).Json(HttpStatusCode.NoContent);

        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.Http.GetAsync("/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.Http.GetAsync("/nao-existe")).StatusCode);
        var login = await (await http.PostAsJsonAsync("/auth/login", new { email = usuario.Email, senha = "nova-senha-456" })).Json(HttpStatusCode.OK);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task Quem_cadastra_o_email_de_outra_pessoa_nao_fica_com_a_conta()
    {
        // O golpista cadastra o e-mail da vítima com uma senha dele.
        var golpista = api.NovoCliente();
        var vitima = api.NovoCliente();
        var email = NovoEmail();
        await (await Usuarios.RegistrarAsync(golpista, "Golpista", email)).Json(HttpStatusCode.Created);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(email).Last().Corpo);

        // A vítima abre o link, mas não sabe a senha: a conta não é ativada.
        Assert.True((await (await vitima.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token })).Json(HttpStatusCode.BadRequest))
            .GetProperty("errors").TryGetProperty("senha", out _));
        Assert.True((await (await vitima.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = "nao-sei-123" })).Json(HttpStatusCode.BadRequest))
            .GetProperty("errors").TryGetProperty("senha", out _));
        Assert.Equal("email_nao_confirmado",
            await (await golpista.PostAsJsonAsync("/auth/login", new { email, senha = Usuarios.SenhaPadrao })).Codigo(HttpStatusCode.Forbidden));

        // Com "Esqueci a senha" ela assume a conta, já confirmada, e o golpista fica de fora.
        (usuarioId, token) = await PedirNovaSenhaAsync(api, vitima, email);
        await (await vitima.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "senha-da-vitima-1" })).Json(HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.OK, (await vitima.PostAsJsonAsync("/auth/login", new { email, senha = "senha-da-vitima-1" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await golpista.PostAsJsonAsync("/auth/login", new { email, senha = Usuarios.SenhaPadrao })).StatusCode);
    }

    [Fact]
    public async Task Confirmar_o_email_devolve_o_email_e_pode_repetir()
    {
        var http = api.NovoCliente();
        var email = NovoEmail();
        await (await Usuarios.RegistrarAsync(http, "Teste", email)).Json(HttpStatusCode.Created);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(email).Last().Corpo);

        for (var i = 0; i < 2; i++)
        {
            var corpo = await (await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = Usuarios.SenhaPadrao })).Json(HttpStatusCode.OK);
            Assert.Equal(email, corpo.GetProperty("email").GetString());
        }
    }

    [Theory]
    [InlineData("Europe/Lisbon", "Europe/Lisbon")]
    [InlineData("Marte/Olympus", "America/Sao_Paulo")]
    [InlineData("", "America/Sao_Paulo")]
    public async Task Fuso_do_aparelho_e_guardado_e_o_desconhecido_vira_o_padrao(string fuso, string esperado)
    {
        var resposta = await Usuarios.RegistrarAsync(api.NovoCliente(), "Ana", NovoEmail(), fuso: fuso);

        Assert.Equal(esperado, (await resposta.Json(HttpStatusCode.Created)).GetProperty("fuso").GetString());
    }
}
