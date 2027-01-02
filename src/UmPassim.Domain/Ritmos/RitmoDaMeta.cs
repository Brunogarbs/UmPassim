using UmPassim.Domain.Calendario;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Parcelas;
using UmPassim.Domain.Registros;

namespace UmPassim.Domain.Ritmos;

/// <summary>Como vai uma meta semanal ou de dinheiro, desde o início do plano vigente.</summary>
/// <param name="Periodos">Semanas fechadas ou, no dinheiro, meses fechados que a pessoa já informou.</param>
/// <param name="MesesSemValor">Meses que fecharam sem a pessoa dizer quanto foi. Ficam fora da conta até ela contar.</param>
/// <param name="Alcancada">Só no dinheiro: chegou ao valor ou quitou a dívida.</param>
public sealed record RitmoDaMeta(
    Ritmo Ritmo, decimal Realizado, decimal Esperado, int Periodos, IReadOnlyList<DateOnly> MesesSemValor, bool Alcancada, bool PrazoVencido)
{
    public decimal Media => Periodos == 0 ? 0 : Realizado / Periodos;

    /// <summary>A tela convida a rever o plano. Quem quiser pode rever mesmo sem convite.</summary>
    public bool PedeRevisao => !Alcancada && (PrazoVencido || Ritmo.Situacao == SituacaoDoRitmo.Rever);

    public static RitmoDaMeta Semanal(Meta meta, IEnumerable<Registro> registros, IEnumerable<Semana> fechadas, DateOnly hoje)
    {
        var plano = meta.PlanoVigente!;
        var semanas = fechadas.Where(s => meta.PlanoDaSemana(s) == plano).Select(s => s.Inicio).ToHashSet();
        var feito = (int)registros.Where(r => r.MetaId == meta.Id && semanas.Contains(Semana.De(r.Data).Inicio)).Sum(r => r.Quantidade);
        var combinado = new RitmoSemanal(plano.RitmoNormal!.Value, plano.RitmoMinimo!.Value);
        return new(CalculoDeRitmo.Semanal(feito, combinado, semanas.Count), feito, combinado.Normal * semanas.Count, semanas.Count, [], false, plano.Prazo < hoje);
    }

    public static RitmoDaMeta DeDinheiro(Meta meta, IReadOnlyCollection<Registro> registros, DateOnly hoje)
    {
        var plano = meta.PlanoVigente!;
        var porMes = registros.Where(r => r.MetaId == meta.Id).ToDictionary(r => r.Data, r => r.Quantidade);
        var fechamentos = meta.Fechamentos(hoje).ToList();
        var valores = fechamentos.Where(f => meta.PlanoDoMes(f) == plano && porMes.ContainsKey(f)).Select(f => porMes[f]).ToList();
        var parcela = ParcelaMensal.De(plano.Parcela!.Value, plano.PercentualApertado!.Value);
        var alcancada = ContaDoMes.FaltaEm(meta, registros, hoje) == 0;
        var ritmo = CalculoDeRitmo.Mensal(valores, parcela);
        return new(
            alcancada ? ritmo with { Situacao = SituacaoDoRitmo.NoRitmo } : ritmo,
            valores.Sum(),
            parcela.Normal * valores.Count,
            valores.Count,
            [.. fechamentos.Where(f => !porMes.ContainsKey(f))],
            alcancada,
            plano.Prazo < hoje);
    }
}
