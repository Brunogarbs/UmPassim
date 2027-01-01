using UmPassim.Domain.Comum;
using UmPassim.Domain.Metas;

namespace UmPassim.Tests.Metas;

public class TipoDeMetaTests
{
    /// <summary>A tabela da seção 1 da especificação.</summary>
    [Theory]
    [InlineData(Area.Financas, Subcategoria.JuntarDinheiro, Acompanhamento.Dinheiro, null)]
    [InlineData(Area.Financas, Subcategoria.Investir, Acompanhamento.Dinheiro, null)]
    [InlineData(Area.Financas, Subcategoria.QuitarDivida, Acompanhamento.Dinheiro, null)]
    [InlineData(Area.Corpo, Subcategoria.Treino, Acompanhamento.Semanal, Unidade.Treino)]
    [InlineData(Area.Corpo, Subcategoria.Esporte, Acompanhamento.Semanal, Unidade.Treino)]
    [InlineData(Area.Corpo, Subcategoria.Peso, Acompanhamento.Medicao, null)]
    [InlineData(Area.Corpo, Subcategoria.Medidas, Acompanhamento.Medicao, null)]
    [InlineData(Area.EstudoECrescimento, Subcategoria.Leitura, Acompanhamento.Semanal, Unidade.Dia)]
    [InlineData(Area.EstudoECrescimento, Subcategoria.Curso, Acompanhamento.Semanal, Unidade.Aula)]
    [InlineData(Area.EstudoECrescimento, Subcategoria.Idioma, Acompanhamento.Semanal, Unidade.Hora)]
    [InlineData(Area.EstudoECrescimento, Subcategoria.Faculdade, Acompanhamento.Semanal, Unidade.Hora)]
    [InlineData(Area.EstudoECrescimento, Subcategoria.ProvaOuConcurso, Acompanhamento.Semanal, Unidade.Hora)]
    [InlineData(Area.Carreira, Subcategoria.AprenderHabilidade, Acompanhamento.Semanal, Unidade.Hora)]
    [InlineData(Area.Carreira, Subcategoria.CrescerOndeEstou, Acompanhamento.Semanal, Unidade.Hora)]
    [InlineData(Area.Carreira, Subcategoria.NegocioProprio, Acompanhamento.Semanal, Unidade.Hora)]
    [InlineData(Area.Carreira, Subcategoria.CertificadoOuRegistro, Acompanhamento.Semanal, Unidade.Hora)]
    [InlineData(Area.Carreira, Subcategoria.NovoEmprego, Acompanhamento.Semanal, Unidade.Candidatura)]
    [InlineData(Area.Mente, null, Acompanhamento.Semanal, Unidade.Vez)]
    [InlineData(Area.Relacionamentos, null, Acompanhamento.Semanal, Unidade.Vez)]
    [InlineData(Area.Casa, null, Acompanhamento.Semanal, Unidade.Vez)]
    [InlineData(Area.Lazer, null, Acompanhamento.Semanal, Unidade.Vez)]
    public void Cada_tipo_tem_seu_acompanhamento_e_sua_unidade(Area area, Subcategoria? subcategoria, Acompanhamento acompanhamento, Unidade? unidade)
    {
        var tipo = TipoDeMeta.De(area, subcategoria);

        Assert.Equal(acompanhamento, tipo.Acompanhamento);
        Assert.Equal(unidade, tipo.Unidade);
    }

    [Fact]
    public void Toda_subcategoria_pertence_a_uma_unica_area()
    {
        foreach (var subcategoria in Enum.GetValues<Subcategoria>())
            Assert.Single(Enum.GetValues<Area>(), area => TipoDeMeta.Combina(area, subcategoria));
    }

    [Theory]
    [InlineData(Area.Corpo, Subcategoria.Leitura)]
    [InlineData(Area.Corpo, null)]
    [InlineData(Area.Mente, Subcategoria.Treino)]
    [InlineData((Area)99, null)]
    public void Subcategoria_de_outra_area_e_recusada(Area area, Subcategoria? subcategoria) =>
        Assert.Equal("subcategoria_invalida", Assert.Throws<RegraDeNegocioException>(() => TipoDeMeta.De(area, subcategoria)).Codigo);
}
