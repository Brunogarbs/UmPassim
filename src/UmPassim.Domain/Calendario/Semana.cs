namespace UmPassim.Domain.Calendario;

/// <summary>Semana de segunda a domingo.</summary>
public readonly record struct Semana
{
    private Semana(DateOnly inicio) => Inicio = inicio;

    public DateOnly Inicio { get; }

    public DateOnly Fim => Inicio.AddDays(6);

    public static Semana De(DateOnly data) => new(data.AddDays(-(((int)data.DayOfWeek + 6) % 7)));

    /// <summary>
    /// Primeira semana de uma meta: a da segunda-feira depois da criação, nunca antes do início do ciclo.
    /// Quem cria numa segunda começa na segunda seguinte.
    /// </summary>
    public static Semana Primeira(DateOnly criacao, DateOnly inicioDoCiclo)
    {
        var depoisDaCriacao = De(criacao).Inicio.AddDays(7);
        var semanaDoCiclo = De(inicioDoCiclo).Inicio;
        var noCiclo = semanaDoCiclo < inicioDoCiclo ? semanaDoCiclo.AddDays(7) : semanaDoCiclo;

        return new(depoisDaCriacao > noCiclo ? depoisDaCriacao : noCiclo);
    }
}
