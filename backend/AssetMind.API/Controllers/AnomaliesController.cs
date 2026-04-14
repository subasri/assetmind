using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AssetMind.API.Data;
using AssetMind.API.Models;

namespace AssetMind.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnomaliesController(AssetMindDbContext db) : ControllerBase
{
    /// <summary>
    /// Paginated list of anomaly events.
    /// Query params: assetId, severity (Warning|Critical), dateFrom, dateTo, page, pageSize.
    /// </summary>
    [HttpGet]
    public async Task<PagedResult<AnomalyEventDto>> GetAnomalies(
        [FromQuery] int? assetId,
        [FromQuery] string? severity,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        pageSize = Math.Clamp(pageSize, 1, 500);
        page     = Math.Max(page, 1);

        var query = db.AnomalyEvents
            .AsNoTracking()
            .Include(ae => ae.Asset)
            .AsQueryable();

        if (assetId.HasValue)   query = query.Where(ae => ae.AssetId == assetId.Value);
        if (dateFrom.HasValue)  query = query.Where(ae => ae.Timestamp >= dateFrom.Value);
        if (dateTo.HasValue)    query = query.Where(ae => ae.Timestamp <= dateTo.Value);
        if (!string.IsNullOrWhiteSpace(severity) &&
            Enum.TryParse<Severity>(severity, true, out var sev))
            query = query.Where(ae => ae.Severity == sev);

        int total = await query.CountAsync();

        var items = await query
            .OrderByDescending(ae => ae.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ae => new AnomalyEventDto(
                ae.Id, ae.AssetId, ae.Asset.Name,
                ae.Timestamp, ae.Metric, ae.Value,
                ae.Severity.ToString(), ae.Description))
            .ToListAsync();

        return new PagedResult<AnomalyEventDto>(items, total, page, pageSize);
    }

    /// <summary>Returns the anomaly timeline for a single asset (newest first).</summary>
    [HttpGet("asset/{assetId:int}")]
    public async Task<ActionResult<IEnumerable<AnomalyEventDto>>> GetByAsset(
        int assetId,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        [FromQuery] int limit = 200)
    {
        var asset = await db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == assetId);
        if (asset is null) return NotFound();

        var query = db.AnomalyEvents
            .AsNoTracking()
            .Where(ae => ae.AssetId == assetId);

        if (dateFrom.HasValue) query = query.Where(ae => ae.Timestamp >= dateFrom.Value);
        if (dateTo.HasValue)   query = query.Where(ae => ae.Timestamp <= dateTo.Value);

        var items = await query
            .OrderByDescending(ae => ae.Timestamp)
            .Take(Math.Clamp(limit, 1, 1000))
            .Select(ae => new AnomalyEventDto(
                ae.Id, ae.AssetId, asset.Name,
                ae.Timestamp, ae.Metric, ae.Value,
                ae.Severity.ToString(), ae.Description))
            .ToListAsync();

        return Ok(items);
    }

    /// <summary>Health summary — count of anomalies by severity across all assets.</summary>
    [HttpGet("summary")]
    public async Task<object> GetSummary()
    {
        var counts = await db.AnomalyEvents
            .GroupBy(ae => ae.Severity)
            .Select(g => new { Severity = g.Key.ToString(), Count = g.Count() })
            .ToListAsync();

        return new { Counts = counts };
    }
}
