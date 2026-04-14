using Microsoft.EntityFrameworkCore;
using AssetMind.API.Models;

namespace AssetMind.API.Data;

public class AssetMindDbContext(DbContextOptions<AssetMindDbContext> options) : DbContext(options)
{
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<SensorReading> SensorReadings => Set<SensorReading>();
    public DbSet<AnomalyEvent> AnomalyEvents => Set<AnomalyEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Asset
        modelBuilder.Entity<Asset>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Name).HasMaxLength(100).IsRequired();
            e.Property(a => a.Location).HasMaxLength(100);
            e.Property(a => a.Zone).HasMaxLength(50);
            e.Property(a => a.Type).HasConversion<string>();
            e.Property(a => a.Criticality).HasConversion<string>();
        });

        // SensorReading
        modelBuilder.Entity<SensorReading>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => r.AssetId);
            e.HasIndex(r => r.Timestamp);
            e.HasOne(r => r.Asset)
             .WithMany(a => a.Readings)
             .HasForeignKey(r => r.AssetId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // AnomalyEvent
        modelBuilder.Entity<AnomalyEvent>(e =>
        {
            e.HasKey(ae => ae.Id);
            e.HasIndex(ae => ae.AssetId);
            e.HasIndex(ae => ae.Timestamp);
            e.Property(ae => ae.Metric).HasMaxLength(50);
            e.Property(ae => ae.Description).HasMaxLength(500);
            e.Property(ae => ae.Severity).HasConversion<string>();
            e.HasOne(ae => ae.Asset)
             .WithMany(a => a.AnomalyEvents)
             .HasForeignKey(ae => ae.AssetId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
