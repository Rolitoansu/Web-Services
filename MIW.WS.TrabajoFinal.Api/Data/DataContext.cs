using MIW.WS.TrabajoFinal.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.Data
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options) { }

        public DbSet<EstacionDeServicio> Estaciones => Set<EstacionDeServicio>();
        public DbSet<Municipio> Municipios => Set<Municipio>();
        public DbSet<Combustible> Combustibles => Set<Combustible>();
        public DbSet<PrecioCombustible> Precios => Set<PrecioCombustible>();
        public DbSet<Favorito> Favoritos => Set<Favorito>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Municipio>().Property(m => m.MunicipioId).ValueGeneratedNever();

            modelBuilder.Entity<EstacionDeServicio>(e =>
            {
                e.HasIndex(x => x.ExtCode).IsUnique();
                e.HasOne(x => x.Municipio).WithMany(m => m.Estaciones)
                    .HasForeignKey(x => x.MunicipioId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<PrecioCombustible>(e =>
            {
                e.HasIndex(p => new { p.EstacionDeServicioId, p.CombustibleId, p.Fecha }).IsUnique();
                e.Property(p => p.Precio).HasPrecision(6, 3);
                // SQLite no sabe ordenar por decimal: en local se guarda como REAL.
                if (Database.IsSqlite()) e.Property(p => p.Precio).HasConversion<double>();
            });

            modelBuilder.Entity<Favorito>(e =>
            {
                e.HasKey(f => new { f.UserId, f.EstacionDeServicioId });
                // Al borrar una estación desaparece de los favoritos de todos los usuarios.
                e.HasOne(f => f.EstacionDeServicio).WithMany()
                    .HasForeignKey(f => f.EstacionDeServicioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Combustible>(e =>
            {
                e.HasIndex(c => c.Codigo).IsUnique();
                // Catálogo de combustibles del Ministerio (lo crea EnsureCreated).
                e.HasData(
                    new Combustible { CombustibleId = 1, Codigo = "G95E5", Nombre = "Gasolina 95 E5" },
                    new Combustible { CombustibleId = 2, Codigo = "G95E10", Nombre = "Gasolina 95 E10" },
                    new Combustible { CombustibleId = 3, Codigo = "G95E5P", Nombre = "Gasolina 95 E5 Premium" },
                    new Combustible { CombustibleId = 4, Codigo = "G98E5", Nombre = "Gasolina 98 E5" },
                    new Combustible { CombustibleId = 5, Codigo = "G98E10", Nombre = "Gasolina 98 E10" },
                    new Combustible { CombustibleId = 6, Codigo = "GOA", Nombre = "Gasóleo A" },
                    new Combustible { CombustibleId = 7, Codigo = "GOAP", Nombre = "Gasóleo Premium" },
                    new Combustible { CombustibleId = 8, Codigo = "GOB", Nombre = "Gasóleo B" },
                    new Combustible { CombustibleId = 9, Codigo = "GLP", Nombre = "Gases licuados del petróleo" },
                    new Combustible { CombustibleId = 10, Codigo = "GNC", Nombre = "Gas natural comprimido" },
                    new Combustible { CombustibleId = 11, Codigo = "GNL", Nombre = "Gas natural licuado" },
                    new Combustible { CombustibleId = 12, Codigo = "H2", Nombre = "Hidrógeno" },
                    new Combustible { CombustibleId = 13, Codigo = "ADBLUE", Nombre = "AdBlue" },
                    new Combustible { CombustibleId = 14, Codigo = "DREN", Nombre = "Diésel renovable" },
                    new Combustible { CombustibleId = 15, Codigo = "GREN", Nombre = "Gasolina renovable" });
            });
        }
    }
}
