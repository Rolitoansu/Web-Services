using Carburo.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace Carburo.Auth.Infrastructure;

public class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Rol>(e =>
        {
            e.ToTable("Roles");
            e.Property(r => r.Id).ValueGeneratedNever();
            e.Property(r => r.Nombre).HasMaxLength(20);
            e.HasIndex(r => r.Nombre).IsUnique();
            e.HasData(Rol.Semilla);
        });

        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("Usuarios");
            e.Property(u => u.Email).HasMaxLength(256);
            e.Property(u => u.EmailNormalizado).HasMaxLength(256);
            e.Property(u => u.Nombre).HasMaxLength(50);
            e.Property(u => u.PasswordHash).HasMaxLength(512);
            e.HasIndex(u => u.EmailNormalizado).IsUnique();
            e.HasOne(u => u.Rol).WithMany().HasForeignKey(u => u.RolId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("RefreshTokens");
            e.Property(t => t.TokenHash).HasMaxLength(64).IsFixedLength();
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasOne(t => t.Usuario).WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
