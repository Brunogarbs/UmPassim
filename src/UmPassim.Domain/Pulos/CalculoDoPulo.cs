namespace UmPassim.Domain.Pulos;

public static class CalculoDoPulo
{
    /// <returns>Nulo quando não há meta semanal: sem pulo nem sequência.</returns>
    public static Pulo? Calcular(IReadOnlyCollection<MetaDaSemana> metas)
    {
        if (metas.Count == 0)
            return null;
        if (metas.All(meta => meta.ChegouAoNormal))
            return Pulo.Alto;

        return metas.Count(meta => meta.ChegouAoMinimo) * 2 >= metas.Count ? Pulo.Baixo : Pulo.Nenhum;
    }

    /// <summary>Semanas seguidas com pulo alto ou baixo, contadas da mais recente para trás.</summary>
    /// <param name="semanasFechadas">Da mais antiga para a mais recente, sem a semana atual.</param>
    public static int Sequencia(IEnumerable<Pulo> semanasFechadas) =>
        semanasFechadas.Reverse().TakeWhile(pulo => pulo != Pulo.Nenhum).Count();
}
