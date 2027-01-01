using UmPassim.Domain.Calendario;

namespace UmPassim.Domain.Metas;

public static class InicioDoPlano
{
    /// <summary>Meta semanal começa na primeira segunda-feira; mensal, no dia da criação. Nunca antes do ciclo.</summary>
    public static DateOnly De(Acompanhamento acompanhamento, DateOnly criacao, DateOnly inicioDoCiclo) =>
        acompanhamento == Acompanhamento.Semanal
            ? Semana.Primeira(criacao, inicioDoCiclo).Inicio
            : criacao > inicioDoCiclo ? criacao : inicioDoCiclo;
}
