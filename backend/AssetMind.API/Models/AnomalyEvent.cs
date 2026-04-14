namespace AssetMind.API.Models;

public enum Severity { Warning, Critical }

public class AnomalyEvent
{
    public long Id { get; set; }
    public int AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public DateTime Timestamp { get; set; }
    public string Metric { get; set; } = string.Empty;  // e.g. "Temperature"
    public double Value { get; set; }
    public Severity Severity { get; set; }
    public string Description { get; set; } = string.Empty;
}
