using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UmPassim.Domain.Ciclos;
using UmPassim.Infra.Identidade;

namespace UmPassim.Infra.Persistencia.Mapeamentos;

internal sealed class MapeamentoDoCiclo : IEntityTypeConfiguration<Ciclo>
{
    public void Configure(EntityTypeBuilder<Ciclo> ciclo)
    {
        ciclo.ToTable("ciclos");
        ciclo.Property(c => c.Id).ValueGeneratedNever();
        ciclo.Property(c => c.Titulo).HasMaxLength(40);
        ciclo.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        ciclo.HasIndex(c => new { c.UsuarioId, c.Inicio }).IsUnique();
    }
}
