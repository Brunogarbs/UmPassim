using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using UmPassim.Domain.CheckIns;
using UmPassim.Domain.Ciclos;
using UmPassim.Domain.Metas;
using UmPassim.Domain.Registros;
using UmPassim.Infra.Identidade;

namespace UmPassim.Infra.Persistencia;

public sealed class UmPassimDbContext(DbContextOptions<UmPassimDbContext> options)
    : IdentityUserContext<Usuario, Guid>(options), IDataProtectionKeyContext
{
    public const string NomeDaConnectionString = "UmPassim";

    /// <summary>Chaves do Data Protection (tokens de confirmação de e-mail e redefinição de senha).</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Ciclo> Ciclos => Set<Ciclo>();

    public DbSet<Meta> Metas => Set<Meta>();

    public DbSet<Registro> Registros => Set<Registro>();

    public DbSet<CheckIn> CheckIns => Set<CheckIn>();

    /// <summary>Configuração única do provider, usada pela DI e pela factory de design-time.</summary>
    public static void Configurar(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(ConexaoPostgres.Normalizar(connectionString), npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Usuario>(usuario =>
        {
            usuario.ToTable("usuarios");
            usuario.Property(u => u.Nome).HasMaxLength(Usuario.TamanhoMaximoDoNome).IsRequired();
            usuario.Property(u => u.Fuso).HasMaxLength(Fusos.TamanhoMaximo).IsRequired();
            usuario.Property(u => u.DiaDoCheckIn).HasConversion<string>().HasMaxLength(10);
            usuario.HasIndex(u => u.NormalizedUserName).HasDatabaseName("ix_usuarios_normalized_user_name");
            // O Identity só garante o e-mail único na aplicação; dois cadastros ao mesmo tempo passariam.
            usuario.HasIndex(u => u.NormalizedEmail).HasDatabaseName(IndiceDoEmail).IsUnique();
        });

        // O Identity fixa nomes "AspNet*"; renomeia para snake_case como o resto do banco.
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("usuario_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("usuario_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("usuario_tokens");

        builder.ApplyConfigurationsFromAssembly(typeof(UmPassimDbContext).Assembly);
    }

    public const string IndiceDoEmail = "ix_usuarios_normalized_email";

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        // timestamptz no Npgsql só aceita offset zero: normaliza tudo para UTC ao gravar.
        configuration.Properties<DateTimeOffset>().HaveConversion<ParaUtc>();
        configuration.Properties<DateTimeOffset?>().HaveConversion<ParaUtc>();

        // Dinheiro: numeric(12,2) por padrão (até R$ 9.999.999.999,99).
        configuration.Properties<decimal>().HavePrecision(12, 2);
        configuration.Properties<decimal?>().HavePrecision(12, 2);
    }

    private sealed class ParaUtc() : ValueConverter<DateTimeOffset, DateTimeOffset>(
        valor => valor.ToUniversalTime(),
        valor => valor);
}
