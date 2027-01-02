using UmPassim.Domain.Calendario;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Pulos;
using UmPassim.Domain.Ritmos;

namespace UmPassim.Domain.Registros;

/// <param name="Feito">Tudo o que foi registrado na semana.</param>
public sealed record MetaNoBalanco(Meta Meta, int Feito, RitmoSemanal Ritmo)
{
    public bool AbaixoDoMinimo => Feito < Ritmo.Minimo;
}

/// <param name="Pulo">Nulo quando nenhuma meta semanal corria na semana.</param>
public sealed record BalancoDaSemana(Semana Semana, IReadOnlyList<MetaNoBalanco> Metas, Pulo? Pulo)
{
    public static BalancoDaSemana De(Semana semana, IEnumerable<Meta> metas, IEnumerable<Registro> registros)
    {
        var feitoPorMeta = registros
            .Where(r => r.Data >= semana.Inicio && r.Data <= semana.Fim)
            .GroupBy(r => r.MetaId)
            .ToDictionary(g => g.Key, g => (int)g.Sum(r => r.Quantidade));
        var daSemana = metas
            .Select(m => (Meta: m, Plano: m.PlanoDaSemana(semana)))
            .Where(m => m.Plano is not null)
            .Select(m => new MetaNoBalanco(m.Meta, feitoPorMeta.GetValueOrDefault(m.Meta.Id), new(m.Plano!.RitmoNormal!.Value, m.Plano.RitmoMinimo!.Value)))
            .ToList();

        return new(semana, daSemana, CalculoDoPulo.Calcular([.. daSemana.Select(m => new MetaDaSemana(m.Feito, m.Ritmo))]));
    }
}
