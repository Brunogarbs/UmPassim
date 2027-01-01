namespace UmPassim.Domain.Comum;

/// <summary>Base das entidades: o Id é criado aqui, em ordem de tempo, e não pelo banco.</summary>
public abstract class Entidade
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}
