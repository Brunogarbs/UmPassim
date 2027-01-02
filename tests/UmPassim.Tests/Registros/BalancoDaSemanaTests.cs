using UmPassim.Domain.Calendario;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Pulos;
using UmPassim.Domain.Registros;
using static UmPassim.Tests.Registros.MetasDeTeste;

namespace UmPassim.Tests.Registros;

public class BalancoDaSemanaTests
{
    private static readonly Semana Primeira = Semana.De(new(2027, 1, 4));
    private static readonly DateOnly Hoje = new(2027, 2, 10);

    [Fact]
    public void Soma_so_os_dias_da_semana()
    {
        var (treino, idioma) = (Treino(2, 1), Idioma());
        Registro[] registros =
        [
            new(treino, new(2027, 1, 4), 1, Hoje), new(treino, new(2027, 1, 10), 1, Hoje), new(treino, new(2027, 1, 11), 1, Hoje),
            new(idioma, new(2027, 1, 6), 2, Hoje),
        ];

        var balanco = BalancoDaSemana.De(Primeira, [treino, idioma], registros);

        Assert.Equal([2, 2], balanco.Metas.Select(m => m.Feito));
        Assert.Equal(Pulo.Baixo, balanco.Pulo);
    }

    [Fact]
    public void Meta_mensal_e_semana_antes_do_inicio_ficam_de_fora()
    {
        Assert.Null(BalancoDaSemana.De(Primeira, [Juntar(), Peso()], []).Pulo);
        Assert.Empty(BalancoDaSemana.De(Semana.De(new(2026, 12, 28)), [Treino()], []).Metas);
    }

    [Fact]
    public void Depois_do_prazo_a_meta_sai_da_semana()
    {
        var meta = Criar(new(Area.Corpo, Subcategoria.Treino, new(2027, 1, 13), RitmoNormal: 4, RitmoMinimo: 3));

        Assert.NotNull(meta.PlanoDaSemana(Semana.De(new(2027, 1, 13))));
        Assert.Null(meta.PlanoDaSemana(Semana.De(new(2027, 1, 18))));
    }
}
