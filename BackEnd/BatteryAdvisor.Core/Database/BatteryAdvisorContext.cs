using BatteryAdvisor.Core.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace BatteryAdvisor.Core.Database;

public class BatteryAdvisorContext : DbContext
{
    public DbSet<ConfigurationModel> Configurations { get; set; } = null!;
    public DbSet<EnergyHistoryModel> EnergyHistory { get; set; } = null!;

    public BatteryAdvisorContext(DbContextOptions<BatteryAdvisorContext> options) : base(options)
    {   
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ConfigurationModel>()
            .HasIndex(x => x.Name)
            .IsUnique();

        modelBuilder.Entity<EnergyHistoryModel>()
            .HasIndex(x => new { x.EntityId, x.EntityType, x.Year, x.Month })
            .IsUnique();
    }
}