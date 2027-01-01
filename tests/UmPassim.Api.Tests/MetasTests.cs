using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class MetasTests(ApiFixture api)
{
    // O relógio dos testes de ponta a ponta começa no agora real, então o prazo é sempre relativo a ele.
    private string Prazo => DateOnly.FromDateTime(api.Relogio.GetUtcNow().DateTime).AddYears(1).ToString("yyyy-MM-dd");

    private object Treino(int normal = 4, int minimo = 3) =>
        new { area = "Corpo", subcategoria = "Treino", prazo = Prazo, ritmoNormal = normal, ritmoMinimo = minimo };

    private object Nova(string titulo = "Academia", object? plano = null, Guid? id = null) =>
        new { id = id ?? Guid.NewGuid(), area = "Corpo", titulo, porque = "Ter energia", plano };

    private static Task<HttpResponseMessage> CriarAsync(UsuarioDeTeste quem, params object[] metas) =>
        quem.Http.PostAsJsonAsync("/goals", new { metas });

    private async Task<UsuarioDeTeste> ComCicloAsync()
    {
        var usuario = await Usuarios.CriarAsync(api);
        await (await usuario.Http.PostAsync("/cycles", null)).Json(HttpStatusCode.Created);
        return usuario;
    }

    private static async Task<JsonElement> ListarAsync(UsuarioDeTeste quem) => await (await quem.Http.GetAsync("/goals")).Json(HttpStatusCode.OK);

    private static string? Texto(JsonElement json, string campo) => json.GetProperty(campo).GetString();

    [Fact]
    public async Task Ciclo_se_repete_sem_duplicar()
    {
        var usuario = await Usuarios.CriarAsync(api);
        Assert.False((await ListarAsync(usuario)).GetProperty("ciclo").GetProperty("iniciado").GetBoolean());

        var primeiro = await (await usuario.Http.PostAsync("/cycles", null)).Json(HttpStatusCode.Created);
        var segundo = await (await usuario.Http.PostAsync("/cycles", null)).Json(HttpStatusCode.OK);

        Assert.Equal(Texto(primeiro, "inicio"), Texto(segundo, "inicio"));
        Assert.True((await ListarAsync(usuario)).GetProperty("ciclo").GetProperty("iniciado").GetBoolean());
    }

    [Fact]
    public async Task Cria_metas_ativas_e_do_radar_de_uma_vez()
    {
        var usuario = await ComCicloAsync();
        var dinheiro = new { area = "Financas", subcategoria = "JuntarDinheiro", prazo = Prazo, valorDesejado = 1000, percentualApertado = 60 };
        var peso = new { area = "Corpo", subcategoria = "Peso", prazo = Prazo, medidas = new[] { new { medida = "Peso", hoje = 80.5, desejado = 75 } } };

        await (await CriarAsync(usuario, Nova(plano: Treino()), Nova("Reserva", dinheiro), Nova("Peso", peso), Nova("Nadar"))).Json(HttpStatusCode.Created);

        var lista = await ListarAsync(usuario);
        Assert.Equal(2, lista.GetProperty("vagas").GetInt32());
        var metas = lista.GetProperty("metas").EnumerateArray().ToDictionary(m => Texto(m, "titulo")!);
        Assert.Equal(4, metas.Count);
        Assert.Equal(("Ativa", "Radar"), (Texto(metas["Academia"], "situacao"), Texto(metas["Nadar"], "situacao")));
        Assert.Equal("Treino", Texto(metas["Academia"].GetProperty("plano"), "unidade"));
        Assert.Equal(JsonValueKind.Null, metas["Nadar"].GetProperty("plano").ValueKind);
        // A área do plano vale sobre a escolhida na lista.
        Assert.Equal("Financas", Texto(metas["Reserva"], "area"));
        Assert.True(metas["Reserva"].GetProperty("plano").GetProperty("parcela").GetDecimal() > metas["Reserva"].GetProperty("plano").GetProperty("parcelaApertada").GetDecimal());
        Assert.Equal(80.5m, metas["Peso"].GetProperty("indicadores")[0].GetProperty("valorInicial").GetDecimal());
    }

    [Fact]
    public async Task Repetir_o_pedido_nao_duplica()
    {
        var usuario = await ComCicloAsync();
        object[] metas = [Nova(plano: Treino()), Nova("Nadar")];

        await (await CriarAsync(usuario, metas)).Json(HttpStatusCode.Created);
        await (await CriarAsync(usuario, metas)).Json(HttpStatusCode.OK);

        Assert.Equal(2, (await ListarAsync(usuario)).GetProperty("metas").GetArrayLength());
    }

    [Fact]
    public async Task Sexta_meta_ativa_e_recusada_e_nada_entra()
    {
        var usuario = await ComCicloAsync();

        var resposta = await CriarAsync(usuario, [.. Enumerable.Range(1, 6).Select(i => Nova($"Meta {i}", Treino()))]);

        Assert.Equal("limite_de_metas", await resposta.Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal(0, (await ListarAsync(usuario)).GetProperty("metas").GetArrayLength());
    }

    [Fact]
    public async Task Pedidos_ao_mesmo_tempo_nao_passam_do_limite()
    {
        var usuario = await ComCicloAsync();

        var respostas = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => CriarAsync(usuario, Nova($"Meta {i}", Treino()))));

        Assert.Equal(5, respostas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(0, (await ListarAsync(usuario)).GetProperty("vagas").GetInt32());
    }

    [Fact]
    public async Task Sem_ciclo_nao_cria()
    {
        var usuario = await Usuarios.CriarAsync(api);

        Assert.Equal("sem_ciclo", await (await CriarAsync(usuario, Nova())).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Erro_aponta_a_meta_e_o_campo()
    {
        var usuario = await ComCicloAsync();

        var regra = await (await CriarAsync(usuario, Nova(), Nova(plano: Treino(2, 3)))).Json(HttpStatusCode.BadRequest);
        Assert.True(regra.GetProperty("errors").TryGetProperty("metas[1].ritmoMinimo", out _));

        var formato = await (await CriarAsync(usuario, Nova(new string('a', 81)))).Json(HttpStatusCode.BadRequest);
        Assert.True(formato.GetProperty("errors").TryGetProperty("metas[0].titulo", out _));
    }

    [Theory]
    [InlineData("""{"metas":null}""")]
    [InlineData("""{"metas":[]}""")]
    [InlineData("""{"metas":[null]}""")]
    [InlineData("""{"metas":[{"area":"Jardim","titulo":"x"}]}""")]
    [InlineData("""{"metas":[{"area":3,"titulo":"x"}]}""")]
    [InlineData("""{"metas":[{"area":"Casa, Lazer","titulo":"x"}]}""")]
    [InlineData("""{"metas":[{"id":"0197a000-0000-7000-8000-000000000001","area":"Corpo","titulo":"x","plano":{"area":"Corpo","subcategoria":"Medidas","medidas":[null]}}]}""")]
    public async Task Pedido_malformado_responde_400(string corpo)
    {
        var usuario = await ComCicloAsync();

        var resposta = await usuario.Http.PostAsync("/goals", new StringContent(corpo, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Previa_soma_as_horas_com_as_metas_que_ja_existem()
    {
        var usuario = await ComCicloAsync();
        await CriarAsync(usuario, Nova(plano: Treino()));

        var previa = await (await usuario.Http.PostAsJsonAsync("/goals/preview", new { metas = new[] { Treino(2, 1), new { area = "Corpo" } } })).Json(HttpStatusCode.OK);

        Assert.Equal((360, 240), (previa.GetProperty("minutosNormal").GetInt32(), previa.GetProperty("minutosMinimo").GetInt32()));
        Assert.Equal("subcategoria", Texto(previa.GetProperty("metas")[1].GetProperty("pendencias")[0], "campo"));
    }

    [Fact]
    public async Task Corrige_os_textos()
    {
        var usuario = await ComCicloAsync();
        var id = (await (await CriarAsync(usuario, Nova(plano: Treino()))).Json(HttpStatusCode.Created))[0].Id();

        var corrigida = await (await usuario.Http.PutAsJsonAsync($"/goals/{id}", new { titulo = "Musculação", porque = "" })).Json(HttpStatusCode.OK);

        Assert.Equal("Musculação", Texto(corrigida, "titulo"));
        Assert.Null(Texto(corrigida, "porque"));
        Assert.Equal(4, corrigida.GetProperty("plano").GetProperty("ritmoNormal").GetInt32());
    }

    [Fact]
    public async Task Ativa_uma_meta_do_radar_quando_ha_vaga()
    {
        var usuario = await ComCicloAsync();
        var id = (await (await CriarAsync(usuario, Nova("Nadar"))).Json(HttpStatusCode.Created))[0].Id();

        var semPlano = await (await usuario.Http.PostAsJsonAsync($"/goals/{id}/activate", new { area = "Corpo" })).Json(HttpStatusCode.BadRequest);
        Assert.True(semPlano.GetProperty("errors").TryGetProperty("subcategoria", out _));

        var ativa = await (await usuario.Http.PostAsJsonAsync($"/goals/{id}/activate", Treino())).Json(HttpStatusCode.OK);
        Assert.Equal("Ativa", Texto(ativa, "situacao"));
        Assert.Equal("meta_fora_do_radar", await (await usuario.Http.PostAsJsonAsync($"/goals/{id}/activate", Treino())).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Com_cinco_ativas_o_radar_espera()
    {
        var usuario = await ComCicloAsync();
        var id = Guid.NewGuid();
        await (await CriarAsync(usuario, [Nova("Nadar", id: id), .. Enumerable.Range(1, 5).Select(i => Nova($"Meta {i}", Treino()))])).Json(HttpStatusCode.Created);

        Assert.Equal("limite_de_metas", await (await usuario.Http.PostAsJsonAsync($"/goals/{id}/activate", Treino())).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Meta_de_outra_pessoa_nao_existe()
    {
        var dona = await ComCicloAsync();
        var id = (await (await CriarAsync(dona, Nova("Nadar"))).Json(HttpStatusCode.Created))[0].Id();
        var outra = await ComCicloAsync();

        Assert.Equal("nao_encontrado", await (await outra.Http.PutAsJsonAsync($"/goals/{id}", new { titulo = "Minha" })).Codigo(HttpStatusCode.NotFound));
        Assert.Equal("nao_encontrado", await (await outra.Http.PostAsJsonAsync($"/goals/{id}/activate", Treino())).Codigo(HttpStatusCode.NotFound));
        Assert.Equal("conflito", await (await CriarAsync(outra, Nova(id: id))).Codigo(HttpStatusCode.Conflict));
        Assert.Equal(0, (await ListarAsync(outra)).GetProperty("metas").GetArrayLength());
        Assert.Equal("Nadar", Texto((await ListarAsync(dona)).GetProperty("metas")[0], "titulo"));
    }

    [Theory]
    [InlineData("GET", "/goals")]
    [InlineData("POST", "/goals")]
    [InlineData("POST", "/goals/preview")]
    [InlineData("POST", "/cycles")]
    public async Task Exige_login(string metodo, string rota)
    {
        using var pedido = new HttpRequestMessage(new(metodo), rota) { Content = metodo == "GET" ? null : JsonContent.Create(new { }) };

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.NovoCliente().SendAsync(pedido)).StatusCode);
    }

    [Fact]
    public async Task Excluir_a_conta_apaga_as_metas()
    {
        var usuario = await ComCicloAsync();
        await (await CriarAsync(usuario, Nova(plano: Treino()))).Json(HttpStatusCode.Created);

        await (await usuario.Http.PostAsJsonAsync("/me/delete", new { senha = usuario.Senha })).Json(HttpStatusCode.NoContent);

        using var escopo = api.Fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<UmPassimDbContext>();
        Assert.False(await banco.Metas.AnyAsync(m => m.UsuarioId == usuario.Id));
        Assert.False(await banco.Ciclos.AnyAsync(c => c.UsuarioId == usuario.Id));
    }
}
