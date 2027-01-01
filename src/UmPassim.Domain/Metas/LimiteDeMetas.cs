using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Metas;

public static class LimiteDeMetas
{
    public const int Ativas = 5;
    /// <summary>Folgado: só impede que alguém encha o banco.</summary>
    public const int NoRadar = 50;

    public static void ExigirVaga(int ativas)
    {
        if (ativas >= Ativas)
            throw new RegraDeNegocioException("limite_de_metas", "Cabem até 5 metas por vez. Esta pode esperar no Radar.");
    }

    public static void ExigirEspacoNoRadar(int noRadar)
    {
        if (noRadar >= NoRadar)
            throw new RegraDeNegocioException("radar_cheio", "Seu Radar já tem 50 metas, o máximo que cabe nele.");
    }
}
