namespace AssetMind.API.Models;

public enum AssetType { Pump, Motor, Compressor, Turbine }
public enum Criticality { Low, Medium, High }

public class Asset
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public AssetType Type { get; set; }
    public string Location { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public Criticality Criticality { get; set; }
    public DateTime InstallationDate { get; set; }

    public ICollection<SensorReading> Readings { get; set; } = [];
    public ICollection<AnomalyEvent> AnomalyEvents { get; set; } = [];
}
