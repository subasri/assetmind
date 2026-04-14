using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AssetMind.API.Data;
using AssetMind.API.Models;

namespace AssetMind.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReadingsController(AssetMindDbContext db) : ControllerBase
{
    /// <summary>
    /// Paginated, filterable list of sensor readings.
    /// Query params: assetId, dateFrom, dateTo, page (1-based), pageSize (default 50, max 500).
    /// </summary>
    [HttpGet]
    public async Task<PagedResult<SensorReadingDto>> GetReadings(
        [FromQuery] int? assetId,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        pageSize = Math.Clamp(pageSize, 1, 500);
        page     = Math.Max(page, 1);

        var query = db.SensorReadings
            .AsNoTracking()
            .Include(r => r.Asset)
            .AsQueryable();

        if (assetId.HasValue)    query = query.Where(r => r.AssetId == assetId.Value);
        if (dateFrom.HasValue)   query = query.Where(r => r.Timestamp >= dateFrom.Value);
        if (dateTo.HasValue)     query = query.Where(r => r.Timestamp <= dateTo.Value);

        int total = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new SensorReadingDto(
                r.Id, r.AssetId, r.Asset.Name, r.Timestamp,
                r.Temperature, r.Vibration, r.Pressure, r.RPM, r.OilLevel))
            .ToListAsync();

        return new PagedResult<SensorReadingDto>(items, total, page, pageSize);
    }

    /// <summary>
    /// Returns readings for a single asset (optionally filtered by date range).
    /// Useful for asset detail charts — defaults to last 24 h.
    /// </summary>
    [HttpGet("asset/{assetId:int}")]
    public async Task<IEnumerable<SensorReadingDto>> GetByAsset(
        int assetId,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo)
    {
        dateFrom ??= DateTime.UtcNow.AddHours(-24);
        dateTo   ??= DateTime.UtcNow;

        var asset = await db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == assetId);
        if (asset is null) return [];

        return await db.SensorReadings
            .AsNoTracking()
            .Where(r => r.AssetId == assetId
                     && r.Timestamp >= dateFrom
                     && r.Timestamp <= dateTo)
            .OrderBy(r => r.Timestamp)
            .Select(r => new SensorReadingDto(
                r.Id, r.AssetId, asset.Name, r.Timestamp,
                r.Temperature, r.Vibration, r.Pressure, r.RPM, r.OilLevel))
            .ToListAsync();
    }

    /// <summary>Exports all matching readings as a CSV file.</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Export(
        [FromQuery] int? assetId,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo)
    {
        var query = db.SensorReadings
            .AsNoTracking()
            .Include(r => r.Asset)
            .AsQueryable();

        if (assetId.HasValue)  query = query.Where(r => r.AssetId == assetId.Value);
        if (dateFrom.HasValue) query = query.Where(r => r.Timestamp >= dateFrom.Value);
        if (dateTo.HasValue)   query = query.Where(r => r.Timestamp <= dateTo.Value);

        var readings = await query.OrderByDescending(r => r.Timestamp).ToListAsync();

        var csv = new StringBuilder();
        csv.AppendLine("Id,AssetId,AssetName,Timestamp,Temperature,Vibration,Pressure,RPM,OilLevel");
        foreach (var r in readings)
            csv.AppendLine($"{r.Id},{r.AssetId},{r.Asset.Name},{r.Timestamp:O}," +
                           $"{r.Temperature:F2},{r.Vibration:F2},{r.Pressure:F2},{r.RPM:F0},{r.OilLevel:F1}");

        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", "readings.csv");
    }
}
