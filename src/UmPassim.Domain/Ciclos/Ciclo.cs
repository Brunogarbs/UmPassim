using UmPassim.Domain.Calendario;
using UmPassim.Domain.Comum;

namespace UmPassim.Domain.Ciclos;

/// <summary>Um ano de metas de uma pessoa.</summary>
public sealed class Ciclo : Entidade
{
    private Ciclo() { }

    public Ciclo(Guid usuarioId, int ano)
    {
        UsuarioId = usuarioId;
        Titulo = ano.ToString("0000");
        Inicio = new(ano, 1, 1);
        Fim = Prazo.Sugerido(ano);
    }

    /// <summary>O ciclo que alguém sem ciclo em andamento começaria hoje.</summary>
    public static Ciclo Novo(Guid usuarioId, DateOnly hoje) => new(usuarioId, Prazo.AnoDoCicloNovo(hoje));

    public Guid UsuarioId { get; private set; }

    public string Titulo { get; private set; } = null!;

    public DateOnly Inicio { get; private set; }

    public DateOnly Fim { get; private set; }
}
