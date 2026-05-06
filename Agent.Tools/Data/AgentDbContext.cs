using Agent.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Agent.Tools.Data;

public class AgentDbContext : DbContext
{
    public DbSet<MigrationMonitorLog> MigrationMonitorLogs { get; set; } = null!;

    public AgentDbContext(DbContextOptions<AgentDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MigrationMonitorLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.SessionId).HasMaxLength(32).IsRequired();
            e.Property(x => x.Decision).HasMaxLength(50).IsRequired();
            e.Property(x => x.Mensaje).HasMaxLength(1000);
            e.Property(x => x.DiferenciaTotal).HasColumnType("decimal(18,2)");
            e.HasIndex(x => x.SessionId);
        });
    }
}
