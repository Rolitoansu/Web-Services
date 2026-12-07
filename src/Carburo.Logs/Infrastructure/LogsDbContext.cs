using Carburo.Logs.Domain;
using Microsoft.EntityFrameworkCore;

namespace Carburo.Logs.Infrastructure;

public class LogsDbContext(DbContextOptions<LogsDbContext> options) : DbContext(options)
{
    public DbSet<LogEntry> Logs => Set<LogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LogEntry>(e =>
        {
            e.ToTable("Logs");
            e.Property(l => l.Service).HasMaxLength(64);
            e.Property(l => l.Level).HasMaxLength(16);
            e.Property(l => l.Category).HasMaxLength(256);
            e.Property(l => l.CorrelationId).HasMaxLength(64);
            e.HasIndex(l => l.Timestamp);
            e.HasIndex(l => new { l.Service, l.Timestamp });
            e.HasIndex(l => new { l.LevelValue, l.Timestamp });
            e.HasIndex(l => l.CorrelationId);
        });
    }
}
