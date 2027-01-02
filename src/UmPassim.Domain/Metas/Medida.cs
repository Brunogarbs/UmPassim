namespace UmPassim.Domain.Metas;

/// <summary>O que um indicador acompanha.</summary>
public enum Medida
{
    Peso,
    Cintura,
    Quadril,
    Braco,
    Coxa,
    Peito,
    Livros,
    Aulas,
}

public static class Medidas
{
    public static bool EhDoCorpo(this Medida medida) => medida is not (Medida.Livros or Medida.Aulas);

    /// <summary>Quilos ou centímetros que uma pessoa pode ter.</summary>
    public static bool Aceita(decimal? valor) => valor is > 0 and <= 1000;

    public static string Unidade(this Medida medida) => medida switch
    {
        Medida.Peso => "kg",
        Medida.Livros => "livros",
        Medida.Aulas => "aulas",
        _ => "cm",
    };
}
