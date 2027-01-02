using UmPassim.Domain.Calendario;
using UmPassim.Domain.Comum;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Parcelas;
using UmPassim.Domain.Registros;
using UmPassim.Domain.Ritmos;

namespace UmPassim.Domain.Replanejamento;

/// <param name="Cabe">O que a pessoa disse ou, se ainda não disse, uma sugestão a partir do que ela vem fazendo.</param>
/// <param name="Inicio">Quando o plano novo começa.</param>
public sealed record PropostaSemanal(RitmoSemanal Atual, int Cabe, DateOnly Inicio, IReadOnlyList<SaidaSemanal> Saidas);

/// <param name="Cabe">O que a pessoa disse ou, se ainda não disse, uma sugestão a partir do que ela vem guardando.</param>
/// <param name="Guardado">Com o que já tinha no começo. Nulo na dívida.</param>
/// <param name="Falta">O que falta guardar ou, na dívida, o saldo com os juros.</param>
public sealed record PropostaDeDinheiro(decimal Cabe, decimal? Guardado, decimal Falta, DateOnly Inicio, IReadOnlyList<SaidaDeDinheiro> Saidas);

/// <summary>As saídas de uma meta, com o que ela já tem de histórico.</summary>
public static class Proposta
{
    public static PropostaSemanal Semanal(Meta meta, RitmoDaMeta ritmo, int? cabe, DateOnly hoje)
    {
        var plano = meta.PlanoEmAndamento(Acompanhamento.Semanal);
        var atual = new RitmoSemanal(plano.RitmoNormal!.Value, plano.RitmoMinimo!.Value);
        var media = ritmo.Periodos == 0 ? atual.Minimo : (int)Math.Round(ritmo.Media, MidpointRounding.AwayFromZero);
        var escolhido = cabe ?? Math.Clamp(media, 1, Math.Max(1, atual.Normal - 1));
        return new(atual, escolhido, InicioDoReplanejamento.DaSemana(plano, hoje), ReplanejamentoSemanal.Saidas(atual, escolhido));
    }

    public static PropostaDeDinheiro DeDinheiro(Meta meta, IReadOnlyCollection<Registro> registros, RitmoDaMeta ritmo, decimal? cabe, DateOnly hoje)
    {
        var plano = meta.PlanoEmAndamento(Acompanhamento.Dinheiro);
        if (ritmo.MesesSemValor is [var mes, ..])
            throw new RegraDeNegocioException("mes_sem_valor", $"Conte antes quanto foi em {mes:MM/yyyy}. A conta nova depende disso.");

        var fechamento = InicioDoReplanejamento.UltimoFechamento(plano, hoje);
        var falta = ContaDoMes.FaltaEm(meta, registros, fechamento);
        var media = Math.Floor(ritmo.Media);
        var escolhido = cabe ?? (media > 0 ? media : Math.Max(1, ParcelaMensal.De(plano.Parcela!.Value, plano.PercentualApertado!.Value).Apertado));
        var divida = meta.Subcategoria == Subcategoria.QuitarDivida;
        var guardado = plano.ValorDesejado!.Value - falta;
        return new(
            escolhido,
            divida ? null : guardado,
            falta,
            InicioDoReplanejamento.DoMes(plano, hoje),
            divida
                ? ReplanejamentoDeDinheiro.Quitar(falta, plano.JurosAoMes, escolhido, fechamento, plano.Prazo)
                : ReplanejamentoDeDinheiro.Juntar(plano.ValorDesejado.Value, guardado, escolhido, fechamento, plano.Prazo));
    }
}
