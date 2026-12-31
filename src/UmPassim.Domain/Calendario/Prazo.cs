using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Calendario;

public static class Prazo
{
    /// <summary>Ano do ciclo novo: em dezembro, já é o do ano seguinte.</summary>
    public static int AnoDoCicloNovo(DateOnly hoje) => hoje.Month == 12 ? hoje.Year + 1 : hoje.Year;

    /// <summary>Último dia do ano do ciclo.</summary>
    public static DateOnly Sugerido(int anoDoCiclo) => new(anoDoCiclo, 12, 31);

    /// <summary>
    /// Meses do início ao prazo, contando os dois. O início é o mês da criação ou o do ciclo, o que vier depois.
    /// </summary>
    public static int Meses(DateOnly criacao, DateOnly inicioDoCiclo, DateOnly prazo)
    {
        var inicio = criacao > inicioDoCiclo ? criacao : inicioDoCiclo;
        if (prazo < inicio)
            throw new RegraDeNegocioException("prazo_antes_do_inicio", "O prazo precisa ser depois do início da meta.");

        return MesesEntre(inicio, prazo) + 1;
    }

    /// <summary>Meses que ainda vão fechar depois do último fechamento. Zero quando o prazo já passou.</summary>
    public static int MesesRestantes(DateOnly ultimoFechamento, DateOnly prazo) =>
        Math.Max(0, MesesEntre(ultimoFechamento, prazo));

    private static int MesesEntre(DateOnly de, DateOnly ate) =>
        (ate.Year - de.Year) * 12 + ate.Month - de.Month;
}
