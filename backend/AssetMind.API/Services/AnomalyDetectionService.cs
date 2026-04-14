using AssetMind.API.Models;

namespace AssetMind.API.Services;

/// <summary>
/// Stateless service that evaluates a SensorReading for anomalies.
/// Maintains a per-asset, per-metric rolling window in memory for statistical detection.
/// </summary>
public class AnomalyDetectionService
{
    private const int RollingWindowSize = 60;

    // [assetId][metric] -> rolling queue of recent values
    private readonly Dictionary<int, Dictionary<string, Queue<double>>> _windows = [];
    private readonly Lock _lock = new();

    // Threshold rules: (metric, warningThreshold, criticalThreshold)
    private static readonly (string Metric, double Warning, double Critical)[] Thresholds =
    [
        ("Temperature", 95.0, 110.0),
        ("Vibration",   8.5,  12.0),
        ("Pressure",    9.5,  12.0),
    ];

    /// <summary>
    /// Evaluates the reading and returns any AnomalyEvent detected (or null).
    /// Only the most severe event per reading is returned to avoid duplicates.
    /// </summary>
    public AnomalyEvent? Evaluate(SensorReading reading)
    {
        var metrics = new Dictionary<string, double>
        {
            ["Temperature"] = reading.Temperature,
            ["Vibration"]   = reading.Vibration,
            ["Pressure"]    = reading.Pressure,
            ["RPM"]         = reading.RPM,
            ["OilLevel"]    = reading.OilLevel,
        };

        AnomalyEvent? worst = null;

        foreach (var (metric, value) in metrics)
        {
            UpdateWindow(reading.AssetId, metric, value);

            var evt = CheckThreshold(reading, metric, value)
                   ?? CheckStatistical(reading, metric, value);

            if (evt != null && (worst == null || evt.Severity > worst.Severity))
                worst = evt;
        }

        return worst;
    }

    // ── Threshold-based ──────────────────────────────────────────────────────

    private static AnomalyEvent? CheckThreshold(SensorReading reading, string metric, double value)
    {
        foreach (var (m, warning, critical) in Thresholds)
        {
            if (m != metric) continue;

            if (value > critical)
                return MakeEvent(reading, metric, value, Severity.Critical,
                    $"{metric} critically high: {value:F1} (threshold {critical})");

            if (value > warning)
                return MakeEvent(reading, metric, value, Severity.Warning,
                    $"{metric} above warning threshold: {value:F1} (threshold {warning})");
        }
        return null;
    }

    // ── Statistical (> mean + 2σ of rolling window) ───────────────────────────

    private AnomalyEvent? CheckStatistical(SensorReading reading, string metric, double value)
    {
        lock (_lock)
        {
            if (!_windows.TryGetValue(reading.AssetId, out var assetWindows))
                return null;
            if (!assetWindows.TryGetValue(metric, out var window) || window.Count < 10)
                return null;

            var values = window.ToArray();
            double mean = values.Average();
            double stdDev = Math.Sqrt(values.Average(v => Math.Pow(v - mean, 2)));

            if (stdDev < 0.001) return null; // flat signal — skip

            if (value > mean + 2 * stdDev)
                return MakeEvent(reading, metric, value, Severity.Warning,
                    $"{metric} statistical anomaly: {value:F1} (mean {mean:F1}, σ {stdDev:F1})");
        }
        return null;
    }

    // ── Rolling window maintenance ────────────────────────────────────────────

    private void UpdateWindow(int assetId, string metric, double value)
    {
        lock (_lock)
        {
            if (!_windows.TryGetValue(assetId, out var assetWindows))
            {
                assetWindows = [];
                _windows[assetId] = assetWindows;
            }

            if (!assetWindows.TryGetValue(metric, out var queue))
            {
                queue = new Queue<double>();
                assetWindows[metric] = queue;
            }

            queue.Enqueue(value);
            if (queue.Count > RollingWindowSize)
                queue.Dequeue();
        }
    }

    private static AnomalyEvent MakeEvent(
        SensorReading reading, string metric, double value, Severity severity, string desc) =>
        new()
        {
            AssetId     = reading.AssetId,
            Timestamp   = reading.Timestamp,
            Metric      = metric,
            Value       = value,
            Severity    = severity,
            Description = desc
        };
}
