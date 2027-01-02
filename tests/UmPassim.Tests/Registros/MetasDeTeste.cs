using UmPassim.Domain.Ciclos;
using UmPassim.Domain.Metas;

namespace UmPassim.Tests.Registros;

/// <summary>Metas ativas de 2027, criadas em 01/01.</summary>
internal static class MetasDeTeste
{
    public static readonly DateOnly Criacao = new(2027, 1, 1);
    private static readonly Ciclo Ciclo = new(Guid.NewGuid(), 2027);

    public static Meta Criar(DadosDaMeta dados, DateOnly? criacao = null)
    {
        var meta = new Meta(Ciclo, dados.Area, "Meta", null, criacao ?? Criacao);
        meta.Ativar(dados with { Prazo = dados.Prazo ?? new(2027, 12, 31) }, Ciclo, criacao ?? Criacao);
        return meta;
    }

    public static Meta Treino(int normal = 4, int minimo = 3) => Criar(new(Area.Corpo, Subcategoria.Treino, RitmoNormal: normal, RitmoMinimo: minimo));

    public static Meta Idioma(int normal = 3, int minimo = 1) => Criar(new(Area.EstudoECrescimento, Subcategoria.Idioma, RitmoNormal: normal, RitmoMinimo: minimo));

    public static Meta Juntar(decimal valor = 40000, DateOnly? prazo = null, DateOnly? criacao = null) =>
        Criar(new(Area.Financas, Subcategoria.JuntarDinheiro, prazo, ValorDesejado: valor), criacao);

    public static Meta Divida(decimal valor, decimal? juros) => Criar(new(Area.Financas, Subcategoria.QuitarDivida, ValorDesejado: valor, JurosAoMes: juros));

    public static Meta Peso() => Criar(new(Area.Corpo, Subcategoria.Peso, Medidas: [new(Medida.Peso, 82.5m, 76)]));
}
