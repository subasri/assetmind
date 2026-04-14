namespace AssetMind.API.Models;

// ── Assets ─────────────────────────────────────────────────────────────────

public record AssetDto(
    int Id,
    string Name,
    string Type,
    string Location,
    string Zone,
    string Criticality,
    DateTime InstallationDate);

public record AssetDetailDto(
    int Id,
    string Name,
    string Type,
    string Location,
    string Zone,
    string Criticality,
    DateTime InstallationDate,
    SensorReadingDto? LatestReading,
    int AnomalyCount);

// ── Sensor Readings ─────────────────────────────────────────────────────────

public record SensorReadingDto(
    long Id,
    int AssetId,
    string AssetName,
    DateTime Timestamp,
    double Temperature,
    double Vibration,
    double Pressure,
    double RPM,
    double OilLevel);

// ── Anomaly Events ──────────────────────────────────────────────────────────

public record AnomalyEventDto(
    long Id,
    int AssetId,
    string AssetName,
    DateTime Timestamp,
    string Metric,
    double Value,
    string Severity,
    string Description);

// ── Pagination wrapper ──────────────────────────────────────────────────────

public record PagedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int Page,
    int PageSize);
