using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Pulos;
using UmPassim.Domain.Registros;

namespace UmPassim.Api.Semanas;

/// <param name="MaximoPorDia">Com 1, o dia é só feito ou não feito.</param>
public sealed record MetaDaSemanaResponse(Guid Id, string Titulo, Unidade Unidade, int MaximoPorDia, int Feito, int Normal, int Minimo)
{
    public static MetaDaSemanaResponse De(MetaNoBalanco m) => new(
        m.Meta.Id, m.Meta.Titulo, m.Meta.Tipo!.Unidade!.Value, m.Meta.Tipo.MaximoPorDia, m.Feito, m.Ritmo.Normal, m.Ritmo.Minimo);
}

/// <param name="Pulo">Parcial enquanto a semana corre. Nulo sem meta semanal ou antes de ela começar.</param>
/// <param name="Plano">O que a pessoa escolheu no check-in anterior.</param>
public sealed record SemanaResponse(DateOnly Inicio, DateOnly Fim, Pulo? Pulo, PlanoDaSemana Plano, IReadOnlyList<MetaDaSemanaResponse> Metas)
{
    public static SemanaResponse De(BalancoDaSemana b, PlanoDaSemana plano, DateOnly hoje) => new(
        b.Semana.Inicio, b.Semana.Fim, b.Semana.Inicio > hoje ? null : b.Pulo, plano, [.. b.Metas.Select(MetaDaSemanaResponse.De)]);
}
