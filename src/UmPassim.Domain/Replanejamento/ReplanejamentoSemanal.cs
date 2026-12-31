using UmPassim.Domain.Comum;
using UmPassim.Domain.Ritmos;

namespace UmPassim.Domain.Replanejamento;

public static class ReplanejamentoSemanal
{
    /// <param name="cabe">Quanto cabe por semana. Só gera a semana mais leve se for menor que o ritmo atual.</param>
    public static IReadOnlyList<SaidaSemanal> Saidas(RitmoSemanal atual, int cabe)
    {
        if (cabe < 1)
            throw new RegraDeNegocioException("ritmo_invalido", "O ritmo da semana começa em 1.");

        var saidas = new List<SaidaSemanal>();
        if (cabe < atual.Normal)
            saidas.Add(new(TipoDeSaida.SemanaMaisLeve, new RitmoSemanal(cabe, Math.Min(atual.Minimo, cabe))));
        saidas.Add(new(TipoDeSaida.ManterPlano, atual));
        saidas.Add(new(TipoDeSaida.GuardarNoRadar, null));

        return saidas;
    }
}
