using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using UmPassim.Api.Comum;
using UmPassim.Infra.Email;
using UmPassim.Infra.Identidade;

namespace UmPassim.Api.Autenticacao;

/// <summary>E-mails de confirmação e de redefinição de senha, com links para o front.</summary>
public sealed class EmailsDeConta(
    UserManager<Usuario> usuarios, IEnviadorDeEmail enviador, IntervaloEntreEmails intervalo,
    IOptions<OpcoesDoApp> app, IOptions<DataProtectionTokenProviderOptions> tokens)
{
    public async Task EnviarConfirmacaoAsync(Usuario usuario, CancellationToken ct)
    {
        if (!intervalo.Reservar(usuario.Id, "confirmacao"))
            return;

        var link = Link("confirmar-email", usuario, await usuarios.GenerateEmailConfirmationTokenAsync(usuario));
        await enviador.EnviarAsync(Montar(
            usuario,
            assunto: "Confirme seu e-mail no UmPassim",
            titulo: "Falta só confirmar seu e-mail",
            pedido: "Para ativar sua conta e montar suas metas, confirme seu e-mail.",
            botao: "Confirmar meu e-mail",
            link,
            ressalva: "Se você não criou esta conta, ignore este e-mail."), ct);
    }

    public async Task EnviarRedefinicaoDeSenhaAsync(Usuario usuario, CancellationToken ct)
    {
        if (!intervalo.Reservar(usuario.Id, "senha"))
            return;

        var link = Link("redefinir-senha", usuario, await usuarios.GeneratePasswordResetTokenAsync(usuario));
        await enviador.EnviarAsync(Montar(
            usuario,
            assunto: "Redefinição de senha do UmPassim",
            titulo: "Vamos criar uma nova senha",
            pedido: "Recebemos um pedido para trocar a senha da sua conta.",
            botao: "Criar nova senha",
            link,
            ressalva: "Se você não pediu isso, ignore este e-mail; sua senha continua a mesma."), ct);
    }

    private string Link(string pagina, Usuario usuario, string token) =>
        $"{app.Value.UrlDoFront.TrimEnd('/')}/{pagina}?usuarioId={usuario.Id}&token={Codificar(token)}";

    private MensagemDeEmail Montar(Usuario usuario, string assunto, string titulo, string pedido, string botao, string link, string ressalva) =>
        new ModeloDeEmail(usuario.Email!, usuario.Nome, assunto, titulo, pedido, botao, link,
            $"O link vale por {tokens.Value.TokenLifespan.TotalHours:0} horas.", ressalva).Montar();

    /// <summary>Tokens do Identity têm caracteres que não podem ir crus numa URL.</summary>
    public static string Codificar(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    public static string? Decodificar(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
