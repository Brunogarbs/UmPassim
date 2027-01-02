using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Api.Tests;

/// <summary>Uma pessoa que criou as metas em 01/01/2027: a primeira semana é a de 04/01, e janeiro fecha no dia 31.</summary>
[Collection(ColecaoApi.Nome)]
public sealed class SemanaTests : IDisposable
{
    private static readonly DateOnly Criacao = new(2027, 1, 1);
    private static readonly DateOnly PrimeiraSemana = new(2027, 1, 4);
    private static readonly DateOnly UltimaDeJaneiro = new(2027, 1, 25);
    private static readonly DateOnly FimDeJaneiro = new(2027, 1, 31);

    private readonly ApiFixture _api;
    private readonly FakeTimeProvider _relogio = new(MeioDia(Criacao));
    private readonly WebApplicationFactory<Program> _fabrica;

    public SemanaTests(ApiFixture api)
    {
        _api = api;
        _fabrica = api.ComRelogio(_relogio);
    }

    public void Dispose() => _fabrica.Dispose();

    private sealed record Pessoa(UsuarioDeTeste Quem, Guid Treino, Guid Idioma, Guid Reserva, Guid Peso)
    {
        public HttpClient Http => Quem.Http;
    }

    private static DateTimeOffset MeioDia(DateOnly dia) => new(dia, new(15, 0), TimeSpan.Zero);

    private void IrPara(DateOnly dia) => _relogio.SetUtcNow(MeioDia(dia));

    private static string Dia(DateOnly data) => data.ToString("yyyy-MM-dd");

    private static Task<HttpResponseMessage> MarcarAsync(HttpClient http, Guid meta, DateOnly dia, object? quantidade) =>
        http.PutAsJsonAsync($"/goals/{meta}/entries/{Dia(dia)}", new { quantidade });

    private static async Task<JsonElement> LerAsync(HttpClient http, string rota) => await (await http.GetAsync(rota)).Json(HttpStatusCode.OK);

    private static Task<JsonElement> JaneiroAsync(HttpClient http) => LerAsync(http, "/calendar/2027/1");

    private async Task<T> NoBancoAsync<T>(Func<UmPassimDbContext, Task<T>> acao)
    {
        using var escopo = _fabrica.Services.CreateScope();
        return await acao(escopo.ServiceProvider.GetRequiredService<UmPassimDbContext>());
    }

    private async Task<Pessoa> ComMetasAsync(bool mensais = true)
    {
        var quem = await Usuarios.CriarAsync(_api, cliente: _fabrica.CreateClient());
        await (await quem.Http.PostAsync("/cycles", null)).Json(HttpStatusCode.Created);
        const string prazo = "2027-12-31";
        var pessoa = new Pessoa(quem, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var metas = new List<object>
        {
            new { id = pessoa.Treino, area = "Corpo", titulo = "Academia", porque = "Ter energia", plano = new { area = "Corpo", subcategoria = "Treino", prazo, ritmoNormal = 2, ritmoMinimo = 1 } },
            new { id = pessoa.Idioma, area = "EstudoECrescimento", titulo = "Inglês", plano = new { area = "EstudoECrescimento", subcategoria = "Idioma", prazo, ritmoNormal = 3, ritmoMinimo = 1 } },
        };
        if (mensais)
        {
            metas.Add(new { id = pessoa.Reserva, area = "Financas", titulo = "Reserva", plano = new { area = "Financas", subcategoria = "JuntarDinheiro", prazo, valorDesejado = 40000 } });
            metas.Add(new { id = pessoa.Peso, area = "Corpo", titulo = "Peso", plano = new { area = "Corpo", subcategoria = "Peso", prazo, medidas = new[] { new { medida = "Peso", hoje = 82.5, desejado = 76 } } } });
        }
        await (await quem.Http.PostAsJsonAsync("/goals", new { metas })).Json(HttpStatusCode.Created);
        return pessoa;
    }

    private static object CheckIn(Pessoa p, DateOnly semana, decimal guardado = 2334, decimal? peso = null) => new
    {
        semana = Dia(semana),
        guardado = new[] { new { metaId = p.Reserva, valor = guardado } },
        medicoes = new[] { new { metaId = p.Peso, medida = "Peso", valor = peso } },
    };

    [Fact]
    public async Task Antes_da_primeira_semana_nada_se_marca_nem_se_fecha()
    {
        var p = await ComMetasAsync(mensais: false);

        Assert.Equal("dia_fora_do_plano", await (await MarcarAsync(p.Http, p.Treino, Criacao, 1)).Codigo(HttpStatusCode.UnprocessableEntity));
        IrPara(new(2027, 1, 3));
        var janeiro = await JaneiroAsync(p.Http);
        Assert.Equal(0, janeiro.GetProperty("paraFechar").GetArrayLength());
        Assert.Equal(0, janeiro.GetProperty("semanas")[0].GetProperty("metas").GetArrayLength());
        Assert.Equal("semana_sem_metas", await (await p.Http.PostAsJsonAsync("/check-ins", new { semana = "2026-12-28" })).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Marcar_o_dia_devolve_a_semana_com_o_pulo()
    {
        var p = await ComMetasAsync(mensais: false);
        IrPara(new(2027, 1, 13));
        var segunda = PrimeiraSemana;

        var semana = await (await MarcarAsync(p.Http, p.Treino, segunda, 1)).Json(HttpStatusCode.OK);
        Assert.Equal("Baixo", semana.GetProperty("pulo").GetString());
        await (await MarcarAsync(p.Http, p.Treino, segunda.AddDays(1), 1)).Json(HttpStatusCode.OK);
        semana = await (await MarcarAsync(p.Http, p.Idioma, segunda, 3)).Json(HttpStatusCode.OK);
        Assert.Equal("Alto", semana.GetProperty("pulo").GetString());

        // Zero apaga, e repetir o mesmo valor não soma.
        await (await MarcarAsync(p.Http, p.Idioma, segunda, 3)).Json(HttpStatusCode.OK);
        semana = await (await MarcarAsync(p.Http, p.Treino, segunda, 0)).Json(HttpStatusCode.OK);
        Assert.Equal([1, 3], semana.GetProperty("metas").EnumerateArray().Select(m => m.GetProperty("feito").GetInt32()));

        var registros = (await JaneiroAsync(p.Http)).GetProperty("registros").EnumerateArray();
        Assert.Contains(registros, r => r.GetProperty("metaId").GetGuid() == p.Idioma && r.GetProperty("quantidade").GetInt32() == 3);
        Assert.DoesNotContain(registros, r => r.GetProperty("metaId").GetGuid() == p.Treino && r.GetProperty("data").GetString() == Dia(segunda));
    }

    [Fact]
    public async Task Calendario_traz_as_semanas_inteiras_do_mes_e_o_pulo_so_das_que_ja_comecaram()
    {
        var p = await ComMetasAsync(mensais: false);
        IrPara(new(2027, 1, 13));

        var semanas = (await JaneiroAsync(p.Http)).GetProperty("semanas").EnumerateArray();

        Assert.Equal(
            [("2026-12-28", null), ("2027-01-04", "Nenhum"), ("2027-01-11", "Nenhum"), ("2027-01-18", null), ("2027-01-25", null)],
            semanas.Select(s => (s.GetProperty("inicio").GetString()!, s.GetProperty("pulo").GetString())));
        Assert.Equal(HttpStatusCode.BadRequest, (await p.Http.GetAsync("/calendar/2027/13")).StatusCode);
    }

    [Fact]
    public async Task Dia_futuro_e_quantidade_errada_sao_recusados()
    {
        var p = await ComMetasAsync();
        var hoje = new DateOnly(2027, 1, 13);
        IrPara(hoje);

        Assert.Equal("dia_futuro", await (await MarcarAsync(p.Http, p.Treino, hoje.AddDays(1), 1)).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("quantidade_invalida", await (await MarcarAsync(p.Http, p.Treino, hoje, 2)).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("meta_sem_registro", await (await MarcarAsync(p.Http, p.Peso, hoje, 80)).Codigo(HttpStatusCode.UnprocessableEntity));
        await (await MarcarAsync(p.Http, p.Treino, hoje, null)).Json(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Marcar_duas_vezes_ao_mesmo_tempo_nao_duplica()
    {
        var p = await ComMetasAsync();
        var hoje = new DateOnly(2027, 1, 13);
        IrPara(hoje);

        var respostas = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => MarcarAsync(p.Http, p.Treino, hoje, 1)));

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(1, await NoBancoAsync(banco => banco.Registros.CountAsync(r => r.MetaId == p.Treino)));
    }

    [Fact]
    public async Task Fechar_a_semana_guarda_os_motivos_e_o_plano_da_proxima()
    {
        var p = await ComMetasAsync(mensais: false);
        IrPara(new(2027, 1, 10));

        var antes = await LerAsync(p.Http, "/check-ins/2027-01-04");
        Assert.Equal(JsonValueKind.Null, antes.GetProperty("fechamento").ValueKind);
        Assert.Equal(JsonValueKind.Null, antes.GetProperty("mes").ValueKind);
        var proxima = antes.GetProperty("proximaSemana");
        Assert.Equal((300, 120), (proxima.GetProperty("minutosNormal").GetInt32(), proxima.GetProperty("minutosMinimo").GetInt32()));

        var corpo = new { semana = "2027-01-04", motivos = new[] { "Viagem" }, proximaSemana = "Minima" };
        var feito = await (await p.Http.PostAsJsonAsync("/check-ins", corpo)).Json(HttpStatusCode.OK);
        Assert.Equal("Nenhum", feito.GetProperty("pulo").GetString());
        Assert.Equal("Viagem", feito.GetProperty("fechamento").GetProperty("motivos")[0].GetString());

        var janeiro = await JaneiroAsync(p.Http);
        Assert.Equal(["Normal", "Normal", "Minima", "Normal", "Normal"], janeiro.GetProperty("semanas").EnumerateArray().Select(s => s.GetProperty("plano").GetString()));
        Assert.True(janeiro.GetProperty("paraFechar")[0].GetProperty("feito").GetBoolean());

        // Corrigir um dia da semana fechada ajusta o pulo, e refazer sem nada abaixo do mínimo dispensa os motivos.
        await (await MarcarAsync(p.Http, p.Treino, PrimeiraSemana, 1)).Json(HttpStatusCode.OK);
        await (await MarcarAsync(p.Http, p.Idioma, PrimeiraSemana, 1)).Json(HttpStatusCode.OK);
        var refeito = await (await p.Http.PostAsJsonAsync("/check-ins", corpo)).Json(HttpStatusCode.OK);
        Assert.Equal("Baixo", refeito.GetProperty("pulo").GetString());
        Assert.Equal(0, refeito.GetProperty("fechamento").GetProperty("motivos").GetArrayLength());
        Assert.Equal(1, await NoBancoAsync(banco => banco.CheckIns.CountAsync(c => c.UsuarioId == p.Quem.Id)));
    }

    [Fact]
    public async Task No_ultimo_domingo_o_check_in_fecha_o_mes()
    {
        var p = await ComMetasAsync();
        IrPara(FimDeJaneiro);
        for (var dia = PrimeiraSemana; dia < FimDeJaneiro; dia = dia.AddDays(7))
            await (await MarcarAsync(p.Http, p.Treino, dia, 1)).Json(HttpStatusCode.OK);

        // No domingo ainda dá para fechar a semana anterior; só a última fecha o mês.
        Assert.Equal([null, "2027-01-31"], (await JaneiroAsync(p.Http)).GetProperty("paraFechar").EnumerateArray().Select(s => s.GetProperty("mes").GetString()));
        var perguntas = await LerAsync(p.Http, "/check-ins/2027-01-25");
        var dinheiro = perguntas.GetProperty("dinheiro")[0];
        Assert.Equal((3334m, 2334m, JsonValueKind.Null), (dinheiro.GetProperty("normal").GetDecimal(), dinheiro.GetProperty("apertado").GetDecimal(), dinheiro.GetProperty("valor").ValueKind));
        Assert.Equal("Peso", perguntas.GetProperty("medidas")[0].GetProperty("medida").GetString());

        var feito = await (await p.Http.PostAsJsonAsync("/check-ins", CheckIn(p, UltimaDeJaneiro, peso: 80.5m))).Json(HttpStatusCode.OK);

        var conta = feito.GetProperty("dinheiro")[0].GetProperty("conta");
        Assert.Equal((37666m, 11, 3425m, 91m), (conta.GetProperty("falta").GetDecimal(), conta.GetProperty("mesesRestantes").GetInt32(), conta.GetProperty("parcela").GetDecimal(), conta.GetProperty("aMaisQueOPlano").GetDecimal()));
        Assert.Equal(-2, feito.GetProperty("medidas")[0].GetProperty("diferenca").GetDecimal());
        var academia = feito.GetProperty("metas")[0].GetProperty("noMes");
        Assert.Equal((4, 8), (academia.GetProperty("feito").GetInt32(), academia.GetProperty("normal").GetInt32()));
        Assert.Equal(4, feito.GetProperty("pulosDoMes").GetArrayLength());

        // Refazer corrige o valor e, em branco, tira a medida.
        feito = await (await p.Http.PostAsJsonAsync("/check-ins", CheckIn(p, UltimaDeJaneiro, guardado: 0))).Json(HttpStatusCode.OK);
        Assert.Equal(0, feito.GetProperty("dinheiro")[0].GetProperty("valor").GetDecimal());
        Assert.Equal(JsonValueKind.Null, feito.GetProperty("medidas")[0].GetProperty("valor").ValueKind);
    }

    [Fact]
    public async Task Sem_dizer_quanto_guardou_o_mes_nao_fecha()
    {
        var p = await ComMetasAsync();
        IrPara(FimDeJaneiro);

        var resposta = await (await p.Http.PostAsJsonAsync("/check-ins", new { semana = "2027-01-25" })).Json(HttpStatusCode.BadRequest);

        Assert.True(resposta.GetProperty("errors").TryGetProperty("guardado", out _));
        Assert.Equal(0, await NoBancoAsync(banco => banco.CheckIns.CountAsync(c => c.UsuarioId == p.Quem.Id)));
    }

    [Fact]
    public async Task Fora_da_janela_a_semana_ja_se_fechou_sozinha()
    {
        var p = await ComMetasAsync(mensais: false);

        IrPara(new(2027, 1, 9));
        Assert.Equal("fora_do_check_in", await (await p.Http.GetAsync("/check-ins/2027-01-04")).Codigo(HttpStatusCode.UnprocessableEntity));
        IrPara(new(2027, 1, 18));
        Assert.Equal("fora_do_check_in", await (await p.Http.PostAsJsonAsync("/check-ins", new { semana = "2027-01-04" })).Codigo(HttpStatusCode.UnprocessableEntity));
        await (await p.Http.PostAsJsonAsync("/check-ins", new { semana = "2027-01-12" })).Json(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Mes_que_passou_sem_valor_pode_ser_informado_depois()
    {
        var p = await ComMetasAsync();
        IrPara(new(2027, 2, 7));
        Assert.Equal(0, (await JaneiroAsync(p.Http)).GetProperty("mesesSemValor").GetArrayLength());
        IrPara(new(2027, 2, 8));
        Assert.Equal("2027-01-31", (await JaneiroAsync(p.Http)).GetProperty("mesesSemValor")[0].GetProperty("fechamento").GetString());

        var conta = await (await p.Http.PostAsJsonAsync($"/goals/{p.Reserva}/entries/2027-01-31/preview", new { quantidade = 1000 })).Json(HttpStatusCode.OK);
        Assert.Equal(39000, conta.GetProperty("falta").GetDecimal());
        // Zero fica gravado: a pessoa respondeu.
        Assert.Equal(HttpStatusCode.NoContent, (await MarcarAsync(p.Http, p.Reserva, FimDeJaneiro, 0)).StatusCode);

        Assert.Equal(0, (await JaneiroAsync(p.Http)).GetProperty("mesesSemValor").GetArrayLength());
        Assert.Equal(0, (await LerAsync(p.Http, $"/goals/{p.Reserva}/months"))[0].GetProperty("valor").GetDecimal());
        Assert.Equal(0, (await LerAsync(p.Http, $"/goals/{p.Treino}/months")).GetArrayLength());
    }

    [Fact]
    public async Task Registros_de_outra_pessoa_nao_existem()
    {
        var (dona, outra) = (await ComMetasAsync(), await ComMetasAsync());
        IrPara(FimDeJaneiro);
        await (await MarcarAsync(dona.Http, dona.Treino, FimDeJaneiro, 1)).Json(HttpStatusCode.OK);

        Assert.Equal("nao_encontrado", await (await MarcarAsync(outra.Http, dona.Treino, FimDeJaneiro, 0)).Codigo(HttpStatusCode.NotFound));
        Assert.Equal("nao_encontrado", await (await outra.Http.GetAsync($"/goals/{dona.Reserva}/months")).Codigo(HttpStatusCode.NotFound));
        Assert.Equal("nao_encontrado", await (await outra.Http.PostAsJsonAsync($"/goals/{dona.Reserva}/entries/2027-01-31/preview", new { quantidade = 1 })).Codigo(HttpStatusCode.NotFound));
        // O check-in ignora metas que não são da pessoa: falta o valor da meta dela.
        await (await outra.Http.PostAsJsonAsync("/check-ins", CheckIn(dona, UltimaDeJaneiro))).Json(HttpStatusCode.BadRequest);
        Assert.Equal(0, (await JaneiroAsync(outra.Http)).GetProperty("registros").GetArrayLength());
        Assert.Equal(1, (await JaneiroAsync(dona.Http)).GetProperty("registros").GetArrayLength());
    }

    [Fact]
    public async Task Excluir_a_conta_apaga_registros_e_check_ins()
    {
        var p = await ComMetasAsync();
        IrPara(FimDeJaneiro);
        await (await p.Http.PostAsJsonAsync("/check-ins", CheckIn(p, UltimaDeJaneiro, peso: 80))).Json(HttpStatusCode.OK);

        await (await p.Http.PostAsJsonAsync("/me/delete", new { senha = p.Quem.Senha })).Json(HttpStatusCode.NoContent);

        Assert.False(await NoBancoAsync(banco => banco.Registros.AnyAsync(r => r.UsuarioId == p.Quem.Id)));
        Assert.False(await NoBancoAsync(banco => banco.CheckIns.AnyAsync(c => c.UsuarioId == p.Quem.Id)));
    }

    [Theory]
    [InlineData("GET", "/calendar/2027/1")]
    [InlineData("GET", "/check-ins/2027-01-04")]
    [InlineData("POST", "/check-ins")]
    [InlineData("GET", "/goals/0192f0c1-2b6a-7c3d-8e4f-5a6b7c8d9e0f/months")]
    public async Task Exige_login(string metodo, string rota)
    {
        using var pedido = new HttpRequestMessage(new(metodo), rota) { Content = metodo == "GET" ? null : JsonContent.Create(new { }) };

        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.NovoCliente().SendAsync(pedido)).StatusCode);
    }
}
