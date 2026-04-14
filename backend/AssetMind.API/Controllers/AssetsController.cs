using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AssetMind.API.Data;
using AssetMind.API.Models;

namespace AssetMind.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssetsController(AssetMindDbContext db) : ControllerBase
{
    /// <summary>Returns all assets with their latest reading.</summary>
    [HttpGet]
    public async Task<IEnumerable<AssetDetailDto>> GetAll()
    {
        var assets = await db.Assets.AsNoTracking().ToListAsync();

        // Fetch the latest reading id per asset in one query
        var latestIds = await db.SensorReadings
            .GroupBy(r => r.AssetId)
            .Select(g => g.OrderByDescending(r => r.Timestamp).First().Id)
            .ToListAsync();

        var latestReadings = await db.SensorReadings
            .AsNoTracking()
            .Where(r => latestIds.Contains(r.Id))
            .Include(r => r.Asset)
            .ToDictionaryAsync(r => r.AssetId);

        var anomalyCounts = await db.AnomalyEvents
            .GroupBy(ae => ae.AssetId)
            .Select(g => new { AssetId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AssetId, x => x.Count);

        return assets.Select(a => new AssetDetailDto(
            a.Id, a.Name, a.Type.ToString(), a.Location, a.Zone,
            a.Criticality.ToString(), a.InstallationDate,
            latestReadings.TryGetValue(a.Id, out var r) ? MapReading(r, a.Name) : null,
            anomalyCounts.GetValueOrDefault(a.Id, 0)));
    }

    /// <summary>Returns one asset with its latest reading and anomaly count.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AssetDetailDto>> GetById(int id)
    {
        var asset = await db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (asset is null) return NotFound();

        var latest = await db.SensorReadings
            .AsNoTracking()
            .Where(r => r.AssetId == id)
            .OrderByDescending(r => r.Timestamp)
            .FirstOrDefaultAsync();

        int anomalyCount = await db.AnomalyEvents.CountAsync(ae => ae.AssetId == id);

        return new AssetDetailDto(
            asset.Id, asset.Name, asset.Type.ToString(),
            asset.Location, asset.Zone, asset.Criticality.ToString(),
            asset.InstallationDate,
            latest is not null ? MapReading(latest, asset.Name) : null,
            anomalyCount);
    }

    private static SensorReadingDto MapReading(SensorReading r, string assetName) =>
        new(r.Id, r.AssetId, assetName, r.Timestamp,
            r.Temperature, r.Vibration, r.Pressure, r.RPM, r.OilLevel);
}
