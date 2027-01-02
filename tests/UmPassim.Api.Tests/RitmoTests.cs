using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;

namespace UmPassim.Api.Tests;

/// <summary>A pessoa da tela aprovada: começou em 04/01/2027 e chega ao fim de março com o inglês e o dinheiro atrasados.</summary>
[Collection(ColecaoApi.Nome)]
public sealed class RitmoTests : IDisposable
{
    private static readonly DateOnly Segunda = new(2027, 1, 4);
    private static readonly DateOnly Marco = new(2027, 3, 28);

    private readonly ApiFixture _api;
    private readonly FakeTimeProvider _relogio = new(MeioDia(new(2027, 1, 1)));
    private readonly WebApplicationFactory<Program> _fabrica;

    public RitmoTests(ApiFixture api)
    {
        _api = api;
        _fabrica = api.ComRelogio(_relogio);
    }

    public void Dispose() => _fabrica.Dispose();

    private sealed record Pessoa(HttpClient Http, Guid Treino, Guid Idioma, Guid Reserva, Guid Peso);

    private static DateTimeOffset MeioDia(DateOnly dia) => new(dia, new(15, 0), TimeSpan.Zero);

    private void IrPara(DateOnly dia) => _relogio.AdjustTime(MeioDia(dia));

    private static async Task<JsonElement> LerAsync(HttpClient http, string rota) => await (await http.GetAsync(rota)).Json(HttpStatusCode.OK);

    private static Task<HttpResponseMessage> ProporAsync(HttpClient http, Guid meta, object? cabe = null) =>
        http.PostAsJsonAsync($"/goals/{meta}/replan/preview", new { cabe });

    private static Task<HttpResponseMessage> EscolherAsync(HttpClient http, Guid meta, string saida, object? cabe = null, int versao = 1) =>
        http.PostAsJsonAsync($"/goals/{meta}/plans", new { versao, saida, cabe });

    private static async Task MarcarAsync(HttpClient http, Guid meta, DateOnly dia, decimal quantidade) =>
        Assert.True((await http.PutAsJsonAsync($"/goals/{meta}/entries/{dia:yyyy-MM-dd}", new { quantidade })).IsSuccessStatusCode);

    private static JsonElement Meta(JsonElement lista, Guid id) => lista.GetProperty("metas").EnumerateArray().Single(m => m.GetProperty("id").GetGuid() == id);

    private static IEnumerable<string?> Tipos(JsonElement proposta) => proposta.GetProperty("saidas").EnumerateArray().Select(s => s.GetProperty("tipo").GetString());

    /// <summary>Doze semanas com 4 treinos e inglês em sete delas; 2.000 guardados por mês. Termina no domingo 28/03, com o check-in feito.</summary>
    private async Task<Pessoa> EmMarcoAsync(bool comCheckIn = true)
    {
        IrPara(new(2027, 1, 1));
        var quem = await Usuarios.CriarAsync(_api, cliente: _fabrica.CreateClient());
        await (await quem.Http.PostAsync("/cycles", null)).Json(HttpStatusCode.Created);
        const string prazo = "2027-12-31";
        var p = new Pessoa(quem.Http, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var metas = new object[]
        {
            new { id = p.Treino, area = "Corpo", titulo = "Academia", plano = new { area = "Corpo", subcategoria = "Treino", prazo, ritmoNormal = 2, ritmoMinimo = 1 } },
            new { id = p.Idioma, area = "EstudoECrescimento", titulo = "Inglês", plano = new { area = "EstudoECrescimento", subcategoria = "Idioma", prazo, ritmoNormal = 3, ritmoMinimo = 1 } },
            new { id = p.Reserva, area = "Financas", titulo = "Reserva", plano = new { area = "Financas", subcategoria = "JuntarDinheiro", prazo, valorDesejado = 40000 } },
            new { id = p.Peso, area = "Corpo", titulo = "Peso", plano = new { area = "Corpo", subcategoria = "Peso", prazo, medidas = new[] { new { medida = "Peso", hoje = 82.5, desejado = 76 } } } },
        };
        await (await p.Http.PostAsJsonAsync("/goals", new { metas })).Json(HttpStatusCode.Created);

        IrPara(Marco);
        for (var semana = 0; semana < 12; semana++)
        {
            var inicio = Segunda.AddDays(7 * semana);
            await MarcarAsync(p.Http, p.Treino, inicio, 1);
            await MarcarAsync(p.Http, p.Treino, inicio.AddDays(2), 1);
            if (semana < 7)
                await MarcarAsync(p.Http, p.Idioma, inicio, 2);
        }
        foreach (var mes in new DateOnly[] { new(2027, 1, 31), new(2027, 2, 28), Marco })
            await MarcarAsync(p.Http, p.Reserva, mes, 2000);
        if (comCheckIn)
            foreach (var semana in new[] { "2027-03-15", "2027-03-22" })
                await (await p.Http.PostAsJsonAsync("/check-ins", new { semana, guardado = new[] { new { metaId = p.Reserva, valor = 2000 } }, medicoes = new[] { new { metaId = p.Peso, medida = "Peso", valor = 80 } } })).Json(HttpStatusCode.OK);
        return p;
    }

    [Fact]
    public async Task Ritmo_mostra_as_situacoes_a_sequencia_e_a_distancia_do_peso()
    {
        var p = await EmMarcoAsync();

        var ritmo = await LerAsync(p.Http, "/pace");

        Assert.Equal((12, 12), (ritmo.GetProperty("sequencia").GetInt32(), ritmo.GetProperty("pulos").GetArrayLength()));
        Assert.Equal(("NoRitmo", 24m), (Meta(ritmo, p.Treino).GetProperty("situacao").GetString(), Meta(ritmo, p.Treino).GetProperty("realizado").GetDecimal()));
        var ingles = Meta(ritmo, p.Idioma);
        Assert.Equal(("Rever", 14m, 36m, true), (ingles.GetProperty("situacao").GetString(), ingles.GetProperty("realizado").GetDecimal(), ingles.GetProperty("esperado").GetDecimal(), ingles.GetProperty("pedeRevisao").GetBoolean()));
        Assert.Equal(("Rever", 10002m), (Meta(ritmo, p.Reserva).GetProperty("situacao").GetString(), Meta(ritmo, p.Reserva).GetProperty("esperado").GetDecimal()));
        var peso = Meta(ritmo, p.Peso);
        Assert.Equal((JsonValueKind.Null, 4m), (peso.GetProperty("situacao").ValueKind, peso.GetProperty("medidas")[0].GetProperty("distancia").GetDecimal()));
    }

    [Fact]
    public async Task Semana_ainda_aberta_nao_conta_na_sequencia()
    {
        var p = await EmMarcoAsync(comCheckIn: false);

        Assert.Equal(10, (await LerAsync(p.Http, "/pace")).GetProperty("sequencia").GetInt32());
        IrPara(new(2027, 4, 5));
        Assert.Equal(12, (await LerAsync(p.Http, "/pace")).GetProperty("sequencia").GetInt32());
    }

    [Fact]
    public async Task Dinheiro_escolhe_chegar_mais_tarde_e_o_plano_antigo_fica()
    {
        var p = await EmMarcoAsync();

        var proposta = await (await ProporAsync(p.Http, p.Reserva)).Json(HttpStatusCode.OK);
        Assert.Equal((2000m, 34000m, "2027-04-01"), (proposta.GetProperty("cabe").GetDecimal(), proposta.GetProperty("falta").GetDecimal(), proposta.GetProperty("inicio").GetString()));
        Assert.Equal(["ChegarMaisTarde", "DiminuirValor", "ManterValorEData"], Tipos(proposta));
        Assert.Equal(1778, proposta.GetProperty("saidas")[2].GetProperty("acimaDoQueCabe").GetDecimal());
        Assert.Equal(["ManterValorEData"], Tipos(await (await ProporAsync(p.Http, p.Reserva, 3800)).Json(HttpStatusCode.OK)));
        Assert.Equal("saida_indisponivel", await (await EscolherAsync(p.Http, p.Reserva, "DiminuirValor", 3800)).Codigo(HttpStatusCode.UnprocessableEntity));

        var meta = await (await EscolherAsync(p.Http, p.Reserva, "ChegarMaisTarde", 2000)).Json(HttpStatusCode.OK);

        var plano = meta.GetProperty("plano");
        Assert.Equal(("2028-08-31", 2000m, 2, "ChegarMaisTarde"), (plano.GetProperty("prazo").GetString(), plano.GetProperty("parcela").GetDecimal(), plano.GetProperty("versao").GetInt32(), plano.GetProperty("motivo").GetString()));
        Assert.Equal(3334, meta.GetProperty("planosAnteriores")[0].GetProperty("parcela").GetDecimal());
        Assert.Equal("Comecando", Meta(await LerAsync(p.Http, "/pace"), p.Reserva).GetProperty("situacao").GetString());
        Assert.Equal(3, (await LerAsync(p.Http, $"/goals/{p.Reserva}/months")).GetArrayLength());
        // Repetir o pedido com o plano que já mudou não cria outro.
        Assert.Equal("plano_mudou", await (await EscolherAsync(p.Http, p.Reserva, "ChegarMaisTarde", 2000)).Codigo(HttpStatusCode.Conflict));

        // Em abril, o check-in sugere a parcela nova.
        IrPara(new(2027, 4, 25));
        Assert.Equal(2000, (await LerAsync(p.Http, "/check-ins/2027-04-19")).GetProperty("dinheiro")[0].GetProperty("normal").GetDecimal());
    }

    [Fact]
    public async Task Semana_mais_leve_vale_a_partir_de_segunda()
    {
        var p = await EmMarcoAsync();

        var proposta = await (await ProporAsync(p.Http, p.Idioma)).Json(HttpStatusCode.OK);
        Assert.Equal((1m, "2027-03-29"), (proposta.GetProperty("cabe").GetDecimal(), proposta.GetProperty("inicio").GetString()));
        Assert.Equal(["SemanaMaisLeve", "ManterPlano", "GuardarNoRadar"], Tipos(proposta));
        await (await ProporAsync(p.Http, p.Idioma, 1.5)).Json(HttpStatusCode.BadRequest);
        await (await ProporAsync(p.Http, p.Idioma, 0)).Json(HttpStatusCode.BadRequest);

        await (await EscolherAsync(p.Http, p.Idioma, "SemanaMaisLeve", 1)).Json(HttpStatusCode.OK);

        var semanas = (await LerAsync(p.Http, "/calendar/2027/3")).GetProperty("semanas").EnumerateArray().ToList();
        Assert.Equal([3, 1], semanas.TakeLast(2).Select(s => Meta(s, p.Idioma).GetProperty("normal").GetInt32()));
        Assert.Equal(12, (await LerAsync(p.Http, "/pace")).GetProperty("sequencia").GetInt32());
    }

    [Fact]
    public async Task Guardar_no_Radar_libera_a_vaga_sem_apagar_o_que_foi_feito()
    {
        var p = await EmMarcoAsync();

        await (await EscolherAsync(p.Http, p.Idioma, "GuardarNoRadar")).Json(HttpStatusCode.OK);

        var metas = await LerAsync(p.Http, "/goals");
        Assert.Equal((2, "Radar", "2027-01-04"), (metas.GetProperty("vagas").GetInt32(), Meta(metas, p.Idioma).GetProperty("situacao").GetString(), Meta(metas, p.Idioma).GetProperty("comecouEm").GetString()));
        Assert.DoesNotContain((await LerAsync(p.Http, "/pace")).GetProperty("metas").EnumerateArray(), m => m.GetProperty("id").GetGuid() == p.Idioma);
        var janeiro = await LerAsync(p.Http, "/calendar/2027/1");
        Assert.Equal(4, janeiro.GetProperty("registros").EnumerateArray().Count(r => r.GetProperty("metaId").GetGuid() == p.Idioma));
        var ultima = (await LerAsync(p.Http, "/calendar/2027/3")).GetProperty("semanas").EnumerateArray().Last();
        Assert.Equal([p.Treino], ultima.GetProperty("metas").EnumerateArray().Select(m => m.GetProperty("id").GetGuid()));
        Assert.Equal("meta_sem_replanejamento", await (await ProporAsync(p.Http, p.Idioma)).Codigo(HttpStatusCode.UnprocessableEntity));

        IrPara(new(2027, 5, 5));
        var plano = new { area = "EstudoECrescimento", subcategoria = "Idioma", prazo = "2027-12-31", ritmoNormal = 2, ritmoMinimo = 1 };
        var voltou = await (await p.Http.PostAsJsonAsync($"/goals/{p.Idioma}/activate", plano)).Json(HttpStatusCode.OK);
        Assert.Equal((2, "2027-05-10"), (voltou.GetProperty("plano").GetProperty("versao").GetInt32(), voltou.GetProperty("plano").GetProperty("vigenteDesde").GetString()));
    }

    [Fact]
    public async Task Sem_o_valor_do_mes_a_pessoa_conta_antes_de_replanejar()
    {
        var p = await EmMarcoAsync();
        IrPara(new(2027, 5, 10));

        Assert.Equal("mes_sem_valor", await (await ProporAsync(p.Http, p.Reserva, 2000)).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("2027-04-25", Meta(await LerAsync(p.Http, "/pace"), p.Reserva).GetProperty("mesSemValor").GetString());
        Assert.Equal("meta_sem_replanejamento", await (await ProporAsync(p.Http, p.Peso)).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Meta_de_outra_pessoa_nao_existe_para_replanejar()
    {
        var (dona, outra) = (await EmMarcoAsync(comCheckIn: false), await EmMarcoAsync(comCheckIn: false));

        Assert.Equal("nao_encontrado", await (await ProporAsync(outra.Http, dona.Reserva, 2000)).Codigo(HttpStatusCode.NotFound));
        Assert.Equal("nao_encontrado", await (await EscolherAsync(outra.Http, dona.Idioma, "GuardarNoRadar")).Codigo(HttpStatusCode.NotFound));
        Assert.DoesNotContain((await LerAsync(outra.Http, "/pace")).GetProperty("metas").EnumerateArray(), m => m.GetProperty("id").GetGuid() == dona.Idioma);
        Assert.Equal("Ativa", Meta(await LerAsync(dona.Http, "/goals"), dona.Idioma).GetProperty("situacao").GetString());
    }

    [Theory]
    [InlineData("GET", "/pace")]
    [InlineData("POST", "/goals/0192f0c1-2b6a-7c3d-8e4f-5a6b7c8d9e0f/replan/preview")]
    [InlineData("POST", "/goals/0192f0c1-2b6a-7c3d-8e4f-5a6b7c8d9e0f/plans")]
    public async Task Exige_login(string metodo, string rota)
    {
        using var pedido = new HttpRequestMessage(new(metodo), rota) { Content = metodo == "GET" ? null : JsonContent.Create(new { }) };

        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.NovoCliente().SendAsync(pedido)).StatusCode);
    }
}
