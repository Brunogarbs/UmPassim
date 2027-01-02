using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;
using UmPassim.Infra.Identidade;

namespace UmPassim.Infra.Persistencia.Mapeamentos;

internal sealed class MapeamentoDaSemana : IEntityTypeConfiguration<Registro>, IEntityTypeConfiguration<CheckIn>
{
    public void Configure(EntityTypeBuilder<Registro> registro)
    {
        registro.ToTable("registros");
        registro.Property(r => r.Id).ValueGeneratedNever();
        registro.HasOne<Usuario>().WithMany().HasForeignKey(r => r.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        registro.HasOne<Meta>().WithMany().HasForeignKey(r => r.MetaId).OnDelete(DeleteBehavior.Cascade);
        registro.HasIndex(r => new { r.MetaId, r.Data }).IsUnique();
        registro.HasIndex(r => new { r.UsuarioId, r.Data });
    }

    public void Configure(EntityTypeBuilder<CheckIn> checkIn)
    {
        checkIn.ToTable("check_ins");
        checkIn.Property(c => c.Id).ValueGeneratedNever();
        checkIn.PrimitiveCollection(c => c.Motivos).ElementType(m => m.HasConversion<string>());
        checkIn.Property(c => c.ProximaSemana).HasConversion<string>().HasMaxLength(30);
        checkIn.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        checkIn.HasIndex(c => new { c.UsuarioId, c.Semana }).IsUnique();
    }
}
