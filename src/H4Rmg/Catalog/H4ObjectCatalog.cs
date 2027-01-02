using H4Core.Data;
using H4Core.Maps;

namespace H4Rmg.Catalog;

public sealed record RmgObjectBlueprint(
    string Name,
    string DefName,
    ushort TypeId,
    string TypeName,
    ushort SubTypeId,
    string SubTypeName,
    int Width,
    int Height,
    int GuardDx,
    int GuardDy,
    int Value,
    int Weight,
    bool IsMaterialPile = false
);

public sealed record RmgMineBlueprint(
    string DefName,
    ushort SubTypeId,
    string SubTypeName,
    string Orientation,
    ushort OrientationId,
    int Value
);

public sealed record RmgDecorBlueprint(
    string DefName,
    ushort SubTypeId,
    string SubTypeName,
    ushort SubType2Id,
    string SubType2Name
);

public static class H4ObjectCatalog
{
    public static readonly (string Alignment, string DefRight, string DefLeft, H4AlignmentMask Mask)[] Towns =
    [
        ("life",   "castle.Haven.Fort R",      "castle.Haven.Fort",      H4AlignmentMask.Life),
        ("order",  "castle.Academy.Fort R",    "castle.Academy.Fort",    H4AlignmentMask.Order),
        ("death",  "castle.Necropolis.fort r", "castle.Necropolis.Fort", H4AlignmentMask.Death),
        ("chaos",  "castle.Asylum.Fort R",     "castle.Asylum.Fort",     H4AlignmentMask.Chaos),
        ("nature", "castle.Preserve.fort r",   "castle.Preserve.fort",   H4AlignmentMask.Nature),
        ("might",  "castle.Stronghold.fort r", "castle.Stronghold.fort", H4AlignmentMask.Might)
    ];

    // All 7 mines verified directly from v29 (WoW / Equilibris 3.51) maps
    public static readonly RmgMineBlueprint GoldMine     = new("mine.Gold R",          0, "gold_mine",      "right", 1, 7000);
    public static readonly RmgMineBlueprint Sawmill      = new("mine.Sawmill R",       1, "sawmill",        "right", 1, 1500);
    public static readonly RmgMineBlueprint OrePit       = new("mine.Ore Pit R",       2, "ore_pit",        "right", 1, 1500);
    public static readonly RmgMineBlueprint CrystalMine  = new("mine.Crystal R",       3, "crystal_mine",   "right", 1, 3500);
    public static readonly RmgMineBlueprint SulfurMine   = new("mine.Sulfur R",        4, "sulfur_mine",    "right", 1, 3500);
    public static readonly RmgMineBlueprint AlchemistLab = new("mine.Alchemists Lab",  5, "alchemists_lab", "left",  0, 3500);
    public static readonly RmgMineBlueprint GemMine      = new("mine.Gem R",           6, "gem_mine",       "right", 1, 3500);

    public static readonly RmgMineBlueprint[] RareMines =
    [
        CrystalMine, SulfurMine, AlchemistLab, GemMine
    ];

    // All 7 Abandoned Mines verified byte-for-byte from v29 Fire and Ice.h4c (TypeId = 0, "abandoned_mine")
    public static readonly RmgMineBlueprint[] AbandonedMines =
    [
        new("mine.Abandoned.Gold",           0, "abandoned_gold_mine",      "left", 0, 7500),
        new("mine.Abandoned.Sawmill",        1, "abandoned_sawmill",        "left", 0, 2200),
        new("mine.Abandoned.Ore Pit",        2, "abandoned_ore_pit",        "left", 0, 2200),
        new("mine.Abandoned.Crystal",        3, "abandoned_crystal_mine",   "left", 0, 4200),
        new("mine.Abandoned.Sulphur",        4, "abandoned_sulfur_mine",    "left", 0, 4200),
        new("mine.Abandoned.Alchemists Lab", 5, "abandoned_alchemists_lab", "left", 0, 4200),
        new("mine.Abandoned.Gem",            6, "abandoned_gem_mine",       "left", 0, 4200)
    ];

    public static H4AbandonedMineObject CreateAbandonedMine(Random rng, int x, int y, int z = 0, int? specificIndex = null)
    {
        var bp = AbandonedMines[specificIndex.HasValue ? Math.Clamp(specificIndex.Value, 0, AbandonedMines.Length - 1) : rng.Next(AbandonedMines.Length)];
        return new H4AbandonedMineObject
        {
            X = x, Y = y, Z = z,
            DefName = bp.DefName,
            SubTypeId = bp.SubTypeId,
            SubTypeName = bp.SubTypeName,
            OrientationId = bp.OrientationId,
            Orientation = bp.Orientation
        };
    }

    // All 7 Resource Veins / Deposits (WoW v29.2: TypeId = 100, "vein"; tree_of_knowledge = 99)
    public static readonly RmgMineBlueprint[] ResourceVeins =
    [
        new("mine.Vein.Gold",      0, "gold_vein",        "left", 0, 2500),
        new("mine.Vein.Wood Pile", 1, "logging_camp",     "left", 0, 1400),
        new("mine.Vein.Ore",       2, "ore_deposit",      "left", 0, 1400),
        new("mine.Vein.Crystal",   3, "crystal_vein",     "left", 0, 2000),
        new("mine.Vein.Sulfur",    4, "sulfur_vein",      "left", 0, 2000),
        new("mine.Vein.Cinnabar",  5, "cinnabar_deposit", "left", 0, 2000),
        new("mine.Vein.Gem",       6, "gem_vein",         "left", 0, 2000)
    ];

    public static H4AlignedObject CreateResourceVein(Random rng, int x, int y, int z = 0, int? specificIndex = null)
    {
        var bp = ResourceVeins[specificIndex.HasValue ? Math.Clamp(specificIndex.Value, 0, ResourceVeins.Length - 1) : rng.Next(ResourceVeins.Length)];
        return new H4AlignedObject
        {
            X = x, Y = y, Z = z,
            DefName = bp.DefName,
            TypeId = 100, TypeName = "vein",
            SubTypeId = bp.SubTypeId, SubTypeName = bp.SubTypeName,
            SubType2Id = bp.OrientationId, SubType2Name = bp.Orientation
        };
    }

    // All 25 Aligned Magic Shrines (5 Schools x 5 Levels) verified byte-for-byte from v29 Bandits of the Rifen Maze.h4c
    public static readonly (string CapName, ushort SchoolId, string SchoolName)[] ShrineSchools =
    [
        ("Life",   0, "life"),
        ("Order",  1, "order"),
        ("Death",  2, "death"),
        ("Chaos",  3, "chaos"),
        ("Nature", 4, "nature")
    ];

    public static H4ShrineObject CreateShrine(H4Terrain terrain, int level, Random rng, int x, int y, int z = 0, int? schoolIndex = null)
    {
        int lvl = Math.Clamp(level, 1, 5);
        int idx = schoolIndex ?? terrain switch
        {
            H4Terrain.GrassLush or H4Terrain.FieldOfLife or H4Terrain.FieldOfGlory => 0,
            H4Terrain.MagicPlains or H4Terrain.EnchantedStone or H4Terrain.Snow or H4Terrain.Ice => 1,
            H4Terrain.CursedGround or H4Terrain.SubterraneanRock => 2,
            H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.ScorchedEarth or H4Terrain.SwampDeep => 3,
            H4Terrain.GrassDry or H4Terrain.MagicGarden or H4Terrain.SwampShallow => 4,
            _ => rng.Next(ShrineSchools.Length)
        };
        var s = ShrineSchools[Math.Clamp(idx, 0, ShrineSchools.Length - 1)];
        return new H4ShrineObject
        {
            X = x, Y = y, Z = z,
            DefName = $"shrines.{s.CapName} {lvl}",
            Level = lvl,
            SchoolId = s.SchoolId,
            SchoolName = s.SchoolName
        };
    }

    // Verified v29 Creature Banks (15 land banks, TypeId = 20 = 0x14, "creature_bank")
    public static readonly RmgObjectBlueprint[] CreatureBanks =
    [
        new("Bandit Camp",     "creature bank.Bandit Camp",     20, "creature_bank", 11, "bandit_camp",    2, 2, 0, 2,  3500, 10),
        new("Imp Cache",       "creature bank.Imp Cache",       20, "creature_bank", 12, "imp_cache",      2, 2, 0, 2,  4000, 10),
        new("Faerie Ring",     "creature bank.Faerie Ring",     20, "creature_bank", 10, "faerie_ring",    2, 2, 0, 2,  4500,  8),
        new("Forest Glenn",    "creature bank.Forest Glenn",    20, "creature_bank", 16, "forest_glenn",   2, 2, 0, 2,  5500,  8),
        new("Graveyard",       "creature bank.Graveyard",       20, "creature_bank",  4, "graveyard",      3, 3, 0, 3,  6000,  8),
        new("Red Dwarf Mines", "creature bank.Red Dwarf Mines", 20, "creature_bank",  7, "dwarven_mines",  2, 3, 0, 3,  6500,  8),
        new("Harpy Nest",      "creature bank.Harpy Nest",      20, "creature_bank", 20, "harpy_nest",     2, 2, 0, 2,  7500,  7),
        new("Griffin Nest",    "creature bank.Griffin Nest",    20, "creature_bank",  3, "griffin_nest",   2, 2, 0, 2,  8000,  7),
        new("Crypt",           "creature bank.Crypt",           20, "creature_bank", 19, "crypt",          3, 3, 0, 3,  8500,  7),
        new("Ruins",           "creature bank.ruins",           20, "creature_bank", 15, "ruins",          3, 3, 0, 3,  9000,  6),
        new("Lair",            "creature bank.Lair",            20, "creature_bank", 17, "lair",           2, 2, 0, 2,  9500,  6),
        new("Ivory Tower",     "creature bank.Ivory Tower",     20, "creature_bank",  6, "ivory_tower",    2, 2, 0, 2, 11000,  5),
        new("Temple of Light", "creature bank.Temple",          20, "creature_bank",  9, "temple_of_light",3, 3, 0, 3, 11500,  5),
        new("Keep",            "creature bank.Keep",            20, "creature_bank",  2, "keep",           2, 2, 0, 2, 12000,  5),
        new("Labyrinth",       "creature bank.Labyrinth",       20, "creature_bank",  8, "minotaurs_maze", 3, 2, 0, 2, 13000,  4),
        new("Pyramid",         "creature bank.Pyramid",         20, "creature_bank",  5, "pyramid",        3, 3, 0, 3, 15000,  4),
        new("Dragon City",     "creature bank.Dragon City",     20, "creature_bank",  1, "dragon_city",    4, 4, 0, 4, 22000,  3)
    ];

    public static H4WeeklyGeneratorObject CreateWaterWheel(int x, int y, bool faceRight) => new()
    {
        X = x, Y = y, Z = 0,
        DefName = faceRight ? "mine.Weekly.Water Wheel R" : "mine.Weekly.Water Wheel",
        SubTypeId = 0, SubTypeName = "water_wheel",
        Owner = H4PlayerColor.Neutral
    };

    public static H4WeeklyGeneratorObject CreateRandomWeeklyGenerator(Random rng, int x, int y, int z = 0)
    {
        (string Def, ushort SubId, string SubName)[] pool =
        [
            ("mine.Weekly.woodcutters_cottage", 1, "woodcutters_cottage"),
            ("mine.Weekly.Miner's Guilds",      2, "miners_guild"),
            ("mine.Weekly.Crystal Pool",        3, "crystal_garden"),
            ("mine.Weekly.Imp Pit",             4, "imp_pit"),
            ("mine.Weekly.Apprentice's Lab",    5, "apprentices_lab"),
            ("mine.Weekly.Leprechaun",          6, "leprechaun")
        ];
        var pick = pool[rng.Next(pool.Length)];
        return new H4WeeklyGeneratorObject { X = x, Y = y, Z = z, DefName = pick.Def, SubTypeId = pick.SubId, SubTypeName = pick.SubName, Owner = H4PlayerColor.Neutral };
    }

    public static H4SchoolObject CreateSchool(string? preferredTheme, Random rng, int x, int y, int z = 0, bool experimentalSkills = false)
    {
        (string Def, ushort SubId, string SubName, byte[] Mask, bool IsMagic)[] schools =
        [
            // 100% official 6-byte SkillMasks verified from 40 original HoMM 4 maps:
            ("Skill Enhancer.Magic University",  0, "magic_university", [0x00, 0x00, 0x00, 0xE0, 0xFF, 0x0F], true),
            ("Skill Enhancer.War College",       1, "war_college",      [0x00, 0x00, 0xFE, 0x1F, 0x00, 0x00], false),
            ("Skill Enhancer.School of Magic",   2, "school_of_magic",  [0x00, 0xF0, 0x01, 0x00, 0x00, 0x00], true),
            ("Skill Enhancer.School of War",     3, "school_of_war",    [0x00, 0x0F, 0x00, 0x00, 0x00, 0x00], false),
            ("Skill Enhancer.Library",           4, "library",          [0x00, 0xF0, 0x01, 0xE0, 0xFF, 0x0F], true),
            ("Skill Enhancer.Veteran's_Guild",   5, "war_institute",    [0x00, 0x0F, 0xFE, 0x1F, 0x00, 0x00], false),
            ("Skill Enhancer.Witch's Hut",       6, "witchs_hut",       [0x00, 0xF0, 0x01, 0x00, 0x00, 0x00], true),
            ("Skill Enhancer.beastmaster's hut", 7, "beastmasters_hut", [0x00, 0x0F, 0x00, 0x00, 0x00, 0x00], false)
        ];
        var pool = preferredTheme == "Magic"
            ? schools.Where(s => s.IsMagic).ToArray()
            : preferredTheme == "Desert"
                ? schools.Where(s => !s.IsMagic).ToArray()
                : schools;
        var pick = pool[rng.Next(pool.Length)];
        byte[] mask = pick.Mask.ToArray();
        if (experimentalSkills)
        {
            // Beta mode: OR secondary skill branches into the school's skill mask so every academy/hut
            // can also teach standalone secondary branches without stripping primary skills from Libraries/Guilds!
            byte[] extra = pick.IsMagic
                ? [0x00, 0x00, 0x00, 0xE0, 0xFF, 0x0F]
                : [0x00, 0x00, 0xFE, 0x1F, 0x00, 0x00];
            for (int i = 0; i < 6; i++)
                mask[i] |= extra[i];
        }
        return new H4SchoolObject { X = x, Y = y, Z = z, DefName = pick.Def, SubTypeId = pick.SubId, SubTypeName = pick.SubName, SkillMask = mask };
    }

    public static H4ConservatoryObject CreateConservatory(H4Terrain terrain, Random rng, int x, int y, int z = 0)
    {
        (string Def, ushort SubId, string SubName)[] guilds =
        [
            ("mage_guilds.life",   0, "life"),
            ("mage_guilds.order",  1, "order"),
            ("mage_guilds.death",  2, "death"),
            ("mage_guilds.chaos",  3, "chaos"),
            ("mage_guilds.nature", 4, "nature")
        ];
        int idx = terrain switch
        {
            H4Terrain.GrassLush or H4Terrain.FieldOfLife or H4Terrain.FieldOfGlory => 0,
            H4Terrain.MagicPlains or H4Terrain.EnchantedStone or H4Terrain.Snow => 1,
            H4Terrain.CursedGround or H4Terrain.SubterraneanRock => 2,
            H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.SwampDeep => 3,
            H4Terrain.GrassDry or H4Terrain.MagicGarden => 4,
            _ => rng.Next(guilds.Length)
        };
        var pick = guilds[idx];
        return new H4ConservatoryObject { X = x, Y = y, Z = z, DefName = pick.Def, SubTypeId = pick.SubId, SubTypeName = pick.SubName };
    }

    public static H4AlignedObject CreateObelisk(int x, int y, bool black = false) => new()
    {
        X = x, Y = y, Z = 0,
        DefName = black ? "miscellaneous.Obelisks.Black" : "miscellaneous.Obelisks.Gold",
        TypeId = 47, TypeName = "obelisk",
        SubTypeId = (ushort)(black ? 4 : 0), SubTypeName = black ? "black" : "gold",
        SubType2Id = 0, SubType2Name = ""
    };

    /// <summary>
    /// Coastal Ferry (orientations 1..4 for the 4 cardinal shorelines, verified from Conquest of Four lakes.h4c &amp; heroes4.h4r):
    ///   1 ("Ferry"):  anchor on LAND, dry shore -Y, open water +Y
    ///   2 ("Ferry2"): anchor on LAND, dry shore -X, open water +X
    ///   3 ("Ferry3"): anchor on WATER, open water -Y, dry shore +Y
    ///   4 ("Ferry4"): anchor on WATER, open water -X, dry shore +X
    /// </summary>
    public static H4AlignedObject CreateFerry(int x, int y, int orientation, int z = 0)
    {
        int ori = Math.Clamp(orientation, 1, 4);
        string defName = ori == 1 ? "water objects.Ferry" : $"water objects.Ferry{ori}";
        return new H4AlignedObject
        {
            X = x, Y = y, Z = z,
            DefName = defName,
            TypeId = 29, TypeName = "ferry",
            SubTypeId = (ushort)(ori - 1), SubTypeName = ori.ToString(),
            SubType2Id = 0, SubType2Name = ""
        };
    }

    public static (H4AlignedObject Hut, H4AlignedObject Eye) CreateMagiPair(int hx, int hy, int ex, int ey, int colorIndex)
    {
        (ushort Id, string Lower, string Cap)[] colors =
        [
            (0, "blue", "Blue"), (1, "green", "Green"), (2, "orange", "Orange"),
            (3, "purple", "Purple"), (4, "red", "Red"), (5, "teal", "Teal")
        ];
        var c = colors[Math.Abs(colorIndex) % colors.Length];
        var hut = new H4AlignedObject
        {
            X = hx, Y = hy, Z = 0,
            DefName = $"Shroud Removers.Hut_Magi.{c.Cap}",
            TypeId = 34, TypeName = "hut_of_the_magi",
            SubTypeId = c.Id, SubTypeName = c.Lower, SubType2Id = 0, SubType2Name = ""
        };
        var eye = new H4AlignedObject
        {
            X = ex, Y = ey, Z = 0,
            DefName = $"Shroud Removers.Eye_Magi.{c.Cap}",
            TypeId = 27, TypeName = "eye_of_the_magi",
            SubTypeId = c.Id, SubTypeName = c.Lower, SubType2Id = 0, SubType2Name = ""
        };
        return (hut, eye);
    }

    public static readonly RmgObjectBlueprint Windmill =
        new("Windmill", "mine.Weekly.windmill", 103, "windmill", 0, "", 2, 2, 0, 2, 1800, 6);

    public static readonly RmgObjectBlueprint LearningStone =
        new("Learning Stone", "Power Ups.Learning Stone", 2, "academy", 0, "", 1, 1, -1, 1, 1800, 7);

    // Small 1x1 pickups ideal for rich treasure clusters (all 22 verified v29!)
    public static readonly RmgObjectBlueprint[] ClusterPickups =
    [
        new("Gold Pile",           "Resources.Gold",                     41, "material_pile",        0, "gold_pile",          1, 1, 0, 1,  800, 18, IsMaterialPile: true),
        new("Wood Pile",           "Resources.Wood",                     41, "material_pile",        1, "wood_pile",          1, 1, 0, 1,  600, 12, IsMaterialPile: true),
        new("Ore Pile",            "Resources.Ore",                      41, "material_pile",        2, "ore_pile",           1, 1, 0, 1,  600, 12, IsMaterialPile: true),
        new("Crystal Pile",        "Resources.Crystal",                  41, "material_pile",        3, "crystal_pile",       1, 1, 0, 1,  900,  7, IsMaterialPile: true),
        new("Sulfur Pile",         "Resources.Sulfur",                   41, "material_pile",        4, "sulfur_pile",        1, 1, 0, 1,  900,  7, IsMaterialPile: true),
        new("Mercury Pot",         "Resources.Mercury",                  41, "material_pile",        5, "pot_of_mecury",      1, 1, 0, 1,  900,  7, IsMaterialPile: true),
        new("Gem Pile",            "Resources.Gem",                      41, "material_pile",        6, "gem_pile",           1, 1, 0, 1,  900,  7, IsMaterialPile: true),
        new("Random Resource",     "Resources.Random Resource",          63, "random_material_pile", 0, "",                   1, 1, 0, 1,  900, 12, IsMaterialPile: true),
        new("Campfire",            "Resources.Campfire",                 12, "campfire",             0, "",                   1, 1, 0, 1, 1000,  9),
        new("Skeleton Corpse",     "Resources.Skeleton",                 19, "corpse",               0, "",                   1, 1, 0, 1, 1400,  6),
        new("Medicine Wagon",      "Resources.Medicine Wagon",           42, "medicine_wagon",       0, "",                   1, 1, 0, 1, 1200,  5),
        new("Treasure Chest",      "Resources.Treasure Chest",           98, "treasure",             2, "treasure_chest",     1, 1, 0, 1, 1500, 18),
        new("Traveler's Backpack", "Resources.Traveler's backpack",      98, "treasure",             0, "travelers_backpack", 1, 1, 0, 1, 1200, 10),
        new("Mage's Chest",        "Resources.Mage's Chest",             98, "treasure",             1, "mages_chest",        1, 1, 0, 1, 1400,  8),
        new("Random Item",         "artifacts.random artifact.Item",     60, "random_artifact",      0, "item",               1, 1, 0, 1, 1600, 10),
        new("Random Treasure Art", "artifacts.random artifact.Treasure", 60, "random_artifact",      1, "treasure",           1, 1, 0, 1, 3200,  9),
        new("Random Minor Art",    "artifacts.random artifact.Minor",    60, "random_artifact",      2, "minor",              1, 1, 0, 1, 5800,  6),
        new("Random Major Art",    "artifacts.random artifact.Major",    60, "random_artifact",      3, "major",              1, 1, 0, 1, 9500,  4),
        new("Ruby of Offense",     "power ups.Ruby",                     39, "magic_gem",            2, "ruby_of_offense",    1, 1, 0, 1, 2000,  5),
        new("Sapphire of Health",  "power ups.Sapphire",                 39, "magic_gem",            1, "sapphire_of_health", 1, 1, 0, 1, 2000,  5),
        new("Emerald of Speed",    "power ups.Emerald",                  39, "magic_gem",            3, "emerald_of_speed",   1, 1, 0, 1, 2200,  5),
        new("Opal of Magic",       "power ups.Opal",                     39, "magic_gem",            0, "opal_of_magic",      1, 1, 0, 1, 2000,  5)
    ];

    public static readonly RmgObjectBlueprint Stables =
        new("Stables",         "movement modifiers.Stables",         45, "movement_booster", 0, "stables",         2, 2, -1, 2, 1600, 6);
    public static readonly RmgObjectBlueprint Oasis =
        new("Oasis",           "movement modifiers.Oasis",           45, "movement_booster", 1, "oasis",           2, 2, -1, 2, 1600, 4);
    public static readonly RmgObjectBlueprint BrimstoneLodge =
        new("Brimstone Lodge", "movement modifiers.Brimstone Lodge", 54, "pathfinder",       0, "brimstone_lodge", 2, 2, -1, 2, 1400, 3);
    public static readonly RmgObjectBlueprint WinterLodge =
        new("Winter Lodge",    "movement modifiers.Winter Lodge",    54, "pathfinder",       1, "winter_lodge",    2, 2, -1, 2, 1400, 3);
    public static readonly RmgObjectBlueprint DesertHut =
        new("Desert Hut",      "movement modifiers.Desert Hut",      54, "pathfinder",       2, "desert_hut",      2, 2, -1, 2, 1400, 3);
    public static readonly RmgObjectBlueprint WetLogInn =
        new("Wet Log Inn",     "movement modifiers.Wet Log Inn",     54, "pathfinder",       4, "wet_log_inn",     2, 2, -1, 2, 1400, 3);
    public static readonly RmgObjectBlueprint BarbariansCamp =
        new("Barbarian's Camp","movement modifiers.Barbarian's Camp",54,"pathfinder",       3, "barbarians_camp", 2, 2, -1, 2, 1400, 3);

    // Adventure power-up, movement modifier, pathfinder, mana recharger, temple, morale/luck & scholar buildings (all 100% v29 verified!)
    public static readonly RmgObjectBlueprint[] PowerUpBuildings =
    [
        LearningStone,
        Windmill,
        Stables,
        Oasis,
        new("Rally Flag",          "movement modifiers.Rally Flag",      45, "movement_booster",     3, "rally_flag",         1, 1, -1, 1, 1400, 5),
        new("Water Trough",        "movement modifiers.Water Trough",    45, "movement_booster",     2, "watering_hole",      1, 1, -1, 1, 1200, 6),
        BrimstoneLodge,
        WinterLodge,
        DesertHut,
        WetLogInn,
        BarbariansCamp,
        new("Arena",               "power ups.Arena",                     3, "arena",                0, "",                   2, 2, -1, 2, 4000, 6),
        new("Coliseum of Might",   "power ups.arena_might",              17, "coliseum",             0, "might",              3, 2, -1, 2, 4500, 5),
        new("Coliseum of Magic",   "power ups.arena_magic",              17, "coliseum",             1, "magic",              3, 2, -1, 2, 4500, 5),
        new("Training Grounds",    "power ups.Training Grounds",         97, "training_grounds",     0, "",                   2, 2, -1, 2, 3200, 5),
        new("Tree of Knowledge",   "power ups.Tree of Knowledge",        99, "tree_of_knowledge",    0, "",                   1, 1, -1, 1, 3500, 5),
        new("Sacred Fountain",     "power ups.Sacred Fountain",          74, "sacred_grove",         0, "",                   2, 2, -1, 2, 2600, 4),
        new("Fountain of Fortune", "power ups.Fountain of Fortune",      31, "fountain",             4, "fountain_of_fortune",1, 1, -1, 1, 1000, 5),
        new("Fountain of Strength","power ups.Fountain of Strength",     31, "fountain",             0, "fountain_of_strength",1,1, -1, 1, 1400, 5),
        new("Fountain of Vigor",   "power ups.Fountain of Vigor",        31, "fountain",             2, "fountain_of_vigor",  1, 1, -1, 1, 1200, 5),
        new("Fountain of Youth",   "power ups.fountain of Youth",        31, "fountain",             5, "fountain_of_youth",  1, 1, -1, 1, 1500, 4),
        new("Pool of Power",       "power ups.Pool of Power",            31, "fountain",             3, "pool_of_power",      1, 1, -1, 1, 1500, 4),
        new("Spring of Speed",     "power ups.Spring of Speed",          31, "fountain",             1, "spring_of_speed",    1, 1, -1, 1, 1400, 4),
        // Mana Rechargers (6 verified v29)
        new("Magic Well",          "Mana Rechargers.magic well",         40, "mana_recharger",       0, "magic_well",         1, 1, -1, 1, 1200, 6),
        new("Magic Fountain",      "Mana Rechargers.Magic Fountain",     40, "mana_recharger",       1, "fountain_of_magic",  2, 2, -1, 2, 1400, 4),
        new("Magician's Pool",     "Mana Rechargers.Magician's Pool",    40, "mana_recharger",       2, "magicians_pool",     2, 2, -1, 2, 1600, 4),
        new("Scarlet Swan Lake",   "Mana Rechargers.Lake of the Scarlet Swan",40,"mana_recharger",   3, "scarlet_swan_lake",  2, 2, -1, 2, 1800, 3),
        new("Magic Spring",        "Mana Rechargers.magic spring",       40, "mana_recharger",       4, "magic_spring",       2, 2, -1, 2, 1400, 4),
        new("Mana Vortex",         "Mana Rechargers.Mana Vortex",        40, "mana_recharger",       5, "mana_vortex",        2, 2, -1, 2, 2200, 3),
        // Morale, Luck & Alignment Temples (10 verified v29.2: temple = TypeId 92)
        new("Clover Field",        "moral-luck boosters.Clover Field",   16, "clover_field",         0, "",                   2, 2, -1, 2,  900, 5),
        new("Faerie Ring (Luck)",  "moral-luck boosters.Faerie Ring",    28, "faerie_ring",          0, "",                   2, 2, -1, 2,  900, 4),
        new("Idol of Fortune",     "moral-luck boosters.Adventurers Totem",35,"idol_of_fortune",     0, "",                   1, 1, -1, 1, 1000, 5),
        new("Luck Stone",          "moral-luck boosters.luck Stone",      7, "blattner_stone",       0, "",                   2, 2, -1, 2, 1000, 4),
        new("Rainbow",             "moral-luck boosters.Rainbow",        59, "rainbow",              0, "",                   2, 2, -1, 2, 1200, 3),
        new("Temple of Life",      "moral-luck boosters.Temple of Light",92, "temple",               0, "life",               2, 2, -1, 2, 1400, 3),
        new("Temple of Order",     "moral-luck boosters.Temple of Order",92, "temple",               1, "order",              2, 2, -1, 2, 1400, 3),
        new("Temple of Death",     "moral-luck boosters.Temple of Darkness",92,"temple",             2, "death",              2, 2, -1, 2, 1400, 3),
        new("Temple of Chaos",     "moral-luck boosters.Temple of Chaos",92, "temple",               3, "chaos",              2, 2, -1, 2, 1400, 3),
        new("Temple of Nature",    "moral-luck boosters.Temple of Nature",92,"temple",               4, "nature",             2, 2, -1, 2, 1400, 3),
        // Scholars & Skill/Spell Teachers (9 verified v29)
        new("Tactician",           "Scholars.Tactician",                 89, "teacher",              0, "tactician",          1, 1, -1, 1, 2000, 3),
        new("Combat Trainer",      "Scholars.Combat",                    89, "teacher",              1, "trainer",            1, 1, -1, 1, 2000, 3),
        new("Scout Teacher",       "Scholars.Scout",                     89, "teacher",              2, "scout",              1, 1, -1, 1, 1800, 3),
        new("Noble Teacher",       "Scholars.Noble",                     89, "teacher",              3, "noble",              1, 1, -1, 1, 1800, 3),
        new("Priest Teacher",      "Scholars.Priest",                    89, "teacher",              4, "priest",             1, 1, -1, 1, 2000, 3),
        new("Scholar",             "Scholars.Scholar",                   89, "teacher",              5, "scholar",            1, 1, -1, 1, 2200, 4),
        new("Lich Teacher",        "Scholars.Lich",                      89, "teacher",              6, "lich",               1, 1, -1, 1, 2200, 3),
        new("Sorcerer Teacher",    "Scholars.Sorcerer",                  89, "teacher",              7, "sorcerer",           1, 1, -1, 1, 2200, 3),
        new("Druid Teacher",       "Scholars.Druid",                     89, "teacher",              8, "druid",              1, 1, -1, 1, 2200, 3),
        // Utility & Shroud Removers
        new("Blacksmith",          "miscellaneous.BlackSmith",            6, "blacksmith",           0, "",                   2, 2, -1, 2, 1500, 5),
        new("Trading Post",        "miscellaneous.Trading Post",         96, "trading_post",         0, "",                   2, 2, -1, 2, 1800, 5),
        new("Tavern",              "miscellaneous.tavern",               88, "tavern",               0, "",                   2, 2, -1, 2, 1600, 4),
        new("Sanctuary",           "miscellaneous.Sanctuary",            75, "sanctuary",            0, "",                   2, 2, -1, 2, 1500, 4),
        new("Mercenary Camp",      "power ups.Mercenary Camp",           43, "mercenary_camp",       0, "",                   3, 3, -1, 3, 2500, 4),
        new("Redwood Tree",        "Shroud Removers.Redwood Tree",       94, "tower",                0, "redwood_tree",       1, 1, -1, 1, 1000, 5),
        new("Watch Tower",         "Shroud Removers.Tower",              94, "tower",                1, "tower",              1, 1, -1, 1, 1200, 4),
        new("Spires of Ice",       "Shroud Removers.Spires of Ice",      94, "tower",                2, "ice_spire",          3, 3, -1, 3, 1200, 3)
    ];

    public static string GetBuildingDescription(string name) => name switch
    {
        "Stables" => "Конюшни: +400 очков хода до конца недели (ускоряет армию!)",
        "Oasis" => "Оазис: +800 очков хода и +1 к морали (идеально для пустынь)",
        "Rally Flag" => "Знамя сбора: +400 очков хода, +1 мораль, +1 удача",
        "Water Trough" => "Водопой: +400 очков хода в этот день",
        "Brimstone Lodge" => "Серный приют: убирает штраф хода на вулканической земле",
        "Winter Lodge" => "Зимняя сторожка: убирает штраф хода на снегу и льду",
        "Desert Hut" => "Хижина кочевников: убирает штраф хода в песках",
        "Wet Log Inn" => "Болотная таверна: убирает штраф хода в болотах",
        "Arena" => "+2 к атаке или защите навсегда (классическая Арена)",
        "Coliseum of Might" => "Колизей Силы: +2 к ближней атаке и защите",
        "Coliseum of Magic" => "Колизей Магии: +2 к силе заклинаний и мане",
        "Training Grounds" => "Тренировочная площадка (+опыт/навыки воина)",
        "Learning Stone" => "Камень обучения (+1000 опыта каждому герою)",
        "Tree of Knowledge" => "Древо знаний (+1 уровень героя)",
        "Sacred Fountain" => "Священная роща (повышение морали/удачи/маны)",
        "Fountain of Fortune" => "Фонтан Удачи (+удача до следующего боя)",
        "Fountain of Strength" => "Фонтан Силы (+атака до следующего боя)",
        "Fountain of Vigor" => "Фонтан Бодрости (+здоровье до следующего боя)",
        "Fountain of Youth" => "Фонтан Юности (+передвижение и мораль)",
        "Pool of Power" => "Источник Маны (удвоение/восстановление маны)",
        "Spring of Speed" => "Источник Скорости (+скорость в бою)",
        "Windmill" => "Ветряная мельница (еженедельные ресурсы)",
        "Blacksmith" => "Кузница (продажа зелий и базового снаряжения)",
        "Trading Post" => "Рынок (обмен ресурсов и торговля)",
        "Tavern" => "Таверна (найм героев, слухи и мораль)",
        "Sanctuary" => "Святилище (безопасное укрытие для армии)",
        "Mercenary Camp" => "Лагерь наёмников (+3 к атаке навсегда)",
        "Redwood Tree" => "Секвойя-наблюдатель (открывает туман войны)",
        "Watch Tower" => "Смотровая башня (открывает большой радиус карты)",
        "Cartographer" => "Картограф (открывает всю сушу/море за золото)",
        _ => "Приключенческая постройка"
    };

    // Verified v29 Specific Creature Dwellings (TypeId = 21, "creature_dwelling") tagged by Biome/Lore Theme
    public sealed record SpecificDwellingSpec(string DefName, ushort SubTypeId, string SubTypeName, int Level, string Theme);

    public static readonly SpecificDwellingSpec[] SpecificDwellings =
    [
        // Swamp / Chaos (Base)
        new("creature generators.Den Of thieves",       3,  "bandit_dwelling",            1, "Swamp"),
        new("creature generators.Orc Camp",             46, "orc_dwelling",               1, "Swamp"),
        new("creature generators.Troglodyte Warren",    58, "troglodyte_dwelling",        1, "Swamp"),
        new("creature generators.Harpy Nest",           30, "harpy_dwelling",             2, "Swamp"),
        new("creature generators.Statuary Garden",      37, "medusa_dwelling",            2, "Swamp"),
        new("creature generators.PillarOfEyes",         5,  "beholder_dwelling",          2, "Swamp"),
        new("creature generators.Troll Cave",           59, "troll_dwelling",             2, "Swamp"),
        new("creature generators.Minotaur's Maze",      39, "minotaur_dwelling",          2, "Swamp"),
        new("creature generators.Hydra Pond",           31, "hydra_dwelling",             4, "Swamp"),
        // Desert / Rough / Might (Base)
        new("creature generators.Centaur Stables",      8,  "centaur_dwelling",           1, "Desert"),
        new("creature generators.Berserker Dwelling",   26, "berserker_dwelling",         1, "Desert"),
        new("creature generators.Nomad Tents",          44, "nomad_dwelling",             2, "Desert"),
        new("creature generators.Ogre Fort",            45, "ogre_mage_dwelling",         3, "Desert"),
        new("creature generators.Cyclops Cave",         13, "cyclops_dwelling",           3, "Desert"),
        new("creature generators.Cliff Nest",           56, "thunderbird_dwelling",       3, "Desert"),
        new("creature generators.Behemoth Crag",        4,  "behemoth_dwelling",          4, "Desert"),
        // Volcanic / Lava / Fire (Base)
        new("creature generators.Torture Chamber",      33, "imp_dwelling",               1, "Volcanic"),
        new("creature generators.Kennels",              9,  "cerberus_dwelling",          2, "Volcanic"),
        new("creature generators.Altar of Fire",        22, "fire_elemental_dwelling",    3, "Volcanic"),
        new("creature generators.Lava Tube",            19, "efreet_dwelling",            3, "Volcanic"),
        new("creature generators.Black Wood",           43, "nightmare_dwelling",         3, "Volcanic"),
        new("creature generators.Dragon Cave",          6,  "black_dragon_dwelling",      4, "Volcanic"),
        new("creature generators.Temple of the Damned", 15, "devil_dwelling",             4, "Volcanic"),
        // Magic / Order / Snow (Base)
        new("creature generators.Halfling Burrow",      29, "halfling_dwelling",          1, "Magic"),
        new("creature generators.Dwarven Mines",        17, "dwarf_dwelling",             1, "Snow"),
        new("creature generators.Parapet",              23, "gargoyle_dwelling",          2, "Magic"),
        new("creature generators.Mage Tower",           35, "mage_dwelling",              2, "Magic"),
        new("creature generators.Golem Factory",        27, "gold_golem_dwelling",        2, "Magic"),
        new("creature generators.Altar of Wishes",      24, "genie_dwelling",             3, "Magic"),
        new("creature generators.Golden Pavilion",      42, "naga_dwelling",              3, "Magic"),
        new("creature generators.Altar of Air",         0,  "air_elemental_dwelling",     3, "Magic"),
        new("creature generators.Altar of Water",       62, "water_elemental_dwelling",   3, "Magic"),
        new("creature generators.Altar of Earth",       18, "earth_elemental_dwelling",   3, "Magic"),
        new("creature generators.Ice Gate",             32, "ice_demon_dwelling",         3, "Snow"),
        new("creature generators.Dragon Factory",       16, "dragon_golem_dwelling",      4, "Magic"),
        new("creature generators.Cloud Castle",         57, "titan_dwelling",             4, "Snow"),
        // Forest / Nature (Base)
        new("creature generators.Fae Trees",            55, "sprite_dwelling",            1, "Forest"),
        new("creature generators.Wolf Den",             64, "wolf_dwelling",              1, "Forest"),
        new("creature generators.Magic Rainbow",        34, "leprechaun_dwelling",        1, "Forest"),
        new("creature generators.Homestead",            20, "elf_dwelling",               2, "Forest"),
        new("creature generators.Tiger Den",            63, "white_tiger_dwelling",       2, "Forest"),
        new("creature generators.hot_house",            66, "waspwort_dwelling",          2, "Forest"),
        new("creature generators.Wine_Keg",             51, "saytr_dwelling",             2, "Forest"),
        new("creature generators.Griffin Cliffs",       28, "griffin_dwelling",           3, "Forest"),
        new("creature generators.Unicorn Glade",        60, "unicorn_dwelling",           3, "Forest"),
        new("creature generators.Mantis Nest",          36, "mantis_dwelling",            4, "Forest"),
        new("creature generators.Magic Forest",         21, "faerie_dragon_dwelling",     4, "Forest"),
        new("creature generators.Funeral Pyre",         48, "phoenix_dwelling",           4, "Forest"),
        // Death / Cursed (Base)
        new("creature generators.Cemetery",             53, "skeleton_dwelling",          1, "Death"),
        new("creature generators.Crypt",                65, "zombie_dwelling",            1, "Death"),
        new("creature generators.Barrow Mound",         25, "ghost_dwelling",             2, "Death"),
        new("creature generators.Embalmers Lab",        41, "mummy_dwelling",             2, "Death"),
        new("creature generators.Spawning Pit",         14, "venom_spawn_dwelling",       3, "Death"),
        new("creature generators.Mansion",              61, "vampire_dwelling",           3, "Death"),
        new("creature generators.Dragon Graveyard",     7,  "bone_dragon_dwelling",       4, "Death"),
        // Life / Plains (Base)
        new("creature generators.Hovel",                47, "peasant_dwelling",           1, "Life"),
        new("creature generators.Squire's Guild",       54, "squire_dwelling",            1, "Life"),
        new("creature generators.Archery Range",        11, "crossbowman_dwelling",       1, "Life"),
        new("creature generators.Guardhouse",           49, "pikeman_dwelling",           2, "Life"),
        new("creature generators.Ballista Works",       2,  "ballista_dwelling",          2, "Life"),
        new("creature generators.Barracks",             12, "crusader_dwelling",          3, "Life"),
        new("creature generators.Monestary",            40, "monk_dwelling",              3, "Life"),
        new("creature generators.Knight's Chapter",     10, "champion_dwelling",          4, "Life"),
        new("creature generators.Altar of Light",       1,  "angel_dwelling",             4, "Life"),
        // Coastal / Pirates
        new("creature generators.Pirates Cove",         50, "pirate_dwelling",            1, "Coastal"),
        // Winds of War Expansion Dwellings (6 dwellings verified from x2_override.h4r!)
        new("creature generators.Beast_pen",            72, "frenzied_gnasher_dwelling",  2, "Volcanic"),
        new("creature generators.Goblin_armory",        67, "goblin_knight_dwelling",     2, "Swamp"),
        new("creature generators.Ward_sorcery",         68, "evil_sorceress_dwelling",    3, "Magic"),
        new("creature generators.Siege_workshop",       71, "catapult_dwelling",          3, "Desert"),
        new("creature generators.Gargantuan_dell",      69, "gargantuan_dwelling",        4, "Forest"),
        new("creature generators.Dark_knights_sanctum", 70, "dark_champion_dwelling",     4, "Death")
    ];

    public static string InferBiomeTheme(H4Terrain terrain, string? microCategory = null)
    {
        if (!string.IsNullOrEmpty(microCategory))
        {
            if (microCategory is "Arcane" or "Magic") return "Magic";
            if (microCategory is "Dragon") return "Volcanic";
            if (microCategory is "Cursed" or "Cavern") return "Death";
            if (microCategory is "Forest" or "Woods") return "Forest";
            if (microCategory is "War" or "Desert" or "Mountain") return "Desert";
            if (microCategory is "Snow") return "Snow";
            if (microCategory is "Swamp") return "Swamp";
            if (microCategory is "Market" or "Scenic") return "Life";
        }
        return terrain switch
        {
            H4Terrain.SwampDeep or H4Terrain.SwampShallow => "Swamp",
            H4Terrain.SandDesert or H4Terrain.SandBeach or H4Terrain.RoughRocky or H4Terrain.RoughSunBaked => "Desert",
            H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.ScorchedEarth => "Volcanic",
            H4Terrain.MagicPlains or H4Terrain.EnchantedStone or H4Terrain.MagicGarden => "Magic",
            H4Terrain.CursedGround or H4Terrain.SubterraneanRock => "Death",
            H4Terrain.Snow or H4Terrain.Ice => "Snow",
            H4Terrain.GrassDry or H4Terrain.FieldOfLife => "Forest",
            _ => "Life"
        };
    }

    public static bool HasAllowedDwelling(HashSet<string>? enabledBuildings)
        => enabledBuildings == null || SpecificDwellings.Any(d => enabledBuildings.Contains(d.DefName));

    public static H4DwellingObject CreateBiomeDwelling(
        H4Terrain terrain, string? microCategory, int minLevel, int maxLevel, Random rng, int x, int y, int z = 0, HashSet<string>? enabledBuildings = null)
    {
        bool IsDwellingAllowed(SpecificDwellingSpec d) => enabledBuildings == null || enabledBuildings.Contains(d.DefName);
        string theme = InferBiomeTheme(terrain, microCategory);
        var pool = SpecificDwellings.Where(d => IsDwellingAllowed(d) && d.Theme == theme && d.Level >= minLevel && d.Level <= maxLevel).ToList();
        if (pool.Count == 0 && theme == "Snow")
            pool = SpecificDwellings.Where(d => IsDwellingAllowed(d) && d.Theme is "Snow" or "Magic" && d.Level >= minLevel && d.Level <= maxLevel).ToList();
        if (pool.Count == 0)
            pool = SpecificDwellings.Where(d => IsDwellingAllowed(d) && d.Theme == theme).ToList();
        if (pool.Count == 0)
            pool = SpecificDwellings.Where(d => IsDwellingAllowed(d) && d.Level >= minLevel && d.Level <= maxLevel).ToList();
        if (pool.Count == 0)
            pool = SpecificDwellings.Where(IsDwellingAllowed).ToList();
        if (pool.Count == 0)
            pool = SpecificDwellings.ToList();

        var chosen = pool[rng.Next(pool.Count)];
        return new H4DwellingObject
        {
            X = x, Y = y, Z = z,
            DefName = chosen.DefName,
            SubTypeId = chosen.SubTypeId,
            SubTypeName = chosen.SubTypeName,
            Owner = H4PlayerColor.Neutral
        };
    }

    // Verified 100% Pure Playable Lore Artifacts (205 Base+GS+WoW from heroes4.h4r/x2_override.h4r + 3 Equilibris 3.51 exclusive!)
    public sealed record LoreArtifactSpec(string DefName, ushort ArtifactId, string SubTypeName, int Tier, string Theme, bool IsEquilibrisOnly = false);

    public static LoreArtifactSpec[] SpecificArtifacts => H4ArtifactCatalog.All;

    // Thread-local per-map artifact spawn tracker: prevents duplicate clusters (e.g. 4 Elven Chainmails in a row!)
    // via deck/bag draw (preferring unspawned artifacts first) + minimum 28-tile spacing between duplicates!
    private sealed class ArtifactSpawnState
    {
        public readonly Dictionary<ushort, int> Counts = new();
        public readonly Dictionary<ushort, List<(int X, int Y, int Z)>> Positions = new();
    }

    [ThreadStatic]
    private static ArtifactSpawnState? _artifactState;

    public static void ResetArtifactTracker()
    {
        _artifactState = new ArtifactSpawnState();
    }

    public static bool HasAllowedArtifact(HashSet<int>? allowedArtifactIds, bool isEquilibris)
        => SpecificArtifacts.Any(a => (!a.IsEquilibrisOnly || isEquilibris) && (allowedArtifactIds == null || allowedArtifactIds.Contains(a.ArtifactId)));

    public static int GetArtifactSpawnCount(ushort artifactId)
        => _artifactState != null && _artifactState.Counts.TryGetValue(artifactId, out int c) ? c : 0;

    public static void RegisterExternalArtifact(ushort artifactId, int x, int y, int z)
    {
        var state = _artifactState ??= new ArtifactSpawnState();
        state.Counts[artifactId] = (state.Counts.TryGetValue(artifactId, out int c) ? c : 0) + 1;
        if (!state.Positions.TryGetValue(artifactId, out var list))
            state.Positions[artifactId] = list = new List<(int, int, int)>();
        list.Add((x, y, z));
    }

    public static H4AlignedObject CreateLoreArtifact(
        H4Terrain terrain, string? microCategory, int minTier, int maxTier,
        HashSet<int>? allowedArtifactIds, Random rng, int x, int y, int z = 0, bool isEquilibris = false)
    {
        string theme = InferBiomeTheme(terrain, microCategory);
        bool IsAllowed(LoreArtifactSpec a) =>
            (!a.IsEquilibrisOnly || isEquilibris) &&
            (allowedArtifactIds != null
                ? allowedArtifactIds.Contains(a.ArtifactId)
                : (a.ArtifactId != 69 && a.ArtifactId != 229 && a.ArtifactId != 230));

        var allTier = SpecificArtifacts.Where(a => a.Tier >= minTier && a.Tier <= maxTier && IsAllowed(a)).ToList();
        if (allTier.Count == 0)
            allTier = SpecificArtifacts.Where(IsAllowed).ToList();
        // Never leak Equilibris-only artifacts (IDs 20, 37, 38) or cursed/campaign blades onto maps even on empty fallback!
        if (allTier.Count == 0)
            allTier = SpecificArtifacts.Where(a => (!a.IsEquilibrisOnly || isEquilibris) && a.ArtifactId != 69 && a.ArtifactId != 229 && a.ArtifactId != 230).ToList();

        var state = _artifactState ??= new ArtifactSpawnState();
        int GetCount(ushort id) => state.Counts.TryGetValue(id, out int c) ? c : 0;
        bool TooClose(ushort id)
        {
            if (!state.Positions.TryGetValue(id, out var pts)) return false;
            foreach (var p in pts)
            {
                if (p.Z != z) continue;
                int dx = p.X - x, dy = p.Y - y;
                if (dx * dx + dy * dy < 28 * 28) return true;
            }
            return false;
        }

        // 1) Avoid repeating any artifact within 28 tiles on the same layer whenever alternatives exist
        var candidates = allTier.Where(a => !TooClose(a.ArtifactId)).ToList();
        if (candidates.Count == 0) candidates = allTier;

        // 2) Deck/bag draw: strongly prefer artifacts with the lowest global spawn count on this map
        //    (so every allowed artifact in the tier appears once before any duplicate is rolled!)
        int minCount = candidates.Min(a => GetCount(a.ArtifactId));
        var fresh = candidates.Where(a => GetCount(a.ArtifactId) == minCount).ToList();
        if (fresh.Count > 0) candidates = fresh;

        // 3) Gentle biome flavor (2.2x weight for matching theme, never bottlenecking a 2-item theme pool!)
        int totalW = 0;
        foreach (var a in candidates)
            totalW += (a.Theme == theme ? 22 : 10);

        int roll = rng.Next(Math.Max(1, totalW));
        LoreArtifactSpec chosen = candidates[candidates.Count - 1];
        int acc = 0;
        foreach (var a in candidates)
        {
            acc += (a.Theme == theme ? 22 : 10);
            if (roll < acc)
            {
                chosen = a;
                break;
            }
        }

        state.Counts[chosen.ArtifactId] = GetCount(chosen.ArtifactId) + 1;
        if (!state.Positions.TryGetValue(chosen.ArtifactId, out var list))
            state.Positions[chosen.ArtifactId] = list = new List<(int, int, int)>();
        list.Add((x, y, z));

        return new H4AlignedObject
        {
            X = x, Y = y, Z = z,
            DefName = chosen.DefName,
            TypeId = 4, TypeName = "artifact",
            SubTypeId = chosen.ArtifactId, SubTypeName = chosen.SubTypeName,
            SubType2Id = 0, SubType2Name = ""
        };
    }

    // Verified WoW v29.2 Keymaster Tents (TypeId = 37) & Border Gates (TypeId = 8):
    // Official SubTypeIds: 0=teal, 1=red, 2=blue, 3=green, 4=yellow, 5=purple
    public static readonly (ushort Id, string Lower, string Cap)[] KeymasterColors =
    [
        (2, "blue",   "Blue"),
        (1, "red",    "Red"),
        (3, "green",  "Green"),
        (5, "purple", "Purple"),
        (0, "teal",   "Teal")
    ];

    public static H4AlignedObject CreateBorderGate(int x, int y, int colorIndex, bool faceRight)
    {
        var c = KeymasterColors[Math.Abs(colorIndex) % KeymasterColors.Length];
        return new H4AlignedObject
        {
            X = x, Y = y, Z = 0,
            DefName = $"Borderguard-Bordergate.b Gate {c.Cap}{(faceRight ? " R" : "")}",
            TypeId = 8, TypeName = "border_gate",
            SubTypeId = c.Id, SubTypeName = c.Lower,
            SubType2Id = (ushort)(faceRight ? 1 : 0), SubType2Name = faceRight ? "right" : "left"
        };
    }

    public static H4AlignedObject CreateKeymasterTent(int x, int y, int colorIndex)
    {
        var c = KeymasterColors[Math.Abs(colorIndex) % KeymasterColors.Length];
        return new H4AlignedObject
        {
            X = x, Y = y, Z = 0,
            DefName = $"miscellaneous.Keymasters.{c.Cap}",
            TypeId = 37, TypeName = "keymaster_tent",
            SubTypeId = c.Id, SubTypeName = c.Lower,
            SubType2Id = 0, SubType2Name = ""
        };
    }

    // Verified v29 Bridges (TypeId = 10 = 0x0A, "bridge", SubTypeId = 1 "ramp" / 0 "span")
    // Bridge.wood.R spans along X (NW-SE); Bridge.wood.L spans along Y (NE-SW).
    public static H4AlignedObject CreateBridge(int x, int y, bool alongX) => new()
    {
        X = x,
        Y = y,
        Z = 0,
        DefName = alongX ? "movement modifiers.Bridge.wood.R" : "movement modifiers.Bridge.wood.L",
        TypeId = 10,
        TypeName = "bridge",
        SubTypeId = 1,
        SubTypeName = "ramp",
        SubType2Id = 0,
        SubType2Name = ""
    };

    /// <summary>
    /// Places a clean, non-overlapping bridge perpendicular to the river, scanning to the TRUE land banks on both sides:
    /// - 1..2 tile river width: 1 single arched Bridge.wood.R / Bridge.wood.L centered on the crossing.
    /// - 3+ tile river width: multi-piece stone bridge verified pixel-perfect from editor-fixed HoMM 4 maps:
    ///   - alongX (constant Y): ramp 3 at (firstWaterX - 1) [land bank, spans 2 tiles into firstWaterX],
    ///     Bridge 1a at (firstWaterX + 1 .. lastWaterX - 1), ramp 1 at (lastWaterX) [exits onto lastWaterX + 1 land bank].
    ///   - alongY (constant X): ramp 2 at (firstWaterY - 1) [land bank, spans 2 tiles into firstWaterY],
    ///     Bridge 2a at (firstWaterY + 1 .. lastWaterY - 1), ramp 4 at (lastWaterY) [exits onto lastWaterY + 1 land bank].
    /// Also smoothly connects the road on BOTH land banks directly into the bridge ramps!
    /// </summary>
    public static bool PlaceBridgeSpan(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom,
        List<(int X, int Y)> run, bool alongX,
        HashSet<(int X, int Y)> bridgeSpots, bool[,] occupied,
        bool[,] roadMask, H4Road roadType,
        (int X, int Y)? entryLand = null, (int X, int Y)? exitLand = null,
        bool[,]? blocked = null, bool skipBypassCheck = false,
        HashSet<(int X, int Y)>? bridgeWalkable = null)
    {
        if (run.Count == 0) return false;

        bool IsAnyWater(int x, int y)
        {
            if (!geom.IsInside(x, y)) return true;
            var t = geom.GetTile(layer, x, y).Terrain;
            return t is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep;
        }
        bool IsPureRiver(int x, int y) => geom.IsInside(x, y) && geom.GetTile(layer, x, y).Terrain == H4Terrain.WaterRiver;
        bool IsLakeOrSea(int x, int y)
        {
            if (!geom.IsInside(x, y)) return false;
            var t = geom.GetTile(layer, x, y).Terrain;
            return t is H4Terrain.WaterShallow or H4Terrain.WaterDeep;
        }

        // Exact collision test against EVERY existing non-decorative object on Z=0
        // (prevents bridges from EVER overlapping a Shipyard, Town, Mine, Lighthouse, Ferry, Army, etc.!)
        bool HitsExistingStructure(int x, int y)
        {
            foreach (var o in map.Objects)
            {
                if (o.Z != 0) continue;
                if (o is H4AlignedObject ao && ao.TypeName == "decorative") continue;
                switch (o)
                {
                    case H4TownObject or H4RandomTownObject:
                        if (x >= o.X - 1 && x <= o.X + 6 && y >= o.Y - 1 && y <= o.Y + 6) return true;
                        break;
                    case H4ShipyardObject sh:
                        // Include both dry body AND water dock clearance so ships & ramps never collide!
                        int xMax = sh.FaceRight ? o.X + 4 : o.X + 3;
                        int yMax = sh.FaceRight ? o.Y + 3 : o.Y + 4;
                        if (x >= o.X - 1 && x <= xMax && y >= o.Y - 1 && y <= yMax) return true;
                        break;
                    case H4MineObject or H4AbandonedMineObject:
                        if (x >= o.X - 1 && x <= o.X + 3 && y >= o.Y - 1 && y <= o.Y + 2) return true;
                        break;
                    case H4LighthouseObject:
                        if (x >= o.X - 1 && x <= o.X + 2 && y >= o.Y - 1 && y <= o.Y + 2) return true;
                        break;
                    case H4AlignedObject a2 when a2.TypeName == "bridge":
                        if (Math.Abs(x - o.X) <= 5 && Math.Abs(y - o.Y) <= 5) return true;
                        break;
                    case H4AlignedObject:
                        if (x >= o.X - 1 && x <= o.X + 2 && y >= o.Y - 1 && y <= o.Y + 2) return true;
                        break;
                    case H4ArmyObject:
                        if (Math.Abs(x - o.X) <= 1 && Math.Abs(y - o.Y) <= 1) return true;
                        break;
                    default:
                        if (Math.Abs(x - o.X) <= 2 && Math.Abs(y - o.Y) <= 2) return true;
                        break;
                }
            }
            return false;
        }

        bool IsDryWalkableLand(int x, int y)
        {
            if (!geom.IsInsideWithMargin(x, y, 4)) return false;
            if (IsAnyWater(x, y)) return false;
            if (blocked != null && blocked[x, y]) return false;
            if (HitsExistingStructure(x, y)) return false;
            return true;
        }

        bool HasDryLandBypass(int sx, int sy, int tx, int ty, int maxSteps)
        {
            if (sx == tx && sy == ty) return true;
            var dist = new Dictionary<(int, int), int>(128) { [(sx, sy)] = 0 };
            var q = new Queue<(int X, int Y)>();
            q.Enqueue((sx, sy));
            while (q.Count > 0)
            {
                var (x, y) = q.Dequeue();
                int d = dist[(x, y)];
                if (d >= maxSteps) continue;
                foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                {
                    int nx = x + dx, ny = y + dy;
                    if (!geom.IsInsideWithMargin(nx, ny, 3) || IsAnyWater(nx, ny)) continue;
                    if (blocked != null && blocked[nx, ny]) continue;
                    if (nx == tx && ny == ty) return true;
                    if (!dist.ContainsKey((nx, ny)))
                    {
                        dist[(nx, ny)] = d + 1;
                        q.Enqueue((nx, ny));
                    }
                }
            }
            return false;
        }

        // Scan pure WaterRiver ONLY along X or Y from pivot (max 6 river tiles — NEVER cross lakes/oceans!)
        (bool Ok, int FirstW, int LastW, int FixedC) TryScanPureRiver((int X, int Y) pivot, bool scanX)
        {
            if (!IsPureRiver(pivot.X, pivot.Y)) return (false, 0, 0, 0);
            int cur = scanX ? pivot.X : pivot.Y;
            int fixedC = scanX ? pivot.Y : pivot.X;
            int minW = cur, maxW = cur;
            bool hitMinLand = false, hitMaxLand = false;

            for (int step = 1; step <= 6; step++)
            {
                int nx = scanX ? cur - step : fixedC;
                int ny = scanX ? fixedC : cur - step;
                if (!geom.IsInsideWithMargin(nx, ny, 4)) break;
                if (IsPureRiver(nx, ny)) minW = cur - step;
                else if (IsLakeOrSea(nx, ny)) return (false, 0, 0, 0); // NEVER bridge into a lake or ocean!
                else if (IsDryWalkableLand(nx, ny)) { hitMinLand = true; break; }
                else return (false, 0, 0, 0); // hit blocked structure/town/shipyard!
            }
            for (int step = 1; step <= 6; step++)
            {
                int nx = scanX ? cur + step : fixedC;
                int ny = scanX ? fixedC : cur + step;
                if (!geom.IsInsideWithMargin(nx, ny, 4)) break;
                if (IsPureRiver(nx, ny)) maxW = cur + step;
                else if (IsLakeOrSea(nx, ny)) return (false, 0, 0, 0); // NEVER bridge into a lake or ocean!
                else if (IsDryWalkableLand(nx, ny)) { hitMaxLand = true; break; }
                else return (false, 0, 0, 0); // hit blocked structure/town/shipyard!
            }

            int waterLen = maxW - minW + 1;
            if (!hitMinLand || !hitMaxLand || waterLen < 1 || waterLen > 6)
                return (false, 0, 0, 0);
            return (true, minW, maxW, fixedC);
        }

        // Validate EVERY piece of a candidate bridge atomically (zero double bridges, zero overlaps, zero lake edges!)
        bool ValidateCandidate(bool spanX, int firstW, int lastW, int fixedC)
        {
            int waterLen = lastW - firstW + 1;
            int minBankX = spanX ? firstW - 1 : fixedC;
            int minBankY = spanX ? fixedC : firstW - 1;
            int maxBankX = spanX ? lastW + 1 : fixedC;
            int maxBankY = spanX ? fixedC : lastW + 1;

            if (!IsDryWalkableLand(minBankX, minBankY) || !IsDryWalkableLand(maxBankX, maxBankY))
                return false;

            // For multi-piece stone bridges (3+ tiles), also require clean dry approach tiles right behind BOTH ramps!
            if (waterLen >= 3)
            {
                int appMinX = spanX ? firstW - 2 : fixedC;
                int appMinY = spanX ? fixedC : firstW - 2;
                int appMaxX = spanX ? lastW + 2 : fixedC;
                int appMaxY = spanX ? fixedC : lastW + 2;
                if (!IsDryWalkableLand(appMinX, appMinY) || !IsDryWalkableLand(appMaxX, appMaxY))
                    return false;
            }

            // Check EVERY tile along the bridge span & banks against:
            // (a) existing bridges within +/-4 of bridgeSpots (= +/-5 actual tiles, eliminates duplicate parallel bridges!),
            // (b) existing structures (Shipyards, Towns, Mines, Lighthouses, Ferries, Armies!),
            // (c) lakes/oceans touching the bridge footprint (prevents lake-edge bridges!)
            for (int c = firstW - 1; c <= lastW + 1; c++)
            {
                int tx = spanX ? c : fixedC;
                int ty = spanX ? fixedC : c;
                if (c >= firstW && c <= lastW && !IsPureRiver(tx, ty))
                    return false;
                if (HitsExistingStructure(tx, ty))
                    return false;

                for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                    if (bridgeSpots.Contains((tx + dx, ty + dy)))
                        return false;

                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (IsLakeOrSea(tx + dx, ty + dy))
                        return false;
            }

            // Reject unnecessary bridges where heroes can simply ride around on dry shore!
            if (!skipBypassCheck)
            {
                int bypassLimit = waterLen >= 3 ? 16 : 10;
                if (HasDryLandBypass(minBankX, minBankY, maxBankX, maxBankY, bypassLimit))
                    return false;
            }

            return true;
        }

        // Evaluate pivots from run (starting at center, radiating outward) to pick the SHORTEST valid perpendicular crossing!
        bool bestFound = false;
        bool spanAlongX = alongX;
        int firstW = 0, lastW = 0, fixedCoord = 0;
        int bestLen = 999;

        int midIdx = run.Count / 2;
        var pivotOrder = Enumerable.Range(0, run.Count)
            .OrderBy(i => Math.Abs(i - midIdx))
            .Select(i => run[i]);

        foreach (var pivot in pivotOrder)
        {
            var sx = TryScanPureRiver(pivot, true);
            var sy = TryScanPureRiver(pivot, false);

            void Consider((bool Ok, int FirstW, int LastW, int FixedC) cand, bool isX)
            {
                if (!cand.Ok) return;
                int len = cand.LastW - cand.FirstW + 1;
                if (len > bestLen || (len == bestLen && bestFound && isX != alongX)) return;
                if (!ValidateCandidate(isX, cand.FirstW, cand.LastW, cand.FixedC)) return;
                bestFound = true;
                bestLen = len;
                spanAlongX = isX;
                firstW = cand.FirstW;
                lastW = cand.LastW;
                fixedCoord = cand.FixedC;
            }

            Consider(sx, true);
            Consider(sy, false);
            if (bestFound && bestLen <= 2) break;
        }

        // If NO valid, obstacle-free, genuinely needed pure-river crossing exists -> abort cleanly (NEVER build half-bridges!)
        if (!bestFound)
            return false;

        int waterLen = lastW - firstW + 1;

        void ConnectBankRoad(int bx, int by, (int X, int Y)? target)
        {
            void PaintLand(int px, int py)
            {
                if (!geom.IsInsideWithMargin(px, py, 3) || IsAnyWater(px, py)) return;
                if (blocked != null && blocked[px, py]) return;
                var tile = geom.GetTile(layer, px, py);
                if (tile.Road == H4Road.None) tile.Road = roadType;
                roadMask[px, py] = true;
            }
            PaintLand(bx, by);
            if (target is not { } tgt) return;
            // Short L-shaped land stitch (up to 8 tiles) from bridge bank tile directly to the approaching road!
            int dist = Math.Abs(tgt.X - bx) + Math.Abs(tgt.Y - by);
            if (dist == 0 || dist > 10) return;
            int cx = bx, cy = by;
            for (int iter = 0; iter < 12 && (cx != tgt.X || cy != tgt.Y); iter++)
            {
                int dx = Math.Sign(tgt.X - cx);
                int dy = Math.Sign(tgt.Y - cy);
                bool CanStep(int nx, int ny) => !IsAnyWater(nx, ny) && (blocked == null || !blocked[nx, ny]);
                if (dx != 0 && CanStep(cx + dx, cy)) cx += dx;
                else if (dy != 0 && CanStep(cx, cy + dy)) cy += dy;
                else if (dx != 0 && dy != 0 && CanStep(cx + dx, cy + dy)) { cx += dx; cy += dy; }
                else break;
                PaintLand(cx, cy);
            }
        }

        // Helper to match minBank / maxBank with the closer of entryLand / exitLand
        void StitchBothBanks(int minBx, int minBy, int maxBx, int maxBy)
        {
            (int X, int Y)? minTarget = null, maxTarget = null;
            if (entryLand is { } e && exitLand is { } x)
            {
                int dEtoMin = Math.Abs(e.X - minBx) + Math.Abs(e.Y - minBy);
                int dXtoMin = Math.Abs(x.X - minBx) + Math.Abs(x.Y - minBy);
                if (dEtoMin <= dXtoMin) { minTarget = e; maxTarget = x; }
                else { minTarget = x; maxTarget = e; }
            }
            else if (entryLand is { } onlyE)
            {
                int dMin = Math.Abs(onlyE.X - minBx) + Math.Abs(onlyE.Y - minBy);
                int dMax = Math.Abs(onlyE.X - maxBx) + Math.Abs(onlyE.Y - maxBy);
                if (dMin <= dMax) minTarget = onlyE; else maxTarget = onlyE;
            }
            ConnectBankRoad(minBx, minBy, minTarget);
            ConnectBankRoad(maxBx, maxBy, maxTarget);
        }

        // Standard 1..2 tile river crossing: 1 single complete arched wooden bridge
        if (waterLen <= 2)
        {
            int centerCoord = (firstW + lastW) / 2;
            int bx = spanAlongX ? centerCoord : fixedCoord;
            int by = spanAlongX ? fixedCoord : centerCoord;
            map.Objects.Add(CreateBridge(bx, by, spanAlongX));
            for (int c = firstW; c <= lastW; c++)
            {
                int wx = spanAlongX ? c : fixedCoord;
                int wy = spanAlongX ? fixedCoord : c;
                MarkBridgeZone(bridgeSpots, occupied, wx, wy);
                bridgeWalkable?.Add((wx, wy));
            }
            if (spanAlongX) StitchBothBanks(firstW - 1, fixedCoord, lastW + 1, fixedCoord);
            else            StitchBothBanks(fixedCoord, firstW - 1, fixedCoord, lastW + 1);
            return true;
        }

        // 3+ tile wide river crossing: multi-piece stone bridge reaching BOTH land banks cleanly!
        // Verified exact coordinates from editor-fixed HoMM 4 maps:
        // - min-side ramp sits at (firstW - 1) on LAND and spans 2 tiles into firstW!
        // - interior spans sit at (firstW + 1 .. lastW - 1) on WATER!
        // - max-side ramp sits at (lastW) on WATER and exits onto (lastW + 1) LAND!
        if (spanAlongX)
        {
            int fixedY = fixedCoord;
            int minRampX = firstW - 1;
            int maxRampX = lastW;

            map.Objects.Add(new H4AlignedObject
            {
                X = minRampX, Y = fixedY, Z = 0,
                DefName = "movement modifiers.Bridge.ramp 3",
                TypeId = 10, TypeName = "bridge", SubTypeId = 1, SubTypeName = "ramp", SubType2Id = 0, SubType2Name = ""
            });
            MarkBridgeZone(bridgeSpots, occupied, minRampX, fixedY);
            MarkBridgeZone(bridgeSpots, occupied, firstW, fixedY);
            bridgeWalkable?.Add((minRampX, fixedY));
            bridgeWalkable?.Add((firstW, fixedY));

            for (int bx = firstW + 1; bx < maxRampX; bx++)
            {
                map.Objects.Add(new H4AlignedObject
                {
                    X = bx, Y = fixedY, Z = 0,
                    DefName = "movement modifiers.Bridge.Bridge 1a",
                    TypeId = 10, TypeName = "bridge", SubTypeId = 0, SubTypeName = "span", SubType2Id = 0, SubType2Name = ""
                });
                MarkBridgeZone(bridgeSpots, occupied, bx, fixedY);
                bridgeWalkable?.Add((bx, fixedY));
            }

            map.Objects.Add(new H4AlignedObject
            {
                X = maxRampX, Y = fixedY, Z = 0,
                DefName = "movement modifiers.Bridge.ramp 1",
                TypeId = 10, TypeName = "bridge", SubTypeId = 1, SubTypeName = "ramp", SubType2Id = 0, SubType2Name = ""
            });
            MarkBridgeZone(bridgeSpots, occupied, maxRampX, fixedY);
            bridgeWalkable?.Add((maxRampX, fixedY));
            // Paint ramp land tile + stitch approach tile cleanly behind both ramps
            ConnectBankRoad(minRampX, fixedY, (minRampX - 1, fixedY));
            StitchBothBanks(minRampX - 1, fixedY, maxRampX + 1, fixedY);
        }
        else
        {
            int fixedX = fixedCoord;
            int minRampY = firstW - 1;
            int maxRampY = lastW;

            map.Objects.Add(new H4AlignedObject
            {
                X = fixedX, Y = minRampY, Z = 0,
                DefName = "movement modifiers.Bridge.ramp 2",
                TypeId = 10, TypeName = "bridge", SubTypeId = 1, SubTypeName = "ramp", SubType2Id = 0, SubType2Name = ""
            });
            MarkBridgeZone(bridgeSpots, occupied, fixedX, minRampY);
            MarkBridgeZone(bridgeSpots, occupied, fixedX, firstW);
            bridgeWalkable?.Add((fixedX, minRampY));
            bridgeWalkable?.Add((fixedX, firstW));

            for (int by = firstW + 1; by < maxRampY; by++)
            {
                map.Objects.Add(new H4AlignedObject
                {
                    X = fixedX, Y = by, Z = 0,
                    DefName = "movement modifiers.Bridge.Bridge 2a",
                    TypeId = 10, TypeName = "bridge", SubTypeId = 0, SubTypeName = "span", SubType2Id = 0, SubType2Name = ""
                });
                MarkBridgeZone(bridgeSpots, occupied, fixedX, by);
                bridgeWalkable?.Add((fixedX, by));
            }

            map.Objects.Add(new H4AlignedObject
            {
                X = fixedX, Y = maxRampY, Z = 0,
                DefName = "movement modifiers.Bridge.ramp 4",
                TypeId = 10, TypeName = "bridge", SubTypeId = 1, SubTypeName = "ramp", SubType2Id = 0, SubType2Name = ""
            });
            MarkBridgeZone(bridgeSpots, occupied, fixedX, maxRampY);
            bridgeWalkable?.Add((fixedX, maxRampY));
            ConnectBankRoad(fixedX, minRampY, (fixedX, minRampY - 1));
            StitchBothBanks(fixedX, minRampY - 1, fixedX, maxRampY + 1);
        }
        return true;
    }

    private static void MarkBridgeZone(HashSet<(int X, int Y)> bridgeSpots, bool[,] occupied, int bx, int by)
    {
        int size = occupied.GetLength(0);
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int nx = bx + dx, ny = by + dy;
            bridgeSpots.Add((nx, ny));
            if (nx >= 0 && nx < size && ny >= 0 && ny < size)
                occupied[nx, ny] = true;
        }
    }

    /// <summary>
    /// Builds a clean, straight-lined Stone Fortress Courtyard verified pixel-perfect from editor-authored HoMM 4 maps:
    /// - 4 corner towers: Walls.{Evil|Regular}.03 at (x0,y0), (x1,y0), (x0,y1), (x1,y1)
    /// - Straight horizontal walls (along X): Walls.{Evil|Regular}.01 at y=y0 and y=y1
    /// - Straight vertical walls (along Y):   Walls.{Evil|Regular}.02 at x=x0 and x=x1
    /// - 3-tile entrance gap on gateSide (0=S, 1=E, 2=N, 3=W); optionally fits a real H4GarrisonObject seamlessly in the gap!
    /// </summary>
    public static void BuildStoneFortressWalls(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom,
        bool[,] occupied, bool[,] blocked, bool[,] roadMask,
        int x0, int y0, int x1, int y1, bool isEvil, int gateSide,
        H4GarrisonObject? gateGarrison = null)
    {
        string prefix = isEvil ? "Walls.Evil" : "Walls.Regular";
        ushort sub2Id = (ushort)(isEvil ? 1 : 0);
        string sub2Name = isEvil ? "stone" : "cavern";

        H4AlignedObject MakeWall(int wx, int wy, string suffix) => new()
        {
            X = wx, Y = wy, Z = 0,
            DefName = $"{prefix}.{suffix}",
            TypeId = 22, TypeName = "decorative",
            SubTypeId = 39, SubTypeName = "wall",
            SubType2Id = sub2Id, SubType2Name = sub2Name
        };

        int midX = (x0 + x1) / 2;
        int midY = (y0 + y1) / 2;

        bool CanPlaceWall(int wx, int wy)
        {
            if (!geom.IsInsideWithMargin(wx, wy, 5) || roadMask[wx, wy] || occupied[wx, wy] || blocked[wx, wy]) return false;
            var t = geom.GetTile(layer, wx, wy).Terrain;
            return t is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver);
        }

        // 4 corner towers (.03)
        (int X, int Y)[] corners = [(x0, y0), (x1, y0), (x0, y1), (x1, y1)];
        foreach (var (cx, cy) in corners)
        {
            if (!CanPlaceWall(cx, cy)) continue;
            map.Objects.Add(MakeWall(cx, cy, "03"));
            occupied[cx, cy] = true;
            blocked[cx, cy] = true;
        }

        // Top (N, y=y0) & Bottom (S, y=y1) straight horizontal walls (.01)
        for (int x = x0 + 1; x < x1; x++)
        {
            bool gapN = gateSide == 2 && Math.Abs(x - midX) <= 1;
            if (!gapN && CanPlaceWall(x, y0))
            {
                map.Objects.Add(MakeWall(x, y0, "01"));
                occupied[x, y0] = true;
                blocked[x, y0] = true;
            }
            bool gapS = gateSide == 0 && Math.Abs(x - midX) <= 1;
            if (!gapS && CanPlaceWall(x, y1))
            {
                map.Objects.Add(MakeWall(x, y1, "01"));
                occupied[x, y1] = true;
                blocked[x, y1] = true;
            }
        }

        // Left (W, x=x0) & Right (E, x=x1) straight vertical walls (.02)
        for (int y = y0 + 1; y < y1; y++)
        {
            bool gapW = gateSide == 3 && Math.Abs(y - midY) <= 1;
            if (!gapW && CanPlaceWall(x0, y))
            {
                map.Objects.Add(MakeWall(x0, y, "02"));
                occupied[x0, y] = true;
                blocked[x0, y] = true;
            }
            bool gapE = gateSide == 1 && Math.Abs(y - midY) <= 1;
            if (!gapE && CanPlaceWall(x1, y))
            {
                map.Objects.Add(MakeWall(x1, y, "02"));
                occupied[x1, y] = true;
                blocked[x1, y] = true;
            }
        }

        // Optional Garrison seated cleanly inside the 3-tile wall opening!
        if (gateGarrison != null)
        {
            bool faceRight = gateSide is 1 or 3;
            gateGarrison.FaceRight = faceRight;
            gateGarrison.IsEvil = isEvil;
            gateGarrison.X = gateSide switch { 1 => x1, 3 => x0, _ => midX - 1 };
            gateGarrison.Y = gateSide switch { 0 => y1, 2 => y0, _ => midY - 1 };
            bool canSeatGarrison = true;
            for (int gi = 0; gi < 3 && canSeatGarrison; gi++)
            {
                int gx = faceRight ? gateGarrison.X : gateGarrison.X + gi;
                int gy = faceRight ? gateGarrison.Y + gi : gateGarrison.Y;
                if (!geom.IsInsideWithMargin(gx, gy, 5) || roadMask[gx, gy] || blocked[gx, gy])
                {
                    canSeatGarrison = false;
                    break;
                }
                var gt = geom.GetTile(layer, gx, gy).Terrain;
                if (gt is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver)
                    canSeatGarrison = false;
            }
            if (canSeatGarrison)
            {
                map.Objects.Add(gateGarrison);
                for (int gi = 0; gi < 3; gi++)
                {
                    int gx = faceRight ? gateGarrison.X : gateGarrison.X + gi;
                    int gy = faceRight ? gateGarrison.Y + gi : gateGarrison.Y;
                    occupied[gx, gy] = true;
                }
            }
        }
    }

    /// <summary>
    /// Builds a clean rectangular Wooden Fence Pen verified pixel-perfect from editor-authored HoMM 4 maps:
    /// - Corner posts at (x0,y0)=Top, (x1,y0)=Right, (x0,y1)=Left, (x1,y1)=Bottom
    /// - Horizontal rails: Walls.Fence.NE along y=y0, Walls.Fence.SW along y=y1
    /// - Vertical rails:   Walls.Fence.SE along x=x0-1, Walls.Fence.NW along x=x1+1
    /// Leaves a clean entrance gap on openSide (0=S, 1=E, 2=N, 3=W).
    /// </summary>
    public static void BuildWoodenFencePen(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom,
        bool[,] occupied, bool[,] blocked, bool[,] roadMask,
        int x0, int y0, int x1, int y1, int openSide)
    {
        H4AlignedObject MakeFence(int fx, int fy, string part) => new()
        {
            X = fx, Y = fy, Z = 0,
            DefName = $"Walls.Fence.{part}",
            TypeId = 46, TypeName = "nothing",
            SubTypeId = 0, SubTypeName = "",
            SubType2Id = 0, SubType2Name = ""
        };

        bool CanPlace(int fx, int fy)
        {
            if (!geom.IsInsideWithMargin(fx, fy, 5) || roadMask[fx, fy] || blocked[fx, fy]) return false;
            var t = geom.GetTile(layer, fx, fy).Terrain;
            return t is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver);
        }

        int midX = (x0 + x1) / 2;
        int midY = (y0 + y1) / 2;

        // 4 corner posts
        (int X, int Y, string Part)[] posts =
        [
            (x0, y0, "Top"), (x1, y0, "Right"), (x0, y1, "Left"), (x1, y1, "Bottom")
        ];
        foreach (var (px, py, part) in posts)
        {
            if (CanPlace(px, py))
            {
                map.Objects.Add(MakeFence(px, py, part));
                occupied[px, py] = true;
            }
        }

        // Top (NE) & Bottom (SW) rails (strictly between corner posts so corners never get duplicate objects!)
        for (int x = x0 + 1; x < x1; x++)
        {
            if (!(openSide == 2 && Math.Abs(x - midX) <= 1) && CanPlace(x, y0) && !occupied[x, y0])
            {
                map.Objects.Add(MakeFence(x, y0, "NE"));
                occupied[x, y0] = true;
            }
            if (!(openSide == 0 && Math.Abs(x - midX) <= 1) && CanPlace(x, y1) && !occupied[x, y1])
            {
                map.Objects.Add(MakeFence(x, y1, "SW"));
                occupied[x, y1] = true;
            }
        }

        // Left (SE at x0-1) & Right (NW at x1+1) rails
        for (int y = y0; y <= y1; y++)
        {
            if (!(openSide == 3 && Math.Abs(y - midY) <= 1) && CanPlace(x0 - 1, y) && !occupied[x0 - 1, y])
            {
                map.Objects.Add(MakeFence(x0 - 1, y, "SE"));
                occupied[x0 - 1, y] = true;
            }
            if (!(openSide == 1 && Math.Abs(y - midY) <= 1) && CanPlace(x1 + 1, y) && !occupied[x1 + 1, y])
            {
                map.Objects.Add(MakeFence(x1 + 1, y, "NW"));
                occupied[x1 + 1, y] = true;
            }
        }
    }

    /// <summary>
    /// Creates a working empty Ship (verified byte-for-byte against +6hips.h4c!).
    /// In HoMM 4, a real working ship is an empty Neutral H4ArmyObject with ShipAlignment = 0..5
    /// (0=Life, 1=Order, 2=Death, 3=Chaos, 4=Nature, 5=Might), NOT the legacy "water objects.Ship" placeholder!
    /// </summary>
    public static H4ArmyObject CreateShip(int x, int y, int z = 0, byte? alignment = null, Random? rng = null) => new()
    {
        X = x,
        Y = y,
        Z = z,
        Owner = H4PlayerColor.Neutral,
        HasHero = false,
        CustomPatrol = false,
        ShipAlignment = alignment ?? (byte)(rng ?? Random.Shared).Next(6),
        AiImportance = 0,
        GiveStartingTroops = false
    };

    /// <summary>
    /// Creates a manned Neutral Pirate Ship (H4ArmyObject with ShipAlignment = 0..5 + authentic Pirate / Sea crews!).
    /// Optionally roams the sea when WanderingArmies is enabled!
    /// </summary>
    public static H4ArmyObject CreatePirateShip(H4GameDatabase db, Random rng, int x, int y, int targetValue, bool wandering = false)
    {
        // Authentic pirate & maritime ship crews: Pirates (50), Bandits (3), Crossbowmen (11), Water Elementals (62), Genies (24), Air Elementals (0)
        ushort[] crewIds = [50, 50, 50, 3, 11, 62, 24, 0];
        ushort mainId = crewIds[rng.Next(crewIds.Length)];
        var mainDef = db.Creatures.FirstOrDefault(c => c.Id == mainId);
        double unitPower = mainDef?.PowerValue ?? 120.0;
        ushort count = (ushort)Math.Clamp((int)Math.Round(targetValue / Math.Max(40.0, unitPower)), 3, 60);

        var ship = new H4ArmyObject
        {
            X = x, Y = y, Z = 0,
            Owner = H4PlayerColor.Neutral,
            HasHero = false,
            ShipAlignment = (byte)rng.Next(6),
            CustomPatrol = wandering,
            PatrolType = (byte)(wandering ? 1 : 0),
            PatrolRadius = 7
        };
        ship.Stacks.Add((mainId, count));
        // Add a companion Pirate crew stack on larger fleets!
        if (mainId != 50 && rng.NextDouble() < 0.65)
            ship.Stacks.Add((50, (ushort)Math.Clamp((int)count, 6, 35)));
        return ship;
    }

    /// <summary>
    /// Creates wild swimming sea creatures (Mermaids id=38 & Sea Monsters id=52) directly on water (ShipAlignment = 0xFF, no boat!).
    /// </summary>
    public static H4ArmyObject CreateSeaCreature(H4GameDatabase db, Random rng, int x, int y, int targetValue, bool wandering = false)
    {
        bool isSeaMonster = targetValue >= 8000 || rng.NextDouble() < 0.42;
        ushort cid = isSeaMonster ? (ushort)52 : (ushort)38; // 52 = Sea Monster, 38 = Mermaid
        var def = db.Creatures.FirstOrDefault(c => c.Id == cid);
        double unitPower = def?.PowerValue ?? (isSeaMonster ? 1400.0 : 220.0);
        ushort count = (ushort)Math.Clamp((int)Math.Round(targetValue / Math.Max(60.0, unitPower)), isSeaMonster ? 2 : 6, isSeaMonster ? 14 : 45);

        var army = new H4ArmyObject
        {
            X = x, Y = y, Z = 0,
            Owner = H4PlayerColor.Neutral,
            HasHero = false,
            ShipAlignment = 0xFF, // swims directly in water!
            CustomPatrol = wandering,
            PatrolType = (byte)(wandering ? 1 : 0),
            PatrolRadius = 7
        };
        army.Stacks.Add((cid, count));
        if (isSeaMonster && rng.NextDouble() < 0.5)
            army.Stacks.Add((38, (ushort)rng.Next(8, 22))); // Mermaids accompanying Sea Monsters!
        return army;
    }

    // Verified v29 Water Objects & Water Creature Banks (placed on WaterDeep lake/sea interiors)
    public static readonly RmgObjectBlueprint[] WaterObjects =
    [
        new("Flotsam",            "water objects.flotsam",            30, "flotsam",            0, "",              2, 2, 0, 0,  600, 10),
        new("Flotsam 2",          "water objects.Flotsam 2",          30, "flotsam",            0, "",              2, 2, 0, 0,  600,  8),
        new("Flotsam 3",          "water objects.Flotsam 3",          30, "flotsam",            0, "",              1, 1, 0, 0,  600,  7),
        new("Flotsam 4",          "water objects.Flotsam 4",          30, "flotsam",            0, "",              1, 1, 0, 0,  600,  7),
        new("Sea Chest",          "water objects.Sea Chest",          98, "treasure",           3, "sea_chest",     1, 1, 0, 0, 1400, 10),
        new("Buoy",               "water objects.buoy",               11, "buoy",               0, "",              1, 1, 0, 0,  800,  6),
        new("Dolphin School",     "water objects.Dolphin School",     24, "dolphin_school",     0, "",              2, 2, 0, 0,  900,  6),
        new("Oyster",             "moral-luck boosters.Oyster",       51, "oyster",             0, "",              1, 1, 0, 0, 1000,  5),
        new("Shipwreck Survivor", "water objects.Shipwreck Survivor", 80, "shipwreck_survivor", 0, "",              1, 1, 0, 0, 1800,  6),
        new("Derelict Ship",      "creature bank.Derelict Ship",      20, "creature_bank",     18, "derelict_ship", 2, 2, 0, 0, 5000,  4),
        new("Shipwreck",          "creature bank.Shipwreck",          20, "creature_bank",     14, "shipwreck",     2, 2, 0, 0, 4500,  4),
        new("Shipwreck 2",        "creature bank.Shipwreck 2",        20, "creature_bank",     14, "shipwreck",     2, 2, 0, 0, 4500,  3),
        new("Pirate Islands",     "creature bank.Pirate Islands",     20, "creature_bank",      0, "pirate_islands",2, 2, 0, 0, 6500,  3),
        new("Cartographer",       "Shroud Removers.Cartographer",     14, "cartographer",       0, "",              2, 2, 0, 0, 3000,  2)
    ];

    // Verified v29 Water Decorations (Kelp, Sharks, Whales & Fish, TypeId = 22 = "decorative")
    public static readonly RmgDecorBlueprint[] WaterDecorations =
    [
        new("water objects.Kelp.01", 20, "kelp",  0, ""),
        new("water objects.Kelp.05", 20, "kelp",  0, ""),
        new("water objects.Kelp.10", 20, "kelp",  0, ""),
        new("water objects.Kelp.11", 20, "kelp",  0, ""),
        new("water objects.Kelp.12", 20, "kelp",  0, ""),
        new("animals.shark",         33, "shark", 0, ""),
        new("animals.Whale",         44, "whale", 0, ""),
        new("animals.fish01",        13, "fish",  0, ""),
        new("animals.fish02",        13, "fish",  0, "")
    ];

    // Verified v29 Waterfalls (TypeId = 22 = "decorative", SubTypeId = 40 = "waterfall")
    public static readonly RmgDecorBlueprint[] Waterfalls =
    [
        new("water falls.1", 40, "waterfall", 0, ""),
        new("water falls.2", 40, "waterfall", 0, ""),
        new("water falls.3", 40, "waterfall", 0, ""),
        new("water falls.4", 40, "waterfall", 0, ""),
        new("water falls.5", 40, "waterfall", 0, ""),
        new("water falls.6", 40, "waterfall", 0, ""),
        new("water falls.7", 40, "waterfall", 0, ""),
        new("water falls.8", 40, "waterfall", 0, ""),
        new("water falls.9", 40, "waterfall", 0, "")
    ];

    public static H4AlignedObject CreateWaterfall(Random rng, int x, int y)
    {
        var bp = Waterfalls[rng.Next(Waterfalls.Length)];
        return new H4AlignedObject
        {
            X = x, Y = y, Z = 0,
            DefName = bp.DefName,
            TypeId = 22, TypeName = "decorative",
            SubTypeId = bp.SubTypeId, SubTypeName = bp.SubTypeName,
            SubType2Id = 0, SubType2Name = ""
        };
    }

    public static H4AlignedObject CreateWaterDecoration(Random rng, int x, int y)
    {
        // Use ALL verified water decor pools from H4DecorCatalog (28 WaterRocks, 16 Kelp, plus Sharks/Whales/Fish!)
        double roll = rng.NextDouble();
        RmgDecorBlueprint bp;
        if (roll < 0.35 && H4DecorCatalog.WaterRocks.Length > 0)
            bp = H4DecorCatalog.WaterRocks[rng.Next(H4DecorCatalog.WaterRocks.Length)];
        else if (roll < 0.72 && H4DecorCatalog.Kelp.Length > 0)
            bp = H4DecorCatalog.Kelp[rng.Next(H4DecorCatalog.Kelp.Length)];
        else
            bp = WaterDecorations[rng.Next(WaterDecorations.Length)];

        return new H4AlignedObject
        {
            X = x, Y = y, Z = 0,
            DefName = bp.DefName,
            TypeId = 22, TypeName = "decorative",
            SubTypeId = bp.SubTypeId, SubTypeName = bp.SubTypeName,
            SubType2Id = bp.SubType2Id, SubType2Name = bp.SubType2Name
        };
    }

    // Biome obstacle helper backed by the full 1,403-item pure H4DecorCatalog (zero legacy stub arrays!)
    public static H4AlignedObject CreateBiomeObstacle(H4Terrain terrain, Random rng, int x, int y, bool preferMountain = false)
    {
        static RmgDecorBlueprint Pick(RmgDecorBlueprint[] arr, Random r) => arr[r.Next(arr.Length)];
        RmgDecorBlueprint bp;
        if (preferMountain && rng.NextDouble() < 0.40)
        {
            bp = terrain switch
            {
                H4Terrain.Snow or H4Terrain.Ice => Pick(H4DecorCatalog.SnowMountains, rng),
                H4Terrain.VolcanicHot or H4Terrain.VolcanicCool => Pick(H4DecorCatalog.LavaMountains, rng),
                H4Terrain.SandDesert or H4Terrain.SandBeach => Pick(H4DecorCatalog.DesertMountains, rng),
                H4Terrain.RoughRocky or H4Terrain.RoughSunBaked => Pick(H4DecorCatalog.RoughMountains, rng),
                H4Terrain.SubterraneanRock or H4Terrain.SubterraneanDirt => Pick(H4DecorCatalog.SubterraneanMountains, rng),
                _ => Pick(H4DecorCatalog.GrassRoughMountains, rng)
            };
        }
        else
        {
            bp = terrain switch
            {
                H4Terrain.Snow or H4Terrain.Ice
                    => Pick(H4DecorCatalog.SnowTrees, rng),
                H4Terrain.SwampDeep or H4Terrain.SwampShallow
                    => Pick(H4DecorCatalog.SwampTrees, rng),
                H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.ScorchedEarth
                    => rng.NextDouble() < 0.65 ? Pick(H4DecorCatalog.LavaRocks, rng) : Pick(H4DecorCatalog.DeadTrees, rng),
                H4Terrain.SandDesert or H4Terrain.SandBeach
                    => rng.NextDouble() < 0.55 ? Pick(H4DecorCatalog.DesertTrees, rng) : Pick(H4DecorCatalog.SandRocks, rng),
                H4Terrain.RoughRocky or H4Terrain.RoughSunBaked
                    => Pick(H4DecorCatalog.RoughRocks, rng),
                H4Terrain.SubterraneanRock or H4Terrain.SubterraneanDirt
                    => Pick(H4DecorCatalog.SubterraneanRocks, rng),
                H4Terrain.CursedGround
                    => Pick(H4DecorCatalog.DeadTrees, rng),
                H4Terrain.Dirt or H4Terrain.DirtMossy
                    => rng.NextDouble() < 0.45 ? Pick(H4DecorCatalog.RoughRocks, rng) : (rng.NextDouble() < 0.35 ? Pick(H4DecorCatalog.DeadTrees, rng) : Pick(H4DecorCatalog.GrassTrees, rng)),
                _ => Pick(H4DecorCatalog.GrassTrees, rng)
            };
        }

        return new H4AlignedObject
        {
            X = x,
            Y = y,
            Z = 0,
            DefName = bp.DefName,
            TypeId = 22,
            TypeName = "decorative",
            SubTypeId = bp.SubTypeId,
            SubTypeName = bp.SubTypeName,
            SubType2Id = bp.SubType2Id,
            SubType2Name = bp.SubType2Name
        };
    }

    public static H4ArmyObject CreateGuard(
        H4GameDatabase db, Random rng, int x, int y, int targetValue,
        H4Terrain? terrain = null, string? microCategory = null, bool wandering = false, int z = 0)
    {
        int desiredLevel = targetValue switch
        {
            < 4200 => 1,
            < 10500 => 2,
            < 21000 => 3,
            _ => 4
        };

        var basePool = db.Creatures
            .Where(c => c.Level == desiredLevel && c.Id is not (2 or 71 or 38 or 52) && c.GoldCost > 0)
            .ToList();

        var pool = basePool;
        if (terrain.HasValue || !string.IsNullOrEmpty(microCategory))
        {
            string theme = InferBiomeTheme(terrain ?? H4Terrain.GrassLush, microCategory);
            string preferredAlign = theme switch
            {
                "Swamp" or "Volcanic" => "chaos",
                "Desert" => "might",
                "Magic" or "Snow" => "order",
                "Forest" => "nature",
                "Death" => "death",
                "Life" => "life",
                _ => ""
            };
            if (!string.IsNullOrEmpty(preferredAlign))
            {
                var themed = basePool.Where(c => c.Alignment.Equals(preferredAlign, StringComparison.OrdinalIgnoreCase)).ToList();
                if (themed.Count > 0 && rng.NextDouble() < 0.80)
                    pool = themed;
            }
        }

        if (pool.Count == 0)
            pool = db.Creatures.Where(c => c.Level == 1 && c.GoldCost > 0).ToList();

        var chosen = pool[rng.Next(pool.Count)];

        var army = new H4ArmyObject
        {
            X = x,
            Y = y,
            Z = z,
            Owner = H4PlayerColor.Neutral,
            CustomPatrol = wandering,
            PatrolType = wandering ? (byte)1 : (byte)0, // 1 = wander, 0 = guard
            PatrolRadius = wandering ? (byte)rng.Next(8, 16) : (byte)5
        };

        static ushort CalcStackCount(double valueBudget, double powerValue, int lvl)
        {
            // Per-tier calibrated against HoMM 4 weekly growth & real combat power at 100% Guard Strength:
            // Inner start (1100..3800): ~10..26 T1; Outer start (3800..7000): ~22..38 T1 or ~8..15 T2;
            // Neutral (7500..15500): ~13..24 T2 or ~5..9 T3; Treasure/Deep (18000..32000): ~9..14 T3 or ~3..6 T4.
            double tierDiv = lvl switch
            {
                1 => 4.6,
                2 => 4.0,
                3 => 3.6,
                _ => 3.4
            };
            int c = (int)Math.Round(valueBudget / Math.Max(1.0, powerValue * tierDiv));
            return (ushort)Math.Clamp(c, 1, lvl == 4 ? 6 : lvl == 3 ? 14 : lvl == 2 ? 26 : 48);
        }

        // 42% of neutral armies (and Garrisons!) are authentic multi-stack faction warbands
        // (e.g., Dwarves + Halflings, Squires + Crossbowmen, Mages + Golems, Vampires + Ghosts),
        // splitting targetValue across 2..3 stacks so total difficulty stays balanced!
        bool makeMixed = targetValue >= 1400 && rng.NextDouble() < 0.42;
        if (makeMixed)
        {
            // Find allied support creatures of the SAME alignment (same level or 1 tier lower)
            var supportPool = db.Creatures
                .Where(c => c.Id != chosen.Id
                         && c.Id is not (2 or 71 or 38 or 52)
                         && c.GoldCost > 0
                         && c.Alignment.Equals(chosen.Alignment, StringComparison.OrdinalIgnoreCase)
                         && c.Level <= desiredLevel
                         && c.Level >= Math.Max(1, desiredLevel - 1))
                .ToList();

            if (supportPool.Count > 0)
            {
                var support1 = supportPool[rng.Next(supportPool.Count)];
                bool threeStacks = targetValue >= 7000 && supportPool.Count >= 2 && rng.NextDouble() < 0.35;
                if (threeStacks)
                {
                    var support2Pool = supportPool.Where(c => c.Id != support1.Id).ToList();
                    var support2 = support2Pool[rng.Next(support2Pool.Count)];
                    army.Stacks.Add((chosen.Id, CalcStackCount(targetValue * 0.50, chosen.PowerValue, chosen.Level)));
                    army.Stacks.Add((support1.Id, CalcStackCount(targetValue * 0.30, support1.PowerValue, support1.Level)));
                    army.Stacks.Add((support2.Id, CalcStackCount(targetValue * 0.20, support2.PowerValue, support2.Level)));
                }
                else
                {
                    army.Stacks.Add((chosen.Id, CalcStackCount(targetValue * 0.62, chosen.PowerValue, chosen.Level)));
                    army.Stacks.Add((support1.Id, CalcStackCount(targetValue * 0.38, support1.PowerValue, support1.Level)));
                }
                return army;
            }
        }

        army.Stacks.Add((chosen.Id, CalcStackCount(targetValue, chosen.PowerValue, desiredLevel)));
        return army;
    }

    // Verified exact heroes4.exe engine spell IDs (0..187) banned in Fair Multiplayer / Competitive PvP mode:
    // 6=Berserk, 18=Phantom Image (clone), 54=Hand of Death, 62=Hypnotize, 96=Mass Slow,
    // 126=Raise Vampires, 130=Cat Reflexes, 137=Sanctuary, 171=Summon Phoenix,
    // 176=Summon Water Elemental, 181=Town Gate, 182=Vampiric Touch, 184=Water Walk
    public static readonly int[] MultiplayerBannedSpellIds =
        [6, 18, 54, 62, 96, 126, 130, 137, 171, 176, 181, 182, 184];

    /// <summary>
    /// Builds the verified 24-byte (188-bit) HoMM 4 spell availability bitmask with multiplayer-broken spells cleared (0).
    /// </summary>
    public static byte[] BuildMultiplayerSpellMask()
    {
        var mask = new byte[24];
        for (int i = 0; i < 23; i++) mask[i] = 0xFF;
        mask[23] = 0x0F; // bits 184..187 = 1, upper nibble 0 (188 total spells)
        foreach (int id in MultiplayerBannedSpellIds)
        {
            if (id >= 0 && id < 188)
                mask[id / 8] &= (byte)~(1 << (id % 8));
        }
        return mask;
    }

    /// <summary>
    /// Creates a themed Neutral Hero-Boss guarding a Treasure Vault or Frontier Arena:
    /// custom RU/EN name, class-matched skills (36 bytes), known spellbook (24 bytes),
    /// 2..3 slot-matched equipped Major/Relic artifacts (which drop to the victorious hero!), and elite escort stacks!
    /// </summary>
    public static H4ArmyObject CreateNeutralBossHero(
        H4GameDatabase db, Random rng, int x, int y, int z,
        int level, double guardMult, H4Terrain terrain,
        HashSet<int>? allowedArtifactIds, bool isEquilibris, double artifactMult, bool ru,
        HashSet<int>? usedArchetypes = null)
    {
        string theme = InferBiomeTheme(terrain);
        int archetype = theme switch
        {
            "Death"    => 0,
            "Volcanic" or "Swamp" => 1,
            "Desert"   => 2,
            "Life"     => 3,
            "Magic" or "Snow" => 4,
            "Forest"   => 5,
            _          => rng.Next(6)
        };
        if (usedArchetypes != null && usedArchetypes.Contains(archetype))
        {
            var unused = Enumerable.Range(0, 6).Where(a => !usedArchetypes.Contains(a)).ToList();
            if (unused.Count > 0) archetype = unused[rng.Next(unused.Count)];
        }
        usedArchetypes?.Add(archetype);

        (string NameRu, string NameEn, byte HeroClass, (int Skill, byte Rank)[] Skills, int[] Spells, (ushort Cid, int BaseCnt)[] Escort) spec = archetype switch
        {
            0 => ("Архилич Малгор", "Archlich Malgor", 5, // Necromancer
                  [(1, 2), (6, 4), (27, 3), (28, 3), (29, 4), (14, 2)],
                  [23, 63, 43, 147],
                  [(7, 2), (61, 7), (25, 14)]),
            1 => ("Пиромант Игнис", "Pyromancer Ignis", 7, // Sorcerer
                  [(1, 2), (7, 4), (30, 3), (31, 4), (32, 3)],
                  [39, 43, 66, 65, 17, 26],
                  [(6, 2), (19, 6), (43, 7)]),
            2 => ("Вождь Коргат", "Warlord Korgath", 10, // Barbarian
                  [(0, 3), (1, 4), (9, 3), (10, 3), (12, 4), (14, 4)],
                  [],
                  [(4, 2), (13, 6), (56, 6)]),
            3 => ("Паладин Аврелий", "Paladin Aurelius", 0, // Knight
                  [(0, 3), (1, 3), (10, 3), (11, 3), (12, 3), (4, 3), (21, 3)],
                  [10, 53, 30, 133],
                  [(1, 2), (10, 4), (12, 12)]),
            4 => ("Архимаг Вейрон", "Archmage Veyron", 3, // Mage
                  [(1, 2), (5, 4), (24, 3), (25, 4), (26, 3)],
                  [27, 63, 11, 178, 147],
                  [(57, 2), (24, 7), (42, 6)]),
            _ => ("Друид Сильван", "Elder Druid Silvanus", 9, // Druid
                  [(1, 2), (8, 4), (33, 3), (34, 3), (35, 4), (13, 2)],
                  [3, 33, 164, 10],
                  [(21, 2), (60, 7), (28, 8)])
        };

        var skills = new byte[36];
        Array.Fill(skills, (byte)0xFF);
        foreach (var (sk, rank) in spec.Skills)
            if (sk >= 0 && sk < 36) skills[sk] = rank;

        var spellMask = new byte[24];
        foreach (int sp in spec.Spells)
            if (sp >= 0 && sp < 188) spellMask[sp / 8] |= (byte)(1 << (sp % 8));

        // Equip 2..3 slot-matched Major/Relic artifacts (never cursed Fizbin 69 or Grail 231, respecting deduplication!)
        var equipped = new ushort?[14];
        if (artifactMult > 0.001 && HasAllowedArtifact(allowedArtifactIds, isEquilibris))
        {
            var candidates = H4ArtifactCatalog.All
                .Where(a => (!a.IsEquilibrisOnly || isEquilibris)
                         && a.Tier >= 2 && a.Tier <= 4
                         && a.ArtifactId is not (69 or 124 or 166 or 229 or 230 or 231)
                         && (allowedArtifactIds == null || allowedArtifactIds.Contains(a.ArtifactId)))
                .OrderBy(a => GetArtifactSpawnCount(a.ArtifactId))
                .ThenBy(_ => rng.Next())
                .ToList();

            static int TryResolveHeroSlot(ushort artifactId, string defName)
            {
                // Throwing weapons (Barbarian Throwing Club=21, Centaur's Spear=34, Throwing Spear=196) belong in Ranged slot 0!
                if (artifactId is 21 or 34 or 196) return 0;
                if (defName.StartsWith("artifacts.weapons.", StringComparison.OrdinalIgnoreCase)) return 13;
                if (defName.StartsWith("artifacts.staves.", StringComparison.OrdinalIgnoreCase)) return 13;
                if (defName.StartsWith("artifacts.armor.", StringComparison.OrdinalIgnoreCase)) return 12;
                if (defName.StartsWith("artifacts.cloaks.", StringComparison.OrdinalIgnoreCase)) return 11;
                if (defName.StartsWith("artifacts.amulets.", StringComparison.OrdinalIgnoreCase)) return 8;
                if (defName.StartsWith("artifacts.Helms.", StringComparison.OrdinalIgnoreCase)) return 2;
                if (defName.StartsWith("artifacts.boots.", StringComparison.OrdinalIgnoreCase)) return 1;
                if (defName.StartsWith("artifacts.bows.", StringComparison.OrdinalIgnoreCase)) return 0;
                if (defName.StartsWith("artifacts.rings.", StringComparison.OrdinalIgnoreCase)) return 3;
                if (defName.StartsWith("artifacts.shields.", StringComparison.OrdinalIgnoreCase)) return 10;
                return -1;
            }

            int wantArts = artifactMult >= 1.5 ? 3 : 2;
            int placedArts = 0;
            foreach (var art in candidates)
            {
                if (placedArts >= wantArts) break;
                int slot = TryResolveHeroSlot(art.ArtifactId, art.DefName);
                if (slot < 0) continue;
                if (slot == 3 && equipped[3].HasValue && !equipped[9].HasValue) slot = 9;
                if (equipped[slot].HasValue) continue;
                // Avoid equipping shield (10) together with a weapon/staff (13)
                if ((slot == 10 && equipped[13].HasValue) || (slot == 13 && equipped[10].HasValue)) continue;
                equipped[slot] = art.ArtifactId;
                RegisterExternalArtifact(art.ArtifactId, x, y, z);
                placedArts++;
            }
        }

        double gScale = Math.Clamp(guardMult, 0.35, 3.5);
        int clampedLevel = Math.Clamp(level, 7, 25);
        var army = new H4ArmyObject
        {
            X = x,
            Y = y,
            Z = z,
            Owner = H4PlayerColor.Neutral,
            HasHero = true,
            HeroClass = spec.HeroClass,
            HeroLevel = (ushort)clampedLevel,
            HeroCustomName = ru ? spec.NameRu : spec.NameEn,
            HeroBonusAtk = (byte)(clampedLevel >= 14 ? 3 : 2),
            HeroBonusDef = (byte)(clampedLevel >= 14 ? 3 : 2),
            HeroBonusSp = (byte)(spec.Spells.Length > 0 ? 3 : 0),
            HeroCustomSkills = skills,
            HeroSpellMask = spellMask,
            HeroEquippedArtifacts = equipped,
            CustomPatrol = true,
            PatrolType = 0, // guard spot
            PatrolRadius = 4
        };

        foreach (var (cid, baseCnt) in spec.Escort)
        {
            ushort cnt = (ushort)Math.Clamp((int)Math.Round(baseCnt * gScale), 1, 35);
            army.Stacks.Add((cid, cnt));
        }

        return army;
    }

    public static H4MapObject Instantiate(RmgObjectBlueprint bp, int x, int y)
    {
        if (bp.IsMaterialPile)
        {
            return new H4MaterialPileObject
            {
                X = x,
                Y = y,
                Z = 0,
                DefName = bp.DefName,
                TypeId = bp.TypeId,
                TypeName = bp.TypeName,
                SubTypeId = bp.SubTypeId,
                SubTypeName = bp.SubTypeName,
                Amount = 0
            };
        }

        return new H4AlignedObject
        {
            X = x,
            Y = y,
            Z = 0,
            DefName = bp.DefName,
            TypeId = bp.TypeId,
            TypeName = bp.TypeName,
            SubTypeId = bp.SubTypeId,
            SubTypeName = bp.SubTypeName,
            SubType2Id = 0,
            SubType2Name = ""
        };
    }
}
