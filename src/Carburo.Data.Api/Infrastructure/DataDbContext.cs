using Carburo.Data.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Carburo.Data.Api.Infrastructure;

public class DataDbContext(DbContextOptions<DataDbContext> options) : DbContext(options)
{
    public DbSet<EstacionDeServicio> Estaciones => Set<EstacionDeServicio>();
    public DbSet<Municipio> Municipios => Set<Municipio>();
    public DbSet<Combustible> Combustibles => Set<Combustible>();
    public DbSet<PrecioCombustible> Precios => Set<PrecioCombustible>();
    public DbSet<CombustibleDisponible> CombustiblesDisponibles => Set<CombustibleDisponible>();
    public DbSet<Favorita> Favoritas => Set<Favorita>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Municipio>(e =>
        {
            e.ToTable("Municipios");
            e.Property(m => m.Id).ValueGeneratedNever();
            e.Property(m => m.Nombre).HasMaxLength(100);
            e.HasIndex(m => m.Nombre);
        });

        modelBuilder.Entity<Combustible>(e =>
        {
            e.ToTable("Combustibles");
            e.Property(c => c.Id).ValueGeneratedNever();
            e.Property(c => c.Codigo).HasMaxLength(10);
            e.Property(c => c.Nombre).HasMaxLength(100);
            e.Property(c => c.Unidad).HasMaxLength(10);
            e.HasIndex(c => c.Codigo).IsUnique();
            e.HasData(CatalogoCombustibles.Todos);
        });

        modelBuilder.Entity<EstacionDeServicio>(e =>
        {
            e.ToTable("Estaciones");
            e.HasIndex(x => x.ExtCode).IsUnique();
            e.HasIndex(x => x.Rotulo);
            e.Property(x => x.Rotulo).HasMaxLength(100);
            e.Property(x => x.Horario).HasMaxLength(250);
            e.Property(x => x.Direccion).HasMaxLength(250);
            e.Property(x => x.Localidad).HasMaxLength(100);
            e.Property(x => x.CodigoPostal).HasMaxLength(5).IsFixedLength();
            e.Property(x => x.Ubicacion).HasColumnType("geography");
            e.Property(x => x.Margen).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Remision).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.TipoVenta).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.PorcentajeBioetanol).HasPrecision(5, 2);
            e.Property(x => x.PorcentajeEsterMetilico).HasPrecision(5, 2);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.Ignore(x => x.Latitud);
            e.Ignore(x => x.Longitud);

            e.HasOne(x => x.Municipio).WithMany(m => m.Estaciones)
                .HasForeignKey(x => x.MunicipioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PrecioCombustible>(e =>
        {
            e.ToTable("PreciosCombustible");
            e.HasKey(p => new { p.EstacionId, p.CombustibleId, p.Fecha });
            e.Property(p => p.Precio).HasPrecision(6, 3);
            e.HasIndex(p => new { p.CombustibleId, p.Fecha });
            e.HasIndex(p => p.Fecha);
            e.HasOne(p => p.Estacion).WithMany(x => x.Precios)
                .HasForeignKey(p => p.EstacionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(p => p.Combustible).WithMany()
                .HasForeignKey(p => p.CombustibleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CombustibleDisponible>(e =>
        {
            e.ToTable("CombustiblesDisponibles");
            e.HasKey(c => new { c.EstacionId, c.CombustibleId });
            e.Property(c => c.PrecioActual).HasPrecision(6, 3);
            e.HasIndex(c => new { c.CombustibleId, c.PrecioActual });
            e.HasOne(c => c.Estacion).WithMany(x => x.CombustiblesDisponibles)
                .HasForeignKey(c => c.EstacionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Combustible).WithMany()
                .HasForeignKey(c => c.CombustibleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Favorita>(e =>
        {
            e.ToTable("Favoritas");
            e.HasKey(f => new { f.UserId, f.EstacionId });
            e.HasOne(f => f.Estacion).WithMany()
                .HasForeignKey(f => f.EstacionId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
