using Microsoft.EntityFrameworkCore;
using AssetMind.API.Models;

namespace AssetMind.API.Data;

public static class DatabaseSeeder
{
    private static readonly string[] Locations =
        ["Plant A", "Plant B", "Plant C", "Offshore Platform 1", "Offshore Platform 2"];

    private static readonly string[] Zones =
        ["Zone 1", "Zone 2", "Zone 3", "Zone 4", "Zone 5"];

    public static async Task SeedAsync(AssetMindDbContext db)
    {
        if (await db.Assets.AnyAsync())
            return;

        var rng = new Random(42);
        var assets = new List<Asset>();
        var assetTypes = Enum.GetValues<AssetType>();
        var criticalities = Enum.GetValues<Criticality>();

        int counter = 1;
        foreach (var type in assetTypes)
        {
            int count = type switch
            {
                AssetType.Pump => 25,
                AssetType.Motor => 20,
                AssetType.Compressor => 15,
                AssetType.Turbine => 15,
                _ => 10
            };

            for (int i = 1; i <= count; i++, counter++)
            {
                assets.Add(new Asset
                {
                    Name = $"{type}-{counter:D3}",
                    Type = type,
                    Location = Locations[rng.Next(Locations.Length)],
                    Zone = Zones[rng.Next(Zones.Length)],
                    Criticality = criticalities[rng.Next(criticalities.Length)],
                    InstallationDate = DateTime.UtcNow.AddDays(-rng.Next(365, 3650))
                });
            }
        }

        db.Assets.AddRange(assets);
        await db.SaveChangesAsync();
    }
}
