using Microsoft.EntityFrameworkCore;
using AssetMind.API.Data;
using AssetMind.API.Models;

namespace AssetMind.API.Services;

public class SimulatorService(
    IServiceScopeFactory scopeFactory,
    AnomalyDetectionService anomalyDetection,
    IConfiguration configuration,
    ILogger<SimulatorService> logger) : BackgroundService
{
    // Base sensor profiles per asset type
    private static readonly Dictionary<AssetType, SensorProfile> Profiles = new()
    {
        [AssetType.Pump]        = new(70, 3.0, 5.0, 1450, 85),
        [AssetType.Motor]       = new(65, 2.5, 4.0, 1800, 90),
        [AssetType.Compressor]  = new(80, 4.0, 8.0, 3600, 80),
        [AssetType.Turbine]     = new(75, 3.5, 6.5, 3000, 75),
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalMs     = configuration.GetValue("Simulator:IntervalMs", 1000);
        double spikeChance = configuration.GetValue("Simulator:AnomalySpikeChance", 0.02);

        logger.LogInformation("SimulatorService starting — interval {IntervalMs}ms, spike chance {SpikeChance:P0}",
            intervalMs, spikeChance);

        // Load assets once; they don't change at runtime
        List<Asset> assets;
        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetMindDbContext>();
            assets = await db.Assets.AsNoTracking().ToListAsync(stoppingToken);
        }

        if (assets.Count == 0)
        {
            logger.LogWarning("SimulatorService: no assets found — skipping simulation.");
            return;
        }

        logger.LogInformation("SimulatorService: simulating {Count} assets", assets.Count);

        var rng = new Random();

        while (!stoppingToken.IsCancellationRequested)
        {
            var tick = DateTime.UtcNow;
            var readings  = new List<SensorReading>(assets.Count);
            var anomalies = new List<AnomalyEvent>();

            foreach (var asset in assets)
            {
                var profile = Profiles[asset.Type];
                var reading = GenerateReading(asset, profile, tick, rng, spikeChance);
                readings.Add(reading);

                var anomaly = anomalyDetection.Evaluate(reading);
                if (anomaly != null)
                    anomalies.Add(anomaly);
            }

            // Persist in a short-lived scope to avoid long-lived DbContext
            using (var scope = scopeFactory.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AssetMindDbContext>();
                db.SensorReadings.AddRange(readings);
                if (anomalies.Count > 0)
                    db.AnomalyEvents.AddRange(anomalies);
                await db.SaveChangesAsync(stoppingToken);
            }

            if (anomalies.Count > 0)
                logger.LogDebug("Tick {Tick}: {ReadingCount} readings, {AnomalyCount} anomalies",
                    tick, readings.Count, anomalies.Count);

            await Task.Delay(intervalMs, stoppingToken);
        }
    }

    private static SensorReading GenerateReading(
        Asset asset, SensorProfile p, DateTime timestamp, Random rng, double spikeChance)
    {
        bool spike = rng.NextDouble() < spikeChance;

        return new SensorReading
        {
            AssetId     = asset.Id,
            Timestamp   = timestamp,
            Temperature = Jitter(p.BaseTemp,        3.0,  spike ? 40.0 : 0, rng),
            Vibration   = Jitter(p.BaseVibration,   0.5,  spike ? 10.0 : 0, rng),
            Pressure    = Jitter(p.BasePressure,     0.4,  spike ? 6.0  : 0, rng),
            RPM         = Jitter(p.BaseRPM,          50.0, spike ? 500.0: 0, rng),
            OilLevel    = Math.Clamp(Jitter(p.BaseOilLevel, 1.0, spike ? -30.0 : 0, rng), 0, 100),
        };
    }

    /// Applies Gaussian-ish noise around a base value, plus an optional deterministic spike offset.
    private static double Jitter(double @base, double noise, double spike, Random rng) =>
        @base + (rng.NextDouble() - 0.5) * 2 * noise + spike;
}

/// Baseline sensor values for each asset type.
internal record SensorProfile(
    double BaseTemp,
    double BaseVibration,
    double BasePressure,
    double BaseRPM,
    double BaseOilLevel);
