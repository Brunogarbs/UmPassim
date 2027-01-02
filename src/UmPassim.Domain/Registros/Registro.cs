using UmPassim.Domain.Calendario;
using UmPassim.Domain.Comum;
using UmPassim.Domain.Metas;

namespace UmPassim.Domain.Registros;

/// <summary>Quanto foi feito numa meta num dia ou, no dinheiro, quanto foi guardado no mês que fecha nesse dia.</summary>
public sealed class Registro : Entidade
{
    private Registro() { }

    public Registro(Meta meta, DateOnly data, decimal quantidade, DateOnly hoje)
    {
        Conferir(meta, data, quantidade, hoje);
        (UsuarioId, MetaId, Data, Quantidade) = (meta.UsuarioId, meta.Id, data, quantidade);
    }

    public Guid UsuarioId { get; private set; }

    public Guid MetaId { get; private set; }

    public DateOnly Data { get; private set; }

    public decimal Quantidade { get; private set; }

    public void Corrigir(Meta meta, decimal quantidade, DateOnly hoje)
    {
        Conferir(meta, Data, quantidade, hoje);
        Quantidade = quantidade;
    }

    /// <summary>Dia futuro fica bloqueado; dia passado pode ser corrigido, mesmo de semana já fechada.</summary>
    public static void Conferir(Meta meta, DateOnly data, decimal quantidade, DateOnly hoje)
    {
        if (data > hoje)
            throw new RegraDeNegocioException("dia_futuro", "Este dia ainda não chegou.");

        switch (meta.Tipo?.Acompanhamento)
        {
            case Acompanhamento.Semanal:
                if (meta.PlanoDaSemana(Semana.De(data)) is null)
                    throw new RegraDeNegocioException("dia_fora_do_plano", "A meta não estava em andamento neste dia.");
                if (quantidade < 0 || quantidade > meta.Tipo.MaximoPorDia || quantidade != decimal.Truncate(quantidade))
                    throw new RegraDeNegocioException("quantidade_invalida", $"A quantidade do dia vai de 0 a {meta.Tipo.MaximoPorDia}.");
                break;
            case Acompanhamento.Dinheiro:
                if (!FechamentoDoMes.EhFechamento(data) || meta.PlanoDoMes(data) is null)
                    throw new RegraDeNegocioException("mes_fora_do_plano", "A meta não estava em andamento neste mês.");
                if (quantidade is < 0 or > Pendencias.MaiorValor)
                    throw new RegraDeNegocioException("quantidade_invalida", "Confira o valor.");
                break;
            default:
                throw new RegraDeNegocioException("meta_sem_registro", "Esta meta não recebe registros.");
        }
    }
}
