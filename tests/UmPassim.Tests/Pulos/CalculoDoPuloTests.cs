using UmPassim.Domain.Pulos;

namespace UmPassim.Tests.Pulos;

public class CalculoDoPuloTests
{
    [Theory]
    [InlineData(4, 5, 3, 3, Pulo.Alto)]
    [InlineData(3, 4, 2, 2, Pulo.Baixo)]
    [InlineData(3, 2, 0, 2, Pulo.Baixo)]
    [InlineData(3, 2, 0, 0, Pulo.Baixo)] // metade exata
    [InlineData(3, 0, 0, 0, Pulo.Nenhum)]
    [InlineData(7, 7, 9, 2, Pulo.Baixo)] // sobra em uma meta não compensa outra
    [InlineData(0, 0, 0, 0, Pulo.Nenhum)]
    public void Exemplos_com_quatro_metas(int treino, int leitura, int ingles, int programacao, Pulo esperado) =>
        Assert.Equal(esperado, CalculoDoPulo.Calcular([
            new(treino, new(4, 3)), new(leitura, new(5, 2)), new(ingles, new(3, 1)), new(programacao, new(3, 1))]));

    [Fact]
    public void Uma_de_tres_metas_e_menos_da_metade() =>
        Assert.Equal(Pulo.Nenhum, CalculoDoPulo.Calcular([
            new(4, new(4, 3)), new(0, new(5, 2)), new(0, new(3, 1))]));

    [Fact]
    public void Sem_meta_semanal_nao_ha_pulo() => Assert.Null(CalculoDoPulo.Calcular([]));

    [Fact]
    public void Pulo_alto_e_baixo_mantem_a_sequencia() =>
        Assert.Equal(3, CalculoDoPulo.Sequencia([Pulo.Alto, Pulo.Nenhum, Pulo.Baixo, Pulo.Alto, Pulo.Baixo]));

    [Fact]
    public void Semana_parada_recomeca_a_sequencia()
    {
        Assert.Equal(0, CalculoDoPulo.Sequencia([Pulo.Alto, Pulo.Nenhum]));
        Assert.Equal(0, CalculoDoPulo.Sequencia([]));
    }
}
