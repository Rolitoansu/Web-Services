using MIW.WS.TrabajoFinal.Logging.Model;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Logging.Data
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options) { }

        public DbSet<Log> Logs => Set<Log>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Log>(e =>
            {
                e.HasIndex(l => l.Date);
                e.HasIndex(l => new { l.Service, l.Date });
                e.HasIndex(l => new { l.Level, l.Date });
            });
        }
    }
}
