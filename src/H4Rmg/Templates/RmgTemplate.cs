using System.Text.Json;
using System.Text.Json.Serialization;
using H4Core.Data;
using H4Core.Maps;

namespace H4Rmg.Templates;

public enum ZoneType
{
    PlayerStart,
    Neutral,
    Treasure
}

public enum GeographyMode
{
    InlandLakes,
    OneBigIsland,
    FourIslands,
    TwoContinents,
    HighlandLake,
    // Civilization-inspired map scripts!
    InlandSea,       // Civ "Inland Sea": huge central sea surrounded by a ring of continents
    Archipelago,     // Civ "Archipelago": open ocean dotted with lush islands & treasure islets
    RingWorld,       // Civ "Ring / Donut": giant continental ring with inner sea + outer ocean
    FractalPangaea,  // Civ "Fractal Pangaea": wild FBM fractal coastline with deep bays & peninsulas
    Fjords           // Civ "Fjords": deep sea fjords cutting far inland dividing dramatic peninsulas
}

public enum TeamMode
{
    FreeForAll,
    Coop2v2VsAi, // Red+Blue (Humans) vs Green+Orange (AI) — 2v2 Couch Co-op Hotseat!
    Teams2v2,    // Red+Blue vs Green+Orange (all selectable Human/AI)
    Coop3v3VsAi, // Red+Blue+Green (Humans) vs Orange+Purple+Teal (AI) — 3v3 Grand Co-op!
    Teams3v3     // Red+Blue+Green vs Orange+Purple+Teal (all selectable Human/AI)
}

public sealed class ZoneSpec
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public ZoneType Type { get; set; } = ZoneType.Neutral;
    public int? OwnerPlayerIndex { get; set; } // 0..5 for PlayerStart
    public double AnchorX { get; set; } = 0.5; // 0..1 inside diamond
    public double AnchorY { get; set; } = 0.5;
    public double Weight { get; set; } = 1.0;
    public H4Terrain Terrain { get; set; } = H4Terrain.GrassDry;
    public int NeutralTowns { get; set; } = 0;
    public bool GuaranteedWoodAndOre { get; set; } = false;
    public int RareMines { get; set; } = 1;
    public int GoldMines { get; set; } = 0;
    public int TreasureBudget { get; set; } = 15000;
    public int MinGuardValue { get; set; } = 1500;
    public int MaxGuardValue { get; set; } = 6000;
}

public sealed class ZoneConnection
{
    public int FromZoneId { get; set; }
    public int ToZoneId { get; set; }
    public int GuardValue { get; set; } = 8000;
    public bool HasRoad { get; set; } = true;
    public bool IsPortal { get; set; } = false;
}

public sealed class RmgTemplate
{
    public string Name { get; set; } = "Default";
    public string Description { get; set; } = "";
    public H4MapSize MapSize { get; set; } = H4MapSize.Medium;
    public GeographyMode Geography { get; set; } = GeographyMode.InlandLakes;
    public bool EnablePortals { get; set; } = true;
    public bool AntiStealGuards { get; set; } = false;
    public bool HasUnderground { get; set; } = false;
    public int PlayerCount { get; set; } = 2;
    public List<ZoneSpec> Zones { get; set; } = new();
    public List<ZoneConnection> Connections { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOpts);
    public static RmgTemplate FromJson(string json) =>
        JsonSerializer.Deserialize<RmgTemplate>(json, JsonOpts)
        ?? throw new InvalidDataException("Invalid RMG template JSON.");
}

public static class RmgTemplates
{
    /// <summary>
    /// 1v1 Medium map inspired by Jebus Cross:
    ///   - 2 rich player start zones (NW & SE)
    ///   - 2 side neutral/expansion zones (NE & SW)
    ///   - 1 central high-value desert/volcanic Treasure Zone with guarded passes
    /// </summary>
    public static RmgTemplate CreateJebus1v1Medium() => new()
    {
        Name = "H4 Jebus 1v1 (Medium)",
        Description = "Balanced 1v1 template: two rich starting zones, two side expansions, and a high-value central treasure zone.",
        MapSize = H4MapSize.Medium,
        HasUnderground = false,
        PlayerCount = 2,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "Red Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.34, AnchorY = 0.28, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 0,
                TreasureBudget = 22000, MinGuardValue = 800, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 2, Name = "Blue Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.66, AnchorY = 0.72, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 0,
                TreasureBudget = 22000, MinGuardValue = 800, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 3, Name = "Central Treasure", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 1.15, Terrain = H4Terrain.SandDesert,
                NeutralTowns = 1, RareMines = 2, GoldMines = 2,
                TreasureBudget = 55000, MinGuardValue = 6000, MaxGuardValue = 22000
            },
            new ZoneSpec
            {
                Id = 4, Name = "North-East Expansion", Type = ZoneType.Neutral,
                AnchorX = 0.66, AnchorY = 0.30, Weight = 0.9, Terrain = H4Terrain.Snow,
                NeutralTowns = 1, RareMines = 2, GoldMines = 1,
                TreasureBudget = 26000, MinGuardValue = 2500, MaxGuardValue = 9000
            },
            new ZoneSpec
            {
                Id = 5, Name = "South-West Expansion", Type = ZoneType.Neutral,
                AnchorX = 0.34, AnchorY = 0.70, Weight = 0.9, Terrain = H4Terrain.Dirt,
                NeutralTowns = 1, RareMines = 2, GoldMines = 1,
                TreasureBudget = 26000, MinGuardValue = 2500, MaxGuardValue = 9000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 3, GuardValue = 12000, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 3, GuardValue = 12000, HasRoad = true },
            new ZoneConnection { FromZoneId = 1, ToZoneId = 4, GuardValue = 5000, HasRoad = true },
            new ZoneConnection { FromZoneId = 1, ToZoneId = 5, GuardValue = 5000, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 4, GuardValue = 5000, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 5, GuardValue = 5000, HasRoad = true }
        ]
    };

    /// <summary>
    /// 4-player Large map (great for 2v2 Co-op!):
    /// Red + Blue are neighbors on the West/NW side; Green + Orange are neighbors on the East/SE side.
    /// Allies share a flank road, while enemies must clash through the rich Central Treasure Zone!
    /// </summary>
    public static RmgTemplate CreateClassic4PlayerLarge() => new()
    {
        Name = "H4 Crossroads 4P (Large)",
        Description = "Balanced 4-player Large map (ideal for 2v2 Co-op): Red+Blue allies on West, Green+Orange on East, meeting via Central Treasure Zone.",
        MapSize = H4MapSize.Large,
        HasUnderground = false,
        PlayerCount = 4,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "Red Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.38, AnchorY = 0.22, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 2, Name = "Blue Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.22, AnchorY = 0.56, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 3, Name = "Green Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 2,
                AnchorX = 0.78, AnchorY = 0.44, Weight = 1.0, Terrain = H4Terrain.Snow,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 4, Name = "Orange Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 3,
                AnchorX = 0.62, AnchorY = 0.78, Weight = 1.0, Terrain = H4Terrain.Dirt,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 5, Name = "Central Treasure", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 1.25, Terrain = H4Terrain.SandDesert,
                NeutralTowns = 1, RareMines = 3, GoldMines = 2,
                TreasureBudget = 65000, MinGuardValue = 7000, MaxGuardValue = 24000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 5, GuardValue = 13000, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 5, GuardValue = 13000, HasRoad = true },
            new ZoneConnection { FromZoneId = 3, ToZoneId = 5, GuardValue = 13000, HasRoad = true },
            new ZoneConnection { FromZoneId = 4, ToZoneId = 5, GuardValue = 13000, HasRoad = true },
            // Ally flank roads (automatically skipped in FFA so enemies never have direct highways!)
            new ZoneConnection { FromZoneId = 1, ToZoneId = 2, GuardValue = 4500, HasRoad = true },
            new ZoneConnection { FromZoneId = 3, ToZoneId = 4, GuardValue = 4500, HasRoad = true }
        ]
    };

    /// <summary>
    /// Fast 1v1 Small map for quick testing and blitz games.
    /// </summary>
    public static RmgTemplate CreateDuel1v1Small() => new()
    {
        Name = "H4 Blitz Duel 1v1 (Small)",
        Description = "Compact 1v1 map with two starting zones and a contested treasure center.",
        MapSize = H4MapSize.Small,
        HasUnderground = false,
        PlayerCount = 2,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "Red Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.36, AnchorY = 0.28, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 1,
                TreasureBudget = 12000, MinGuardValue = 600, MaxGuardValue = 3000
            },
            new ZoneSpec
            {
                Id = 2, Name = "Blue Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.64, AnchorY = 0.72, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 1,
                TreasureBudget = 12000, MinGuardValue = 600, MaxGuardValue = 3000
            },
            new ZoneSpec
            {
                Id = 3, Name = "Center", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 0.9, Terrain = H4Terrain.SandDesert,
                NeutralTowns = 1, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 4000, MaxGuardValue = 12000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 3, GuardValue = 6000, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 3, GuardValue = 6000, HasRoad = true }
        ]
    };

    /// <summary>
    /// 1v1 Medium map on One Big Island surrounded by navigable ocean, sandy beaches, shipyards & sea treasures.
    /// </summary>
    public static RmgTemplate CreateOneBigIsland2PMedium() => new()
    {
        Name = "H4 One Big Island 1v1 (Medium)",
        Description = "One large organic island surrounded by deep ocean, beaches, coastal shipyards, and rich sea treasures.",
        MapSize = H4MapSize.Medium,
        Geography = GeographyMode.OneBigIsland,
        PlayerCount = 2,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "West Coast Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.36, AnchorY = 0.36, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 20000, MinGuardValue = 800, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 2, Name = "East Coast Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.64, AnchorY = 0.64, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 20000, MinGuardValue = 800, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 3, Name = "Island Heart", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 1.1, Terrain = H4Terrain.SandDesert,
                NeutralTowns = 1, RareMines = 2, GoldMines = 2,
                TreasureBudget = 48000, MinGuardValue = 5500, MaxGuardValue = 20000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 3, GuardValue = 10000, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 3, GuardValue = 10000, HasRoad = true }
        ]
    };

    /// <summary>
    /// 4-player Large Archipelago: 4 player islands + central Treasure Island separated by navigable sea, with Shipyards!
    /// </summary>
    public static RmgTemplate CreateFourIslands4PLarge() => new()
    {
        Name = "H4 Four Islands 4P (Large)",
        Description = "4 separate player islands + central Treasure Island in an open ocean, each with coastal Shipyards and sea loot.",
        MapSize = H4MapSize.Large,
        Geography = GeographyMode.FourIslands,
        PlayerCount = 4,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "North-West Island", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.36, AnchorY = 0.24, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5500
            },
            new ZoneSpec
            {
                Id = 2, Name = "South-East Island", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.64, AnchorY = 0.76, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5500
            },
            new ZoneSpec
            {
                Id = 3, Name = "South-West Island", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 2,
                AnchorX = 0.24, AnchorY = 0.60, Weight = 1.0, Terrain = H4Terrain.Snow,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5500
            },
            new ZoneSpec
            {
                Id = 4, Name = "North-East Island", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 3,
                AnchorX = 0.76, AnchorY = 0.40, Weight = 1.0, Terrain = H4Terrain.Dirt,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5500
            },
            new ZoneSpec
            {
                Id = 5, Name = "Treasure Atoll", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 0.85, Terrain = H4Terrain.SandDesert,
                NeutralTowns = 1, RareMines = 2, GoldMines = 2,
                TreasureBudget = 60000, MinGuardValue = 7000, MaxGuardValue = 24000
            }
        ],
        Connections = [] // Naval connections via coastal Shipyards!
    };

    /// <summary>
    /// 1v1 Medium map: Two Continents separated by a navigable central sea channel, with Shipyards on both coasts.
    /// </summary>
    public static RmgTemplate CreateTwoContinents2PMedium() => new()
    {
        Name = "H4 Two Continents 1v1 (Medium)",
        Description = "Two rich continents separated by a central navigable sea strait with Shipyards and sea treasures.",
        MapSize = H4MapSize.Medium,
        Geography = GeographyMode.TwoContinents,
        PlayerCount = 2,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "West Continent Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.30, AnchorY = 0.36, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 22000, MinGuardValue = 800, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 2, Name = "West Continent North", Type = ZoneType.Neutral,
                AnchorX = 0.32, AnchorY = 0.64, Weight = 0.9, Terrain = H4Terrain.Dirt,
                NeutralTowns = 1, RareMines = 2, GoldMines = 1,
                TreasureBudget = 26000, MinGuardValue = 2500, MaxGuardValue = 9000
            },
            new ZoneSpec
            {
                Id = 3, Name = "East Continent Start", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.70, AnchorY = 0.64, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 22000, MinGuardValue = 800, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 4, Name = "East Continent South", Type = ZoneType.Neutral,
                AnchorX = 0.68, AnchorY = 0.36, Weight = 0.9, Terrain = H4Terrain.Snow,
                NeutralTowns = 1, RareMines = 2, GoldMines = 1,
                TreasureBudget = 26000, MinGuardValue = 2500, MaxGuardValue = 9000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 2, GuardValue = 5000, HasRoad = true },
            new ZoneConnection { FromZoneId = 3, ToZoneId = 4, GuardValue = 5000, HasRoad = true }
        ]
    };

    /// <summary>
    /// 1v1 Medium map inspired by 'Beyond the lake.h4c': a raised highland plateau lake in the center
    /// with 4 scenic downhill rivers flowing out into the surrounding valleys!
    /// </summary>
    public static RmgTemplate CreateHighlandLake2PMedium() => new()
    {
        Name = "H4 Highland Lake 1v1 (Medium)",
        Description = "Inspired by Beyond the Lake: a raised central mountain plateau lake with 4 downhill outflow rivers into surrounding valleys.",
        MapSize = H4MapSize.Medium,
        Geography = GeographyMode.HighlandLake,
        PlayerCount = 2,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "North-West Valley", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.32, AnchorY = 0.28, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 22000, MinGuardValue = 800, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 2, Name = "South-East Valley", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.68, AnchorY = 0.72, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 2,
                TreasureBudget = 22000, MinGuardValue = 800, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 3, Name = "North-East Highland", Type = ZoneType.Neutral,
                AnchorX = 0.68, AnchorY = 0.28, Weight = 0.95, Terrain = H4Terrain.Snow,
                NeutralTowns = 1, RareMines = 2, GoldMines = 1,
                TreasureBudget = 32000, MinGuardValue = 3500, MaxGuardValue = 12000
            },
            new ZoneSpec
            {
                Id = 4, Name = "South-West Highland", Type = ZoneType.Neutral,
                AnchorX = 0.32, AnchorY = 0.72, Weight = 0.95, Terrain = H4Terrain.Dirt,
                NeutralTowns = 1, RareMines = 2, GoldMines = 1,
                TreasureBudget = 32000, MinGuardValue = 3500, MaxGuardValue = 12000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 3, GuardValue = 6500, HasRoad = true },
            new ZoneConnection { FromZoneId = 1, ToZoneId = 4, GuardValue = 6500, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 3, GuardValue = 6500, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 4, GuardValue = 6500, HasRoad = true }
        ]
    };

    /// <summary>
    /// 4-player Large Portal Arena: 4 mountain-walled starting valleys connected to the central Treasure Zone
    /// ONLY via guarded Two-Way Portals (Gateways 1..4)!
    /// </summary>
    public static RmgTemplate CreatePortalArena4PLarge() => new()
    {
        Name = "H4 Portal Arena 4P (Large)",
        Description = "4 mountain-walled player valleys connected to the central Treasure Arena exclusively through guarded Two-Way Portals.",
        MapSize = H4MapSize.Large,
        Geography = GeographyMode.InlandLakes,
        EnablePortals = true,
        PlayerCount = 4,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "Red Sanctuary", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.40, AnchorY = 0.22, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 2, Name = "Blue Sanctuary", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.60, AnchorY = 0.78, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 3, Name = "Green Sanctuary", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 2,
                AnchorX = 0.22, AnchorY = 0.56, Weight = 1.0, Terrain = H4Terrain.Snow,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 4, Name = "Orange Sanctuary", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 3,
                AnchorX = 0.78, AnchorY = 0.44, Weight = 1.0, Terrain = H4Terrain.Dirt,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 900, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 5, Name = "Central Portal Arena", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 1.25, Terrain = H4Terrain.SandDesert,
                NeutralTowns = 1, RareMines = 3, GoldMines = 2,
                TreasureBudget = 70000, MinGuardValue = 7500, MaxGuardValue = 25000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 5, GuardValue = 11000, HasRoad = false, IsPortal = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 5, GuardValue = 11000, HasRoad = false, IsPortal = true },
            new ZoneConnection { FromZoneId = 3, ToZoneId = 5, GuardValue = 11000, HasRoad = false, IsPortal = true },
            new ZoneConnection { FromZoneId = 4, ToZoneId = 5, GuardValue = 11000, HasRoad = false, IsPortal = true }
        ]
    };

    /// <summary>
    /// Asymmetric 4P Large: Red starts in a small rugged mountain citadel (Weight 0.55) with fewer lands,
    /// while other players control larger sprawling realms. Classic siege / underdog adventure!
    /// </summary>
    public static RmgTemplate CreateAsymmetricSiege4PLarge() => new()
    {
        Name = "H4 Asymmetric Siege 4P (Large)",
        Description = "Unbalanced template: Red is penned into a small rugged mountain citadel while other players rule sprawling empires.",
        MapSize = H4MapSize.Large,
        Geography = GeographyMode.InlandLakes,
        HasUnderground = true,
        EnablePortals = true,
        PlayerCount = 4,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "Small Citadel (Red)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.28, AnchorY = 0.24, Weight = 0.55, Terrain = H4Terrain.RoughRocky,
                GuaranteedWoodAndOre = true, RareMines = 1, GoldMines = 1,
                TreasureBudget = 14000, MinGuardValue = 600, MaxGuardValue = 3500
            },
            new ZoneSpec
            {
                Id = 2, Name = "Sprawling Empire (Blue)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.72, AnchorY = 0.74, Weight = 1.45, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, NeutralTowns = 1, RareMines = 3, GoldMines = 1,
                TreasureBudget = 36000, MinGuardValue = 700, MaxGuardValue = 6000
            },
            new ZoneSpec
            {
                Id = 3, Name = "Northern Steppe (Green)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 2,
                AnchorX = 0.74, AnchorY = 0.28, Weight = 1.25, Terrain = H4Terrain.SandDesert,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 28000, MinGuardValue = 700, MaxGuardValue = 5500
            },
            new ZoneSpec
            {
                Id = 4, Name = "Southern Swamps (Orange)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 3,
                AnchorX = 0.26, AnchorY = 0.72, Weight = 1.05, Terrain = H4Terrain.SwampShallow,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 0,
                TreasureBudget = 22000, MinGuardValue = 700, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 5, Name = "Contested Crown Valley", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 1.15, Terrain = H4Terrain.VolcanicCool,
                NeutralTowns = 1, RareMines = 3, GoldMines = 2,
                TreasureBudget = 68000, MinGuardValue = 6500, MaxGuardValue = 26000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 5, GuardValue = 8500, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 5, GuardValue = 11000, HasRoad = true },
            new ZoneConnection { FromZoneId = 3, ToZoneId = 5, GuardValue = 10000, HasRoad = true },
            new ZoneConnection { FromZoneId = 4, ToZoneId = 5, GuardValue = 9500, HasRoad = true },
            new ZoneConnection { FromZoneId = 1, ToZoneId = 3, GuardValue = 14000, HasRoad = false, IsPortal = true }
        ]
    };

    /// <summary>
    /// Unbalanced 4P Large: Wildly uneven territories — one player starts in a lush oasis, another in harsh badlands
    /// with a secret portal into a massive treasure valley!
    /// </summary>
    public static RmgTemplate CreateBarrenWastes4PLarge() => new()
    {
        Name = "H4 Barren Wastes & Oases (Unbalanced 4P)",
        Description = "Sharply uneven starts: lush golden oases vs harsh volcanic badlands with a secret portal straight into a massive treasure basin.",
        MapSize = H4MapSize.Large,
        Geography = GeographyMode.InlandLakes,
        HasUnderground = true,
        EnablePortals = true,
        PlayerCount = 4,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "Harsh Badlands (Red)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.24, AnchorY = 0.44, Weight = 0.65, Terrain = H4Terrain.VolcanicHot,
                GuaranteedWoodAndOre = true, RareMines = 1, GoldMines = 0,
                TreasureBudget = 12000, MinGuardValue = 600, MaxGuardValue = 3200
            },
            new ZoneSpec
            {
                Id = 2, Name = "Golden Oasis (Blue)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.74, AnchorY = 0.56, Weight = 1.40, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, NeutralTowns = 1, RareMines = 3, GoldMines = 2,
                TreasureBudget = 38000, MinGuardValue = 700, MaxGuardValue = 5500
            },
            new ZoneSpec
            {
                Id = 3, Name = "Frozen Frontier (Green)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 2,
                AnchorX = 0.48, AnchorY = 0.22, Weight = 0.90, Terrain = H4Terrain.Snow,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 20000, MinGuardValue = 700, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 4, Name = "Dune Empire (Orange)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 3,
                AnchorX = 0.52, AnchorY = 0.78, Weight = 1.25, Terrain = H4Terrain.SandDesert,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 30000, MinGuardValue = 700, MaxGuardValue = 5500
            },
            new ZoneSpec
            {
                Id = 5, Name = "Sunken Treasure Basin", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 1.35, Terrain = H4Terrain.SwampDeep,
                NeutralTowns = 1, RareMines = 4, GoldMines = 2,
                TreasureBudget = 82000, MinGuardValue = 8000, MaxGuardValue = 28000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 5, GuardValue = 7000, HasRoad = false, IsPortal = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 5, GuardValue = 13000, HasRoad = true },
            new ZoneConnection { FromZoneId = 3, ToZoneId = 5, GuardValue = 9500, HasRoad = true },
            new ZoneConnection { FromZoneId = 4, ToZoneId = 5, GuardValue = 11000, HasRoad = true }
        ]
    };

    /// <summary>
    /// 2v2 Co-op Crusade (Large): Red & Blue allies share a connected homeland valley against Green & Orange AI overlords,
    /// with a huge guarded neutral frontier and central Citadel plateau in between!
    /// </summary>
    public static RmgTemplate CreateCoopCrusade2v2Large() => new()
    {
        Name = "H4 Co-op Crusade 2v2 (Large)",
        Description = "Built for 2v2 Co-op: allied players share a connected homeland valley separated by mountain ridges and a rich plateau from 2 AI overlords.",
        MapSize = H4MapSize.Large,
        Geography = GeographyMode.InlandLakes,
        HasUnderground = true,
        EnablePortals = true,
        PlayerCount = 4,
        Zones =
        [
            new ZoneSpec
            {
                Id = 1, Name = "Allied West (Red)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0,
                AnchorX = 0.30, AnchorY = 0.28, Weight = 1.0, Terrain = H4Terrain.GrassLush,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 600, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 2, Name = "Allied North (Blue)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1,
                AnchorX = 0.54, AnchorY = 0.22, Weight = 1.0, Terrain = H4Terrain.GrassDry,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 24000, MinGuardValue = 600, MaxGuardValue = 4500
            },
            new ZoneSpec
            {
                Id = 3, Name = "Overlord East (Green AI)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 2,
                AnchorX = 0.72, AnchorY = 0.70, Weight = 1.1, Terrain = H4Terrain.VolcanicCool,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 28000, MinGuardValue = 700, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 4, Name = "Overlord South (Orange AI)", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 3,
                AnchorX = 0.46, AnchorY = 0.78, Weight = 1.1, Terrain = H4Terrain.Snow,
                GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1,
                TreasureBudget = 28000, MinGuardValue = 700, MaxGuardValue = 5000
            },
            new ZoneSpec
            {
                Id = 5, Name = "Central Crusade Plateau", Type = ZoneType.Treasure,
                AnchorX = 0.50, AnchorY = 0.50, Weight = 1.25, Terrain = H4Terrain.SandDesert,
                NeutralTowns = 1, RareMines = 3, GoldMines = 2,
                TreasureBudget = 75000, MinGuardValue = 7000, MaxGuardValue = 26000
            }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 2, GuardValue = 3500, HasRoad = true }, // Ally road!
            new ZoneConnection { FromZoneId = 3, ToZoneId = 4, GuardValue = 3500, HasRoad = true }, // Enemy ally road!
            new ZoneConnection { FromZoneId = 1, ToZoneId = 5, GuardValue = 9500, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 5, GuardValue = 9500, HasRoad = true },
            new ZoneConnection { FromZoneId = 3, ToZoneId = 5, GuardValue = 9500, HasRoad = true },
            new ZoneConnection { FromZoneId = 4, ToZoneId = 5, GuardValue = 9500, HasRoad = true }
        ]
    };

    /// <summary>
    /// Labyrinth Realms (4P Large): 7 regions with heavy borders, neutral strongholds, portals, and underground vaults!
    /// </summary>
    public static RmgTemplate CreateLabyrinthRealms4PLarge() => new()
    {
        Name = "H4 Labyrinth Realms 4P (7 Zones, Large)",
        Description = "7 mountainous regions with neutral strongholds, forest mazes, portals, and underground vaults.",
        MapSize = H4MapSize.Large,
        Geography = GeographyMode.InlandLakes,
        HasUnderground = true,
        EnablePortals = true,
        PlayerCount = 4,
        Zones =
        [
            new ZoneSpec { Id = 1, Name = "NW Realm", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0, AnchorX = 0.30, AnchorY = 0.24, Weight = 0.9, Terrain = H4Terrain.GrassLush, GuaranteedWoodAndOre = true, RareMines = 2, TreasureBudget = 20000, MinGuardValue = 600, MaxGuardValue = 4000 },
            new ZoneSpec { Id = 2, Name = "SE Realm", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1, AnchorX = 0.70, AnchorY = 0.76, Weight = 0.9, Terrain = H4Terrain.GrassDry, GuaranteedWoodAndOre = true, RareMines = 2, TreasureBudget = 20000, MinGuardValue = 600, MaxGuardValue = 4000 },
            new ZoneSpec { Id = 3, Name = "SW Realm", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 2, AnchorX = 0.24, AnchorY = 0.66, Weight = 0.9, Terrain = H4Terrain.Snow, GuaranteedWoodAndOre = true, RareMines = 2, TreasureBudget = 20000, MinGuardValue = 600, MaxGuardValue = 4000 },
            new ZoneSpec { Id = 4, Name = "NE Realm", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 3, AnchorX = 0.76, AnchorY = 0.34, Weight = 0.9, Terrain = H4Terrain.SwampShallow, GuaranteedWoodAndOre = true, RareMines = 2, TreasureBudget = 20000, MinGuardValue = 600, MaxGuardValue = 4000 },
            new ZoneSpec { Id = 5, Name = "West Stronghold", Type = ZoneType.Neutral, AnchorX = 0.36, AnchorY = 0.50, Weight = 0.85, Terrain = H4Terrain.Dirt, NeutralTowns = 1, RareMines = 2, GoldMines = 1, TreasureBudget = 32000, MinGuardValue = 4000, MaxGuardValue = 13000 },
            new ZoneSpec { Id = 6, Name = "East Stronghold", Type = ZoneType.Neutral, AnchorX = 0.64, AnchorY = 0.50, Weight = 0.85, Terrain = H4Terrain.RoughRocky, NeutralTowns = 1, RareMines = 2, GoldMines = 1, TreasureBudget = 32000, MinGuardValue = 4000, MaxGuardValue = 13000 },
            new ZoneSpec { Id = 7, Name = "Heart of the Maze", Type = ZoneType.Treasure, AnchorX = 0.50, AnchorY = 0.50, Weight = 1.0, Terrain = H4Terrain.VolcanicHot, RareMines = 3, GoldMines = 2, TreasureBudget = 75000, MinGuardValue = 9000, MaxGuardValue = 28000 }
        ],
        Connections =
        [
            new ZoneConnection { FromZoneId = 1, ToZoneId = 5, GuardValue = 6500, HasRoad = true },
            new ZoneConnection { FromZoneId = 3, ToZoneId = 5, GuardValue = 6500, HasRoad = true },
            new ZoneConnection { FromZoneId = 2, ToZoneId = 6, GuardValue = 6500, HasRoad = true },
            new ZoneConnection { FromZoneId = 4, ToZoneId = 6, GuardValue = 6500, HasRoad = true },
            new ZoneConnection { FromZoneId = 5, ToZoneId = 7, GuardValue = 12000, HasRoad = true },
            new ZoneConnection { FromZoneId = 6, ToZoneId = 7, GuardValue = 12000, HasRoad = true }
        ]
    };

    /// <summary>
    /// Dragon Archipelago (4P XL): Giant naval exploration map with uneven islands, central Dragon Atoll, and whirlpools!
    /// </summary>
    public static RmgTemplate CreateDragonArchipelago4PXL() => new()
    {
        Name = "H4 Dragon Archipelago 4P (XL)",
        Description = "Huge naval archipelago with uneven player islands, shipyards, whirlpools, and a massive central Dragon Atoll.",
        MapSize = H4MapSize.ExtraLarge,
        Geography = GeographyMode.FourIslands,
        HasUnderground = true,
        EnablePortals = true,
        PlayerCount = 4,
        Zones =
        [
            new ZoneSpec { Id = 1, Name = "Emerald Isle", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 0, AnchorX = 0.34, AnchorY = 0.24, Weight = 1.15, Terrain = H4Terrain.GrassLush, GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1, TreasureBudget = 32000, MinGuardValue = 700, MaxGuardValue = 5500 },
            new ZoneSpec { Id = 2, Name = "Amber Isle", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 1, AnchorX = 0.66, AnchorY = 0.76, Weight = 1.0, Terrain = H4Terrain.SandDesert, GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1, TreasureBudget = 30000, MinGuardValue = 700, MaxGuardValue = 5500 },
            new ZoneSpec { Id = 3, Name = "Frost Isle", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 2, AnchorX = 0.24, AnchorY = 0.62, Weight = 0.85, Terrain = H4Terrain.Snow, GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1, TreasureBudget = 26000, MinGuardValue = 700, MaxGuardValue = 5000 },
            new ZoneSpec { Id = 4, Name = "Mire Isle", Type = ZoneType.PlayerStart, OwnerPlayerIndex = 3, AnchorX = 0.76, AnchorY = 0.38, Weight = 1.1, Terrain = H4Terrain.SwampShallow, GuaranteedWoodAndOre = true, RareMines = 2, GoldMines = 1, TreasureBudget = 30000, MinGuardValue = 700, MaxGuardValue = 5500 },
            new ZoneSpec { Id = 5, Name = "Dragon Atoll", Type = ZoneType.Treasure, AnchorX = 0.50, AnchorY = 0.50, Weight = 1.2, Terrain = H4Terrain.VolcanicHot, NeutralTowns = 1, RareMines = 4, GoldMines = 2, TreasureBudget = 95000, MinGuardValue = 9500, MaxGuardValue = 32000 }
        ],
        Connections = []
    };

    public static Dictionary<string, RmgTemplate> GetAllBuiltInTemplates() => new(StringComparer.OrdinalIgnoreCase)
    {
        ["duel"]               = CreateDuel1v1Small(),
        ["jebus"]              = CreateJebus1v1Medium(),
        ["4p"]                 = CreateClassic4PlayerLarge(),
        ["coop-crusade"]       = CreateCoopCrusade2v2Large(),
        ["asymmetric-siege"]   = CreateAsymmetricSiege4PLarge(),
        ["barren-wastes"]      = CreateBarrenWastes4PLarge(),
        ["labyrinth-realms"]   = CreateLabyrinthRealms4PLarge(),
        ["dragon-archipelago"] = CreateDragonArchipelago4PXL(),
        ["one-island"]         = CreateOneBigIsland2PMedium(),
        ["four-islands"]       = CreateFourIslands4PLarge(),
        ["two-continents"]     = CreateTwoContinents2PMedium(),
        ["highland-lake"]      = CreateHighlandLake2PMedium(),
        ["portal-arena"]       = CreatePortalArena4PLarge()
    };

    /// <summary>
    /// Dynamically builds a clean, geography-aware template for ANY player count (2..6),
    /// ANY GeographyMode, and ANY Zone Style ("classic", "jebus", "scarce", "asymmetric", "portal-arena").
    /// </summary>
    public static RmgTemplate CreateDynamicTemplate(int playerCount, GeographyMode geography, string zoneStyleKey, bool en = false)
    {
        int n = Math.Clamp(playerCount, 2, 6);
        string[] colorNames = ["Red", "Blue", "Green", "Orange", "Purple", "Teal"];
        H4Terrain[] defaultTerrains =
        [
            H4Terrain.GrassLush, H4Terrain.GrassDry, H4Terrain.Snow,
            H4Terrain.Dirt, H4Terrain.SwampShallow, H4Terrain.RoughRocky
        ];

        bool isScarce = zoneStyleKey == "scarce";
        bool isJebus = zoneStyleKey == "jebus";
        bool isAsym = zoneStyleKey == "asymmetric";
        bool isPortal = zoneStyleKey == "portal-arena";
        bool isSiege = zoneStyleKey == "siege-valley";
        bool isExpedition = zoneStyleKey == "expedition";

        string styleName = zoneStyleKey switch
        {
            "jebus"        => en ? "Jebus" : "Супер-центр (Jebus)",
            "scarce"       => en ? "Scarce Frontier" : "Суровые земли",
            "asymmetric"   => en ? "Asymmetric" : "Асимметрия",
            "portal-arena" => en ? "Portal Arena" : "Арена порталов",
            "siege-valley" => en ? "Valley Siege" : "Осада долины",
            "expedition"   => en ? "Heartland Expedition" : "Экспедиция в центр",
            _              => en ? "Classic" : "Классика"
        };

        var tpl = new RmgTemplate
        {
            Name = $"{styleName} ({n}P)",
            Description = $"Dynamic {n}-player {styleName} map on {geography}.",
            MapSize = n >= 5 ? H4MapSize.ExtraLarge : n >= 4 ? H4MapSize.Large : H4MapSize.Medium,
            Geography = geography,
            HasUnderground = true,
            EnablePortals = isPortal || geography is GeographyMode.Archipelago or GeographyMode.FourIslands,
            PlayerCount = n,
            Zones = new List<ZoneSpec>(),
            Connections = new List<ZoneConnection>()
        };

        int startBudget = isScarce ? 12000 : isExpedition ? 16000 : isJebus ? 28000 : 22000;
        int startRare   = isScarce || isExpedition ? 1 : 2;
        int startGold   = isScarce || isExpedition ? 0 : 1;
        int startMaxG   = isScarce ? 3500 : 5000;

        bool hasCenterLand = geography is not (GeographyMode.InlandSea or GeographyMode.RingWorld or GeographyMode.TwoContinents or GeographyMode.HighlandLake);
        bool siegeHasCenterDefender = isSiege && hasCenterLand;

        // Place PlayerStart anchors adapted directly to the chosen Geography & Procedural Scenario Mode!
        for (int i = 0; i < n; i++)
        {
            double ax, ay;
            if (siegeHasCenterDefender && i == 0)
            {
                // Defender holds the fortified Central Valley!
                ax = 0.50;
                ay = 0.50;
            }
            else if (siegeHasCenterDefender)
            {
                // Attackers ring the outer highlands surrounding the valley (staying strictly dry on OneBigIsland!)
                int attCount = Math.Max(1, n - 1);
                double rad = geography == GeographyMode.OneBigIsland ? 0.24 : 0.34;
                double ang = ((i - 1) * Math.PI * 2.0 / attCount) - Math.PI * 0.75;
                ax = Math.Clamp(0.50 + Math.Cos(ang) * rad, 0.16, 0.84);
                ay = Math.Clamp(0.50 + Math.Sin(ang) * rad, 0.16, 0.84);
            }
            else if (geography == GeographyMode.TwoContinents)
            {
                bool west = i < (n + 1) / 2;
                int sideCount = west ? (n + 1) / 2 : n / 2;
                int sideIdx = west ? i : i - (n + 1) / 2;
                ax = west ? 0.24 : 0.76;
                ay = sideCount == 1 ? 0.50 : 0.24 + (0.52 * sideIdx / (sideCount - 1));
            }
            else
            {
                double rad = geography == GeographyMode.RingWorld ? 0.255
                    : geography == GeographyMode.OneBigIsland ? (isExpedition ? 0.25 : 0.235)
                    : geography is GeographyMode.InlandSea or GeographyMode.HighlandLake ? 0.315
                    : isExpedition ? 0.35 : 0.31;
                double ang = (i * Math.PI * 2.0 / n) - Math.PI * 0.75;
                ax = Math.Clamp(0.50 + Math.Cos(ang) * rad, 0.14, 0.86);
                ay = Math.Clamp(0.50 + Math.Sin(ang) * rad, 0.14, 0.86);
            }

            bool isDefender = siegeHasCenterDefender && i == 0;
            double weight = isDefender ? 1.25 : isAsym ? (0.82 + (i % 3) * 0.18) : isExpedition ? 0.78 : 1.0;
            int pBudget = isDefender ? 38000 : isAsym ? (int)(startBudget * weight) : startBudget;
            tpl.Zones.Add(new ZoneSpec
            {
                Id = i + 1,
                Name = isDefender ? $"{colorNames[i]} Citadel Valley" : $"{colorNames[i]} Start",
                Type = ZoneType.PlayerStart,
                OwnerPlayerIndex = i,
                AnchorX = ax,
                AnchorY = ay,
                Weight = weight,
                Terrain = defaultTerrains[i % defaultTerrains.Length],
                NeutralTowns = isDefender ? 1 : 0,
                GuaranteedWoodAndOre = true,
                RareMines = isDefender ? 3 : startRare,
                GoldMines = isDefender ? 2 : startGold,
                TreasureBudget = pBudget,
                MinGuardValue = isScarce ? 600 : 850,
                MaxGuardValue = isDefender ? 8000 : startMaxG
            });
        }

        int nextId = n + 1;

        // Central Treasure Zone (when geography has land in the center and Defender isn't occupying center)
        int? centerId = null;
        if (hasCenterLand && !siegeHasCenterDefender)
        {
            centerId = nextId++;
            tpl.Zones.Add(new ZoneSpec
            {
                Id = centerId.Value,
                Name = isExpedition ? "Lost Heartland" : isJebus ? "Dragon Treasury" : "Central Treasure",
                Type = ZoneType.Treasure,
                AnchorX = 0.50,
                AnchorY = 0.50,
                Weight = isExpedition ? 1.55 : isJebus ? 1.35 : 1.15,
                Terrain = isJebus ? H4Terrain.VolcanicHot : isExpedition ? H4Terrain.GrassDry : H4Terrain.SandDesert,
                NeutralTowns = isExpedition ? 2 : 1,
                RareMines = isExpedition || isJebus ? 4 : 3,
                GoldMines = isExpedition ? 3 : 2,
                TreasureBudget = isExpedition ? 105000 : isJebus ? 85000 : isScarce ? 65000 : 60000,
                MinGuardValue = 6500,
                MaxGuardValue = isExpedition || isJebus ? 28000 : 22000
            });
        }

        // Add Neutral Expansion / Ring Treasure zones for Jebus, Asymmetric, Siege Valley, Expedition, or Ring/Sea/TwoContinents!
        if (!hasCenterLand || isJebus || isAsym || isSiege || isExpedition)
        {
            int extraCount = !hasCenterLand ? Math.Min(n, 4) : isExpedition ? Math.Min(4, n + 1) : (isSiege ? Math.Max(2, n - 1) : 2);
            for (int e = 0; e < extraCount; e++)
            {
                double ex, ey;
                if (geography == GeographyMode.TwoContinents)
                {
                    ex = e % 2 == 0 ? 0.34 : 0.66;
                    ey = e < 2 ? 0.35 : 0.65;
                }
                else
                {
                    double rad = geography == GeographyMode.RingWorld ? 0.255
                        : geography == GeographyMode.OneBigIsland ? 0.22
                        : geography is GeographyMode.InlandSea or GeographyMode.HighlandLake ? 0.315
                        : isExpedition ? 0.24 : 0.26;
                    // On !hasCenterLand ring geographies, place extra zones at exact angular midpoints between PlayerStarts
                    // (using / n instead of / extraCount prevents 5P RingWorld/InlandSea/HighlandLake 9-degree collisions!)
                    double angularDiv = !hasCenterLand ? n : extraCount;
                    double ang = ((e + 0.5) * Math.PI * 2.0 / angularDiv) - Math.PI * 0.75;
                    ex = Math.Clamp(0.50 + Math.Cos(ang) * rad, 0.16, 0.84);
                    ey = Math.Clamp(0.50 + Math.Sin(ang) * rad, 0.16, 0.84);
                }
                bool makeTreasure = (!hasCenterLand && e % 2 == 0) || (siegeHasCenterDefender && e % 2 == 0);
                int eid = nextId++;
                tpl.Zones.Add(new ZoneSpec
                {
                    Id = eid,
                    Name = makeTreasure ? $"Ring Treasure {e + 1}" : isExpedition ? $"Wild Frontier {e + 1}" : $"Frontier {e + 1}",
                    Type = makeTreasure ? ZoneType.Treasure : ZoneType.Neutral,
                    AnchorX = ex,
                    AnchorY = ey,
                    Weight = 0.90,
                    Terrain = defaultTerrains[(e + 2) % defaultTerrains.Length],
                    NeutralTowns = 1,
                    RareMines = makeTreasure ? 3 : 2,
                    GoldMines = 1,
                    TreasureBudget = makeTreasure ? 58000 : isExpedition ? 38000 : 30000,
                    MinGuardValue = makeTreasure ? 5500 : 2600,
                    MaxGuardValue = makeTreasure ? 20000 : 10000
                });
                if (!isPortal && centerId.HasValue)
                    tpl.Connections.Add(new ZoneConnection { FromZoneId = eid, ToZoneId = centerId.Value, GuardValue = 6500 });
                else if (!isPortal && siegeHasCenterDefender)
                    tpl.Connections.Add(new ZoneConnection { FromZoneId = eid, ToZoneId = 1, GuardValue = 8500 });
                else if (!hasCenterLand)
                {
                    // Connect each ring/frontier zone to its nearest PlayerStart zone(s) on the same landmass!
                    // (In Portal Arena on !hasCenterLand, connect to 1 nearest same-landmass start via a guarded frontier pass
                    //  so Ring Treasure/Frontier zones are NEVER walled off while player-to-player travel remains portal-based!)
                    int linkCount = isPortal ? 1 : 2;
                    var nearestStarts = tpl.Zones
                        .Where(z => z.Type == ZoneType.PlayerStart
                            && (geography != GeographyMode.TwoContinents || (z.AnchorX < 0.5) == (ex < 0.5)))
                        .OrderBy(z => (z.AnchorX - ex) * (z.AnchorX - ex) + (z.AnchorY - ey) * (z.AnchorY - ey))
                        .Take(linkCount)
                        .ToList();
                    foreach (var ns in nearestStarts)
                        tpl.Connections.Add(new ZoneConnection { FromZoneId = ns.Id, ToZoneId = eid, GuardValue = makeTreasure ? 7000 : 4500, HasRoad = !isPortal });
                }
            }
        }

        // Connect PlayerStart zones to Center (and ring neighbors) unless Island maps!
        // For Portal Arena, add explicit IsPortal=true connections so every player has a guaranteed Two-Way Gateway to Center!
        bool seaSeparated = geography is GeographyMode.FourIslands or GeographyMode.Archipelago;
        if (isPortal)
        {
            for (int i = 1; i <= n; i++)
            {
                if (centerId.HasValue)
                    tpl.Connections.Add(new ZoneConnection { FromZoneId = i, ToZoneId = centerId.Value, GuardValue = 6500, HasRoad = false, IsPortal = true });
                else if (n >= 2)
                {
                    if (n == 2 && i > 1) break; // avoid duplicate 1->2 & 2->1 portal pair!
                    int nextP = (i % n) + 1;
                    tpl.Connections.Add(new ZoneConnection { FromZoneId = i, ToZoneId = nextP, GuardValue = 6500, HasRoad = false, IsPortal = true });
                }
            }
        }
        else if (!seaSeparated)
        {
            for (int i = 1; i <= n; i++)
            {
                if (siegeHasCenterDefender && i >= 2)
                    tpl.Connections.Add(new ZoneConnection { FromZoneId = i, ToZoneId = 1, GuardValue = 11000 });
                else if (centerId.HasValue)
                    tpl.Connections.Add(new ZoneConnection { FromZoneId = i, ToZoneId = centerId.Value, GuardValue = isJebus || isExpedition ? 9000 : 5000 });
                if ((!hasCenterLand || siegeHasCenterDefender) && n >= 2)
                {
                    if (!siegeHasCenterDefender)
                    {
                        if (n == 2 && i > 1) break; // avoid duplicate 1->2 & 2->1 land connection on 2P !hasCenterLand!
                        int nextP = (i % n) + 1;
                        tpl.Connections.Add(new ZoneConnection { FromZoneId = i, ToZoneId = nextP, GuardValue = 4500 });
                    }
                    else if (i >= 2 && n >= 3)
                    {
                        int nextAtt = i == n ? 2 : i + 1;
                        tpl.Connections.Add(new ZoneConnection { FromZoneId = i, ToZoneId = nextAtt, GuardValue = 5000 });
                    }
                }
            }
        }

        return tpl;
    }
}
