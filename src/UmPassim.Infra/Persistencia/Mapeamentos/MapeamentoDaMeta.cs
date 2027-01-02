using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UmPassim.Domain.Ciclos;
using UmPassim.Domain.Metas;
using UmPassim.Infra.Identidade;

namespace UmPassim.Infra.Persistencia.Mapeamentos;

internal sealed class MapeamentoDaMeta : IEntityTypeConfiguration<Meta>, IEntityTypeConfiguration<Plano>, IEntityTypeConfiguration<Indicador>,
    IEntityTypeConfiguration<Medicao>
{
    private const int TamanhoDosEnums = 30;

    public void Configure(EntityTypeBuilder<Meta> meta)
    {
        meta.ToTable("metas");
        // O Id nasce no domínio. Sem isto, um plano novo numa meta já gravada pareceria uma alteração.
        meta.Property(m => m.Id).ValueGeneratedNever();
        meta.Property(m => m.Area).HasConversion<string>().HasMaxLength(TamanhoDosEnums);
        meta.Property(m => m.Subcategoria).HasConversion<string>().HasMaxLength(TamanhoDosEnums);
        meta.Property(m => m.ObjetivoNoEsporte).HasConversion<string>().HasMaxLength(TamanhoDosEnums);
        meta.Property(m => m.Situacao).HasConversion<string>().HasMaxLength(TamanhoDosEnums);
        meta.Property(m => m.Titulo).HasMaxLength(Meta.TamanhoDoTitulo);
        meta.Property(m => m.Porque).HasMaxLength(Meta.TamanhoDoPorque);
        meta.Property(m => m.OndeQuerChegar).HasMaxLength(Meta.TamanhoDaChegada);
        meta.Property(m => m.Esporte).HasMaxLength(Meta.TamanhoDoEsporte);
        meta.Ignore(m => m.PlanoVigente);
        meta.Ignore(m => m.Tipo);
        meta.Ignore(m => m.ComecouEm);

        // Direto com a pessoa, além do ciclo, para toda consulta filtrar pelo dono sem junção.
        meta.HasOne<Usuario>().WithMany().HasForeignKey(m => m.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        meta.HasOne<Ciclo>().WithMany().HasForeignKey(m => m.CicloId).OnDelete(DeleteBehavior.Cascade);
        meta.HasMany(m => m.Planos).WithOne().HasForeignKey("MetaId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        meta.HasMany(m => m.Indicadores).WithOne().HasForeignKey("MetaId").IsRequired().OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<Plano> plano)
    {
        plano.ToTable("planos");
        plano.Property(p => p.Id).ValueGeneratedNever();
        plano.Property(p => p.JurosAoMes).HasPrecision(7, 4);
        plano.Property(p => p.Motivo).HasConversion<string>().HasMaxLength(200);
        plano.HasIndex("MetaId", nameof(Plano.Versao)).IsUnique();
    }

    public void Configure(EntityTypeBuilder<Indicador> indicador)
    {
        indicador.ToTable("indicadores");
        indicador.Property(i => i.Id).ValueGeneratedNever();
        indicador.Property(i => i.Medida).HasConversion<string>().HasMaxLength(TamanhoDosEnums);
        indicador.Ignore(i => i.Ultima);
        indicador.Ignore(i => i.Distancia);
        indicador.HasIndex("MetaId", nameof(Indicador.Medida)).IsUnique();
        indicador.HasMany(i => i.Medicoes).WithOne().HasForeignKey("IndicadorId").IsRequired().OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<Medicao> medicao)
    {
        medicao.ToTable("medicoes");
        medicao.Property(m => m.Id).ValueGeneratedNever();
        medicao.HasIndex("IndicadorId", nameof(Medicao.Data)).IsUnique();
    }
}
