using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using VentanillaUnica.Domain.Entities;

namespace VentanillaUnica.Infrastructure.Data;

public class VentanillaDbContext : IdentityDbContext<ApplicationUser> {
    public DbSet<Dependencia> Dependencias { get; set; }
    public DbSet<Remitente> Remitentes { get; set; }
    public DbSet<RadicadoEntrante> RadicadosEntrantes { get; set; }
    public DbSet<RadicadoSaliente> RadicadosSalientes { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    public VentanillaDbContext(DbContextOptions<VentanillaDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder) {
        base.OnModelCreating(builder);

        // Aplicar configuraciones
        builder.ApplyConfiguration(new RadicadoEntranteConfiguration());
        builder.ApplyConfiguration(new RemitenteConfiguration());
        builder.ApplyConfiguration(new RadicadoSalienteConfiguration());

        // Seeding
        SeedData(builder);
    }

    private void SeedData(ModelBuilder builder) {
        // Dependencias base
        builder.Entity<Dependencia>().HasData(
            new Dependencia { Id = 1, Nombre = "Secretaría General", Codigo = "SECGEN" },
            new Dependencia { Id = 2, Nombre = "Sistemas", Codigo = "TI" },
            new Dependencia { Id = 3, Nombre = "Talento Humano", Codigo = "RRHH" }
        );

        // Roles
        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "1", Name = "Administrador", NormalizedName = "ADMINISTRADOR" },
            new IdentityRole { Id = "2", Name = "JefeDependencia", NormalizedName = "JEFEDEPENDENCIA" },
            new IdentityRole { Id = "3", Name = "Usuario", NormalizedName = "USUARIO" },
            new IdentityRole { Id = "4", Name = "SecretarioGeneral", NormalizedName = "SECRETARIOGENERAL" }
        );

        // Usuario admin (Password: Admin123!)
        var hasher = new PasswordHasher<ApplicationUser>();
        var adminUser = new ApplicationUser {
            Id = "admin-id",
            UserName = "admin",
            NormalizedUserName = "ADMIN",
            Email = "admin@ventanilla.gov.co",
            NormalizedEmail = "ADMIN@VENTANILLA.GOV.CO",
            EmailConfirmed = true,
            DependenciaId = 1,
            NombreCompleto = "Administrador del Sistema",
            Activo = true,
            FechaCreacion = new DateTime(2024, 1, 1),
            SecurityStamp = Guid.NewGuid().ToString()
        };
        adminUser.PasswordHash = hasher.HashPassword(adminUser, "Admin123!");

        builder.Entity<ApplicationUser>().HasData(adminUser);

        // Asignar rol admin
        builder.Entity<IdentityUserRole<string>>().HasData(
            new IdentityUserRole<string> { UserId = "admin-id", RoleId = "1" }
        );
    }
}

public class RadicadoEntranteConfiguration : IEntityTypeConfiguration<RadicadoEntrante> {
    public void Configure(EntityTypeBuilder<RadicadoEntrante> builder) {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Codigo)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(r => r.Asunto)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasOne(r => r.Remitente)
            .WithMany(r => r.Radicados)
            .HasForeignKey(r => r.RemitenteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.DependenciaAsignada)
            .WithMany(d => d.RadicadosAsignados)
            .HasForeignKey(r => r.DependenciaAsignadaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(r => r.Codigo).IsUnique();
        builder.HasIndex(r => r.FechaRecepcion);
        builder.HasIndex(r => r.DependenciaAsignadaId);
        builder.HasIndex(r => new { r.DependenciaAsignadaId, r.EstadoGestion });
        builder.HasIndex(r => r.EstadoGestion);
    }
}

public class RemitenteConfiguration : IEntityTypeConfiguration<Remitente> {
    public void Configure(EntityTypeBuilder<Remitente> builder) {
        builder.HasIndex(r => r.NumeroDocumento).IsUnique();
    }
}

public class RadicadoSalienteConfiguration : IEntityTypeConfiguration<RadicadoSaliente> {
    public void Configure(EntityTypeBuilder<RadicadoSaliente> builder) {
        builder.HasIndex(r => r.Estado);
        builder.HasIndex(r => r.FechaCreacion);
        builder.Property(r => r.RowVersion).IsRowVersion();
    }
}
