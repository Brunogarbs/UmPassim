namespace UmPassim.Domain.Metas;

/// <summary>Uma resposta que falta ou não serve para montar o plano.</summary>
/// <param name="Campo">O nome da propriedade de <see cref="DadosDaMeta"/>, em camelCase.</param>
public sealed record Pendencia(string Campo, string Mensagem);
