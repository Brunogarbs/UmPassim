using System.Globalization;

namespace UmPassim.Tests;

internal static class Valores
{
    /// <summary>Lê o decimal que o [InlineData] só aceita como texto.</summary>
    public static decimal Dec(string valor) => decimal.Parse(valor, CultureInfo.InvariantCulture);

    public static DateOnly Data(string valor) => DateOnly.ParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
