using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UmPassim.Infra.Identidade;
using UmPassim.Infra.Persistencia;

namespace UmPassim.Infra.Tests;

[Collection(ColecaoPostgres.Nome)]
public class DependencyInjectionTests(PostgresFixture banco)
{
    private ServiceProvider CriarServicos()
    {
        var configuracao = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:UmPassim"] = banco.ConnectionString,
                ["Email:SomenteLog"] = "true",
            })
            .Build();

        return new ServiceCollection().AddLogging().AddInfra(configuracao).BuildServiceProvider();
    }

    [Fact]
    public async Task AddInfra_registra_o_contexto_e_o_identity()
    {
        await using var servicos = CriarServicos();
        await using var escopo = servicos.CreateAsyncScope();
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var email = $"maria{Guid.NewGuid():N}@exemplo.com";

        var criacao = await usuarios.CreateAsync(new Usuario { Nome = "Maria", Email = email }, "senhaForte123");

        Assert.True(criacao.Succeeded, string.Join("; ", criacao.Errors.Select(e => e.Description)));
        var salvo = await usuarios.FindByEmailAsync(email);
        Assert.NotNull(salvo);
        Assert.Equal("Maria", salvo.Nome);
        Assert.NotNull(escopo.ServiceProvider.GetRequiredService<UmPassimDbContext>());
    }

    [Fact]
    public async Task Identity_recusa_email_repetido()
    {
        await using var servicos = CriarServicos();
        await using var escopo = servicos.CreateAsyncScope();
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var existente = await banco.CriarUsuarioAsync();

        var criacao = await usuarios.CreateAsync(
            new Usuario { Nome = "Outro", Email = existente.Email }, "senhaForte123");

        Assert.False(criacao.Succeeded);
        Assert.Contains(criacao.Errors, e => e.Code == "DuplicateEmail");
    }

    [Fact]
    public void AddInfra_sem_connection_string_falha_com_mensagem_clara()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfra(new ConfigurationBuilder().Build()));

        Assert.Contains("ConnectionStrings:UmPassim", ex.Message);
    }
}
