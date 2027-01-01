namespace UmPassim.Infra.Identidade;

public static class Fusos
{
    public const string Padrao = "America/Sao_Paulo";
    public const int TamanhoMaximo = 64;

    /// <summary>
    /// O fuso informado pelo aparelho, ou o padrão se ele não vier ou não for conhecido: a pessoa não escolheu esse
    /// valor, então ele nunca impede o cadastro.
    /// </summary>
    public static string OuPadrao(string? fuso) =>
        fuso is { Length: > 0 and <= TamanhoMaximo } && TimeZoneInfo.TryFindSystemTimeZoneById(fuso, out var achado) && achado.HasIanaId
            ? fuso
            : Padrao;
}
