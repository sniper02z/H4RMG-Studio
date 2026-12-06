using System.Text.Json;

namespace H4Rmg.Catalog;

/// <summary>
/// Editable spawn weights loaded from templates/spawn_weights.json.
/// Allows players to fine-tune relative spawn probabilities of pickups, artifacts, power-up buildings,
/// creature banks, and water objects without recompiling.
/// </summary>
public sealed class RmgSpawnWeights
{
    public Dictionary<string, int> Pickups { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> PowerUpBuildings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> CreatureBanks { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> WaterObjects { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static RmgSpawnWeights LoadOrDefault(string? path = null)
    {
        string? resolved = path;
        if (string.IsNullOrWhiteSpace(resolved) || !File.Exists(resolved))
        {
            string[] candidates =
            [
                Path.Combine(AppContext.BaseDirectory, "templates", "spawn_weights.json"),
                Path.Combine(Environment.CurrentDirectory, "templates", "spawn_weights.json"),
                @"d:\Downloads\h4project\templates\spawn_weights.json"
            ];
            resolved = candidates.FirstOrDefault(File.Exists);
        }

        if (resolved != null && File.Exists(resolved))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<RmgSpawnWeights>(
                    File.ReadAllText(resolved),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip });
                if (loaded != null)
                {
                    loaded.Pickups = new Dictionary<string, int>(loaded.Pickups, StringComparer.OrdinalIgnoreCase);
                    loaded.PowerUpBuildings = new Dictionary<string, int>(loaded.PowerUpBuildings, StringComparer.OrdinalIgnoreCase);
                    loaded.CreatureBanks = new Dictionary<string, int>(loaded.CreatureBanks, StringComparer.OrdinalIgnoreCase);
                    loaded.WaterObjects = new Dictionary<string, int>(loaded.WaterObjects, StringComparer.OrdinalIgnoreCase);
                    return loaded;
                }
            }
            catch
            {
                // Fall back to default blueprint weights if JSON has a syntax typo
            }
        }

        return new RmgSpawnWeights();
    }

    public static RmgObjectBlueprint[] Apply(IEnumerable<RmgObjectBlueprint> source, Dictionary<string, int> overrides)
    {
        return source
            .Select(bp => overrides.TryGetValue(bp.Name, out int w) ? bp with { Weight = Math.Max(0, w) } : bp)
            .Where(bp => bp.Weight > 0)
            .ToArray();
    }
}
