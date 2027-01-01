using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace UmPassim.Api.Autenticacao;

/// <summary>Seção "Jwt" da configuração. A chave nunca vai para o repositório fora do appsettings.Development.json.</summary>
public sealed class OpcoesJwt
{
    public const string Secao = "Jwt";
    public const int TamanhoMinimoDaChaveEmBytes = 32;

    public string Emissor { get; set; } = "umpassim";
    public string Audiencia { get; set; } = "umpassim";

    /// <summary>Segredo HMAC-SHA256, com pelo menos 32 bytes. Em produção: variável de ambiente Jwt__Chave.</summary>
    public string Chave { get; set; } = "";

    /// <summary>Validade do token. Longa porque ainda não há refresh token.</summary>
    public int ExpiracaoEmMinutos { get; set; } = 60 * 24 * 7;

    public SymmetricSecurityKey ChaveDeAssinatura() => new(Encoding.UTF8.GetBytes(Chave));
}
