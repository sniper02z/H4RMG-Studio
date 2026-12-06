using H4Core.Maps;

namespace H4Rmg.Catalog;

public enum MicroBiomeStyle
{
    OpenClearing,      // Walled thematic clearing with guarded entrance
    ForestMaze,        // Dense multi-ring labyrinth of trees/mountains with hidden treasure inside
    BoneRing,          // Ring of dark rocks/lava/walls around a dark shrine/crypt/artifact
    MarketSquare,      // Organized plaza of economic/trade buildings + farms/animals/resource piles
    DragonLair,        // High-tier guarded lair (bank + high dwelling + major artifact + volcanic ground)
    DensePassableWoods,// Dense, lush, PASSABLE woodland/thicket (NO solid wall, blends with host terrain!)
    OpenScenic         // Open, wall-less living landmark (farms with animals, gardens, ruins, geysers, meadows!)
}

/// <summary>
/// A unique lore-rich Micro-Biome / Point of Interest (POI) stamped onto the map.
/// </summary>
public sealed record H4MicroBiomeSpec(
    string Id,
    string Name,
    string Category,
    H4Terrain GroundBrush,
    int Radius,
    MicroBiomeStyle Style,
    BiomeDecorKind BorderDecor,
    BiomeDecorKind AccentDecor,
    string[] BuildingTags,
    int GuardValue,
    string ScriptHookTag,
    bool KeepHostTerrain = false
);

/// <summary>
/// Curated catalog of 60 distinct, zero-duplicate Lore Micro-Biomes across 12 rich themes,
/// utilizing ALL verified HoMM 4 decorative families (burned buildings, farms & pigs, columns,
/// walls, geysers, lava flows, dunes, logs, moss, mushrooms, flowers, shrubs, and all 7 mountain families!).
/// </summary>
public static class H4MicroBiomeRegistry
{
    public static readonly H4MicroBiomeSpec[] All = BuildCatalog();

    private static H4MicroBiomeSpec[] BuildCatalog()
    {
        var list = new List<H4MicroBiomeSpec>(64);

        void Add(string id, string name, string cat, H4Terrain ground, int r, MicroBiomeStyle style,
            BiomeDecorKind border, BiomeDecorKind accent, string[] tags, int guard, string hook = "", bool keepHostTerrain = false)
        {
            list.Add(new H4MicroBiomeSpec(id, name, cat, ground, r, style, border, accent, tags, guard, hook, keepHostTerrain));
        }

        // 1. Arcane Sanctuaries & Great Libraries (5)
        Add("magic_01", "Grand Library of Order",     "Arcane", H4Terrain.MagicPlains,    7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.GrassTrees,   BiomeDecorKind.Columns,   ["conservatory", "tree_knowledge", "shrine4", "gem"], 7000, "library_quest");
        Add("magic_02", "Archmage Observatory",       "Arcane", H4Terrain.EnchantedStone, 7, MicroBiomeStyle.MarketSquare, BiomeDecorKind.SnowTrees,    BiomeDecorKind.Gardens,   ["coliseum_magic", "learning_stone", "shrine3", "artifact_minor"], 7500, "library_quest");
        Add("magic_03", "Fae Blossom Sanctum",        "Arcane", H4Terrain.MagicGarden,    8, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.GrassTrees,   BiomeDecorKind.Flowers,   ["tree_knowledge", "mana_well", "shrine4", "artifact_major"], 8500);
        Add("magic_04", "Alchemist's Mushroom Ring",  "Arcane", H4Terrain.DirtMossy,      7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.SwampTrees,   BiomeDecorKind.Mushrooms, ["shrine2", "mana_well", "vein", "chest"], 5500);
        Add("magic_05", "Runic Column Circle",        "Arcane", H4Terrain.EnchantedStone, 7, MicroBiomeStyle.BoneRing,     BiomeDecorKind.SubterraneanMountains, BiomeDecorKind.Columns, ["shrine5", "artifact_major", "gem"], 9000);

        // 2. Markets, Villages & Farmlands (5)
        Add("market_01", "Grand Merchant Bazaar",     "Market", H4Terrain.SandBeach,      8, MicroBiomeStyle.MarketSquare, BiomeDecorKind.GrassTrees,   BiomeDecorKind.Farms,     ["blacksmith", "windmill", "wagon", "gold", "chest"], 4500, "market_buyer");
        Add("market_02", "Prosperous Pig Farmstead",  "Market", H4Terrain.GrassLush,      7, MicroBiomeStyle.MarketSquare, BiomeDecorKind.GrassTrees,   BiomeDecorKind.AnimalsMeadow, ["windmill", "fountain", "campfire", "chest"], 3500);
        Add("market_03", "Royal Garden Estate",       "Market", H4Terrain.GrassLush,      7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.AutumnTrees,  BiomeDecorKind.Gardens,   ["temple", "learning_stone", "windmill", "artifact_minor"], 5000);
        Add("market_04", "Caravan Crossroads",        "Market", H4Terrain.SandDesert,     7, MicroBiomeStyle.MarketSquare, BiomeDecorKind.DesertTrees,  BiomeDecorKind.Dunes,     ["blacksmith", "wagon", "gold", "artifact_minor"], 5200, "market_buyer");
        Add("market_05", "Mining Guild Camp",         "Market", H4Terrain.Dirt,           7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.PineTrees,    BiomeDecorKind.Farms,     ["abandoned_mine", "vein", "blacksmith", "chest"], 5800);

        // 3. Burned Villages & Cursed Battlefields (5)
        Add("burned_01", "Ashen Burned Village",      "Cursed", H4Terrain.ScorchedEarth,  8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.DeadTrees,    BiomeDecorKind.BurnedBuildings, ["bank", "corpse", "campfire", "artifact_minor"], 6500);
        Add("burned_02", "Cursed Necromancer Keep",   "Cursed", H4Terrain.CursedGround,   8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.LavaMountains,BiomeDecorKind.Walls,     ["dwelling4", "conservatory", "shrine4", "artifact_major"], 11500);
        Add("burned_03", "Crow's Gallows Field",      "Cursed", H4Terrain.CursedGround,   7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.DeadTrees,    BiomeDecorKind.Skeletons, ["bank", "corpse", "artifact_minor"], 7000);
        Add("burned_04", "Ruined Fortress Courtyard", "Cursed", H4Terrain.Dirt,           8, MicroBiomeStyle.MarketSquare, BiomeDecorKind.RoughMountains,BiomeDecorKind.BurnedBuildings, ["arena", "wagon", "merc_camp", "artifact_minor"], 7200);
        Add("burned_05", "Bone Dragon Ossuary",       "Cursed", H4Terrain.CursedGround,   9, MicroBiomeStyle.DragonLair,   BiomeDecorKind.DeadTrees,    BiomeDecorKind.Skeletons, ["dwelling4", "bank", "shrine5", "artifact_major"], 14000);

        // 4. Dragon Lairs & Volcanic Forges (5)
        Add("dragon_01", "Black Dragon Caldera",      "Dragon", H4Terrain.VolcanicHot,    9, MicroBiomeStyle.DragonLair,   BiomeDecorKind.LavaMountains,BiomeDecorKind.LavaFlows, ["dwelling4", "bank", "artifact_major", "vein"], 16500, "dragon_bounty");
        Add("dragon_02", "Brimstone Geyser Basin",    "Dragon", H4Terrain.VolcanicHot,    8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.LavaRocks,    BiomeDecorKind.Geysers,   ["abandoned_mine", "vein", "artifact_major", "gem"], 11000);
        Add("dragon_03", "Obsidian Rift Forge",       "Dragon", H4Terrain.VolcanicCool,   8, MicroBiomeStyle.OpenClearing, BiomeDecorKind.LavaMountains,BiomeDecorKind.CracksHoles, ["blacksmith", "coliseum_might", "artifact_major"], 10500);
        Add("dragon_04", "Infernal Demon Pit",        "Dragon", H4Terrain.VolcanicHot,    8, MicroBiomeStyle.DragonLair,   BiomeDecorKind.LavaMountains,BiomeDecorKind.Geysers,   ["dwelling4", "shrine4", "gold", "gem"], 13500);
        Add("dragon_05", "Titan's Volcanic Arena",    "Dragon", H4Terrain.VolcanicCool,   8, MicroBiomeStyle.MarketSquare, BiomeDecorKind.LavaRocks,    BiomeDecorKind.Columns,   ["coliseum_might", "tree_knowledge", "artifact_major"], 12500);

        // 5. Mountain Labyrinths & Alpine Citadels (5)
        Add("mtn_01",    "Granite Mountain Labyrinth","Mountain",H4Terrain.RoughRocky,   10, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.RoughMountains,BiomeDecorKind.CracksHoles, ["abandoned_mine", "vein", "artifact_major", "chest"], 9500);
        Add("mtn_02",    "Highland Pine Gorge",       "Mountain",H4Terrain.GrassDry,      9, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.GrassRoughMountains, BiomeDecorKind.Logs, ["dwelling3", "beastmaster", "learning_stone", "artifact_minor"], 7500);
        Add("mtn_03",    "Dwarven Mine Stronghold",   "Mountain",H4Terrain.RoughRocky,    8, MicroBiomeStyle.MarketSquare, BiomeDecorKind.RoughMountains,BiomeDecorKind.Walls,     ["abandoned_mine", "blacksmith", "vein", "gold"], 8000);
        Add("mtn_04",    "Eagle's Eyrie Peak",        "Mountain",H4Terrain.Snow,          8, MicroBiomeStyle.OpenClearing, BiomeDecorKind.SnowMountains,BiomeDecorKind.SnowShrubs,["ice_spire", "dwelling3", "artifact_minor", "gem"], 7800);
        Add("mtn_05",    "Cyclops Boulder Canyon",    "Mountain",H4Terrain.RoughSunBaked, 9, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.DesertMountains,BiomeDecorKind.RoughShrubs,["dwelling3", "bank", "vein", "artifact_major"], 10000);

        // 6. Ancient Forests & Woodland Mazes (5)
        Add("forest_01", "Elven Oak Labyrinth",       "Forest", H4Terrain.GrassLush,     10, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.GrassTrees,   BiomeDecorKind.Flowers,   ["dwelling3", "beastmaster", "tree_knowledge", "artifact_minor"], 7200);
        Add("forest_02", "Golden Autumn Thicket",     "Forest", H4Terrain.GrassDry,       9, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.AutumnTrees,  BiomeDecorKind.Stumps,    ["fountain", "learning_stone", "artifact_minor", "vein"], 6000);
        Add("forest_03", "Fallen-Log Druid Glade",    "Forest", H4Terrain.GrassLush,      8, MicroBiomeStyle.OpenClearing, BiomeDecorKind.PineTrees,    BiomeDecorKind.Logs,      ["shrine3", "mana_well", "gem", "chest"], 5500);
        Add("forest_04", "Wildwood Shrub Maze",       "Forest", H4Terrain.GrassLush,      9, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.GrassTrees,   BiomeDecorKind.GrassShrubs,["bank", "clover", "artifact_minor"], 6500);
        Add("forest_05", "Redwood Ranger Outpost",    "Forest", H4Terrain.GrassDry,       7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.PineTrees,    BiomeDecorKind.AnimalsMeadow,["redwood", "beastmaster", "wagon", "chest"], 5200);

        // 7. Frozen Tundra & Glacial Vaults (5)
        Add("snow_01",   "Glacier Vault of Ice",      "Snow",   H4Terrain.Ice,            8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.SnowMountains,BiomeDecorKind.SnowShrubs,["ice_spire", "bank", "artifact_major", "gem"], 10500);
        Add("snow_02",   "Frostbite Pine Maze",       "Snow",   H4Terrain.Snow,           9, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.SnowTrees,    BiomeDecorKind.SnowShrubs,["dwelling3", "shrine3", "artifact_minor"], 7500);
        Add("snow_03",   "Thermal Ice Geysers",       "Snow",   H4Terrain.Snow,           8, MicroBiomeStyle.OpenClearing, BiomeDecorKind.SnowRocks,    BiomeDecorKind.Geysers,   ["mana_well", "abandoned_mine", "vein", "chest"], 7000);
        Add("snow_04",   "Frozen Ruined Citadel",     "Snow",   H4Terrain.Ice,            8, MicroBiomeStyle.MarketSquare, BiomeDecorKind.SnowMountains,BiomeDecorKind.Walls,     ["coliseum_might", "ice_spire", "artifact_minor"], 8200);
        Add("snow_05",   "Yeti's Bone Cavern",        "Snow",   H4Terrain.Snow,           8, MicroBiomeStyle.DragonLair,   BiomeDecorKind.SnowRocks,    BiomeDecorKind.Skeletons, ["dwelling4", "corpse", "artifact_major"], 12000);

        // 8. Swamps, Sunken Ruins & Jungle Shrines (5)
        Add("swamp_01",  "Hydra's Cypress Bog",       "Swamp",  H4Terrain.SwampDeep,      9, MicroBiomeStyle.DragonLair,   BiomeDecorKind.SwampTrees,   BiomeDecorKind.SwampReeds,["dwelling4", "bank", "artifact_major"], 12500);
        Add("swamp_02",  "Sunken Column Temple",      "Swamp",  H4Terrain.SwampShallow,   8, MicroBiomeStyle.OpenClearing, BiomeDecorKind.SwampTrees,   BiomeDecorKind.Columns,   ["temple", "shrine4", "mana_well", "artifact_minor"], 7800);
        Add("swamp_03",  "Mossy Frog & Duck Marsh",   "Swamp",  H4Terrain.DirtMossy,      7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.SwampTrees,   BiomeDecorKind.AnimalsSwamp,["windmill", "campfire", "chest", "gem"], 4800);
        Add("swamp_04",  "Overgrown Vine Labyrinth",  "Swamp",  H4Terrain.SwampShallow,   9, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.SwampTrees,   BiomeDecorKind.Vines,     ["tree_knowledge", "bank", "artifact_minor"], 8200);
        Add("swamp_05",  "Witch's Mushroom Fen",      "Swamp",  H4Terrain.DirtMossy,      8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.SwampRocks,   BiomeDecorKind.Mushrooms, ["shrine3", "conservatory", "artifact_minor"], 6800);

        // 9. Deserts, Dunes & Ancient Pyramids (5)
        Add("desert_01", "Sun-Baked Dune Oasis",      "Desert", H4Terrain.SandDesert,     8, MicroBiomeStyle.OpenClearing, BiomeDecorKind.DesertTrees,  BiomeDecorKind.Dunes,     ["fountain", "wagon", "chest", "artifact_minor"], 6200);
        Add("desert_02", "Pharaoh's Column Pyramid",  "Desert", H4Terrain.SandDesert,     9, MicroBiomeStyle.DragonLair,   BiomeDecorKind.DesertMountains,BiomeDecorKind.Columns, ["bank", "shrine4", "artifact_major", "gem"], 13000);
        Add("desert_03", "Nomad Cactus Canyon",       "Desert", H4Terrain.RoughSunBaked,  8, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.DesertTrees,  BiomeDecorKind.Cacti,     ["dwelling3", "arena", "campfire", "chest"], 7000);
        Add("desert_04", "Sandstone Rift Basin",      "Desert", H4Terrain.SandDesert,     8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.SandRocks,    BiomeDecorKind.CracksHoles,["abandoned_mine", "vein", "artifact_minor"], 7400);
        Add("desert_05", "Behemoth Desert Crag",      "Desert", H4Terrain.RoughSunBaked,  9, MicroBiomeStyle.DragonLair,   BiomeDecorKind.DesertMountains,BiomeDecorKind.Skeletons,["dwelling4", "corpse", "merc_camp", "artifact_major"], 13500);

        // 10. War Camps & Hero Training Grounds (5)
        Add("war_01",    "Grand Coliseum of Champions","War",   H4Terrain.Dirt,           8, MicroBiomeStyle.MarketSquare, BiomeDecorKind.GrassRoughMountains,BiomeDecorKind.Walls,["coliseum_might", "merc_camp", "learning_stone", "wagon"], 7200);
        Add("war_02",    "Barbarian Training Camp",   "War",    H4Terrain.RoughRocky,     7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.RoughRocks,   BiomeDecorKind.RoughShrubs,["arena", "dwelling3", "wagon", "campfire"], 6400);
        Add("war_03",    "Knight's Tournament Field", "War",    H4Terrain.GrassLush,      8, MicroBiomeStyle.MarketSquare, BiomeDecorKind.GrassTrees,   BiomeDecorKind.Farms,     ["arena", "temple", "wagon", "gold"], 6000);
        Add("war_04",    "Siege Ruins & Armory",      "War",    H4Terrain.Dirt,           8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.RoughRocks,   BiomeDecorKind.BurnedBuildings,["blacksmith", "merc_camp", "corpse", "artifact_minor"], 6800);
        Add("war_05",    "Watchtower Garrison",       "War",    H4Terrain.GrassDry,       7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.PineTrees,    BiomeDecorKind.Walls,     ["redwood", "arena", "campfire", "chest"], 5600);

        // 11. Deep Cavern & Subterranean Outcrops (5)
        Add("deep_01",   "Subterranean Crystal Rift", "Cavern", H4Terrain.SubterraneanDirt,8,MicroBiomeStyle.BoneRing,     BiomeDecorKind.SubterraneanMountains,BiomeDecorKind.Mushrooms,["abandoned_mine", "vein", "gem", "artifact_major"], 9500);
        Add("deep_02",   "Underdark Mushroom Maze",   "Cavern", H4Terrain.SubterraneanDirt,9,MicroBiomeStyle.ForestMaze,   BiomeDecorKind.SubterraneanRocks,BiomeDecorKind.Mushrooms,["bank", "shrine3", "artifact_minor", "chest"], 8200);
        Add("deep_03",   "Shadow Column Vault",       "Cavern", H4Terrain.EnchantedStone, 8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.SubterraneanMountains,BiomeDecorKind.Columns,["dwelling4", "shrine4", "artifact_major"], 12500);
        Add("deep_04",   "Abyssal Cracks & Geysers",  "Cavern", H4Terrain.SubterraneanDirt,8,MicroBiomeStyle.OpenClearing, BiomeDecorKind.SubterraneanRocks,BiomeDecorKind.Geysers,["vein", "shrine4", "gold", "gem"], 9000);
        Add("deep_05",   "Mossy Cavern Spring",       "Cavern", H4Terrain.DirtMossy,      7, MicroBiomeStyle.OpenClearing, BiomeDecorKind.SubterraneanRocks,BiomeDecorKind.Moss,   ["mana_well", "learning_stone", "chest", "gem"], 6200);

        // 12. Mythic Treasure Vaults (5)
        Add("vault_01",  "Golden Treasury Vault",     "Vault",  H4Terrain.EnchantedStone, 8, MicroBiomeStyle.MarketSquare, BiomeDecorKind.GrassMountains,BiomeDecorKind.Columns,  ["gold", "vein", "chest", "artifact_major", "gem"], 11000);
        Add("vault_02",  "Ancient Dragon Hoard",      "Vault",  H4Terrain.VolcanicCool,   9, MicroBiomeStyle.DragonLair,   BiomeDecorKind.LavaMountains,BiomeDecorKind.LavaFlows, ["bank", "artifact_major", "gold", "vein"], 15500);
        Add("vault_03",  "Emerald Garden Sanctuary",  "Vault",  H4Terrain.MagicGarden,    8, MicroBiomeStyle.OpenClearing, BiomeDecorKind.GrassTrees,   BiomeDecorKind.Gardens,   ["temple", "tree_knowledge", "mana_well", "artifact_major"], 10500);
        Add("vault_04",  "Forgotten Mountain Vault",  "Vault",  H4Terrain.RoughRocky,     9, MicroBiomeStyle.ForestMaze,   BiomeDecorKind.RoughMountains,BiomeDecorKind.Walls,    ["bank", "abandoned_mine", "artifact_major", "gold"], 12000);
        Add("vault_05",  "Relic Shrine of the Ancients","Vault",H4Terrain.MagicPlains,    8, MicroBiomeStyle.BoneRing,     BiomeDecorKind.SnowMountains,BiomeDecorKind.Columns,   ["shrine5", "coliseum_magic", "artifact_major", "gem"], 13000);

        // 13. Dense Passable Woodlands & Natural Groves (10 — NO walls, NO artifact hoards, blends with host terrain!)
        Add("woods_01",  "Dense Oak Woodland",        "Woods",  H4Terrain.GrassLush,      9, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.GrassTrees,  BiomeDecorKind.Flowers,    ["campfire"], 0, "", keepHostTerrain: true);
        Add("woods_02",  "Autumn Maple Thicket",      "Woods",  H4Terrain.GrassDry,       9, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.AutumnTrees, BiomeDecorKind.Stumps,     ["wood"], 0, "", keepHostTerrain: true);
        Add("woods_03",  "Deep Pine Timberland",      "Woods",  H4Terrain.GrassDry,       9, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.PineTrees,   BiomeDecorKind.Logs,       ["wood", "campfire"], 0, "", keepHostTerrain: true);
        Add("woods_04",  "Snowy Taiga Grove",         "Woods",  H4Terrain.Snow,           8, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.SnowTrees,   BiomeDecorKind.SnowShrubs, ["campfire"], 0, "", keepHostTerrain: true);
        Add("woods_05",  "Misty Cypress Hollow",      "Woods",  H4Terrain.SwampShallow,   8, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.SwampTrees,  BiomeDecorKind.SwampReeds, [], 0, "", keepHostTerrain: true);
        Add("woods_06",  "Mushroom Fairy Glade",      "Woods",  H4Terrain.DirtMossy,      7, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.GrassTrees,  BiomeDecorKind.Mushrooms,  ["clover"], 0, "", keepHostTerrain: true);
        Add("woods_07",  "Lumberjack Logging Camp",   "Woods",  H4Terrain.Dirt,           8, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.PineTrees,   BiomeDecorKind.Stumps,     ["wood", "wood", "campfire"], 1800, "", keepHostTerrain: true);
        Add("woods_08",  "Wild Shrub & Bramble Copse","Woods",  H4Terrain.GrassLush,      8, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.GrassShrubs, BiomeDecorKind.Flowers,    ["clover"], 0, "", keepHostTerrain: true);
        Add("woods_09",  "Deadwood Whispering Grove", "Woods",  H4Terrain.CursedGround,   8, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.DeadTrees,   BiomeDecorKind.Skeletons,  ["campfire"], 2200, "", keepHostTerrain: true);
        Add("woods_10",  "Desert Palm Oasis Grove",   "Woods",  H4Terrain.SandDesert,     7, MicroBiomeStyle.DensePassableWoods, BiomeDecorKind.DesertTrees, BiomeDecorKind.Dunes,      ["fountain"], 0, "", keepHostTerrain: true);

        // 14. Open Living Landmarks — Farms, Pastures, Gardens, Ruins & Natural Wonders (10 — NO solid walls!)
        Add("scenic_01", "Countryside Pig Farmstead", "Scenic", H4Terrain.GrassLush,      8, MicroBiomeStyle.OpenScenic, BiomeDecorKind.Farms,        BiomeDecorKind.AnimalsMeadow, ["windmill", "campfire"], 0, "", keepHostTerrain: true);
        Add("scenic_02", "Royal Pleasure Garden",     "Scenic", H4Terrain.GrassLush,      7, MicroBiomeStyle.OpenScenic, BiomeDecorKind.Gardens,      BiomeDecorKind.Flowers,       ["fountain", "clover"], 0, "", keepHostTerrain: true);
        Add("scenic_03", "Wildflower & Duck Meadow",  "Scenic", H4Terrain.GrassLush,      8, MicroBiomeStyle.OpenScenic, BiomeDecorKind.Flowers,      BiomeDecorKind.AnimalsSwamp,  ["clover"], 0, "", keepHostTerrain: true);
        Add("scenic_04", "Abandoned Burned Hamlet",   "Scenic", H4Terrain.ScorchedEarth,  7, MicroBiomeStyle.OpenScenic, BiomeDecorKind.BurnedBuildings, BiomeDecorKind.Logs,       ["campfire", "chest"], 2500, "", keepHostTerrain: true);
        Add("scenic_05", "Ancient Ruined Colonnade",  "Scenic", H4Terrain.Dirt,           7, MicroBiomeStyle.OpenScenic, BiomeDecorKind.Columns,      BiomeDecorKind.Moss,          ["learning_stone"], 2200, "", keepHostTerrain: true);
        Add("scenic_06", "Old Stone Wall Pasture",    "Scenic", H4Terrain.GrassDry,       7, MicroBiomeStyle.OpenScenic, BiomeDecorKind.Walls,        BiomeDecorKind.AnimalsMeadow, ["windmill"], 0, "", keepHostTerrain: true);
        Add("scenic_07", "Old Battlefield Boneyard",  "Scenic", H4Terrain.Dirt,           7, MicroBiomeStyle.OpenScenic, BiomeDecorKind.Skeletons,    BiomeDecorKind.DeadTrees,     ["campfire"], 2000, "", keepHostTerrain: true);
        Add("scenic_08", "Steaming Geyser Field",     "Scenic", H4Terrain.VolcanicCool,   7, MicroBiomeStyle.OpenScenic, BiomeDecorKind.Geysers,      BiomeDecorKind.CracksHoles,   [], 0, "", keepHostTerrain: true);
        Add("scenic_09", "Shifting Sand Dunes",       "Scenic", H4Terrain.SandDesert,     8, MicroBiomeStyle.OpenScenic, BiomeDecorKind.Dunes,        BiomeDecorKind.Cacti,         ["campfire"], 0, "", keepHostTerrain: true);
        Add("scenic_10", "Mossy Boulder Outcrop",     "Scenic", H4Terrain.RoughRocky,     7, MicroBiomeStyle.OpenScenic, BiomeDecorKind.RoughRocks,   BiomeDecorKind.Moss,          ["redwood"], 0, "", keepHostTerrain: true);

        return list.ToArray();
    }
}
