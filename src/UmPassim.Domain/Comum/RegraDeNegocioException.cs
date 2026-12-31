namespace UmPassim.Domain.Comum;

/// <summary>Regra de negócio violada. A API responde 422 com o <see cref="Codigo"/> em snake_case.</summary>
public sealed class RegraDeNegocioException(string codigo, string mensagem) : Exception(mensagem)
{
    public string Codigo { get; } = codigo;
}
