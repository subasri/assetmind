namespace AssetMind.API.Models;

public class SensorReading
{
    public long Id { get; set; }
    public int AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public DateTime Timestamp { get; set; }

    // Sensor metrics
    public double Temperature { get; set; }   // °C
    public double Vibration { get; set; }     // mm/s
    public double Pressure { get; set; }      // bar
    public double RPM { get; set; }
    public double OilLevel { get; set; }      // %
}
