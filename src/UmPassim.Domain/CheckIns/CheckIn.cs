using UmPassim.Domain.Calendario;
using UmPassim.Domain.Comum;

namespace UmPassim.Domain.CheckIns;

/// <summary>O fechamento de uma semana, um por pessoa por semana.</summary>
public sealed class CheckIn : Entidade
{
    private CheckIn() { }

    public CheckIn(Guid usuarioId, Semana semana, DateOnly hoje, IEnumerable<Motivo> motivos, PlanoDaSemana proximaSemana)
    {
        (UsuarioId, Semana) = (usuarioId, semana.Inicio);
        Refazer(hoje, motivos, proximaSemana);
    }

    public Guid UsuarioId { get; private set; }

    /// <summary>A segunda-feira da semana fechada.</summary>
    public DateOnly Semana { get; private set; }

    public IReadOnlyList<Motivo> Motivos { get; private set; } = [];

    public PlanoDaSemana ProximaSemana { get; private set; }

    public void Refazer(DateOnly hoje, IEnumerable<Motivo> motivos, PlanoDaSemana proximaSemana)
    {
        if (!PodeFechar(Calendario.Semana.De(Semana), hoje))
            throw new RegraDeNegocioException("fora_do_check_in", "Uma semana se fecha do domingo dela até o domingo seguinte.");

        Motivos = [.. motivos.Distinct().Order()];
        ProximaSemana = proximaSemana;
    }

    /// <summary>Do domingo da semana até o domingo seguinte. Depois disso ela se fecha sozinha, com o que foi marcado.</summary>
    public static bool PodeFechar(Semana semana, DateOnly hoje) => hoje >= semana.Fim && hoje <= semana.Fim.AddDays(7);

    /// <summary>As semanas já fechadas, da mais antiga para a mais nova: com check-in feito ou com o período dele encerrado.</summary>
    /// <param name="comCheckIn">As segundas-feiras das semanas que têm check-in.</param>
    public static IEnumerable<Semana> Fechadas(DateOnly desde, DateOnly hoje, IReadOnlySet<DateOnly> comCheckIn)
    {
        for (var semana = Calendario.Semana.De(desde); semana.Fim <= hoje; semana = Calendario.Semana.De(semana.Inicio.AddDays(7)))
            if (comCheckIn.Contains(semana.Inicio) || !PodeFechar(semana, hoje))
                yield return semana;
    }

    /// <summary>As semanas que dá para fechar hoje, da mais antiga para a mais nova: uma ou, no domingo, duas.</summary>
    public static IEnumerable<Semana> ParaFechar(DateOnly hoje) =>
        new[] { hoje.AddDays(-7), hoje }.Select(Calendario.Semana.De).Where(s => PodeFechar(s, hoje));
}
