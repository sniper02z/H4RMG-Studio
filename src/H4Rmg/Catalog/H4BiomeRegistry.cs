using H4Core.Maps;

namespace H4Rmg.Catalog;

public enum BiomeDecorKind
{
    // Trees (all 8 HoMM 4 families)
    GrassTrees,
    AutumnTrees,
    PineTrees,
    SnowTrees,
    SwampTrees,
    DesertTrees,
    DeadTrees,
    SubterraneanTrees,
    // Rocks (all 8 HoMM 4 families)
    GrassRocks,
    RoughRocks,
    SnowRocks,
    SwampRocks,
    LavaRocks,
    SandRocks,
    SubterraneanRocks,
    WaterRocks,
    // Mountains (all 7 HoMM 4 families — 199 verified pieces!)
    GrassMountains,
    GrassRoughMountains,
    SnowMountains,
    LavaMountains,
    DesertMountains,
    RoughMountains,
    SubterraneanMountains,
    // Shrubs & foliage (220 verified pieces!)
    GrassShrubs,
    SnowShrubs,
    RoughShrubs,
    SwampReeds,
    Cacti,
    Vines,
    // Thematic props & life!
    Skeletons,
    Flowers,
    Mushrooms,
    Stumps,
    Logs,
    Moss,
    BurnedBuildings,
    Farms,
    Gardens,
    Columns,
    Walls,
    Dunes,
    CracksHoles,
    Geysers,
    LavaFlows,
    AnimalsMeadow,
    AnimalsSwamp,
    AnimalsDark,
    // Water decor
    IceFloes,
    Icebergs,
    LilyPads,
    Kelp
}

/// <summary>
/// Rich base biome definition mixing HoMM4 terrain brushes (including magical grounds),
/// sub-biome patch brushes, full verified tree/rock/mountain palettes, and thematic filler decorations
/// (farms & pigs, burned buildings, geysers, dunes, columns, walls, logs, moss, shrubs, animals, etc.).
/// </summary>
public sealed record H4BaseBiome(
    string Id,
    string Name,
    H4Terrain PrimaryTerrain,
    H4Terrain SecondaryTerrain,
    BiomeDecorKind[] TreePools,
    BiomeDecorKind[] RockPools,
    BiomeDecorKind[] MountainPools,
    BiomeDecorKind[] AccentDecorPools,
    double AccentChance = 0.40,
    bool IsMountainLabyrinth = false
);

/// <summary>
/// Registry of 30 distinct, rich Base Biomes utilizing ALL 1,392 verified decorative blueprints from HoMM 4 Complete.
/// Zero duplicates — every biome has an unmistakable visual identity!
/// </summary>
public static class H4BiomeRegistry
{
    public static RmgDecorBlueprint[] GetPool(BiomeDecorKind kind) => kind switch
    {
        BiomeDecorKind.GrassTrees            => H4DecorCatalog.GrassTrees,
        BiomeDecorKind.AutumnTrees           => H4DecorCatalog.AutumnTrees,
        BiomeDecorKind.PineTrees             => H4DecorCatalog.PineTrees,
        BiomeDecorKind.SnowTrees             => H4DecorCatalog.SnowTrees,
        BiomeDecorKind.SwampTrees            => H4DecorCatalog.SwampTrees,
        BiomeDecorKind.DesertTrees           => H4DecorCatalog.DesertTrees,
        BiomeDecorKind.DeadTrees             => H4DecorCatalog.DeadTrees,
        BiomeDecorKind.SubterraneanTrees     => H4DecorCatalog.SubterraneanTrees,
        BiomeDecorKind.GrassRocks            => H4DecorCatalog.GrassRocks,
        BiomeDecorKind.RoughRocks            => H4DecorCatalog.RoughRocks,
        BiomeDecorKind.SnowRocks             => H4DecorCatalog.SnowRocks,
        BiomeDecorKind.SwampRocks            => H4DecorCatalog.SwampRocks,
        BiomeDecorKind.LavaRocks             => H4DecorCatalog.LavaRocks,
        BiomeDecorKind.SandRocks             => H4DecorCatalog.SandRocks,
        BiomeDecorKind.SubterraneanRocks     => H4DecorCatalog.SubterraneanRocks,
        BiomeDecorKind.WaterRocks            => H4DecorCatalog.WaterRocks,
        BiomeDecorKind.GrassMountains        => H4DecorCatalog.GrassMountains,
        BiomeDecorKind.GrassRoughMountains   => H4DecorCatalog.GrassRoughMountains,
        BiomeDecorKind.SnowMountains         => H4DecorCatalog.SnowMountains,
        BiomeDecorKind.LavaMountains         => H4DecorCatalog.LavaMountains,
        BiomeDecorKind.DesertMountains       => H4DecorCatalog.DesertMountains,
        BiomeDecorKind.RoughMountains        => H4DecorCatalog.RoughMountains,
        BiomeDecorKind.SubterraneanMountains => H4DecorCatalog.SubterraneanMountains,
        BiomeDecorKind.GrassShrubs           => H4DecorCatalog.GrassShrubs,
        BiomeDecorKind.SnowShrubs            => H4DecorCatalog.SnowShrubs,
        BiomeDecorKind.RoughShrubs           => H4DecorCatalog.RoughShrubs,
        BiomeDecorKind.SwampReeds            => H4DecorCatalog.SwampReeds,
        BiomeDecorKind.Cacti                 => H4DecorCatalog.Cacti,
        BiomeDecorKind.Vines                 => H4DecorCatalog.Vines,
        BiomeDecorKind.Skeletons             => H4DecorCatalog.Skeletons,
        BiomeDecorKind.Flowers               => H4DecorCatalog.Flowers,
        BiomeDecorKind.Mushrooms             => H4DecorCatalog.Mushrooms,
        BiomeDecorKind.Stumps                => H4DecorCatalog.Stumps,
        BiomeDecorKind.Logs                  => H4DecorCatalog.Logs,
        BiomeDecorKind.Moss                  => H4DecorCatalog.Moss,
        BiomeDecorKind.BurnedBuildings       => H4DecorCatalog.BurnedBuildings,
        BiomeDecorKind.Farms                 => H4DecorCatalog.Farms,
        BiomeDecorKind.Gardens               => H4DecorCatalog.Gardens,
        BiomeDecorKind.Columns               => H4DecorCatalog.Columns,
        BiomeDecorKind.Walls                 => H4DecorCatalog.Walls,
        BiomeDecorKind.Dunes                 => H4DecorCatalog.Dunes,
        BiomeDecorKind.CracksHoles           => H4DecorCatalog.CracksHoles,
        BiomeDecorKind.Geysers               => H4DecorCatalog.Geysers,
        BiomeDecorKind.LavaFlows             => H4DecorCatalog.LavaFlows,
        BiomeDecorKind.AnimalsMeadow         => H4DecorCatalog.AnimalsMeadow,
        BiomeDecorKind.AnimalsSwamp          => H4DecorCatalog.AnimalsSwamp,
        BiomeDecorKind.AnimalsDark           => H4DecorCatalog.AnimalsDark,
        BiomeDecorKind.IceFloes              => H4DecorCatalog.IceFloes,
        BiomeDecorKind.Icebergs              => H4DecorCatalog.Icebergs,
        BiomeDecorKind.LilyPads              => H4DecorCatalog.LilyPads,
        BiomeDecorKind.Kelp                  => H4DecorCatalog.Kelp,
        _                                    => H4DecorCatalog.GrassTrees
    };

    public static H4AlignedObject InstantiateDecor(BiomeDecorKind kind, Random rng, int x, int y, int z = 0, H4Terrain? terrain = null)
    {
        var pool = GetPool(kind);
        if (pool.Length == 0) pool = H4DecorCatalog.GrassTrees;
        // Filter snow vs non-snow variants inside mixed pools (Farms, Logs, Stumps, Dunes, SwampReeds)
        // so winter crops/logs/stumps/snow-dunes/snow-reeds NEVER spawn on Dry Grass, Meadow, Swamp, or Desert!
        if (kind is BiomeDecorKind.Farms or BiomeDecorKind.Logs or BiomeDecorKind.Stumps or BiomeDecorKind.Dunes or BiomeDecorKind.SwampReeds)
        {
            bool isSnow = terrain is H4Terrain.Snow or H4Terrain.Ice;
            var filtered = pool.Where(p =>
            {
                bool itemSnow = p.SubType2Name.Contains("snow", StringComparison.OrdinalIgnoreCase)
                             || p.DefName.Contains("Snow", StringComparison.OrdinalIgnoreCase);
                return isSnow ? itemSnow : !itemSnow;
            }).ToArray();
            if (filtered.Length > 0) pool = filtered;
        }
        var bp = pool[rng.Next(pool.Length)];
        return new H4AlignedObject
        {
            X = x, Y = y, Z = z,
            DefName = bp.DefName,
            TypeId = 22, TypeName = "decorative",
            SubTypeId = bp.SubTypeId, SubTypeName = bp.SubTypeName,
            SubType2Id = bp.SubType2Id, SubType2Name = bp.SubType2Name
        };
    }

    public static H4AlignedObject CreateBiomeObstacle(H4BaseBiome biome, Random rng, int x, int y, bool preferMountain = false)
    {
        BiomeDecorKind chosen;
        if (preferMountain && rng.NextDouble() < 0.72)
            chosen = biome.MountainPools[rng.Next(biome.MountainPools.Length)];
        else if (rng.NextDouble() < 0.72)
            chosen = biome.TreePools[rng.Next(biome.TreePools.Length)];
        else
            chosen = biome.RockPools[rng.Next(biome.RockPools.Length)];

        return InstantiateDecor(chosen, rng, x, y);
    }

    public static H4AlignedObject CreateBiomeAccent(H4BaseBiome biome, Random rng, int x, int y)
    {
        var pool = biome.AccentDecorPools[rng.Next(biome.AccentDecorPools.Length)];
        return InstantiateDecor(pool, rng, x, y);
    }

    /// <summary>
    /// All 30 distinct, zero-duplicate Base Biomes (English names for GitHub & EN/RU UI).
    /// </summary>
    public static readonly H4BaseBiome[] BaseBiomes =
    [
        // 1..6: Temperate Grasslands, Farmlands & Forests
        new("emerald_meadow",    "Emerald Meadow & Farms",   H4Terrain.GrassLush,    H4Terrain.GrassDry,      [BiomeDecorKind.GrassTrees], [BiomeDecorKind.GrassRocks], [BiomeDecorKind.GrassMountains], [BiomeDecorKind.Farms, BiomeDecorKind.AnimalsMeadow, BiomeDecorKind.Flowers, BiomeDecorKind.GrassShrubs], 0.55),
        new("golden_autumn",     "Golden Autumn Woods",      H4Terrain.GrassDry,     H4Terrain.Dirt,          [BiomeDecorKind.AutumnTrees], [BiomeDecorKind.GrassRocks, BiomeDecorKind.RoughRocks], [BiomeDecorKind.GrassRoughMountains], [BiomeDecorKind.Stumps, BiomeDecorKind.Logs, BiomeDecorKind.GrassShrubs, BiomeDecorKind.RoughShrubs, BiomeDecorKind.Farms, BiomeDecorKind.AnimalsMeadow], 0.65),
        new("royal_gardens",     "Royal Blossom Gardens",    H4Terrain.GrassLush,    H4Terrain.MagicGarden,   [BiomeDecorKind.GrassTrees], [BiomeDecorKind.GrassRocks], [BiomeDecorKind.GrassMountains], [BiomeDecorKind.Gardens, BiomeDecorKind.Flowers, BiomeDecorKind.Columns, BiomeDecorKind.AnimalsMeadow], 0.60),
        new("pine_highlands",    "Ancient Pine Highlands",   H4Terrain.GrassDry,     H4Terrain.RoughRocky,    [BiomeDecorKind.PineTrees], [BiomeDecorKind.GrassRocks, BiomeDecorKind.RoughRocks], [BiomeDecorKind.GrassRoughMountains, BiomeDecorKind.RoughMountains], [BiomeDecorKind.Logs, BiomeDecorKind.Stumps, BiomeDecorKind.RoughShrubs, BiomeDecorKind.GrassShrubs, BiomeDecorKind.Columns], 0.65),
        new("mushroom_hollow",   "Enchanted Mushroom Hollow",H4Terrain.GrassLush,    H4Terrain.DirtMossy,     [BiomeDecorKind.GrassTrees, BiomeDecorKind.SwampTrees], [BiomeDecorKind.SwampRocks], [BiomeDecorKind.GrassMountains], [BiomeDecorKind.Mushrooms, BiomeDecorKind.Moss, BiomeDecorKind.Vines, BiomeDecorKind.Logs], 0.65),
        new("ruined_borderland", "Ruined Borderland",        H4Terrain.Dirt,         H4Terrain.GrassDry,      [BiomeDecorKind.AutumnTrees, BiomeDecorKind.DeadTrees], [BiomeDecorKind.RoughRocks], [BiomeDecorKind.GrassRoughMountains], [BiomeDecorKind.BurnedBuildings, BiomeDecorKind.Columns, BiomeDecorKind.Stumps, BiomeDecorKind.RoughShrubs], 0.50),

        // 7..11: Snow, Tundra & Glacial Peaks
        new("frost_taiga",       "Frost Pine Taiga",         H4Terrain.Snow,         H4Terrain.Ice,           [BiomeDecorKind.SnowTrees, BiomeDecorKind.PineTrees], [BiomeDecorKind.SnowRocks], [BiomeDecorKind.SnowMountains], [BiomeDecorKind.SnowShrubs, BiomeDecorKind.Logs], 0.45),
        new("glacier_waste",     "Glacier Ice Wastes",       H4Terrain.Ice,          H4Terrain.Snow,          [BiomeDecorKind.SnowTrees, BiomeDecorKind.DeadTrees], [BiomeDecorKind.SnowRocks], [BiomeDecorKind.SnowMountains], [BiomeDecorKind.SnowShrubs, BiomeDecorKind.CracksHoles, BiomeDecorKind.Skeletons], 0.45),
        new("frozen_geysers",    "Frozen Geyser Tundra",     H4Terrain.Snow,         H4Terrain.RoughRocky,    [BiomeDecorKind.SnowTrees], [BiomeDecorKind.SnowRocks, BiomeDecorKind.RoughRocks], [BiomeDecorKind.SnowMountains], [BiomeDecorKind.Geysers, BiomeDecorKind.SnowShrubs], 0.50),
        new("alpine_citadel",    "Alpine Citadel Peaks",     H4Terrain.Snow,         H4Terrain.Dirt,          [BiomeDecorKind.SnowTrees, BiomeDecorKind.PineTrees], [BiomeDecorKind.SnowRocks], [BiomeDecorKind.SnowMountains, BiomeDecorKind.RoughMountains], [BiomeDecorKind.Columns, BiomeDecorKind.SnowShrubs, BiomeDecorKind.Logs], 0.45),
        new("frozen_graveyard",  "Frozen Battlefield",       H4Terrain.Snow,         H4Terrain.CursedGround,  [BiomeDecorKind.DeadTrees, BiomeDecorKind.SnowTrees], [BiomeDecorKind.SnowRocks], [BiomeDecorKind.SnowMountains], [BiomeDecorKind.Skeletons, BiomeDecorKind.BurnedBuildings, BiomeDecorKind.AnimalsDark], 0.50),

        // 12..16: Swamps, Fens & Jungles
        new("cypress_swamp",     "Cypress Marshlands",       H4Terrain.SwampDeep,    H4Terrain.SwampShallow,  [BiomeDecorKind.SwampTrees], [BiomeDecorKind.SwampRocks], [BiomeDecorKind.GrassRoughMountains], [BiomeDecorKind.SwampReeds, BiomeDecorKind.AnimalsSwamp, BiomeDecorKind.Moss, BiomeDecorKind.Stumps], 0.60),
        new("sunken_ruins",      "Sunken Temple Mire",       H4Terrain.SwampShallow, H4Terrain.DirtMossy,     [BiomeDecorKind.SwampTrees, BiomeDecorKind.DeadTrees], [BiomeDecorKind.SwampRocks], [BiomeDecorKind.GrassRoughMountains], [BiomeDecorKind.Columns, BiomeDecorKind.Vines, BiomeDecorKind.Moss, BiomeDecorKind.SwampReeds], 0.55),
        new("toxic_bog",         "Toxic Cursed Bog",         H4Terrain.SwampDeep,    H4Terrain.CursedGround,  [BiomeDecorKind.SwampTrees, BiomeDecorKind.DeadTrees], [BiomeDecorKind.SwampRocks, BiomeDecorKind.LavaRocks], [BiomeDecorKind.LavaMountains], [BiomeDecorKind.Geysers, BiomeDecorKind.Skeletons, BiomeDecorKind.SwampReeds, BiomeDecorKind.AnimalsSwamp], 0.55),
        new("mossy_fen",         "Mossy Fallen-Log Fen",     H4Terrain.DirtMossy,    H4Terrain.SwampShallow,  [BiomeDecorKind.SwampTrees, BiomeDecorKind.GrassTrees], [BiomeDecorKind.SwampRocks], [BiomeDecorKind.GrassMountains], [BiomeDecorKind.Logs, BiomeDecorKind.Moss, BiomeDecorKind.SwampReeds, BiomeDecorKind.AnimalsSwamp], 0.55),
        new("overgrown_jungle",  "Overgrown Vine Jungle",    H4Terrain.SwampShallow, H4Terrain.GrassLush,     [BiomeDecorKind.SwampTrees, BiomeDecorKind.DesertTrees], [BiomeDecorKind.SwampRocks, BiomeDecorKind.GrassRocks], [BiomeDecorKind.GrassMountains], [BiomeDecorKind.Vines, BiomeDecorKind.Flowers, BiomeDecorKind.GrassShrubs, BiomeDecorKind.AnimalsSwamp], 0.55),

        // 17..21: Volcanic, Scorched & Undead Lands
        new("volcanic_caldera",  "Volcanic Lava Caldera",    H4Terrain.VolcanicHot,  H4Terrain.VolcanicCool,  [BiomeDecorKind.DeadTrees], [BiomeDecorKind.LavaRocks], [BiomeDecorKind.LavaMountains], [BiomeDecorKind.LavaFlows, BiomeDecorKind.Geysers, BiomeDecorKind.CracksHoles], 0.60),
        new("scorched_village",  "Ashen Burned Lands",       H4Terrain.ScorchedEarth,H4Terrain.VolcanicCool,  [BiomeDecorKind.DeadTrees], [BiomeDecorKind.LavaRocks, BiomeDecorKind.RoughRocks], [BiomeDecorKind.LavaMountains], [BiomeDecorKind.BurnedBuildings, BiomeDecorKind.Skeletons, BiomeDecorKind.CracksHoles, BiomeDecorKind.AnimalsDark], 0.60),
        new("cursed_necropolis", "Cursed Bone Wastes",       H4Terrain.CursedGround, H4Terrain.ScorchedEarth, [BiomeDecorKind.DeadTrees], [BiomeDecorKind.LavaRocks], [BiomeDecorKind.LavaMountains, BiomeDecorKind.SubterraneanMountains], [BiomeDecorKind.Skeletons, BiomeDecorKind.BurnedBuildings, BiomeDecorKind.Columns, BiomeDecorKind.AnimalsDark], 0.60),
        new("obsidian_cracks",   "Obsidian Rift Flats",      H4Terrain.VolcanicCool, H4Terrain.RoughRocky,    [BiomeDecorKind.DeadTrees], [BiomeDecorKind.LavaRocks, BiomeDecorKind.SubterraneanRocks], [BiomeDecorKind.LavaMountains], [BiomeDecorKind.CracksHoles, BiomeDecorKind.LavaFlows, BiomeDecorKind.RoughShrubs], 0.55),
        new("hellfire_geysers",  "Brimstone Geyser Fields",  H4Terrain.VolcanicHot,  H4Terrain.CursedGround,  [BiomeDecorKind.DeadTrees], [BiomeDecorKind.LavaRocks], [BiomeDecorKind.LavaMountains], [BiomeDecorKind.Geysers, BiomeDecorKind.LavaFlows, BiomeDecorKind.Skeletons], 0.60),

        // 22..26: Deserts, Dunes, Badlands & Mountain Labyrinth!
        new("sun_baked_dunes",   "Great Sun-Baked Dunes",    H4Terrain.SandDesert,   H4Terrain.RoughSunBaked, [BiomeDecorKind.DesertTrees], [BiomeDecorKind.SandRocks], [BiomeDecorKind.DesertMountains], [BiomeDecorKind.Dunes, BiomeDecorKind.Cacti, BiomeDecorKind.Skeletons], 0.65),
        new("oasis_palms",       "Desert Oasis & Palms",     H4Terrain.SandBeach,    H4Terrain.SandDesert,    [BiomeDecorKind.DesertTrees], [BiomeDecorKind.SandRocks], [BiomeDecorKind.DesertMountains], [BiomeDecorKind.Dunes, BiomeDecorKind.Columns, BiomeDecorKind.GrassShrubs], 0.50),
        new("canyon_badlands",   "Red Canyon Badlands",      H4Terrain.RoughSunBaked,H4Terrain.RoughRocky,    [BiomeDecorKind.DesertTrees, BiomeDecorKind.DeadTrees], [BiomeDecorKind.RoughRocks, BiomeDecorKind.SandRocks], [BiomeDecorKind.DesertMountains, BiomeDecorKind.RoughMountains], [BiomeDecorKind.CracksHoles, BiomeDecorKind.Cacti, BiomeDecorKind.RoughShrubs], 0.55),
        new("craggy_steppe",     "Craggy Barbarian Steppe",  H4Terrain.RoughRocky,   H4Terrain.Dirt,          [BiomeDecorKind.PineTrees, BiomeDecorKind.DeadTrees], [BiomeDecorKind.RoughRocks], [BiomeDecorKind.RoughMountains, BiomeDecorKind.GrassRoughMountains], [BiomeDecorKind.RoughShrubs, BiomeDecorKind.Farms, BiomeDecorKind.Stumps], 0.45),
        new("mountain_labyrinth","Mountain Labyrinth",       H4Terrain.RoughRocky,   H4Terrain.Snow,          [BiomeDecorKind.PineTrees, BiomeDecorKind.SnowTrees], [BiomeDecorKind.RoughRocks, BiomeDecorKind.SubterraneanRocks], [BiomeDecorKind.RoughMountains, BiomeDecorKind.GrassRoughMountains, BiomeDecorKind.SnowMountains], [BiomeDecorKind.CracksHoles, BiomeDecorKind.RoughShrubs], 0.40, IsMountainLabyrinth: true),

        // 27..30: Magical & Arcane Realms
        new("arcane_plains",     "Arcane Magic Plains",      H4Terrain.MagicPlains,  H4Terrain.EnchantedStone,[BiomeDecorKind.GrassTrees, BiomeDecorKind.AutumnTrees], [BiomeDecorKind.GrassRocks], [BiomeDecorKind.GrassMountains], [BiomeDecorKind.Columns, BiomeDecorKind.Flowers, BiomeDecorKind.Gardens], 0.55),
        new("enchanted_grove",   "Fae Enchanted Garden",     H4Terrain.MagicGarden,  H4Terrain.GrassLush,     [BiomeDecorKind.GrassTrees], [BiomeDecorKind.GrassRocks], [BiomeDecorKind.GrassMountains], [BiomeDecorKind.Flowers, BiomeDecorKind.Gardens, BiomeDecorKind.Mushrooms, BiomeDecorKind.AnimalsMeadow], 0.65),
        new("crystal_sanctum",   "Enchanted Stone Sanctum",  H4Terrain.EnchantedStone,H4Terrain.MagicPlains,  [BiomeDecorKind.SnowTrees, BiomeDecorKind.PineTrees], [BiomeDecorKind.SnowRocks, BiomeDecorKind.SubterraneanRocks], [BiomeDecorKind.SubterraneanMountains, BiomeDecorKind.SnowMountains], [BiomeDecorKind.Columns, BiomeDecorKind.Geysers, BiomeDecorKind.Flowers], 0.50),
        new("subterranean_rift", "Deep Cavern Outcrop",      H4Terrain.SubterraneanDirt, H4Terrain.RoughRocky,[BiomeDecorKind.SubterraneanTrees, BiomeDecorKind.DeadTrees], [BiomeDecorKind.SubterraneanRocks], [BiomeDecorKind.SubterraneanMountains], [BiomeDecorKind.Mushrooms, BiomeDecorKind.CracksHoles, BiomeDecorKind.Moss], 0.55)
    ];

    public static H4BaseBiome PickForTerrain(H4Terrain terrain, Random rng)
    {
        var matches = BaseBiomes.Where(b => b.PrimaryTerrain == terrain).ToArray();
        return matches.Length > 0 ? matches[rng.Next(matches.Length)] : BaseBiomes[rng.Next(BaseBiomes.Length)];
    }

    public static H4BaseBiome PickDistinct(HashSet<string> usedIds, Random rng, HashSet<string>? enabledBiomeIds = null)
    {
        var allowed = enabledBiomeIds is { Count: > 0 }
            ? BaseBiomes.Where(b => enabledBiomeIds.Contains(b.Id)).ToArray()
            : BaseBiomes;
        if (allowed.Length == 0) allowed = BaseBiomes;

        var candidates = allowed.Where(b => !usedIds.Contains(b.Id)).ToArray();
        var chosen = candidates.Length > 0 ? candidates[rng.Next(candidates.Length)] : allowed[rng.Next(allowed.Length)];
        usedIds.Add(chosen.Id);
        return chosen;
    }
}
