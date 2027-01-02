using UmPassim.Domain.Calendario;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Parcelas;

namespace UmPassim.Domain.Registros;

/// <summary>Como fica uma meta de dinheiro depois de um mês fechado.</summary>
/// <param name="Falta">O que falta guardar ou, na dívida, o saldo com os juros.</param>
/// <param name="Parcela">Refeita para os meses que restam. Nula quando não resta nenhum.</param>
/// <param name="AMaisQueOPlano">Quanto a parcela passou da combinada. Zero quando não passou.</param>
public sealed record ContaDoMes(decimal Falta, int MesesRestantes, decimal? Parcela, decimal AMaisQueOPlano)
{
    /// <summary>Quanto guardar neste mês, refeito com o que já foi guardado nos anteriores.</summary>
    public static ParcelaMensal Sugerida(Meta meta, IEnumerable<Registro> registros, DateOnly fechamento)
    {
        var plano = meta.PlanoDoMes(fechamento)!;
        var meses = Prazo.MesesRestantes(fechamento, plano.Prazo) + 1;
        var falta = FaltaDepoisDe(meta, plano, registros, fechamento.AddMonths(-1));
        return Calcular(meta, plano, falta, meses);
    }

    /// <summary>A conta com o valor deste mês, mesmo antes de gravar.</summary>
    public static ContaDoMes De(Meta meta, IEnumerable<Registro> registros, DateOnly fechamento, decimal valor)
    {
        var plano = meta.PlanoDoMes(fechamento)!;
        var falta = FaltaDepoisDe(meta, plano, registros, fechamento, valor);
        var meses = Prazo.MesesRestantes(fechamento, plano.Prazo);
        decimal? parcela = meses == 0 ? null : Calcular(meta, plano, falta, meses).Normal;
        return new(falta, meses, parcela, Math.Max(0, (parcela ?? 0) - plano.Parcela!.Value));
    }

    private static ParcelaMensal Calcular(Meta meta, Plano plano, decimal falta, int meses) =>
        EhDivida(meta)
            ? CalculoDeParcela.Quitar(falta, plano.JurosAoMes, meses, plano.PercentualApertado!.Value)
            : CalculoDeParcela.Juntar(falta, 0, meses, plano.PercentualApertado!.Value);

    /// <summary>
    /// Quanto falta depois do último mês da conta. Soma desde o primeiro plano: replanejar não apaga o que já foi guardado,
    /// e corrigir um mês antigo continua valendo.
    /// </summary>
    /// <param name="ate">Qualquer dia do último mês que entra na conta.</param>
    /// <param name="valorDoUltimo">Vale no lugar do que está registrado no último mês.</param>
    private static decimal FaltaDepoisDe(Meta meta, Plano plano, IEnumerable<Registro> registros, DateOnly ate, decimal? valorDoUltimo = null)
    {
        var porMes = registros.Where(r => r.MetaId == meta.Id).ToDictionary(r => (r.Data.Year, r.Data.Month), r => r.Quantidade);
        if (valorDoUltimo is { } valor)
            porMes[(ate.Year, ate.Month)] = valor;

        var inicio = meta.ComecouEm!.Value;
        var valores = new List<decimal>();
        for (var mes = new DateOnly(inicio.Year, inicio.Month, 1); mes <= ate; mes = mes.AddMonths(1))
            valores.Add(porMes.GetValueOrDefault((mes.Year, mes.Month)));

        return EhDivida(meta)
            ? Math.Round(Divida.Saldo(plano.ValorDesejado!.Value, plano.JurosAoMes, valores), 2, MidpointRounding.AwayFromZero)
            : Math.Max(0, plano.ValorDesejado!.Value - plano.ValorInicial!.Value - valores.Sum());
    }

    /// <summary>Quanto falta pelo plano de hoje, contando até o último mês fechado.</summary>
    internal static decimal FaltaEm(Meta meta, IEnumerable<Registro> registros, DateOnly hoje) =>
        FaltaDepoisDe(meta, meta.PlanoVigente!, registros, FechamentoDoMes.De(hoje) <= hoje ? hoje : hoje.AddMonths(-1));

    private static bool EhDivida(Meta meta) => meta.Subcategoria == Subcategoria.QuitarDivida;
}
