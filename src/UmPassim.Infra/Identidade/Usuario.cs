using Microsoft.AspNetCore.Identity;

namespace UmPassim.Infra.Identidade;

/// <summary>
/// Conta do usuário (ASP.NET Core Identity). Entra só pelo e-mail, que é único e confirmado por link. O <c>UserName</c>,
/// que o Identity exige, é o próprio Id e nunca aparece. O domínio referencia o usuário só pelo Id.
/// </summary>
public sealed class Usuario : IdentityUser<Guid>
{
    public const int TamanhoMaximoDoNome = 100;

    public string Nome { get; set; } = null!;

    /// <summary>Fuso IANA. Define que dia é hoje para a pessoa.</summary>
    public string Fuso { get; set; } = Fusos.Padrao;

    public DayOfWeek DiaDoCheckIn { get; set; } = DayOfWeek.Sunday;

    public Usuario()
    {
        Id = Guid.CreateVersion7();
        UserName = Id.ToString("N");
        SecurityStamp = Guid.NewGuid().ToString();
    }
}
