using H4Core.Data;
using H4Core.Maps;
using H4Rmg.Catalog;
using H4Rmg.Templates;

namespace H4Rmg.Engine;

public sealed record BalanceOptions(
    bool EnforceBalance = false,
    bool MirrorNeutralTowns = true,
    bool BalanceMicroBiomes = true,
    bool BalancePowerUps = true,
    bool BalanceArtifactsAndResources = true,
    bool BanImbaSpells = true
);

public sealed record StarterGuarantees(
    bool WoodAndOreMines = true,
    bool GoldMine = true,
    bool RareMines = true,
    bool StarterDwellings = true,
    bool StarterShrines = true,
    bool LearningStone = true,
    bool Stables = true,
    bool Windmill = true,
    bool BlacksmithOrMarket = false,
    bool SkillSchool = true,
    bool StarterArtifact = true
);

public sealed record UndergroundTuningOptions(
    bool UseSeparateSliders = false,
    double TreasureMultiplier = 1.3,
    double ArtifactMultiplier = 1.3,
    double GuardMultiplier = 1.0,
    double DecorDensity = 1.0
);

public enum UndergroundStyle
{
    BranchingLabyrinth = 0, // Winding multi-branch cave labyrinth with dead-end treasure alcoves & loops
    PocketCaves = 1,        // Many small isolated pocket caves, with a lucky 45% chance to break into a massive rich Mega-Cavern!
    AutoMixed = 2           // Randomly picks Labyrinth / Pocket Caves / Cellular Caverns / Grand Rift per seed
}

public sealed record CustomAllianceConfig(
    int[] TeamIds,     // length 6, values 1..6 (players sharing a TeamId are allied!)
    bool[] CanBeHuman  // length 6 (true = Human or AI, false = AI only)
);

public sealed record RandomEventOptions(
    int TotalEvents = 3,
    bool EnablePandorasBoxes = true,
    bool EnableLivingDecor = true,
    bool EnableRoadsideEncounters = true,
    bool EnableSeerMiniQuests = true,
    bool EnableCourierAndTimedPass = true
);

public enum DynamicVictoryMode
{
    AutoSurprise = 0,  // ~28% Month-2 surprise (Grail, Central Citadel, or Central Boss)
    AlwaysGrail = 1,   // Always activate Grail victory quest
    AlwaysCitadel = 2, // Always activate Central Citadel conquest
    AlwaysBoss = 3,    // Always activate Legendary Central Boss defeat
    ClassicOnly = 4    // Classic conquest only (no dynamic victory script)
}

public sealed record RmgGenerationOptions(
    RmgTemplate Template,
    H4GameProfile Profile,
    int Seed,
    string? CustomTitle = null,
    bool? AntiStealGuards = null,
    TeamMode TeamMode = TeamMode.FreeForAll,
    double TreasureMultiplier = 1.0,
    double GuardMultiplier = 1.0,
    bool RandomizeBiomesAndLayout = true,
    double ForestDensity = 1.0,
    double MountainDensity = 1.0,
    double DecorDensity = 1.0,
    double ArtifactMultiplier = 1.0,
    bool BiomeMatchedTowns = false,
    int MicroBiomeCount = 12,
    BalanceOptions? Balance = null,
    HashSet<string>? EnabledBaseBiomeIds = null,
    HashSet<string>? EnabledMicroBiomeIds = null,
    HashSet<int>? AllowedArtifactIds = null,
    HashSet<string>? EnabledBuildings = null,
    bool WanderingArmies = false,
    bool PirateShips = true,
    bool ExperimentalSchoolSkills = false,
    int NeutralTownsOverride = -1,
    bool EnableAiBoostScripts = true,
    H4Language Language = H4Language.English,
    bool EnableArtifactBuyerShop = true,
    bool EnableRandomEvents = true,
    string? ArtifactPricesPath = null,
    string? SpawnWeightsPath = null,
    int QualityPasses = 5,
    StarterGuarantees? Starters = null,
    DynamicVictoryMode VictoryMode = DynamicVictoryMode.AutoSurprise,
    UndergroundStyle UndergroundStyle = UndergroundStyle.BranchingLabyrinth,
    RandomEventOptions? RandomEvents = null,
    CustomAllianceConfig? Alliances = null,
    bool EnableBossHeroes = true,
    bool EnableWorldWeeks = true,
    UndergroundTuningOptions? Underground = null,
    string? GeneratorVersion = null
);

public sealed record PlacedMicroBiomeInfo(
    int X,
    int Y,
    int R,
    int ZoneId,
    int EntrySector,
    bool HasGate,
    int GuardValue,
    bool IsWalled,
    string Name,
    bool IsMaze = false
);

public sealed record RmgGenerationResult(
    H4Map Map,
    int Seed,
    int ZonesCount,
    int ObjectsPlaced,
    int RoadsPlaced,
    int GuardsPlaced,
    int ReachableTowns,
    int QualityScore = 100,
    int PassesEvaluated = 1,
    IReadOnlyList<PlacedMicroBiomeInfo>? MicroBiomes = null
);

public sealed partial class H4MapGenerator
{
    private readonly H4GameDatabase _db;

    public H4MapGenerator(H4GameDatabase db)
    {
        _db = db;
    }

    public RmgGenerationResult Generate(RmgGenerationOptions opts)
    {
        int passes = Math.Clamp(opts.QualityPasses, 1, 10);
        if (passes <= 1)
            return GenerateSingleCandidate(opts, 1);

        RmgGenerationResult? best = null;
        int bestScore = int.MinValue;
        for (int p = 0; p < passes; p++)
        {
            // Deterministic sub-seed per pass (pass 0 uses exact opts.Seed)
            int passSeed = p == 0 ? opts.Seed : unchecked(opts.Seed * 1664525 + p * 1013904223) & 0x7FFFFFFF;
            var candOpts = opts with { Seed = passSeed, QualityPasses = 1 };
            var cand = GenerateSingleCandidate(candOpts, passes);
            if (cand.QualityScore > bestScore)
            {
                bestScore = cand.QualityScore;
                best = cand with { Seed = opts.Seed, PassesEvaluated = passes };
            }
            if (bestScore >= 99 && p >= 2) break; // already near-perfect!
        }
        return best!;
    }

    private RmgGenerationResult GenerateSingleCandidate(RmgGenerationOptions opts, int totalPasses)
    {
        H4ObjectCatalog.ResetArtifactTracker();
        var rng = new Random(opts.Seed);
        var tpl = opts.Template;
        int size = (int)tpl.MapSize;
        var geom = new H4GridGeometry(size);

        bool antiSteal = opts.AntiStealGuards ?? tpl.AntiStealGuards;
        string title = opts.CustomTitle ?? $"{tpl.Name} [{opts.Profile}] #{opts.Seed}";
        var map = H4Map.CreateEmpty(tpl.MapSize, tpl.HasUnderground, title);
        map.Language = opts.Language;
        bool isRuDesc = opts.Language == H4Language.Russian;
        string ugStyleTag = opts.UndergroundStyle switch
        {
            UndergroundStyle.PocketCaves => isRuDesc ? "Мелкие пещеры" : "Pocket Caves",
            UndergroundStyle.AutoMixed   => isRuDesc ? "Авто-микс" : "Auto-Mix",
            _                            => isRuDesc ? "Лабиринт" : "Labyrinth"
        };
        string vcTag = opts.VictoryMode switch
        {
            DynamicVictoryMode.AlwaysGrail   => isRuDesc ? "Грааль" : "Grail",
            DynamicVictoryMode.AlwaysCitadel => isRuDesc ? "Цитадель" : "Citadel",
            DynamicVictoryMode.AlwaysBoss    => isRuDesc ? "Главный Босс" : "Central Boss",
            DynamicVictoryMode.ClassicOnly   => isRuDesc ? "Классика" : "Classic",
            _                                => isRuDesc ? "Авто-сюрприз" : "Auto-Surprise"
        };
        var descFlags = new List<string>();
        bool hasMandatoryPortalArenaDesc = !(tpl.Geography is GeographyMode.FourIslands or GeographyMode.Archipelago)
            && !tpl.Connections.Any(c => !c.IsPortal) && tpl.Connections.Any(c => c.IsPortal);
        if (tpl.HasUnderground) descFlags.Add(isRuDesc ? $"Подземелье ({ugStyleTag})" : $"Underground ({ugStyleTag})");
        if (tpl.EnablePortals || hasMandatoryPortalArenaDesc) descFlags.Add(isRuDesc ? "Порталы" : "Portals");
        if (opts.RandomizeBiomesAndLayout) descFlags.Add(isRuDesc ? "Рандом биомов" : "Random Biomes");
        if (opts.BiomeMatchedTowns) descFlags.Add(isRuDesc ? "Родные города" : "Biome Towns");
        if (antiSteal) descFlags.Add(isRuDesc ? "Антивор" : "Anti-Steal");
        if (opts.WanderingArmies) descFlags.Add(isRuDesc ? "Бродячие" : "Wandering");
        if (opts.PirateShips) descFlags.Add(isRuDesc ? "Пираты/Чудища" : "Pirates/Monsters");
        if (opts.ExperimentalSchoolSkills) descFlags.Add(isRuDesc ? "Академии (бета)" : "Exp. Academies (beta)");
        if (opts.Balance?.EnforceBalance == true)
        {
            descFlags.Add(isRuDesc ? "Баланс (PvP)" : "Balanced (PvP)");
            if (opts.Balance.BanImbaSpells) descFlags.Add(isRuDesc ? "Без имба-закл." : "No Imba Spells");
        }
        if (opts.EnableBossHeroes) descFlags.Add(isRuDesc ? "Герои-боссы" : "Boss Heroes");
        if (opts.EnableWorldWeeks) descFlags.Add(isRuDesc ? "Мировые недели" : "World Weeks");
        if (opts.EnableAiBoostScripts) descFlags.Add(isRuDesc ? "ИИ-буст" : "AI Boost");
        if (opts.EnableArtifactBuyerShop) descFlags.Add(isRuDesc ? "Скупщик" : "Art Shop");
        if (opts.EnableRandomEvents) descFlags.Add(isRuDesc ? "RPG-события" : "RPG Events");
        if (opts.VictoryMode != DynamicVictoryMode.ClassicOnly) descFlags.Add(isRuDesc ? $"Победа: {vcTag}" : $"Victory: {vcTag}");

        int pTr = (int)Math.Round(opts.TreasureMultiplier * 100);
        int pAr = (int)Math.Round(opts.ArtifactMultiplier * 100);
        int pGu = (int)Math.Round(opts.GuardMultiplier * 100);
        int pFo = (int)Math.Round(opts.ForestDensity * 100);
        int pMo = (int)Math.Round(opts.MountainDensity * 100);
        int pDe = (int)Math.Round(opts.DecorDensity * 100);
        string slidersLine = isRuDesc
            ? $"Проценты: Ресурсы {pTr}%, Артефакты {pAr}%, Охрана {pGu}%, Леса {pFo}%, Горы {pMo}%, Декор {pDe}%, Мини-биомы: {opts.MicroBiomeCount}."
            : $"Sliders: Loot {pTr}%, Artifacts {pAr}%, Guards {pGu}%, Forests {pFo}%, Mountains {pMo}%, Decor {pDe}%, Mini-Biomes: {opts.MicroBiomeCount}.";
        if (tpl.HasUnderground && opts.Underground?.UseSeparateSliders == true)
        {
            int uTr = (int)Math.Round(opts.Underground.TreasureMultiplier * 100);
            int uAr = (int)Math.Round(opts.Underground.ArtifactMultiplier * 100);
            int uGu = (int)Math.Round(opts.Underground.GuardMultiplier * 100);
            int uDe = (int)Math.Round(opts.Underground.DecorDensity * 100);
            slidersLine += isRuDesc
                ? $" Подземелье: Ресурсы {uTr}%, Артефакты {uAr}%, Охрана {uGu}%, Декор {uDe}%."
                : $" Underground: Loot {uTr}%, Artifacts {uAr}%, Guards {uGu}%, Decor {uDe}%.";
        }
        string flagsLine = (isRuDesc ? "Флаги: " : "Flags: ") + (descFlags.Count > 0 ? string.Join(", ", descFlags) : (isRuDesc ? "базовые" : "default")) + ".";

        map.Description = H4Localization.MapDescription(
                opts.Language, opts.Profile.ToString(), tpl.Name, tpl.Geography.ToString(), antiSteal, opts.Seed,
                generatorVersion: opts.GeneratorVersion, createdAt: DateTime.Now)
            + "\n" + slidersLine + "\n" + flagsLine;
        map.MapSeedOrId = (uint)opts.Seed;
        map.IntendedForMultiplayer = tpl.PlayerCount >= 2;

        // Derive HoMM 4 Map Difficulty (Novice..Champion) from Guard Strength vs Resources & Loot!
        double diffScore = Math.Clamp(opts.GuardMultiplier, 0.25, 5.0) / Math.Pow(Math.Clamp(opts.TreasureMultiplier, 0.5, 4.0), 0.35);
        map.Difficulty = diffScore switch
        {
            < 0.78 => H4Difficulty.Novice,
            < 1.15 => H4Difficulty.Intermediate,
            < 1.65 => H4Difficulty.Advanced,
            < 2.35 => H4Difficulty.Expert,
            _      => H4Difficulty.Champion
        };

        // Apply artifact availability bitmask:
        // - If user chose custom whitelist in ArtifactSelectorDialog, use it directly.
        // - Otherwise enable ALL standard + GS + WoW playable artifacts by default so Dragon City, Pyramids & Banks can drop them!
        {
            var mask = new byte[31];
            if (opts.AllowedArtifactIds != null)
            {
                foreach (int id in opts.AllowedArtifactIds)
                    if (id >= 0 && id < 248) mask[id / 8] |= (byte)(1 << (id % 8));
            }
            else
            {
                bool equi = opts.Profile == H4GameProfile.Equilibris351;
                for (int id = 0; id < 248; id++)
                {
                    // On Classic WoW, keep unused placeholder slots (20, 37, 38) disabled; on Equilibris they are real artifacts!
                    if (!equi && id is 20 or 37 or 38) continue;
                    mask[id / 8] |= (byte)(1 << (id % 8));
                }
            }
            map.CustomArtifactMask = mask;
        }

        // Apply Competitive Multiplayer Spell Ban bitmask when Balance + BanImbaSpells are active
        if (opts.Balance is { EnforceBalance: true, BanImbaSpells: true })
            map.CustomSpellMask = H4ObjectCatalog.BuildMultiplayerSpellMask();

        var layer = map.Layers[0];

        // 1. Setup players & teams (supports ANY custom alliance configuration 2..6P + fallback TeamMode!)
        if (opts.Alliances is { } customAlliances && customAlliances.TeamIds.Length >= tpl.PlayerCount)
        {
            var teamMasks = new Dictionary<int, byte>();
            for (int p = 0; p < tpl.PlayerCount; p++)
            {
                bool canBeHuman = p < customAlliances.CanBeHuman.Length ? customAlliances.CanBeHuman[p] : true;
                map.Players.Add(new H4PlayerSlot
                {
                    Color = (H4PlayerColor)p,
                    CanBeHuman = canBeHuman,
                    CustomAlignments = false,
                    Alignments = H4AlignmentMask.All
                });
                int tid = customAlliances.TeamIds[p];
                teamMasks.TryGetValue(tid, out byte m);
                teamMasks[tid] = (byte)(m | (1 << p));
            }
            foreach (var kv in teamMasks.OrderBy(k => k.Key))
                map.Teams.Add(kv.Value);
        }
        else
        {
            bool is3v3 = tpl.PlayerCount >= 6 && opts.TeamMode is TeamMode.Coop3v3VsAi or TeamMode.Teams3v3;
            bool is2v2 = !is3v3 && tpl.PlayerCount >= 4 && opts.TeamMode is TeamMode.Coop2v2VsAi or TeamMode.Teams2v2 or TeamMode.Coop3v3VsAi or TeamMode.Teams3v3;
            for (int p = 0; p < tpl.PlayerCount; p++)
            {
                bool canBeHuman = opts.TeamMode switch
                {
                    TeamMode.Coop3v3VsAi => p < (tpl.PlayerCount >= 6 ? 3 : 2),
                    TeamMode.Coop2v2VsAi => p < 2,
                    _ => true
                };
                map.Players.Add(new H4PlayerSlot
                {
                    Color = (H4PlayerColor)p,
                    CanBeHuman = canBeHuman,
                    CustomAlignments = false,
                    Alignments = H4AlignmentMask.All
                });
                if (!is2v2 && !is3v3)
                    map.Teams.Add((byte)(1 << p));
            }
            if (is3v3)
            {
                map.Teams.Add(0x07); // Team 1: Red + Blue + Green
                map.Teams.Add(0x38); // Team 2: Orange + Purple + Teal
            }
            else if (is2v2)
            {
                map.Teams.Add(0x03); // Team 1: Red + Blue
                map.Teams.Add(0x0C); // Team 2: Green + Orange
                for (int p = 4; p < tpl.PlayerCount; p++)
                    map.Teams.Add((byte)(1 << p));
            }
        }

        // Attach weekly AI-boost Timed Events (from RMGScripts.c: PlayerMask = 0x3F all 6 colors, HumanAiFlags = 0x02 AI ONLY!
        // Works for ANY color controlled by AI, regardless of which colors humans pick!)
        if (opts.EnableAiBoostScripts)
        {
            H4ScriptBuilder.AddAiWeeklyBoostEvents(map, 0x3F, opts.Language);
        }
        bool isEquiProfile = opts.Profile == H4GameProfile.Equilibris351;

        // 2. Compute zone centers & biomes (with full seed-driven rotation, jitter & 30 Base Biomes shuffle!)
        var balance = opts.Balance ?? new BalanceOptions();
        var zoneCenters = new Dictionary<int, (int X, int Y)>();
        var zoneById = tpl.Zones.ToDictionary(z => z.Id);
        var zoneBiomes = new Dictionary<int, H4BaseBiome>();
        var zoneTerrains = new Dictionary<int, H4Terrain>();
        var zoneWeights = new Dictionary<int, double>();

        var activeBaseBiomes = opts.EnabledBaseBiomeIds is { Count: > 0 }
            ? H4BiomeRegistry.BaseBiomes.Where(b => opts.EnabledBaseBiomeIds.Contains(b.Id)).ToArray()
            : H4BiomeRegistry.BaseBiomes;
        if (activeBaseBiomes.Length == 0) activeBaseBiomes = H4BiomeRegistry.BaseBiomes;
        var shuffledBiomes = activeBaseBiomes.ToArray();
        for (int i = shuffledBiomes.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (shuffledBiomes[i], shuffledBiomes[j]) = (shuffledBiomes[j], shuffledBiomes[i]);
        }

        double rotAngle = opts.RandomizeBiomesAndLayout && tpl.Geography != GeographyMode.TwoContinents
            ? rng.NextDouble() * Math.PI * 2.0
            : 0.0;
        bool flipX = opts.RandomizeBiomesAndLayout && rng.NextDouble() < 0.5;
        bool flipY = opts.RandomizeBiomesAndLayout && rng.NextDouble() < 0.5;
        double cosRot = Math.Cos(rotAngle), sinRot = Math.Sin(rotAngle);

        int biomeIdx = 0;
        foreach (var z in tpl.Zones)
        {
            double nx = z.AnchorX - 0.5;
            double ny = z.AnchorY - 0.5;
            if (flipX) nx = -nx;
            if (flipY) ny = -ny;
            double rx = nx * cosRot - ny * sinRot;
            double ry = nx * sinRot + ny * cosRot;
            if (opts.RandomizeBiomesAndLayout && z.Type != ZoneType.Treasure && !(balance.EnforceBalance && z.Type == ZoneType.PlayerStart))
            {
                rx += (rng.NextDouble() - 0.5) * 0.09;
                ry += (rng.NextDouble() - 0.5) * 0.09;
            }
            double finalAx = Math.Clamp(0.5 + rx, 0.16, 0.84);
            double finalAy = Math.Clamp(0.5 + ry, 0.16, 0.84);

            int ay = Math.Clamp((int)Math.Round(finalAy * (size - 1)), 14, size - 15);
            var (xMin, xMax) = geom.GetRowBounds(ay);
            int ax = Math.Clamp((int)Math.Round(xMin + finalAx * (xMax - xMin)), xMin + 10, xMax - 10);
            zoneCenters[z.Id] = (ax, ay);

            var pickedBiome = opts.RandomizeBiomesAndLayout
                ? shuffledBiomes[biomeIdx++ % shuffledBiomes.Length]
                : activeBaseBiomes.FirstOrDefault(b => b.PrimaryTerrain == z.Terrain) ?? shuffledBiomes[biomeIdx++ % shuffledBiomes.Length];

            zoneBiomes[z.Id] = pickedBiome;
            zoneTerrains[z.Id] = pickedBiome.PrimaryTerrain;
            zoneWeights[z.Id] = (opts.RandomizeBiomesAndLayout && !(balance.EnforceBalance && z.Type == ZoneType.PlayerStart))
                ? z.Weight * (0.85 + rng.NextDouble() * 0.30)
                : z.Weight;
        }

        // 3. Organic 3-octave warped Voronoi zone assignment + sub-biome patches
        var zoneGrid = new int[size, size];
        var blocked = new bool[size, size];       // impassable obstacles (trees, mountains, bodies)
        var occupied = new bool[size, size];      // reserved so objects never overlap
        var roadMask = new bool[size, size];      // laid roads (no objects may spawn here!)

        double p1 = rng.NextDouble() * 100.0, p2 = rng.NextDouble() * 100.0;
        double p3 = rng.NextDouble() * 100.0, p4 = rng.NextDouble() * 100.0;

        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            double wobbleX =
                Math.Sin(y * 0.08 + p1) * 7.5 +
                Math.Cos((x + y) * 0.14 + p2) * 4.0 +
                Math.Sin((x - y) * 0.25 + p3) * 2.0;
            double wobbleY =
                Math.Cos(x * 0.08 + p2) * 7.5 +
                Math.Sin((x - y) * 0.14 + p4) * 4.0 +
                Math.Cos((x + y) * 0.25 + p1) * 2.0;

            int bestZone = tpl.Zones[0].Id;
            double bestDist = double.MaxValue;
            foreach (var z in tpl.Zones)
            {
                var (cx, cy) = zoneCenters[z.Id];
                double dx = (x + wobbleX) - cx;
                double dy = (y + wobbleY) - cy;
                double d = Math.Sqrt(dx * dx + dy * dy) / Math.Max(0.2, zoneWeights[z.Id]);
                if (d < bestDist) { bestDist = d; bestZone = z.Id; }
            }
            zoneGrid[x, y] = bestZone;
        }

        SmoothZones(zoneGrid, geom, passes: 1);
        int noiseSeed = opts.Seed * 7919 + 1337;
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            var biome = zoneBiomes[zoneGrid[x, y]];
            // True non-periodic 3-octave 2D Fractal Value Noise (ZERO checkerboard/grid repetition!)
            double patchNoise = Fbm2D(x * 0.085, y * 0.085, noiseSeed);
            geom.GetTile(layer, x, y).Terrain = patchNoise > 0.58 ? biome.SecondaryTerrain : biome.PrimaryTerrain;
        }

        // 4. Identify SOLID 2-tile-thick zone borders & collect all cells per zone
        var isBorder = new bool[size, size];
        var zoneCells = tpl.Zones.ToDictionary(z => z.Id, _ => new List<(int X, int Y)>());
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            int myZ = zoneGrid[x, y];
            if (geom.IsInsideWithMargin(x, y, 3))
                zoneCells[myZ].Add((x, y));
            bool onEdge = false;
            foreach (var (dx, dy) in H4GridGeometry.Dirs8)
            {
                int nx = x + dx, ny = y + dy;
                if (geom.IsInside(nx, ny) && zoneGrid[nx, ny] != myZ) { onEdge = true; break; }
            }
            if (onEdge)
            {
                isBorder[x, y] = true;
                // Thicken border to 2 tiles so mountain/forest chains form REAL impassable walls!
                foreach (var (dx, dy) in H4GridGeometry.Dirs4)
                {
                    int nx = x + dx, ny = y + dy;
                    if (geom.IsInside(nx, ny)) isBorder[nx, ny] = true;
                }
            }
        }

        // 4b. Generate heightmap & water geography according to template GeographyMode!
        var townCentersForElevation = tpl.Zones.Select(z => zoneCenters[z.Id]).ToList();
        var tileHeight = H4AutoTiler.GenerateElevationAndHeightMap(layer, geom, rng, townCentersForElevation, out var peakCenters, out var lakeCenters);

        var isWater = new bool[size, size];
        byte waterElevLevel = 16; // Gentle 6-unit shore step below plain baseline 22 (eliminates tabletop cliff rims on islands!)

        // Organic FBM-warped peninsula/headland around 6x6 towns (measured from true castle center tc+2.5!)
        bool IsNearTownOrganic(int x, int y, double baseR)
        {
            double maxR2 = (baseR + 5.0) * (baseR + 5.0);
            foreach (var tc in townCentersForElevation)
            {
                double dx = x - (tc.X + 2.5), dy = y - (tc.Y + 2.5);
                double d2 = dx * dx + dy * dy;
                if (d2 > maxR2) continue;
                if (d2 <= 81.0) return true; // Hard 9.0-tile safety core around castle center so 6x6 castle + gate are ALWAYS dry!
                double warp = (Fbm2D(x * 0.085, y * 0.085, noiseSeed + 7717) - 0.5) * 7.2
                            + (Fbm2D(x * 0.17, y * 0.17, noiseSeed + 9923) - 0.5) * 2.8;
                double effR = Math.Max(9.0, baseR + warp);
                if (d2 < effR * effR) return true;
            }
            return false;
        }

        if (tpl.Geography == GeographyMode.OneBigIsland)
        {
            // One true organic island completely surrounded by open navigable ocean (never clipped by map borders!)
            double cx0 = size * 0.5, cy0 = size * 0.5;
            double baseRadius = size * 0.295;
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                double dx = x - cx0, dy = y - cy0;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                double angle = Math.Atan2(dy, dx);
                double coastRadius = baseRadius
                    + Math.Sin(angle * 3 + p1) * (size * 0.028)
                    + Math.Cos(angle * 5 + p2) * (size * 0.015)
                    + Math.Sin(angle * 2 + p3) * (size * 0.018);
                bool nearTown = IsNearTownOrganic(x, y, 11.0);
                if (!nearTown && dist > coastRadius)
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else if (tpl.Geography == GeographyMode.FourIslands)
        {
            // 4 full corner landmasses extending cleanly to the map edges + central Treasure Atoll,
            // separated by a wide navigable cross-shaped sea (no awkward clipped triangles!)
            double halfD = size * 0.5;
            double atollR = size * 0.115;
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                double dxC = x - halfD, dyC = y - halfD;
                double distC = Math.Sqrt(dxC * dxC + dyC * dyC);
                double angC = Math.Atan2(dyC, dxC);
                double atollCoast = atollR + Math.Sin(angC * 4 + p1) * 3.0 + Math.Cos(angC * 3 + p2) * 2.0;
                if (distC <= atollCoast) continue; // central Treasure Atoll is dry land!

                // Wide wavy cross-shaped sea channels separating the 4 corner landmasses
                double waveX = Math.Sin(y * 0.06 + p1) * 5.5 + Math.Cos(y * 0.13 + p2) * 2.5;
                double waveY = Math.Cos(x * 0.06 + p3) * 5.5 + Math.Sin(x * 0.13 + p4) * 2.5;
                bool inSeaChannel = Math.Abs(dxC - waveX) < 10.5 || Math.Abs(dyC - waveY) < 10.5 || distC < atollCoast + 11.0;
                bool nearTown = IsNearTownOrganic(x, y, 12.0);
                if (!nearTown && inSeaChannel)
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else if (tpl.Geography == GeographyMode.TwoContinents)
        {
            // Two full continents extending cleanly all the way to the map edges,
            // separated by a wide wavy navigable central sea strait!
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                double wave = Math.Sin(y * 0.075 + p1) * 7.0 + Math.Cos(y * 0.16 + p2) * 3.0;
                double distFromStrait = Math.Abs((x - size * 0.5) - wave);
                bool nearTown = IsNearTownOrganic(x, y, 12.0);
                if (!nearTown && distFromStrait < 9.5)
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else if (tpl.Geography == GeographyMode.HighlandLake)
        {
            // Inspired by 'Beyond the lake.h4c': raised central mountain plateau lake at elevation 72!
            double lcx = size * 0.5, lcy = size * 0.5;
            double lakeR = size * 0.115;
            waterElevLevel = 72;
            H4AutoTiler.ApplyHighlandPlateau(layer, geom, tileHeight, lcx, lcy, lakeR, slopeWidth: size * 0.12, plateauHeight: waterElevLevel);
            double hlRot = rng.NextDouble() * Math.PI;
            double hlCos = Math.Cos(hlRot), hlSin = Math.Sin(hlRot);
            double hlStretchX = 0.85 + rng.NextDouble() * 0.45;
            double hlStretchY = 0.85 + rng.NextDouble() * 0.45;
            int hlNoiseSeed = rng.Next(100000);
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                double dx = x - lcx, dy = y - lcy;
                double rx = (dx * hlCos - dy * hlSin) / hlStretchX;
                double ry = (dx * hlSin + dy * hlCos) / hlStretchY;
                double dist = Math.Sqrt(rx * rx + ry * ry);
                double warp = (Fbm2D(x * 0.09, y * 0.09, hlNoiseSeed) - 0.5) * lakeR * 0.65
                            + (Fbm2D(x * 0.18, y * 0.18, hlNoiseSeed + 31) - 0.5) * lakeR * 0.28;
                if (dist <= lakeR + warp && !IsNearTownOrganic(x, y, 10.5))
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else if (tpl.Geography == GeographyMode.InlandSea)
        {
            // Civilization "Inland Sea": huge navigable central sea surrounded by a rich ring of continents!
            double cx0 = size * 0.5, cy0 = size * 0.5;
            double seaR = size * 0.195;
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                double dx = x - cx0, dy = y - cy0;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                double ang = Math.Atan2(dy, dx);
                double coast = seaR + Math.Sin(ang * 4 + p1) * (size * 0.025) + Math.Cos(ang * 3 + p2) * (size * 0.018);
                bool nearTown = IsNearTownOrganic(x, y, 12.0);
                // Keep a small central Treasure Island in the middle of the Inland Sea!
                bool onCenterAtoll = dist < size * 0.048 + Math.Sin(ang * 3 + p3) * 1.8;
                if (!nearTown && !onCenterAtoll && dist <= coast)
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else if (tpl.Geography == GeographyMode.Archipelago)
        {
            // Civilization "Archipelago": open ocean dotted with lush islands (one per zone + bonus treasure islets!)
            var bonusIslets = new List<(int X, int Y, double R)>();
            for (int bi = 0; bi < (size >= 228 ? 5 : 3); bi++)
            {
                double ang = bi * (Math.PI * 2.0 / 5.0) + p1;
                double dist = size * (0.16 + 0.08 * ((bi % 2)));
                bonusIslets.Add(((int)(size * 0.5 + Math.Cos(ang) * dist), (int)(size * 0.5 + Math.Sin(ang) * dist), size * 0.055));
            }
            double islandR = size >= 304 ? 26.0 : size >= 228 ? 22.0 : 17.0;
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                double nCoast = Fbm2D(x * 0.06, y * 0.06, noiseSeed + 701) * 7.0 - 3.5;
                bool onLand = false;
                foreach (var tc in townCentersForElevation)
                {
                    double dist = Math.Sqrt((x - tc.X) * (x - tc.X) + (y - tc.Y) * (y - tc.Y));
                    if (dist <= islandR + nCoast) { onLand = true; break; }
                }
                if (!onLand)
                {
                    foreach (var (ix, iy, ir) in bonusIslets)
                    {
                        double dist = Math.Sqrt((x - ix) * (x - ix) + (y - iy) * (y - iy));
                        if (dist <= ir + nCoast * 0.6) { onLand = true; break; }
                    }
                }
                if (!onLand)
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else if (tpl.Geography == GeographyMode.RingWorld)
        {
            // Civilization "Ring / Donut": giant continental ring with inner sea + outer ocean!
            double cx0 = size * 0.5, cy0 = size * 0.5;
            double innerSeaR = size * 0.130;
            double outerOceanR = size * 0.345;
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                double dx = x - cx0, dy = y - cy0;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                double ang = Math.Atan2(dy, dx);
                double wobIn = Math.Sin(ang * 4 + p1) * (size * 0.018) + Math.Cos(ang * 3 + p2) * (size * 0.012);
                double wobOut = Math.Cos(ang * 5 + p3) * (size * 0.020) + Math.Sin(ang * 2 + p4) * (size * 0.014);
                bool nearTown = IsNearTownOrganic(x, y, 12.0);
                if (!nearTown && (dist < innerSeaR + wobIn || dist > outerOceanR + wobOut))
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else if (tpl.Geography == GeographyMode.FractalPangaea)
        {
            // Civilization "Fractal Pangaea": wild FBM fractal coastline with deep bays, peninsulas & offshore islets!
            double cx0 = size * 0.5, cy0 = size * 0.5;
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                double distNorm = Math.Sqrt((x - cx0) * (x - cx0) + (y - cy0) * (y - cy0)) / (size * 0.34);
                double frac = Fbm2D(x * 0.042, y * 0.042, noiseSeed + 9091);
                bool nearTown = IsNearTownOrganic(x, y, 13.0);
                if (!nearTown && (frac - distNorm * 0.55) < 0.16)
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else if (tpl.Geography == GeographyMode.Fjords)
        {
            // Civilization "Fjords": organic, domain-warped sea fjords carving sinuous bays inland from opposite coasts
            // with a SOFT wavy central isthmus (NO hard |ny| cutoff -> zero flat straight shorelines!)
            double cx0 = size * 0.5, cy0 = size * 0.5;
            double fRot = rng.NextDouble() * Math.PI;
            double fCos = Math.Cos(fRot), fSin = Math.Sin(fRot);
            int fSeed = noiseSeed + 3131;
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                bool nearTown = IsNearTownOrganic(x, y, 13.0);
                if (nearTown) continue;

                // Rotate into fjord frame & apply 2D FBM domain warping so inlets curve & branch naturally!
                double dx = (x - cx0) / (size * 0.5);
                double dy = (y - cy0) / (size * 0.5);
                double rx = dx * fCos - dy * fSin;
                double ry = dx * fSin + dy * fCos;

                double warpX = (Fbm2D(x * 0.032, y * 0.032, fSeed) - 0.5) * 0.42;
                double warpY = (Fbm2D(x * 0.032, y * 0.032, fSeed + 109) - 0.5) * 0.42;
                double wx = rx + warpX;
                double wy = ry + warpY;

                // Smooth Gaussian central land spine (gradually tapers fjords instead of slicing them flat!)
                double centerLandSpine = Math.Exp(-Math.Pow(wy / 0.26, 2.0)) * 0.78;
                // Elongated sinuous fjord fingers cutting inward from both outer flanks
                double fjordFingers = Math.Sin(wx * Math.PI * 3.2 + p1) * 0.36
                                    + (Fbm2D(x * 0.055, y * 0.055, fSeed + 271) - 0.5) * 0.58
                                    + (Fbm2D(x * 0.11, y * 0.11, fSeed + 503) - 0.5) * 0.24;
                double coastReach = Math.Clamp(Math.Abs(wy) * 0.85, 0.0, 0.70);

                if (fjordFingers + coastReach - centerLandSpine > 0.34)
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }
        else
        {
            // Default InlandLakes: organic FBM-warped elongated basins (ovals, kidneys, bays, crescents — NEVER triangles!)
            waterElevLevel = 14;
            double lakeBaseR = size >= 304 ? 14.0 : size >= 228 ? 11.5 : size >= 152 ? 8.5 : 6.0;
            var lakeShapes = lakeCenters.Select((lc, idx) =>
            {
                double rot = rng.NextDouble() * Math.PI;
                double stretch = 1.10 + rng.NextDouble() * 0.85; // 1.1..1.95 natural elongation!
                double scale = 0.78 + rng.NextDouble() * 0.44;
                // Optional secondary offset lobe so some lakes form natural kidney / twin-bay shapes
                bool twin = rng.NextDouble() < 0.55;
                double lobeAng = rot + (rng.NextDouble() - 0.5) * 1.4;
                double lobeOffX = twin ? Math.Cos(lobeAng) * lakeBaseR * scale * 0.65 : 0;
                double lobeOffY = twin ? Math.Sin(lobeAng) * lakeBaseR * scale * 0.65 : 0;
                return (lc.X, lc.Y, Cos: Math.Cos(rot), Sin: Math.Sin(rot), Stretch: stretch, R: lakeBaseR * scale, Twin: twin, Lx: lc.X + lobeOffX, Ly: lc.Y + lobeOffY, Seed: rng.Next(100000) + idx * 97);
            }).ToList();

            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                bool nearTown = IsNearTownOrganic(x, y, 12.0);
                if (nearTown) continue;

                bool inDepression = tileHeight[x, y] <= 17.2;
                bool inNamedLake = false;
                for (int li = 0; li < lakeShapes.Count && !inNamedLake; li++)
                {
                    var ls = lakeShapes[li];
                    double dx = x - ls.X, dy = y - ls.Y;
                    if (dx * dx + dy * dy > (ls.R * 2.6) * (ls.R * 2.6)) continue;
                    double rx = (dx * ls.Cos - dy * ls.Sin) / ls.Stretch;
                    double ry = dx * ls.Sin + dy * ls.Cos;
                    double dist = Math.Sqrt(rx * rx + ry * ry);
                    double noiseWarp = (Fbm2D(x * 0.085, y * 0.085, ls.Seed) - 0.5) * ls.R * 0.80
                                     + (Fbm2D(x * 0.17, y * 0.17, ls.Seed + 41) - 0.5) * ls.R * 0.32;
                    if (dist <= ls.R * 0.88 + noiseWarp)
                    {
                        inNamedLake = true;
                    }
                    else if (ls.Twin)
                    {
                        double ldx = x - ls.Lx, ldy = y - ls.Ly;
                        double ldist = Math.Sqrt(ldx * ldx + ldy * ldy);
                        if (ldist <= ls.R * 0.62 + noiseWarp * 0.8)
                            inNamedLake = true;
                    }
                }

                if (inDepression || inNamedLake)
                {
                    isWater[x, y] = true;
                    blocked[x, y] = true;
                    occupied[x, y] = true;
                }
            }
        }

        // Pre-placement 3-pass coastline smoothing on isWater[,]: eliminates 1-tile water fingers & 1-tile land spikes
        // BEFORE elevation flattening, water loot, shipyards, boats, and rivers so ZERO boats/docks are ever stranded!
        for (int iter = 0; iter < 3; iter++)
        {
            var flipToLand = new List<(int X, int Y)>();
            var flipToWater = new List<(int X, int Y)>();
            foreach (var (cx, cy) in geom.EnumerateAllCells())
            {
                int cardWater = 0;
                foreach (var (dx, dy) in H4GridGeometry.Dirs4)
                {
                    int nx = cx + dx, ny = cy + dy;
                    if (geom.IsInside(nx, ny) && isWater[nx, ny]) cardWater++;
                }
                if (isWater[cx, cy] && cardWater <= 1)
                    flipToLand.Add((cx, cy));
                else if (!isWater[cx, cy] && !IsNearTownOrganic(cx, cy, 9.5) && cardWater >= 3)
                    flipToWater.Add((cx, cy));
            }
            foreach (var (fx, fy) in flipToLand)
            {
                isWater[fx, fy] = false;
                blocked[fx, fy] = false;
                occupied[fx, fy] = false;
            }
            foreach (var (fx, fy) in flipToWater)
            {
                isWater[fx, fy] = true;
                blocked[fx, fy] = true;
                occupied[fx, fy] = true;
            }
        }

        // Paint VARIABLE-WIDTH organic coastal shallows (1..6 tiles deep via multi-frequency shelf noise!)
        // so shoals & lagoons stretch far out in some bays while cliffs drop steeply to WaterDeep in others!
        bool isOceanMap = tpl.Geography is GeographyMode.OneBigIsland or GeographyMode.FourIslands or GeographyMode.TwoContinents
            or GeographyMode.InlandSea or GeographyMode.Archipelago or GeographyMode.RingWorld or GeographyMode.FractalPangaea or GeographyMode.Fjords;
        var distToLand = new int[size, size];
        var bfsQ = new Queue<(int X, int Y)>();
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (!isWater[x, y]) { distToLand[x, y] = 0; bfsQ.Enqueue((x, y)); }
            else distToLand[x, y] = 99;
        }
        while (bfsQ.Count > 0)
        {
            var (cx0, cy0) = bfsQ.Dequeue();
            int nd = distToLand[cx0, cy0] + 1;
            if (nd > 7) continue;
            foreach (var (dx, dy) in H4GridGeometry.Dirs8)
            {
                int nx = cx0 + dx, ny = cy0 + dy;
                if (geom.IsInside(nx, ny) && isWater[nx, ny] && distToLand[nx, ny] > nd)
                {
                    distToLand[nx, ny] = nd;
                    bfsQ.Enqueue((nx, ny));
                }
            }
        }

        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (!isWater[x, y]) continue;
            double shelfWave = Fbm2D(x * 0.07, y * 0.07, noiseSeed + 4099);
            int maxShallowDepth = isOceanMap
                ? 1 + (int)Math.Round(Math.Clamp(shelfWave, 0.0, 1.0) * 5.0) // 1..6 tiles wide on oceans!
                : 1 + (int)Math.Round(Math.Clamp(shelfWave, 0.0, 1.0) * 2.0); // 1..3 tiles wide on lakes!
            bool isShallow = distToLand[x, y] <= maxShallowDepth;
            geom.GetTile(layer, x, y).Terrain = isShallow ? H4Terrain.WaterShallow : H4Terrain.WaterDeep;

            // Reserve shore buffer so land buildings/trees NEVER touch water!
            if (distToLand[x, y] == 1)
            {
                MarkRect(occupied, size, x - 3, y - 3, x + 3, y + 3);
                if (isOceanMap)
                {
                    foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (geom.IsInside(nx, ny) && !isWater[nx, ny])
                        {
                            var nt = geom.GetTile(layer, nx, ny);
                            nt.Terrain = nt.Terrain is H4Terrain.Snow or H4Terrain.Ice ? H4Terrain.Ice : H4Terrain.SandBeach;
                        }
                    }
                }
            }
        }

        // Explicitly flatten ALL 4 corner vertices of every water/lake tile BEFORE water objects/rivers!
        // (ApplyBiomeMicroRelief runs right after rivers so rivers flow over smooth macro-terrain and never hit +-15 bumps!)
        H4AutoTiler.FlattenWaterVertices(layer, geom, isWater, waterElevLevel, tileHeight);

        // Sprinkle verified water loot FIRST (scaled by TreasureMultiplier so decor NEVER crowds out Flotsam/Chests/Shipwrecks!)
        var waterSpawnWeights = RmgSpawnWeights.LoadOrDefault(opts.SpawnWeightsPath);
        var activeWaterObjs = RmgSpawnWeights.Apply(H4ObjectCatalog.WaterObjects, waterSpawnWeights.WaterObjects);
        var floatingPickups = activeWaterObjs.Where(w => w.Width == 1 && w.Height == 1).ToArray();
        int waterObjWeight = activeWaterObjs.Sum(w => w.Weight);
        int floatWeight = floatingPickups.Sum(w => w.Weight);
        var waterPlaced = new List<(int X, int Y)>();
        var waterLootPlaced = new HashSet<(int X, int Y)>();

        double waterTScale = Math.Clamp(opts.TreasureMultiplier, 0.25, 6.0);
        double seaLootChance = Math.Clamp((isOceanMap ? 0.042 : 0.095) * Math.Pow(waterTScale, 0.55), 0.015, 0.30);
        int minLootSpacing2 = waterTScale >= 3.0 ? 12 : (isOceanMap ? 22 : 12);
        var cartographerSpots = new List<(int X, int Y)>();
        var nonCartWaterObjs = activeWaterObjs.Where(w => w.TypeName != "cartographer").ToArray();
        int nonCartWeight = nonCartWaterObjs.Sum(w => w.Weight);

        // Pass A: Water loot (Flotsam, Sea Chests, Shipwreck Survivors, Shipwrecks, Derelict Ships, Pirate Islands)
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            var wt = geom.GetTile(layer, x, y).Terrain;
            if (wt is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow)) continue;
            if (rng.NextDouble() >= seaLootChance) continue;
            if (waterPlaced.Any(p => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < minLootSpacing2)) continue;

            if (wt == H4Terrain.WaterDeep && waterObjWeight > 0)
            {
                bool deepInterior = true;
                foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                {
                    int nx = x + dx, ny = y + dy;
                    if (!geom.IsInside(nx, ny) || geom.GetTile(layer, nx, ny).Terrain != H4Terrain.WaterDeep)
                    {
                        deepInterior = false;
                        break;
                    }
                }
                // Large 2x2+ water banks (Shipwreck, Derelict Ship, Pirate Islands) require deepInterior;
                // 1x1 floating pickups (Flotsam, Sea Chest, Survivor, Buoy) can spawn on ANY WaterDeep tile!
                var wbp = deepInterior
                    ? PickWeighted(activeWaterObjs, waterObjWeight, rng)
                    : (floatWeight > 0 ? PickWeighted(floatingPickups, floatWeight, rng) : PickWeighted(activeWaterObjs, waterObjWeight, rng));
                // Never place Cartographers close together (at most 2 per map, >= 42 tiles apart!)
                if (wbp.TypeName == "cartographer")
                {
                    if (cartographerSpots.Count >= 2 || cartographerSpots.Any(c => (c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y) < 1764))
                    {
                        if (nonCartWeight == 0) continue;
                        wbp = PickWeighted(nonCartWaterObjs, nonCartWeight, rng);
                    }
                    else
                    {
                        cartographerSpots.Add((x, y));
                    }
                }
                map.Objects.Add(H4ObjectCatalog.Instantiate(wbp, x, y));
                waterPlaced.Add((x, y));
                waterLootPlaced.Add((x, y));
            }
            else if (wt == H4Terrain.WaterShallow && floatWeight > 0 && rng.NextDouble() < 0.45)
            {
                // Allow floating flotsam/chests on outer shoals next to WaterDeep (so even narrow lakes/bays have water loot!)
                bool touchesDeep = false;
                foreach (var (dx, dy) in H4GridGeometry.Dirs4)
                {
                    int nx = x + dx, ny = y + dy;
                    if (geom.IsInside(nx, ny) && geom.GetTile(layer, nx, ny).Terrain == H4Terrain.WaterDeep) { touchesDeep = true; break; }
                }
                if (!touchesDeep) continue;
                var fbp = PickWeighted(floatingPickups, floatWeight, rng);
                map.Objects.Add(H4ObjectCatalog.Instantiate(fbp, x, y));
                waterPlaced.Add((x, y));
                waterLootPlaced.Add((x, y));
            }
        }

        // Pass B: Water decor (Icebergs, WaterRocks, Kelp, LilyPads, Whales, Sharks) in remaining open deep water
        double seaDecorChance = (isOceanMap ? 0.16 : 0.24) * Math.Clamp(opts.DecorDensity, 0.0, 2.5);
        int minDecorSpacing2 = isOceanMap ? 16 : 12;
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (geom.GetTile(layer, x, y).Terrain != H4Terrain.WaterDeep) continue;
            bool deepInterior = true;
            foreach (var (dx, dy) in H4GridGeometry.Dirs8)
            {
                int nx = x + dx, ny = y + dy;
                if (!geom.IsInside(nx, ny) || geom.GetTile(layer, nx, ny).Terrain != H4Terrain.WaterDeep)
                {
                    deepInterior = false;
                    break;
                }
            }
            if (!deepInterior) continue;
            if (waterPlaced.Any(p => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < minDecorSpacing2)) continue;
            if (rng.NextDouble() < seaDecorChance)
            {
                var nearBiome = zoneBiomes[zoneGrid[x, y]];
                bool coldWater = nearBiome.PrimaryTerrain is H4Terrain.Snow or H4Terrain.Ice;
                H4AlignedObject wDecor;
                if (coldWater)
                    wDecor = H4BiomeRegistry.InstantiateDecor(rng.NextDouble() < 0.35 ? BiomeDecorKind.Icebergs : BiomeDecorKind.IceFloes, rng, x, y);
                else if (!isOceanMap && rng.NextDouble() < 0.72)
                    wDecor = H4BiomeRegistry.InstantiateDecor(rng.NextDouble() < 0.55 ? BiomeDecorKind.LilyPads : BiomeDecorKind.WaterRocks, rng, x, y);
                else
                    wDecor = H4ObjectCatalog.CreateWaterDecoration(rng, x, y);
                map.Objects.Add(wDecor);
                waterPlaced.Add((x, y));
            }
        }

        // Coastal shallow-water reefs, water rocks, kelp & lily pads (keeps 3-tile clear lanes so boats can always land!)
        double shallowDecorChance = 0.065 * Math.Clamp(opts.DecorDensity, 0.0, 2.5);
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (geom.GetTile(layer, x, y).Terrain != H4Terrain.WaterShallow) continue;
            if (rng.NextDouble() >= shallowDecorChance) continue;
            if (waterPlaced.Any(p => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < 16)) continue;
            // Only place on outer shoal edge (next to WaterDeep) so narrow 1-tile beaches stay navigable
            bool touchesDeep = false;
            foreach (var (dx, dy) in H4GridGeometry.Dirs4)
            {
                int nx = x + dx, ny = y + dy;
                if (geom.IsInside(nx, ny) && geom.GetTile(layer, nx, ny).Terrain == H4Terrain.WaterDeep)
                {
                    touchesDeep = true;
                    break;
                }
            }
            if (!touchesDeep) continue;
            var nearBiome = zoneBiomes[zoneGrid[x, y]];
            bool coldWater = nearBiome.PrimaryTerrain is H4Terrain.Snow or H4Terrain.Ice;
            BiomeDecorKind kind = coldWater
                ? (rng.NextDouble() < 0.65 ? BiomeDecorKind.IceFloes : BiomeDecorKind.WaterRocks)
                : (!isOceanMap && rng.NextDouble() < 0.45 ? BiomeDecorKind.LilyPads : (rng.NextDouble() < 0.60 ? BiomeDecorKind.WaterRocks : BiomeDecorKind.Kelp));
            map.Objects.Add(H4BiomeRegistry.InstantiateDecor(kind, rng, x, y));
            waterPlaced.Add((x, y));
        }

        // Manned Neutral Pirate Ships & Wild Swimming Sea Monsters / Mermaids (only when PirateShips is enabled; roam when WanderingArmies is checked!)
        if (opts.PirateShips)
        {
            int extraRoam = opts.WanderingArmies ? (isOceanMap ? 3 : 2) : 0;
            int targetPirates = (isOceanMap ? (size >= 228 ? 8 : 5) : (size >= 228 ? 4 : 2)) + extraRoam;
            var pirateSpots = new List<(int X, int Y)>();
            var deepSeaPool = new List<(int X, int Y)>();
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                if (!geom.IsInsideWithMargin(x, y, 7) || geom.GetTile(layer, x, y).Terrain != H4Terrain.WaterDeep) continue;
                bool openSea = true;
                for (int dy = -2; dy <= 2 && openSea; dy++)
                for (int dx = -2; dx <= 2 && openSea; dx++)
                    if (!geom.IsInside(x + dx, y + dy) || geom.GetTile(layer, x + dx, y + dy).Terrain != H4Terrain.WaterDeep)
                        openSea = false;
                if (openSea) deepSeaPool.Add((x, y));
            }
            double gMult = Math.Clamp(opts.GuardMultiplier, 0.25, 5.0);
            for (int tries = 0; tries < 250 && pirateSpots.Count < targetPirates && deepSeaPool.Count > 0; tries++)
            {
                var cand = deepSeaPool[rng.Next(deepSeaPool.Count)];
                if (pirateSpots.Any(p => (p.X - cand.X) * (p.X - cand.X) + (p.Y - cand.Y) * (p.Y - cand.Y) < 400)) continue;
                if (waterPlaced.Any(w => (w.X - cand.X) * (w.X - cand.X) + (w.Y - cand.Y) * (w.Y - cand.Y) < 16)) continue;
                int pirateVal = (int)Math.Round(rng.Next(4500, 14000) * gMult);
                // Guarantee a balanced mix of authentic Pirate Ships AND wild swimming Sea Monsters / Mermaids!
                var seaEncounter = (pirateSpots.Count % 2 == 0)
                    ? H4ObjectCatalog.CreateSeaCreature(_db, rng, cand.X, cand.Y, pirateVal, wandering: opts.WanderingArmies)
                    : H4ObjectCatalog.CreatePirateShip(_db, rng, cand.X, cand.Y, pirateVal, wandering: opts.WanderingArmies);
                map.Objects.Add(seaEncounter);
                pirateSpots.Add(cand);
                waterPlaced.Add(cand);
            }
        }

        // Carve TRUE map-spanning rivers from Mountain Peaks -> across valleys -> into Lakes or Oceans!
        // Rivers NEVER abort on dry land; they curve around towns and act as real strategic barriers with bridges & Water Wheels!
        var riverSourcePeaks = new List<(int X, int Y)>();
        if (tpl.Geography == GeographyMode.HighlandLake)
        {
            int lcx = size / 2, lcy = size / 2;
            int rimOff = (int)Math.Round(size * 0.125);
            (int X, int Y, int TX, int TY)[] outflows =
            [
                (lcx, lcy - rimOff, lcx, 6),
                (lcx, lcy + rimOff, lcx, size - 7),
                (lcx - rimOff, lcy, 6, lcy),
                (lcx + rimOff, lcy, size - 7, lcy)
            ];
            foreach (var (sx, sy, tx, ty) in outflows)
                CarveDownhillRiver(layer, geom, tileHeight, occupied, (sx, sy), (tx, ty), townCentersForElevation, rng);
        }
        else
        {
            // Measure exact tile area of every connected lake/sea so BIG rivers ONLY empty into LARGE lakes or oceans (never tiny puddles!)
            var waterCompSize = new int[size, size];
            var wSeen = new bool[size, size];
            int maxWaterBodySize = 0;
            foreach (var (wx, wy) in geom.EnumerateAllCells())
            {
                if (!isWater[wx, wy] || wSeen[wx, wy]) continue;
                var comp = new List<(int X, int Y)>();
                var wq = new Queue<(int X, int Y)>();
                wSeen[wx, wy] = true;
                wq.Enqueue((wx, wy));
                while (wq.Count > 0)
                {
                    var cur = wq.Dequeue();
                    comp.Add(cur);
                    foreach (var (dx, dy) in H4GridGeometry.Dirs4)
                    {
                        int nx = cur.X + dx, ny = cur.Y + dy;
                        if (geom.IsInside(nx, ny) && isWater[nx, ny] && !wSeen[nx, ny])
                        {
                            wSeen[nx, ny] = true;
                            wq.Enqueue((nx, ny));
                        }
                    }
                }
                foreach (var c in comp) waterCompSize[c.X, c.Y] = comp.Count;
                if (comp.Count > maxWaterBodySize) maxWaterBodySize = comp.Count;
            }

            int minRiverMouthLake = Math.Min(maxWaterBodySize, size >= 228 ? 220 : size >= 152 ? 140 : 75);
            var waterTargets = new List<(int X, int Y)>();
            for (int sy = 4; sy < size - 4; sy += 4)
            for (int sx = 4; sx < size - 4; sx += 4)
            {
                if (!geom.IsInside(sx, sy)) continue;
                var wt = geom.GetTile(layer, sx, sy).Terrain;
                if (wt is (H4Terrain.WaterDeep or H4Terrain.WaterShallow) && waterCompSize[sx, sy] >= minRiverMouthLake)
                    waterTargets.Add((sx, sy));
            }

            if (waterTargets.Count > 0 && peakCenters.Count > 0)
            {
                int riverCount = size >= 228 ? 3 : 2;
                foreach (var peak in peakCenters.Take(Math.Min(riverCount, peakCenters.Count)))
                {
                    if (!geom.IsInside(peak.X, peak.Y) || isWater[peak.X, peak.Y]) continue;
                    // Pick a FAR large lake/sea mouth (crossing the map if needed!) so big rivers always feed big bodies of water!
                    var farTargets = waterTargets
                        .OrderByDescending(w => (w.X - peak.X) * (w.X - peak.X) + (w.Y - peak.Y) * (w.Y - peak.Y))
                        .Take(Math.Max(1, waterTargets.Count / 3))
                        .ToList();
                    var targetMouth = farTargets[rng.Next(farTargets.Count)];
                    CarveDownhillRiver(layer, geom, tileHeight, occupied, peak, targetMouth, townCentersForElevation, rng, waterCompSize, minRiverMouthLake);
                    riverSourcePeaks.Add(peak);
                }
            }
        }

        // Apply visible biome-aware micro-relief AFTER rivers (skipping WaterRiver & towns!) then re-flatten water shores!
        H4AutoTiler.ApplyBiomeMicroRelief(layer, geom, tileHeight, isWater, townCentersForElevation, opts.Seed + 911);
        H4AutoTiler.FlattenWaterVertices(layer, geom, isWater, waterElevLevel, tileHeight);

        // Place Water Wheels strictly along pure RIVERS (full 2x2 dry body on riverbank, wheel dipping into river edge!)
        if (IsLandmarkEnabled(opts.EnabledBuildings, "Water Wheel"))
        {
        var riverBanks = new List<(int X, int Y, bool FaceRight)>();
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (!geom.IsInsideWithMargin(x, y, 7)) continue;
            // Verify full 2x2 building body [x..x+1] x [y..y+1] is dry, unblocked land!
            // (Note: CarveDownhillRiver marks occupied within radius 2 of rivers, so do NOT reject on occupied here!)
            bool bodyDry = true;
            for (int by = 0; by <= 1 && bodyDry; by++)
            for (int bx = 0; bx <= 1 && bodyDry; bx++)
            {
                int cxw = x + bx, cyw = y + by;
                if (!geom.IsInside(cxw, cyw) || isWater[cxw, cyw] || blocked[cxw, cyw])
                    bodyDry = false;
                else if (geom.GetTile(layer, cxw, cyw).Terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep)
                    bodyDry = false;
            }
            if (!bodyDry) continue;

            // Reject any spot near a lake or sea (WaterShallow / WaterDeep within radius 4)
            bool nearLake = false;
            for (int ly = -4; ly <= 5 && !nearLake; ly++)
            for (int lx = -4; lx <= 5 && !nearLake; lx++)
            {
                int nx = x + lx, ny = y + ly;
                if (!geom.IsInside(nx, ny)) continue;
                var nt = geom.GetTile(layer, nx, ny).Terrain;
                if (nt is H4Terrain.WaterShallow or H4Terrain.WaterDeep)
                    nearLake = true;
            }
            if (nearLake) continue;

            // In HoMM4 isometric view (2x2 body [x..x+1] x [y..y+1]):
            // - "Water Wheel R" dips into the river along its +X edge (x+2, y..y+1)
            // - "Water Wheel"   dips into the river along its +Y edge (x..x+1, y+2)
            bool riverPlusX = (geom.IsInside(x + 2, y) && geom.GetTile(layer, x + 2, y).Terrain == H4Terrain.WaterRiver)
                           || (geom.IsInside(x + 2, y + 1) && geom.GetTile(layer, x + 2, y + 1).Terrain == H4Terrain.WaterRiver);
            bool riverPlusY = (geom.IsInside(x, y + 2) && geom.GetTile(layer, x, y + 2).Terrain == H4Terrain.WaterRiver)
                           || (geom.IsInside(x + 1, y + 2) && geom.GetTile(layer, x + 1, y + 2).Terrain == H4Terrain.WaterRiver);
            if (!riverPlusX && !riverPlusY) continue;

            if (!townCentersForElevation.Any(tc => (tc.X - x) * (tc.X - x) + (tc.Y - y) * (tc.Y - y) < 100))
                riverBanks.Add((x, y, riverPlusX));
        }
        var waterWheels = new List<(int X, int Y)>();
        int targetWheels = size >= 228 ? 4 : 2;
        for (int wi = 0; wi < 120 && waterWheels.Count < targetWheels && riverBanks.Count > 0; wi++)
        {
            var cand = riverBanks[rng.Next(riverBanks.Count)];
            if (waterWheels.Any(w => (w.X - cand.X) * (w.X - cand.X) + (w.Y - cand.Y) * (w.Y - cand.Y) < 400)) continue;
            if (blocked[cand.X, cand.Y] || blocked[cand.X + 1, cand.Y] || blocked[cand.X, cand.Y + 1] || blocked[cand.X + 1, cand.Y + 1]) continue;
            map.Objects.Add(H4ObjectCatalog.CreateWaterWheel(cand.X, cand.Y, cand.FaceRight));
            MarkRect(blocked, size, cand.X, cand.Y, cand.X + 1, cand.Y + 1);
            MarkRect(occupied, size, cand.X - 1, cand.Y - 1, cand.X + 2, cand.Y + 2);
            waterWheels.Add((cand.X, cand.Y));
        }
        }

        // Scenic shoreline & lush riverbank decorations:
        // 1) Steam Geysers wherever Volcanic/Lava terrain meets Water/River!
        // 2) Reeds/Cattails, Flowers, Shrubs, Moss, Logs, Ducks/Frogs along EVERY riverbank!
        // 3) Calm-water Lily Pads inside wider river stretches!
        if (opts.DecorDensity > 0.05)
        {
            double bankDensity = Math.Clamp(opts.DecorDensity, 0.2, 2.0);
            var shoreFxSpots = new List<(int X, int Y)>();
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                if (!geom.IsInsideWithMargin(x, y, 6) || isWater[x, y] || blocked[x, y]) continue;
                var t = geom.GetTile(layer, x, y).Terrain;

                // Calm-water Lily Pads inside wider (2-3 tile) river stretches (never blocking narrow 1-tile streams!)
                if (t == H4Terrain.WaterRiver)
                {
                    if (rng.NextDouble() < 0.09 * bankDensity &&
                        !shoreFxSpots.Any(s => (s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y) < 16))
                    {
                        int rNb = 0;
                        foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                            if (geom.IsInside(x + dx, y + dy) && geom.GetTile(layer, x + dx, y + dy).Terrain == H4Terrain.WaterRiver)
                                rNb++;
                        if (rNb >= 5)
                        {
                            map.Objects.Add(H4BiomeRegistry.InstantiateDecor(BiomeDecorKind.LilyPads, rng, x, y));
                            shoreFxSpots.Add((x, y));
                        }
                    }
                    continue;
                }
                if (t is H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;

                bool touchesRiver = H4GridGeometry.Dirs4.Any(d =>
                    geom.IsInside(x + d.Dx, y + d.Dy) &&
                    geom.GetTile(layer, x + d.Dx, y + d.Dy).Terrain == H4Terrain.WaterRiver);
                bool touchesLake = !touchesRiver && H4GridGeometry.Dirs4.Any(d =>
                    geom.IsInside(x + d.Dx, y + d.Dy) &&
                    geom.GetTile(layer, x + d.Dx, y + d.Dy).Terrain is H4Terrain.WaterShallow or H4Terrain.WaterDeep);
                if (!touchesRiver && !touchesLake) continue;
                if (townCentersForElevation.Any(tc => (tc.X - x) * (tc.X - x) + (tc.Y - y) * (tc.Y - y) < 81)) continue;

                int minSpacing2 = touchesRiver ? 6 : 18; // denser reeds/flora along rivers!
                if (shoreFxSpots.Any(s => (s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y) < minSpacing2)) continue;

                double chance = (touchesRiver ? 0.42 : 0.20) * bankDensity;
                if (rng.NextDouble() >= chance) continue;

                BiomeDecorKind bankKind;
                if (t is H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.ScorchedEarth)
                {
                    bankKind = rng.NextDouble() < 0.60 ? BiomeDecorKind.Geysers : BiomeDecorKind.LavaRocks;
                }
                else if (t is H4Terrain.Snow or H4Terrain.Ice)
                {
                    bankKind = rng.NextDouble() < 0.60 ? BiomeDecorKind.SnowShrubs : BiomeDecorKind.SnowRocks;
                }
                else if (t is H4Terrain.SandDesert or H4Terrain.SandBeach)
                {
                    double r = rng.NextDouble();
                    bankKind = r < 0.40 ? BiomeDecorKind.SwampReeds : r < 0.72 ? BiomeDecorKind.Cacti : BiomeDecorKind.SandRocks;
                }
                else if (t is H4Terrain.SwampDeep or H4Terrain.SwampShallow or H4Terrain.DirtMossy)
                {
                    double r = rng.NextDouble();
                    bankKind = r < 0.60 ? BiomeDecorKind.SwampReeds : r < 0.85 ? BiomeDecorKind.Moss : BiomeDecorKind.AnimalsSwamp;
                }
                else
                {
                    // Lush Grass / Meadow / Dirt / Rough riverbanks: reeds, flowers, shrubs, moss, logs, ducks & frogs!
                    double r = rng.NextDouble();
                    bankKind = r < 0.48 ? BiomeDecorKind.SwampReeds
                             : r < 0.68 ? BiomeDecorKind.Flowers
                             : r < 0.82 ? BiomeDecorKind.GrassShrubs
                             : r < 0.92 ? (rng.NextDouble() < 0.5 ? BiomeDecorKind.Logs : BiomeDecorKind.Moss)
                             : BiomeDecorKind.AnimalsSwamp;
                }

                map.Objects.Add(H4BiomeRegistry.InstantiateDecor(bankKind, rng, x, y, z: 0, terrain: t));
                occupied[x, y] = true;
                shoreFxSpots.Add((x, y));
            }
        }

        // Populate high hill peaks & river headwaters with DENSE LAYERED MOUNTAIN RANGES (overlapping 199 verified mountain textures!)
        bool NearRiverTile(int rx, int ry, int rad)
        {
            for (int dy = -rad; dy <= rad; dy++)
            for (int dx = -rad; dx <= rad; dx++)
            {
                int nx = rx + dx, ny = ry + dy;
                if (geom.IsInside(nx, ny) && geom.GetTile(layer, nx, ny).Terrain == H4Terrain.WaterRiver)
                    return true;
            }
            return false;
        }

        double mtnDensity = Math.Clamp(opts.MountainDensity, 0.0, 5.0);
        if (mtnDensity > 0.01)
        {
            // 1) Dramatic cliff-backed Waterfall headwaters: place a rocky mountain cliff immediately behind
            //    the source, the Waterfall on its front face, and let the river emerge from the waterfall's base!
            foreach (var src in riverSourcePeaks)
            {
                var srcBiome = zoneBiomes[zoneGrid[src.X, src.Y]];
                var mPool = srcBiome.MountainPools[rng.Next(srcBiome.MountainPools.Length)];

                // In HoMM 4's isometric camera (+X down-right, +Y down-left), a Waterfall sprite ALWAYS cascades
                // downward from screen-UP (-X, -Y)! So the solid cliff peak MUST ALWAYS sit behind its upper-back
                // at (-1,-1), (-2,-2), (-2,-1), (-1,-2) so the waterfall visually pours OUT of the mountain rock
                // instead of floating in thin air!
                (int X, int Y)[] cliffBack =
                [
                    (src.X - 2, src.Y - 2),
                    (src.X - 2, src.Y - 1),
                    (src.X - 1, src.Y - 2),
                    (src.X - 1, src.Y - 1)
                ];
                foreach (var (cxm, cym) in cliffBack)
                {
                    if (!geom.IsInsideWithMargin(cxm, cym, 5) || isWater[cxm, cym]) continue;
                    var ct = geom.GetTile(layer, cxm, cym);
                    if (ct.Terrain == H4Terrain.WaterRiver)
                        ct.Terrain = srcBiome.PrimaryTerrain; // convert upstream tail into solid cliff ground
                    map.Objects.Add(H4BiomeRegistry.InstantiateDecor(mPool, rng, cxm, cym));
                    MarkRect(blocked, size, cxm, cym, cxm + 1, cym + 1);
                    MarkRect(occupied, size, cxm - 1, cym - 1, cxm + 2, cym + 2);
                }

                // Place the Waterfall right at the front cliff face where the river emerges!
                map.Objects.Add(H4ObjectCatalog.CreateWaterfall(rng, src.X, src.Y));

                // Outer framing mountain ring around the headwaters (keeping 3-tile clearance from downstream river!)
                for (int dy = -5; dy <= 5; dy++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    int d2 = dx * dx + dy * dy;
                    if (d2 <= 4 || d2 > 25) continue;
                    int mx = src.X + dx, my = src.Y + dy;
                    if (!geom.IsInsideWithMargin(mx, my, 6) || isWater[mx, my]) continue;
                    if (NearRiverTile(mx, my, 3)) continue;
                    var t = geom.GetTile(layer, mx, my).Terrain;
                    if (t is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;
                    if (townCentersForElevation.Any(tc => (tc.X - mx) * (tc.X - mx) + (tc.Y - my) * (tc.Y - my) < 100)) continue;
                    if (rng.NextDouble() < 0.55)
                    {
                        var outerPool = srcBiome.MountainPools[rng.Next(srcBiome.MountainPools.Length)];
                        map.Objects.Add(H4BiomeRegistry.InstantiateDecor(outerPool, rng, mx, my));
                        MarkRect(blocked, size, mx, my, mx + 1, my + 1);
                        MarkRect(occupied, size, mx - 1, my - 1, mx + 2, my + 2);
                    }
                }
            }

            // 2) Continuous layered alpine mountain ridges across all high hills (height >= 43)
            double hillChance = Math.Clamp(0.46 * mtnDensity, 0.08, 0.88);
            for (int y = 7; y < size - 7; y += 2)
            for (int x = 7; x < size - 7; x += 2)
            {
                int jx = x + rng.Next(-1, 2);
                int jy = y + rng.Next(-1, 2);
                if (!geom.IsInsideWithMargin(jx, jy, 7) || tileHeight[jx, jy] < 43.0) continue;
                if (NearRiverTile(jx, jy, 3)) continue;
                var terrain = geom.GetTile(layer, jx, jy).Terrain;
                if (terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;
                if (townCentersForElevation.Any(tc => (tc.X - jx) * (tc.X - jx) + (tc.Y - jy) * (tc.Y - jy) < 121)) continue;
                // On HighlandLake, keep 4 wide diagonal passes (NE/NW/SE/SW) + a clean 4-tile beach collar open
                // so players can ALWAYS climb up to the central Highland Lake and board its boats/shipyard!
                if (tpl.Geography == GeographyMode.HighlandLake)
                {
                    double hdx = jx - size * 0.5, hdy = jy - size * 0.5;
                    double hDist = Math.Sqrt(hdx * hdx + hdy * hdy);
                    double hLakeR = size * 0.115;
                    bool onBeachCollar = hDist <= hLakeR + 5.5;
                    bool onDiagonalPass = Math.Abs(Math.Abs(hdx) - Math.Abs(hdy)) <= 4.5;
                    if (onBeachCollar || onDiagonalPass) continue;
                }
                if (rng.NextDouble() >= hillChance) continue;

                // Layer 1..2 overlapping varied mountain pieces from the biome's full 25..32-piece mountain palette!
                var mBiome = zoneBiomes[zoneGrid[jx, jy]];
                var mPool1 = mBiome.MountainPools[rng.Next(mBiome.MountainPools.Length)];
                map.Objects.Add(H4BiomeRegistry.InstantiateDecor(mPool1, rng, jx, jy));
                MarkRect(blocked, size, jx, jy, jx + 1, jy + 1);
                MarkRect(occupied, size, jx - 1, jy - 1, jx + 2, jy + 2);

                if (tileHeight[jx, jy] >= 52.0 && rng.NextDouble() < 0.60)
                {
                    int ox = jx + rng.Next(-1, 2), oy = jy + rng.Next(-1, 2);
                    if (geom.IsInsideWithMargin(ox, oy, 7) && !NearRiverTile(ox, oy, 3) &&
                        geom.GetTile(layer, ox, oy).Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep))
                    {
                        var mPool2 = mBiome.MountainPools[rng.Next(mBiome.MountainPools.Length)];
                        map.Objects.Add(H4BiomeRegistry.InstantiateDecor(mPool2, rng, ox, oy));
                        MarkRect(blocked, size, ox, oy, ox + 1, oy + 1);
                        MarkRect(occupied, size, ox - 1, oy - 1, ox + 2, oy + 2);
                    }
                }
            }

            // 3) Mountain Labyrinth Biome: carve dramatic internal winding canyon walls inside any Mountain Labyrinth zone!
            foreach (var z in tpl.Zones)
            {
                var zb = zoneBiomes[z.Id];
                if (!zb.IsMountainLabyrinth) continue;
                var zc = zoneCenters[z.Id];
                int labSeed = opts.Seed * 313 + z.Id * 97;
                for (int y = 8; y < size - 8; y += 2)
                for (int x = 8; x < size - 8; x += 2)
                {
                    if (!geom.IsInside(x, y)) continue;
                    if (zoneGrid[x, y] != z.Id || isBorder[x, y] || isWater[x, y] || occupied[x, y]) continue;
                    if (NearRiverTile(x, y, 3)) continue;
                    if ((x - zc.X) * (x - zc.X) + (y - zc.Y) * (y - zc.Y) < 169) continue; // keep town area open
                    var t = geom.GetTile(layer, x, y).Terrain;
                    if (t is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;
                    // Smooth ridged noise forms winding alpine canyons with wide passable corridors between mountain ridges!
                    double ridge = Math.Abs(Fbm2D(x * 0.09, y * 0.09, labSeed) - 0.50);
                    if (ridge < 0.065)
                    {
                        var mp = zb.MountainPools[rng.Next(zb.MountainPools.Length)];
                        map.Objects.Add(H4BiomeRegistry.InstantiateDecor(mp, rng, x, y));
                        MarkRect(blocked, size, x, y, x + 1, y + 1);
                        MarkRect(occupied, size, x - 1, y - 1, x + 2, y + 2);
                    }
                }
            }
        }

        // 5. Place ALL Towns & Mines FIRST, recording their exact entrance gates and blocking their bodies for A*!
        var townGates = new Dictionary<int, (int X, int Y)>();
        var zoneMineEntrances = tpl.Zones.ToDictionary(z => z.Id, _ => new List<(int X, int Y, bool Guarded, int MinG, int MaxG)>());

        int neutralTownsBudget = opts.NeutralTownsOverride; // -1 = use template default; >= 0 = exact target count!
        int neutralTownsPlaced = 0;
        bool mirrorNeutralTowns = balance.EnforceBalance && balance.MirrorNeutralTowns;
        int mirroredStartExtraNeutrals = mirrorNeutralTowns
            ? tpl.Zones.Where(z => z.Type == ZoneType.PlayerStart).Select(z => z.NeutralTowns).DefaultIfEmpty(0).Max()
            : -1;

        foreach (var z in tpl.Zones)
        {
            var (cx, cy) = zoneCenters[z.Id];
            bool isStartTown = z.Type == ZoneType.PlayerStart && z.OwnerPlayerIndex.HasValue;
            bool allowNeutralHere = neutralTownsBudget < 0
                ? z.NeutralTowns > 0
                : neutralTownsPlaced < neutralTownsBudget;
            bool hasTown = isStartTown || allowNeutralHere;
            if (hasTown)
            {
                if (!isStartTown) neutralTownsPlaced++;
                H4PlayerColor owner = (z.Type == ZoneType.PlayerStart && z.OwnerPlayerIndex is int pIdx)
                    ? (H4PlayerColor)pIdx
                    : H4PlayerColor.Neutral;

                bool faceRight = rng.NextDouble() < 0.5;
                string orientStr = faceRight ? "right" : "left";

                if (opts.BiomeMatchedTowns)
                {
                    var nativeTown = PickBiomeNativeTown(zoneTerrains[z.Id], rng);
                    map.Objects.Add(new H4TownObject
                    {
                        X = cx, Y = cy, Z = 0,
                        DefName = faceRight ? nativeTown.DefRight : nativeTown.DefLeft,
                        Alignment = nativeTown.Alignment,
                        Orientation = orientStr,
                        Owner = owner
                    });
                    if (z.Type == ZoneType.PlayerStart && z.OwnerPlayerIndex is int pi && pi >= 0 && pi < map.Players.Count)
                    {
                        map.Players[pi].CustomAlignments = true;
                        map.Players[pi].Alignments = nativeTown.Mask;
                    }
                }
                else
                {
                    // Use Random Town linked to player (so players can freely choose ANY faction in the lobby!)
                    map.Objects.Add(new H4RandomTownObject
                    {
                        X = cx, Y = cy, Z = 0,
                        DefName = faceRight ? "castle.Random Town R" : "castle.Random Town",
                        Orientation = orientStr,
                        Owner = owner,
                        LinkedPlayer = owner != H4PlayerColor.Neutral ? owner : null
                    });
                }

                // Exact 6x6 castle footprint: anchor (cx, cy) is top corner; body spans [cx..cx+5] x [cy..cy+5].
                MarkRect(blocked, size, cx - 1, cy - 1, cx + 6, cy + 6);
                MarkRect(occupied, size, cx - 2, cy - 2, cx + 7, cy + 7);

                H4Road townRoadType = tpl.Connections.Any(c => !c.IsPortal && c.HasRoad && (c.FromZoneId == z.Id || c.ToZoneId == z.Id))
                    ? H4Road.Cobble
                    : H4Road.Dirt;

                if (faceRight)
                {
                    // Right-facing Fort R gate on +X wall: (cx+5..cx+6, cy+2..cy+3), exit (cx+7, cy+2)
                    int gateY0 = Math.Min(size - 6, cy + 2), gateY1 = Math.Min(size - 5, cy + 3);
                    int gateX0 = Math.Min(size - 6, cx + 5), gateX1 = Math.Min(size - 6, cx + 6);
                    int exitX  = Math.Min(size - 6, cx + 7);
                    for (int gy = gateY0; gy <= gateY1; gy++)
                    for (int dx = gateX0; dx <= gateX1; dx++)
                    {
                        if (!geom.IsInside(dx, gy)) continue;
                        if (dx >= cx + 6) blocked[dx, gy] = false;
                        geom.GetTile(layer, dx, gy).Road = townRoadType;
                        roadMask[dx, gy] = true;
                    }
                    if (geom.IsInside(exitX, gateY0))
                    {
                        blocked[exitX, gateY0] = false;
                        geom.GetTile(layer, exitX, gateY0).Road = townRoadType;
                        roadMask[exitX, gateY0] = true;
                    }
                    townGates[z.Id] = (exitX, gateY0);
                }
                else
                {
                    // Left-facing Fort gate on +Y wall: (cx+2..cx+3, cy+5..cy+6), exit (cx+2, cy+7)
                    int gateX0 = Math.Min(size - 6, cx + 2), gateX1 = Math.Min(size - 5, cx + 3);
                    int gateY0 = Math.Min(size - 6, cy + 5), gateY1 = Math.Min(size - 6, cy + 6);
                    int exitY  = Math.Min(size - 6, cy + 7);
                    for (int gx = gateX0; gx <= gateX1; gx++)
                    for (int dy = gateY0; dy <= gateY1; dy++)
                    {
                        if (!geom.IsInside(gx, dy)) continue;
                        if (dy >= cy + 6) blocked[gx, dy] = false;
                        geom.GetTile(layer, gx, dy).Road = townRoadType;
                        roadMask[gx, dy] = true;
                    }
                    if (geom.IsInside(gateX0, exitY))
                    {
                        blocked[gateX0, exitY] = false;
                        geom.GetTile(layer, gateX0, exitY).Road = townRoadType;
                        roadMask[gateX0, exitY] = true;
                    }
                    townGates[z.Id] = (gateX0, exitY);
                }

                // Spawn a Starting Hero with starting troops right outside EVERY PlayerStart town gate (both Left & Right towns)!
                if (z.Type == ZoneType.PlayerStart && z.OwnerPlayerIndex is int hIdx)
                {
                    var (hx, hy) = townGates[z.Id];
                    if (geom.IsInside(hx, hy))
                    {
                        map.Objects.Add(new H4ArmyObject
                        {
                            X = hx, Y = hy, Z = 0,
                            Owner = (H4PlayerColor)hIdx,
                            HasHero = true,
                            HeroClass = 0xFF, // 0xFF = Random class matching player's chosen faction (verified from 24 official maps!)
                            HeroLevel = 1,
                            GiveStartingTroops = true
                        });
                        occupied[hx, hy] = true;
                    }
                }
            }
            else
            {
                townGates[z.Id] = (cx, cy);
            }

            // Place coastal Shipyard + Lighthouse on ocean/island maps (inland lakes get smart Boat vs Shipyard below!)
            if (isOceanMap)
            {
                if (TryFindCoastalShipyardSpot(geom, layer, zoneGrid, isWater, blocked, z.Id, cx, cy, out var shipPos, out var landEntry, out bool shipFaceRight, strictShipyardFootprint: true))
                {
                    map.Objects.Add(new H4ShipyardObject
                    {
                        X = shipPos.X, Y = shipPos.Y, Z = 0,
                        FaceRight = shipFaceRight,
                        Owner = z.Type == ZoneType.PlayerStart && z.OwnerPlayerIndex is int spIdx ? (H4PlayerColor)spIdx : H4PlayerColor.Neutral
                    });
                    // Clear any pre-placed shoreline rocks/reeds inside the Shipyard footprint + 1-tile halo!
                    map.Objects.RemoveAll(o => o.Z == 0 && o is H4AlignedObject ao && ao.TypeName == "decorative"
                        && ao.X >= shipPos.X - 1 && ao.X <= shipPos.X + 3 && ao.Y >= shipPos.Y - 1 && ao.Y <= shipPos.Y + 3);
                    if (shipFaceRight)
                    {
                        MarkRect(blocked, size, shipPos.X, shipPos.Y, shipPos.X + 2, shipPos.Y + 2);
                    }
                    else
                    {
                        MarkRect(blocked, size, shipPos.X, shipPos.Y, shipPos.X + 2, shipPos.Y + 1);
                        blocked[shipPos.X + 1, shipPos.Y + 2] = true;
                    }
                    MarkRect(occupied, size, shipPos.X - 1, shipPos.Y - 1, shipPos.X + 3, shipPos.Y + 3);
                    blocked[landEntry.X, landEntry.Y] = false;
                    zoneMineEntrances[z.Id].Add((landEntry.X, landEntry.Y, false, 0, 0));

                    // Place a coastal Lighthouse nearby for +sea movement (respecting Building Selector!)
                    // Pass blocked (NOT occupied, since coastal shore halo sets occupied!) + keep >= 4 tiles clear of the Shipyard.
                    if (IsLandmarkEnabled(opts.EnabledBuildings, "Lighthouses") &&
                        TryFindCoastalShipyardSpot(geom, layer, zoneGrid, isWater, blocked, z.Id, shipPos.X + 12, shipPos.Y + 12, out var lhPos, out _, out _, strictShipyardFootprint: false,
                            extraReject: (cxL, cyL) => (cxL - shipPos.X) * (cxL - shipPos.X) + (cyL - shipPos.Y) * (cyL - shipPos.Y) < 25))
                    {
                        // Clear any pre-placed shoreline rocks/reeds/shrubs overlapping the Lighthouse 2x2 body + 1-tile halo!
                        map.Objects.RemoveAll(o => o.Z == 0 && o is H4AlignedObject ao && ao.TypeName == "decorative"
                            && ao.X >= lhPos.X - 1 && ao.X <= lhPos.X + 2 && ao.Y >= lhPos.Y - 1 && ao.Y <= lhPos.Y + 2);
                        map.Objects.Add(new H4LighthouseObject { X = lhPos.X, Y = lhPos.Y, Z = 0, Owner = H4PlayerColor.Neutral });
                        MarkRect(blocked, size, lhPos.X, lhPos.Y, lhPos.X + 1, lhPos.Y + 1);
                        MarkRect(occupied, size, lhPos.X - 1, lhPos.Y - 1, lhPos.X + 2, lhPos.Y + 2);
                    }
                }
            }

            var sg = opts.Starters ?? new StarterGuarantees();

            // Place starter Sawmill & Ore Pit (respecting both StarterGuarantees & Building Selector!)
            if (z.Type == ZoneType.PlayerStart && sg.WoodAndOreMines && z.GuaranteedWoodAndOre)
            {
                if (IsMineEnabled(opts.EnabledBuildings, H4ObjectCatalog.Sawmill) && TryFindSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 7, 14, rng, out var sw))
                {
                    PlaceMine(map, blocked, occupied, size, H4ObjectCatalog.Sawmill, sw.X, sw.Y, out var gate);
                    zoneMineEntrances[z.Id].Add((gate.X, gate.Y, true, 1500, 2300));
                }
                if (IsMineEnabled(opts.EnabledBuildings, H4ObjectCatalog.OrePit) && TryFindSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 7, 14, rng, out var op))
                {
                    PlaceMine(map, blocked, occupied, size, H4ObjectCatalog.OrePit, op.X, op.Y, out var gate);
                    zoneMineEntrances[z.Id].Add((gate.X, gate.Y, true, 1500, 2300));
                }
            }

            // Place distinct Rare Mines (filtered by Building Selector!)
            int rareTarget = z.Type == ZoneType.PlayerStart
                ? (sg.RareMines ? Math.Max(1, z.RareMines) : 0)
                : z.RareMines;
            var rarePool = H4ObjectCatalog.RareMines.Where(m => IsMineEnabled(opts.EnabledBuildings, m)).OrderBy(_ => rng.Next()).ToList();
            for (int m = 0; m < Math.Min(rareTarget, rarePool.Count); m++)
            {
                if (TryFindSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 10, size / 3, rng, out var mp))
                {
                    PlaceMine(map, blocked, occupied, size, rarePool[m], mp.X, mp.Y, out var gate);
                    zoneMineEntrances[z.Id].Add((gate.X, gate.Y, true, z.MinGuardValue, z.MaxGuardValue));
                }
            }

            // Place Gold Mines (filtered by Building Selector!)
            int goldTarget = z.Type == ZoneType.PlayerStart
                ? (sg.GoldMine ? Math.Max(1, z.GoldMines) : 0)
                : z.GoldMines;
            if (IsMineEnabled(opts.EnabledBuildings, H4ObjectCatalog.GoldMine))
            {
                for (int g = 0; g < goldTarget; g++)
                {
                    if (TryFindSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 9, size / 3, rng, out var gp))
                    {
                        PlaceMine(map, blocked, occupied, size, H4ObjectCatalog.GoldMine, gp.X, gp.Y, out var gate);
                        zoneMineEntrances[z.Id].Add((gate.X, gate.Y, true, Math.Max(z.MinGuardValue, (int)(z.MaxGuardValue * 0.8)), z.MaxGuardValue));
                    }
                }
            }

            // Per-zone extra neutral towns inside PlayerStart zones (e.g. Asymmetric template or MirrorNeutralTowns!)
            if (z.Type == ZoneType.PlayerStart && neutralTownsBudget < 0)
            {
                int startExtraNeutrals = mirrorNeutralTowns ? mirroredStartExtraNeutrals : z.NeutralTowns;
                for (int en = 0; en < startExtraNeutrals; en++)
                {
                    if (TryFindZoneCellSpot(geom, zoneCells[z.Id], occupied, blocked, roadMask, isBorder, cx, cy, 15, 6, 6, pad: 2, rng, out var ntPos))
                    {
                        bool faceRight = rng.NextDouble() < 0.5;
                        if (opts.BiomeMatchedTowns)
                        {
                            var nativeTown = PickBiomeNativeTown(zoneTerrains[z.Id], rng);
                            map.Objects.Add(new H4TownObject
                            {
                                X = ntPos.X, Y = ntPos.Y, Z = 0,
                                DefName = faceRight ? nativeTown.DefRight : nativeTown.DefLeft,
                                Alignment = nativeTown.Alignment,
                                Orientation = faceRight ? "right" : "left",
                                Owner = H4PlayerColor.Neutral
                            });
                        }
                        else
                        {
                            map.Objects.Add(new H4RandomTownObject
                            {
                                X = ntPos.X, Y = ntPos.Y, Z = 0,
                                DefName = faceRight ? "castle.Random Town R" : "castle.Random Town",
                                Orientation = faceRight ? "right" : "left",
                                Owner = H4PlayerColor.Neutral
                            });
                        }
                        MarkRect(blocked, size, ntPos.X - 1, ntPos.Y - 1, ntPos.X + 6, ntPos.Y + 6);
                        MarkRect(occupied, size, ntPos.X - 2, ntPos.Y - 2, ntPos.X + 7, ntPos.Y + 7);
                        int ntGateX = faceRight ? Math.Min(size - 6, ntPos.X + 7) : Math.Min(size - 6, ntPos.X + 2);
                        int ntGateY = faceRight ? Math.Min(size - 6, ntPos.Y + 2) : Math.Min(size - 6, ntPos.Y + 7);
                        if (faceRight)
                        {
                            for (int gy = ntPos.Y + 2; gy <= ntPos.Y + 3; gy++)
                            for (int gx = ntPos.X + 6; gx <= ntPos.X + 7; gx++)
                                if (geom.IsInside(gx, gy)) { blocked[gx, gy] = false; geom.GetTile(layer, gx, gy).Road = H4Road.Dirt; roadMask[gx, gy] = true; }
                        }
                        else
                        {
                            for (int gx = ntPos.X + 2; gx <= ntPos.X + 3; gx++)
                            for (int gy = ntPos.Y + 6; gy <= ntPos.Y + 7; gy++)
                                if (geom.IsInside(gx, gy)) { blocked[gx, gy] = false; geom.GetTile(layer, gx, gy).Road = H4Road.Dirt; roadMask[gx, gy] = true; }
                        }
                        townCentersForElevation.Add(ntPos);
                        zoneMineEntrances[z.Id].Add((ntGateX, ntGateY, false, 0, 0));
                        neutralTownsPlaced++;
                    }
                }
            }
        }

        // Place any extra user-requested Neutral Towns (when NeutralTownsOverride > non-start zone count!)
        if (neutralTownsBudget > neutralTownsPlaced)
        {
            int extraNeeded = neutralTownsBudget - neutralTownsPlaced;
            var nonStartZones = tpl.Zones.Where(z => z.Type != ZoneType.PlayerStart).ToList();
            var playerStartZones = tpl.Zones.Where(z => z.Type == ZoneType.PlayerStart).ToList();
            var placementPlan = new List<ZoneSpec>();
            if (mirrorNeutralTowns && playerStartZones.Count > 0)
            {
                // Keep neutral town counts strictly mirrored across PlayerStart zones:
                // allocate full equal rounds to PlayerStart zones, and place any odd remainder in central/neutral zones!
                int fullStartRounds = extraNeeded / playerStartZones.Count;
                int remainder = extraNeeded % playerStartZones.Count;
                for (int r = 0; r < remainder && nonStartZones.Count > 0; r++)
                    placementPlan.Add(nonStartZones[r % nonStartZones.Count]);
                for (int r = 0; r < fullStartRounds; r++)
                    placementPlan.AddRange(playerStartZones);
            }
            else
            {
                var zoneOrder = tpl.Zones.OrderBy(z => z.Type == ZoneType.PlayerStart ? 1 : 0).ToList();
                for (int e = 0; e < extraNeeded; e++)
                    placementPlan.Add(zoneOrder[e % zoneOrder.Count]);
            }

            foreach (var tz in placementPlan)
            {
                var tzc = zoneCenters[tz.Id];
                if (TryFindZoneCellSpot(geom, zoneCells[tz.Id], occupied, blocked, roadMask, isBorder, tzc.X, tzc.Y, 15, 6, 6, pad: 2, rng, out var ntPos))
                {
                    bool faceRight = rng.NextDouble() < 0.5;
                    if (opts.BiomeMatchedTowns)
                    {
                        var nativeTown = PickBiomeNativeTown(zoneTerrains[tz.Id], rng);
                        map.Objects.Add(new H4TownObject
                        {
                            X = ntPos.X, Y = ntPos.Y, Z = 0,
                            DefName = faceRight ? nativeTown.DefRight : nativeTown.DefLeft,
                            Alignment = nativeTown.Alignment,
                            Orientation = faceRight ? "right" : "left",
                            Owner = H4PlayerColor.Neutral
                        });
                    }
                    else
                    {
                        map.Objects.Add(new H4RandomTownObject
                        {
                            X = ntPos.X, Y = ntPos.Y, Z = 0,
                            DefName = faceRight ? "castle.Random Town R" : "castle.Random Town",
                            Orientation = faceRight ? "right" : "left",
                            Owner = H4PlayerColor.Neutral
                        });
                    }
                    MarkRect(blocked, size, ntPos.X - 1, ntPos.Y - 1, ntPos.X + 6, ntPos.Y + 6);
                    MarkRect(occupied, size, ntPos.X - 2, ntPos.Y - 2, ntPos.X + 7, ntPos.Y + 7);
                    int ntGateX = faceRight ? Math.Min(size - 6, ntPos.X + 7) : Math.Min(size - 6, ntPos.X + 2);
                    int ntGateY = faceRight ? Math.Min(size - 6, ntPos.Y + 2) : Math.Min(size - 6, ntPos.Y + 7);
                    if (faceRight)
                    {
                        for (int gy = ntPos.Y + 2; gy <= ntPos.Y + 3; gy++)
                        for (int gx = ntPos.X + 6; gx <= ntPos.X + 7; gx++)
                            if (geom.IsInside(gx, gy)) { blocked[gx, gy] = false; geom.GetTile(layer, gx, gy).Road = H4Road.Dirt; roadMask[gx, gy] = true; }
                    }
                    else
                    {
                        for (int gx = ntPos.X + 2; gx <= ntPos.X + 3; gx++)
                        for (int gy = ntPos.Y + 6; gy <= ntPos.Y + 7; gy++)
                            if (geom.IsInside(gx, gy)) { blocked[gx, gy] = false; geom.GetTile(layer, gx, gy).Road = H4Road.Dirt; roadMask[gx, gy] = true; }
                    }
                    townCentersForElevation.Add(ntPos);
                    zoneMineEntrances[tz.Id].Add((ntGateX, ntGateY, false, 0, 0));
                    neutralTownsPlaced++;
                }
            }
        }

        // For ocean/island maps: place 1..3 paired coastal Ferries with exact coastline-matched orientation (Ferry1..4)!
        if (isOceanMap && tpl.Zones.Count >= 2)
        {
            var placedCoastSpots = map.Objects
                .Where(o => o.Z == 0 && o is H4ShipyardObject or H4LighthouseObject)
                .Select(o => (o.X, o.Y))
                .ToList();
            bool TooCloseToCoastStruct(int cxF, int cyF) =>
                placedCoastSpots.Any(cs => (cs.X - cxF) * (cs.X - cxF) + (cs.Y - cyF) * (cs.Y - cyF) < 25);

            int ferryPairs = 0;
            for (int zi = 0; zi + 1 < tpl.Zones.Count && ferryPairs < 3; zi += 2)
            {
                var za = tpl.Zones[zi];
                var zb = tpl.Zones[zi + 1];
                if (!townGates.TryGetValue(za.Id, out var ga) || !townGates.TryGetValue(zb.Id, out var gb)) continue;
                if (TryFindFerrySpot(geom, layer, zoneGrid, isWater, blocked, za.Id, ga.X - 10, ga.Y + 10, out var fa, out int oriA, extraReject: TooCloseToCoastStruct) &&
                    TryFindFerrySpot(geom, layer, zoneGrid, isWater, blocked, zb.Id, gb.X - 10, gb.Y + 10, out var fb, out int oriB, extraReject: TooCloseToCoastStruct))
                {
                    map.Objects.RemoveAll(o => o.Z == 0 && o is H4AlignedObject ao && ao.TypeName == "decorative"
                        && ((Math.Abs(ao.X - fa.X) <= 2 && Math.Abs(ao.Y - fa.Y) <= 2)
                         || (Math.Abs(ao.X - fb.X) <= 2 && Math.Abs(ao.Y - fb.Y) <= 2)));
                    map.Objects.Add(H4ObjectCatalog.CreateFerry(fa.X, fa.Y, oriA));
                    map.Objects.Add(H4ObjectCatalog.CreateFerry(fb.X, fb.Y, oriB));
                    MarkRect(occupied, size, fa.X - 2, fa.Y - 2, fa.X + 2, fa.Y + 2);
                    MarkRect(occupied, size, fb.X - 2, fb.Y - 2, fb.X + 2, fb.Y + 2);
                    placedCoastSpots.Add(fa);
                    placedCoastSpots.Add(fb);
                    ferryPairs++;
                }
            }
        }

        // For inland/highland lakes: large rich lakes get a Shipyard; smaller puddles with a few logs get a ready Boat on shallow water!
        if (!isOceanMap && waterLootPlaced.Count > 0)
            PlaceLakeShipyardsOrBoats(map, layer, geom, isWater, blocked, occupied, waterLootPlaced, z: 0, rng: rng);

        // 6. Route Main Cobble Highways & Frontier Passes between connected zone Town Gates using A* (avoiding ALL structures!)
        int roadsPlaced = 0;
        int guardsPlaced = 0;
        var passCells = new HashSet<(int X, int Y)>();
        var bridgeSpots = new HashSet<(int X, int Y)>();     // 3x3 keepout to prevent parallel bridges & nearby decor
        var bridgeWalkable = new HashSet<(int X, int Y)>();  // EXACT bridge & ramp cells (for road overlays & Pass 5 BFS!)

        bool AreAllies(int zoneIdA, int zoneIdB)
        {
            var za = zoneById[zoneIdA];
            var zb = zoneById[zoneIdB];
            if (za.Type != ZoneType.PlayerStart || zb.Type != ZoneType.PlayerStart) return true; // non-enemy connection
            if (!za.OwnerPlayerIndex.HasValue || !zb.OwnerPlayerIndex.HasValue) return false;
            int bitA = 1 << za.OwnerPlayerIndex.Value;
            int bitB = 1 << zb.OwnerPlayerIndex.Value;
            return map.Teams.Any(mask => (mask & bitA) != 0 && (mask & bitB) != 0);
        }

        // Helper: if high MountainDensity (300-500%) blocked a hill ridge before Step 6, retry A* ignoring decorative mountains
        // and clear any hill mountains directly on the rescued pass!
        List<(int X, int Y)>? FindRoadPathWithMountainFallback((int X, int Y) start, (int X, int Y) goal)
        {
            var p = H4RoadRouter.FindRoadPath(geom, blocked, roadMask, start, goal, tileHeight, layer);
            if (p != null) return p;

            // Build structural-only impassable grid (water + non-decorative structures, ignoring hill mountains)
            var structBlocked = new bool[size, size];
            foreach (var (sx, sy) in geom.EnumerateAllCells())
                if (isWater[sx, sy]) structBlocked[sx, sy] = true;
            foreach (var o in map.Objects)
            {
                if (o.Z != 0 || (o is H4AlignedObject ao && ao.TypeName == "decorative")) continue;
                switch (o)
                {
                    case H4TownObject or H4RandomTownObject:
                        MarkRect(structBlocked, size, o.X - 1, o.Y - 1, o.X + 6, o.Y + 6);
                        break;
                    case H4MineObject or H4AbandonedMineObject:
                        MarkRect(structBlocked, size, o.X, o.Y, o.X + 2, o.Y + 2);
                        break;
                    case H4ShipyardObject:
                        MarkRect(structBlocked, size, o.X, o.Y, o.X + 2, o.Y + 2);
                        break;
                    case H4LighthouseObject or H4WeeklyGeneratorObject:
                        MarkRect(structBlocked, size, o.X, o.Y, o.X + 1, o.Y + 1);
                        break;
                }
            }
            structBlocked[start.X, start.Y] = false;
            structBlocked[goal.X, goal.Y] = false;

            p = H4RoadRouter.FindRoadPath(geom, structBlocked, roadMask, start, goal, tileHeight, layer);
            if (p != null)
            {
                var pathHalo = new HashSet<(int X, int Y)>();
                foreach (var (px, py) in p)
                {
                    for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = px + dx, ny = py + dy;
                        if (geom.IsInside(nx, ny) && !structBlocked[nx, ny])
                        {
                            pathHalo.Add((nx, ny));
                            blocked[nx, ny] = false;
                            // Also clear decorative mountain occupied halos along the rescued pass so Border Pass guards still spawn!
                            bool nearStruct = false;
                            for (int sy = -1; sy <= 1 && !nearStruct; sy++)
                            for (int sx = -1; sx <= 1 && !nearStruct; sx++)
                                if (geom.IsInside(nx + sx, ny + sy) && structBlocked[nx + sx, ny + sy])
                                    nearStruct = true;
                            if (!nearStruct) occupied[nx, ny] = false;
                        }
                    }
                }
                map.Objects.RemoveAll(o => o.Z == 0 && o is H4AlignedObject ao && ao.TypeName == "decorative" && pathHalo.Contains((ao.X, ao.Y)));
            }
            return p;
        }

        foreach (var conn in tpl.Connections)
        {
            if (conn.IsPortal) continue; // handled by Portal Network in step 9b!
            var start = townGates[conn.FromZoneId];
            var goal = townGates[conn.ToZoneId];

            var path = FindRoadPathWithMountainFallback(start, goal);
            if (path == null) continue;

            // Pave full Cobble highways for Ally / Neutral expansion connections;
            // keep hostile PlayerStart<->PlayerStart and PlayerStart<->Treasure passes as wild guarded frontier passes
            // (STILL carving border passes, placing bridges over rivers, and marking roadMask so passes are NEVER sealed!)
            var zA = zoneById[conn.FromZoneId];
            var zB = zoneById[conn.ToZoneId];
            bool areAllies = AreAllies(conn.FromZoneId, conn.ToZoneId);
            bool paveInterZoneRoad = conn.HasRoad && areAllies && (
                (zA.Type == ZoneType.PlayerStart && zB.Type == ZoneType.PlayerStart) || // Ally road
                zA.Type == ZoneType.Neutral || zB.Type == ZoneType.Neutral);            // Nearby expansion road

            (int X, int Y)? guardSpot = null;
            var currentRiverRun = new List<(int X, int Y)>();
            bool riverRunAlongX = true;

            for (int pi = 0; pi < path.Count; pi++)
            {
                var (px, py) = path[pi];
                // Carve 3x3 pass opening (dx, dy in -1..+1) so a single border guard's 3x3 ZoC genuinely blocks the pass!
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int bx = px + dx, by = py + dy;
                    if (!geom.IsInside(bx, by)) continue;
                    if (isBorder[bx, by] && guardSpot == null && dx == 0 && dy == 0
                        && geom.GetTile(layer, bx, by).Terrain != H4Terrain.WaterRiver)
                        guardSpot = (bx, by);
                    isBorder[bx, by] = false;
                    passCells.Add((bx, by));
                }

                var tile = geom.GetTile(layer, px, py);
                // Always bridge rivers along EVERY inter-zone path (including PlayerStart <-> Treasure & Frontier passes!)
                if (tile.Terrain == H4Terrain.WaterRiver)
                {
                    if (currentRiverRun.Count == 0 && pi > 0)
                        riverRunAlongX = path[pi - 1].X != px;
                    currentRiverRun.Add((px, py));
                }
                else if (currentRiverRun.Count > 0)
                {
                    (int X, int Y)? entryLand = (pi - currentRiverRun.Count - 1) >= 0 ? path[pi - currentRiverRun.Count - 1] : null;
                    H4ObjectCatalog.PlaceBridgeSpan(map, layer, geom, currentRiverRun, riverRunAlongX, bridgeSpots, occupied, roadMask,
                        paveInterZoneRoad ? H4Road.Cobble : H4Road.Dirt, entryLand, (px, py), blocked, skipBypassCheck: true, bridgeWalkable: bridgeWalkable);
                    currentRiverRun.Clear();
                }

                // Always mark pass corridor in roadMask so mini-biomes, labyrinths & dense forests NEVER seal it!
                roadMask[px, py] = true;
                if (paveInterZoneRoad && tile.Road == H4Road.None && tile.Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep))
                {
                    tile.Road = H4Road.Cobble;
                    roadsPlaced++;
                }
            }
            if (currentRiverRun.Count > 0)
                H4ObjectCatalog.PlaceBridgeSpan(map, layer, geom, currentRiverRun, riverRunAlongX, bridgeSpots, occupied, roadMask,
                    paveInterZoneRoad ? H4Road.Cobble : H4Road.Dirt, blocked: blocked, skipBypassCheck: true, bridgeWalkable: bridgeWalkable);

            if (guardSpot is { } gs && conn.GuardValue > 0 && !blocked[gs.X, gs.Y] && !occupied[gs.X, gs.Y]
                && geom.GetTile(layer, gs.X, gs.Y).Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep))
            {
                var gTerrain = geom.GetTile(layer, gs.X, gs.Y).Terrain;
                int borderGuardVal = Math.Clamp((int)Math.Round(conn.GuardValue * 0.72 * Math.Clamp(opts.GuardMultiplier, 0.25, 5.0)), 1400, 26000);
                if (borderGuardVal >= 4500 && rng.NextDouble() < 0.35)
                {
                    bool isEvil = gTerrain is H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.CursedGround or H4Terrain.SwampDeep or H4Terrain.SubterraneanRock;
                    bool faceRight = Math.Abs(path[^1].X - path[0].X) >= Math.Abs(path[^1].Y - path[0].Y);
                    var guardArmy = H4ObjectCatalog.CreateGuard(_db, rng, gs.X, gs.Y, borderGuardVal, gTerrain);
                    var gar = new H4GarrisonObject { X = gs.X, Y = gs.Y, Z = 0, IsEvil = isEvil, FaceRight = faceRight, Owner = H4PlayerColor.Neutral };
                    foreach (var st in guardArmy.Stacks) gar.Stacks.Add(st);
                    map.Objects.Add(gar);
                }
                else
                {
                    map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, gs.X, gs.Y, borderGuardVal, gTerrain));
                }
                occupied[gs.X, gs.Y] = true;
                guardsPlaced++;
            }
        }

        // 7. Place SOLID CONTINUOUS Border Mountain & Dense Forest chains along zone borders
        //    (Only sets blocked/occupied when an actual obstacle is placed -> ZERO phantom ghost-blocked tiles!)
        var borderAnchor = new bool[size, size];
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (isBorder[x, y] && !passCells.Contains((x, y)) && !roadMask[x, y] && !occupied[x, y] && !blocked[x, y] && !borderAnchor[x, y] && geom.IsInsideWithMargin(x, y, 5))
            {
                if (rng.NextDouble() < 0.88 && !NearRoad(roadMask, size, x, y))
                {
                    var terrain = geom.GetTile(layer, x, y).Terrain;
                    if (terrain != H4Terrain.WaterRiver && terrain != H4Terrain.WaterShallow && terrain != H4Terrain.WaterDeep)
                    {
                        var zbBorder = zoneBiomes[zoneGrid[x, y]];
                        H4AlignedObject borderObj;
                        bool isMtnObj = false;
                        if (mtnDensity <= 0.01 && opts.ForestDensity <= 0.01)
                        {
                            var rPool = zbBorder.RockPools[rng.Next(zbBorder.RockPools.Length)];
                            borderObj = H4BiomeRegistry.InstantiateDecor(rPool, rng, x, y, z: 0, terrain: terrain);
                        }
                        else if (mtnDensity <= 0.01)
                        {
                            var tPool = zbBorder.TreePools[rng.Next(zbBorder.TreePools.Length)];
                            borderObj = H4BiomeRegistry.InstantiateDecor(tPool, rng, x, y, z: 0, terrain: terrain);
                        }
                        else if (opts.ForestDensity <= 0.01 || rng.NextDouble() < 0.60)
                        {
                            var mPool = zbBorder.MountainPools[rng.Next(zbBorder.MountainPools.Length)];
                            borderObj = H4BiomeRegistry.InstantiateDecor(mPool, rng, x, y, z: 0, terrain: terrain);
                            isMtnObj = true;
                        }
                        else
                        {
                            var tPool = zbBorder.TreePools[rng.Next(zbBorder.TreePools.Length)];
                            borderObj = H4BiomeRegistry.InstantiateDecor(tPool, rng, x, y, z: 0, terrain: terrain);
                        }
                        map.Objects.Add(borderObj);
                        borderAnchor[x, y] = true;
                        blocked[x, y] = true;
                        occupied[x, y] = true;
                        if (isMtnObj)
                        {
                            MarkRect(blocked, size, x, y, x + 1, y + 1);
                            MarkRect(occupied, size, x, y, x + 3, y + 2);
                        }
                        else
                        {
                            MarkRect(occupied, size, x, y, x + 2, y + 2);
                        }
                    }
                }
            }
        }

        // 7b. Frame the outer rim of the map diamond with organic (non-grid!) biome mountains & trees
        double decorDensity = Math.Clamp(opts.DecorDensity, 0.0, 5.0);
        var rimAnchor = new bool[size, size];
        if (decorDensity > 0.01)
        {
            double rimChance = Math.Clamp(0.38 * decorDensity, 0.06, 0.85);
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                if (geom.IsInsideWithMargin(x, y, 4)) continue;
                if (!geom.IsInsideWithMargin(x, y, 1)) continue;
                if (roadMask[x, y] || occupied[x, y] || blocked[x, y] || NearRoad(roadMask, size, x, y) || rimAnchor[x, y]) continue;
                var terrain = geom.GetTile(layer, x, y).Terrain;
                if (terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;

                double rimNoise = Math.Sin(x * 0.23 + p1) + Math.Cos(y * 0.23 + p2);
                bool inOuter2 = !geom.IsInsideWithMargin(x, y, 2);
                if (!inOuter2 && rimNoise < 0.15) continue;

                if (rng.NextDouble() < rimChance)
                {
                    bool preferMtn = (inOuter2 || rng.NextDouble() < 0.55) && mtnDensity > 0.1;
                    map.Objects.Add(H4BiomeRegistry.CreateBiomeObstacle(zoneBiomes[zoneGrid[x, y]], rng, x, y, preferMountain: preferMtn));
                    rimAnchor[x, y] = true;
                    if (rng.NextDouble() < 0.45) MarkRect(rimAnchor, size, x, y, x + 1, y + 1);
                    MarkRect(blocked, size, x, y, x + 1, y + 1);
                    MarkRect(occupied, size, x, y, x + 2, y + 2);
                }
            }
        }

        // Precompute PlayerStart town centers for SMOOTH, map-size-aware Distance-Scaled Difficulty & Loot Progression:
        // Keeps the entire starting homeland gentle & fun (Tier 1 near town, smooth ramp to light Tier 2 at outer start,
        // solid Tier 2/light Tier 3 in Neutral zones, and Tier 3-4 only in deep Frontier / Treasure zones!)
        var startTownCenters = tpl.Zones
            .Where(z => z.Type == ZoneType.PlayerStart)
            .Select(z => zoneCenters[z.Id])
            .ToList();

        double nearRadius = size >= 228 ? 20.0 : size >= 152 ? 17.0 : 13.0;
        double midRadius  = size >= 228 ? 44.0 : size >= 152 ? 36.0 : 25.0;
        double farRadius  = size >= 228 ? 70.0 : size >= 152 ? 54.0 : 38.0;

        (double GuardScale, int MaxGuardCap, int MinArtTier, int MaxArtTier) GetDistanceProgression(int px, int py, ZoneType zType)
        {
            if (startTownCenters.Count == 0) return (0.95, 26000, 1, 4);
            double minD = startTownCenters.Min(sc => Math.Sqrt((sc.X - px) * (sc.X - px) + (sc.Y - py) * (sc.Y - py)));

            // Smooth inner ring right around starting town -> engaging Tier 1 warmup (~10..26 T1, no T2 walls at the gate)
            if (minD <= nearRadius)
            {
                double t = Math.Clamp((minD - 7.0) / Math.Max(1.0, nearRadius - 7.0), 0.0, 1.0);
                double scale = 0.52 + 0.20 * t; // 0.52 .. 0.72
                return (scale, 3800, 1, 1);
            }
            // Outer PlayerStart homeland -> solid Tier 1 & approachable Tier 2 (~8..15 T2, NEVER Tier 3!)
            if (zType == ZoneType.PlayerStart || (minD <= midRadius && zType != ZoneType.Treasure))
            {
                double t = Math.Clamp((minD - nearRadius) / Math.Max(1.0, midRadius - nearRadius), 0.0, 1.0);
                double scale = 0.72 + 0.23 * t; // 0.72 .. 0.95
                int cap = zType == ZoneType.PlayerStart ? 7000 : 9000;
                return (scale, cap, 1, 2);
            }
            // Neutral expansions / borderlands -> strong Tier 2 & solid Tier 3
            if (minD <= farRadius && zType != ZoneType.Treasure)
            {
                double t = Math.Clamp((minD - midRadius) / Math.Max(1.0, farRadius - midRadius), 0.0, 1.0);
                double scale = 0.95 + 0.23 * t; // 0.95 .. 1.18
                return (scale, 15500, 2, 3);
            }
            // Deep frontier / Treasure zone -> true endgame Tier 3-4 guards & Major/Relic loot
            return (1.28, 32000, 3, 4);
        }

        // 8. Route Dirt Branch Roads via A* from each Town Gate to its Mines (and guard rare/gold mine entrances!)
        foreach (var z in tpl.Zones)
        {
            var townGate = townGates[z.Id];
            foreach (var (mx, my, guarded, minG, maxG) in zoneMineEntrances[z.Id])
            {
                var path = H4RoadRouter.FindRoadPath(geom, blocked, roadMask, townGate, (mx, my), tileHeight, layer);
                if (path != null)
                {
                    var branchRiverRun = new List<(int X, int Y)>();
                    bool branchAlongX = true;
                    for (int pi = 0; pi < path.Count; pi++)
                    {
                        var (px, py) = path[pi];
                        var tile = geom.GetTile(layer, px, py);
                        if (tile.Terrain == H4Terrain.WaterRiver)
                        {
                            if (branchRiverRun.Count == 0 && pi > 0)
                                branchAlongX = path[pi - 1].X != px;
                            branchRiverRun.Add((px, py));
                        }
                        else if (branchRiverRun.Count > 0)
                        {
                            (int X, int Y)? bEntry = (pi - branchRiverRun.Count - 1) >= 0 ? path[pi - branchRiverRun.Count - 1] : null;
                            H4ObjectCatalog.PlaceBridgeSpan(map, layer, geom, branchRiverRun, branchAlongX, bridgeSpots, occupied, roadMask, H4Road.Dirt, bEntry, (px, py), blocked, bridgeWalkable: bridgeWalkable);
                            branchRiverRun.Clear();
                        }
                        if (tile.Road == H4Road.None && tile.Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep))
                        {
                            tile.Road = H4Road.Dirt;
                            roadsPlaced++;
                        }
                        roadMask[px, py] = true;
                    }
                    if (branchRiverRun.Count > 0)
                        H4ObjectCatalog.PlaceBridgeSpan(map, layer, geom, branchRiverRun, branchAlongX, bridgeSpots, occupied, roadMask, H4Road.Dirt, blocked: blocked, bridgeWalkable: bridgeWalkable);
                }

                if (guarded && geom.IsInside(mx, my))
                {
                    (int X, int Y)? guardSpot = null;
                    bool IsValidMineGuardTile(int gx, int gy) =>
                        geom.IsInside(gx, gy) && !blocked[gx, gy] && !occupied[gx, gy]
                        && geom.GetTile(layer, gx, gy).Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep);

                    if (IsValidMineGuardTile(mx, my))
                    {
                        guardSpot = (mx, my);
                    }
                    else
                    {
                        foreach (var (ddx, ddy) in H4GridGeometry.Dirs8)
                        {
                            if (IsValidMineGuardTile(mx + ddx, my + ddy))
                            {
                                guardSpot = (mx + ddx, my + ddy);
                                break;
                            }
                        }
                    }

                    if (guardSpot.HasValue)
                    {
                        var gs = guardSpot.Value;
                        var mProg = GetDistanceProgression(gs.X, gs.Y, z.Type);
                        int baseVal = rng.Next(minG, Math.Max(minG + 1, maxG));
                        int gVal = Math.Clamp((int)Math.Round(baseVal * Math.Clamp(opts.GuardMultiplier, 0.25, 5.0) * mProg.GuardScale), 950, mProg.MaxGuardCap);
                        var mgTerrain = geom.GetTile(layer, gs.X, gs.Y).Terrain;
                        map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, gs.X, gs.Y, gVal, mgTerrain));
                        occupied[gs.X, gs.Y] = true;
                        guardsPlaced++;
                    }
                }
                if (geom.IsInside(mx, my))
                    occupied[mx, my] = true;
            }
        }

        // 8b. Stamp UNIQUE WALLED MINI-BIOMES & FOREST MAZES *BEFORE* random clutter so they ALWAYS claim prime landmark space!
        var placedMicroInfos = new List<PlacedMicroBiomeInfo>();
        var microCenters = new List<(int X, int Y, int R, int ZoneId)>();
        bool hasAnyAllowedArtifact = opts.ArtifactMultiplier > 0.001 && H4ObjectCatalog.HasAllowedArtifact(opts.AllowedArtifactIds, isEquiProfile);
        var sharedSpawnWeights = RmgSpawnWeights.LoadOrDefault(opts.SpawnWeightsPath);
        var sharedPriceCfg = ArtifactPriceConfig.LoadOrDefault(opts.ArtifactPricesPath);
        if (opts.MicroBiomeCount > 0)
        {
            var activeMicro = opts.EnabledMicroBiomeIds != null
                ? H4MicroBiomeRegistry.All.Where(m => opts.EnabledMicroBiomeIds.Contains(m.Id)).ToList()
                : H4MicroBiomeRegistry.All.ToList();
            for (int i = activeMicro.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (activeMicro[i], activeMicro[j]) = (activeMicro[j], activeMicro[i]);
            }
            // Guarantee at least one Forest Maze (Лес-Лабиринт) near the front if enabled!
            int mazeIdx = activeMicro.FindIndex(m => m.Style == MicroBiomeStyle.ForestMaze);
            if (mazeIdx > 0)
            {
                var mazeSpec = activeMicro[mazeIdx];
                activeMicro.RemoveAt(mazeIdx);
                activeMicro.Insert(0, mazeSpec);
            }

            bool balanceMicro = balance.EnforceBalance && balance.BalanceMicroBiomes;
            int totalToPlace = Math.Clamp(opts.MicroBiomeCount, 0, 60);
            int placedMicro = 0;
            int nextKeymasterColor = 0;
            var microCountByZone = tpl.Zones.ToDictionary(z => z.Id, _ => 0);
            var exhaustedMicroZones = new HashSet<int>();

            for (int mi = 0; mi < activeMicro.Count && placedMicro < totalToPlace; mi++)
            {
                var spec = activeMicro[mi];
                var availZones = tpl.Zones.Where(z => !exhaustedMicroZones.Contains(z.Id)).ToList();
                if (availZones.Count == 0) break;
                var targetZone = balanceMicro
                    ? availZones.OrderBy(z => microCountByZone[z.Id]).ThenBy(z => z.Id).First()
                    : availZones[rng.Next(availZones.Count)];

                var zc = zoneCenters[targetZone.Id];
                // Varied mini-biome sizes: compact on Small maps so walls don't eat the map, grander on Large/XL!
                int sizeJitter = rng.Next(-2, 3);
                int r = size >= 228
                    ? Math.Clamp(spec.Radius + sizeJitter, 5, 11)
                    : (size >= 152 ? Math.Clamp(spec.Radius - 1 + sizeJitter, 4, 8) : Math.Clamp(spec.Radius - 2, 3, 5));

                bool CanPlaceMiniBiomeAt(int cxCand, int cyCand, int rad, bool allowSharedWall)
                {
                    if (!geom.IsInsideWithMargin(cxCand, cyCand, rad + 4)) return false;
                    if (balanceMicro && zoneGrid[cxCand, cyCand] != targetZone.Id) return false;
                    if (townCentersForElevation.Any(tc => (tc.X - cxCand) * (tc.X - cxCand) + (tc.Y - cyCand) * (tc.Y - cyCand) < (rad + 10) * (rad + 10))) return false;
                    foreach (var mcPrev in microCenters)
                    {
                        int d2 = (mcPrev.X - cxCand) * (mcPrev.X - cxCand) + (mcPrev.Y - cyCand) * (mcPrev.Y - cyCand);
                        int minDist = allowSharedWall ? (mcPrev.R + rad - 1) : (mcPrev.R + rad + 2);
                        if (d2 < minDist * minDist) return false;
                    }
                    if (!IsRectFree(geom, occupied, blocked, roadMask, isBorder, cxCand - 2, cyCand - 2, 5, 5, pad: 0)) return false;
                    // Scan EVERY tile (stride 1!) covering full oval/clover reach (rad*1.25 + 2) so highways, rivers, lakes,
                    // zone border mountain ridges, and existing structures are NEVER stomped!
                    int clearR = (int)Math.Ceiling(rad * 1.25) + 2;
                    int clearR2 = clearR * clearR;
                    int innerR2 = (rad + 1) * (rad + 1);
                    int coreR2 = Math.Max(4, (rad - 1) * (rad - 1));
                    for (int dy = -clearR; dy <= clearR; dy++)
                    for (int dx = -clearR; dx <= clearR; dx++)
                    {
                        int d2 = dx * dx + dy * dy;
                        if (d2 > clearR2) continue;
                        int tx = cxCand + dx, ty = cyCand + dy;
                        if (!geom.IsInside(tx, ty) || roadMask[tx, ty] || isWater[tx, ty] || geom.GetTile(layer, tx, ty).Terrain == H4Terrain.WaterRiver)
                            return false;
                        if (isBorder[tx, ty])
                            return false;
                        if (d2 <= coreR2 && blocked[tx, ty])
                            return false;
                        if (d2 <= innerR2 && !allowSharedWall && (blocked[tx, ty] || occupied[tx, ty]))
                            return false;
                    }
                    return true;
                }

                // 65% of the time, CHAIN this mini-biome directly against an existing mini-biome's outer wall
                // (when BalanceMicroBiomes is ON, only chain against anchors INSIDE the same targetZone!)
                (int X, int Y)? chosenCenter = null;
                var candidateAnchors = balanceMicro
                    ? microCenters.Where(mc => mc.ZoneId == targetZone.Id).ToList()
                    : microCenters;
                if (candidateAnchors.Count > 0 && rng.NextDouble() < 0.65)
                {
                    var anchorList = candidateAnchors.OrderBy(_ => rng.Next()).Take(6).ToList();
                    foreach (var anc in anchorList)
                    {
                        int snapDist = anc.R + r;
                        for (int aTry = 0; aTry < 16; aTry++)
                        {
                            double ang = rng.NextDouble() * Math.PI * 2.0;
                            int cxCand = anc.X + (int)Math.Round(Math.Cos(ang) * snapDist);
                            int cyCand = anc.Y + (int)Math.Round(Math.Sin(ang) * snapDist);
                            if (CanPlaceMiniBiomeAt(cxCand, cyCand, r, allowSharedWall: true))
                            {
                                chosenCenter = (cxCand, cyCand);
                                break;
                            }
                        }
                        if (chosenCenter != null) break;
                    }
                }

                // Fallback: fresh spot inside targetZone (if large radius failed, retry with compact radius before exhausting zone!)
                var zCells = zoneCells[targetZone.Id];
                for (int tries = 0; tries < 140 && chosenCenter == null && zCells.Count > 0; tries++)
                {
                    var cand = zCells[rng.Next(zCells.Count)];
                    if (CanPlaceMiniBiomeAt(cand.X, cand.Y, r, allowSharedWall: false))
                        chosenCenter = cand;
                }
                if (chosenCenter == null && r > 4 && zCells.Count > 0)
                {
                    int compactR = Math.Max(4, r - 3);
                    for (int tries = 0; tries < 100 && chosenCenter == null; tries++)
                    {
                        var cand = zCells[rng.Next(zCells.Count)];
                        if (CanPlaceMiniBiomeAt(cand.X, cand.Y, compactR, allowSharedWall: false))
                        {
                            chosenCenter = cand;
                            r = compactR;
                        }
                    }
                }

                if (chosenCenter is not { } mc)
                {
                    if (balanceMicro && r <= 5) exhaustedMicroZones.Add(targetZone.Id);
                    continue;
                }
                int actualZoneId = zoneGrid[mc.X, mc.Y];
                microCenters.Add((mc.X, mc.Y, r, actualZoneId));
                if (microCountByZone.ContainsKey(actualZoneId)) microCountByZone[actualZoneId]++;

                // Seal up to 3 high-value mini-biomes with a colored Border Gate + paired Keymaster Tent in a DIFFERENT zone!
                int? keyColor = null;
                if (nextKeymasterColor < 3 && spec.GuardValue >= 7000 && tpl.Zones.Count >= 2)
                {
                    var tentCandidates = tpl.Zones.Where(z => z.Id != actualZoneId
                        && (!balance.EnforceBalance || z.Type != ZoneType.PlayerStart)).ToList();
                    if (tentCandidates.Count == 0 && !balance.EnforceBalance)
                        tentCandidates = tpl.Zones.Where(z => z.Id != actualZoneId).ToList();
                    if (tentCandidates.Count > 0)
                    {
                        var tentZone = tentCandidates[nextKeymasterColor % tentCandidates.Count];
                        var tzc = zoneCenters[tentZone.Id];
                        if (TryFindZoneCellSpot(geom, zoneCells[tentZone.Id], occupied, blocked, roadMask, isBorder, tzc.X, tzc.Y, 9, 2, 2, pad: 1, rng, out var tentSpot))
                        {
                            keyColor = nextKeymasterColor++;
                            map.Objects.Add(H4ObjectCatalog.CreateKeymasterTent(tentSpot.X, tentSpot.Y, keyColor.Value));
                            MarkRect(blocked, size, tentSpot.X, tentSpot.Y, tentSpot.X + 1, tentSpot.Y + 1);
                            if (TryPickBuildingGuardSpot(geom, layer, blocked, occupied, roadMask, tentSpot.X, tentSpot.Y, 2, 2, tentSpot.X + 1, tentSpot.Y + 2, out var tgSpot))
                            {
                                var tTer = geom.GetTile(layer, tgSpot.X, tgSpot.Y).Terrain;
                                var tProg = GetDistanceProgression(tgSpot.X, tgSpot.Y, tentZone.Type);
                                int tGuard = Math.Clamp((int)Math.Round(5500 * Math.Clamp(opts.GuardMultiplier, 0.25, 5.0) * tProg.GuardScale), 900, tProg.MaxGuardCap);
                                map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, tgSpot.X, tgSpot.Y, tGuard, tTer));
                                occupied[tgSpot.X, tgSpot.Y] = true;
                                guardsPlaced++;
                            }
                            MarkRect(occupied, size, tentSpot.X - 1, tentSpot.Y - 1, tentSpot.X + 2, tentSpot.Y + 2);
                        }
                    }
                }

                var prog = GetDistanceProgression(mc.X, mc.Y, targetZone.Type);
                int usedEntry = StampMicroBiome(map, layer, geom, occupied, blocked, roadMask, spec, mc.X, mc.Y, r, keyColor, antiSteal, opts.GuardMultiplier * prog.GuardScale, hasAnyAllowedArtifact ? opts.ArtifactMultiplier : 0.0, prog.MinArtTier, prog.MaxArtTier, opts.AllowedArtifactIds, opts.EnabledBuildings, isEquiProfile, opts.ExperimentalSchoolSkills, rng, ref guardsPlaced, maxGuardCap: prog.MaxGuardCap, spawnWeights: sharedSpawnWeights);
                bool isWalledSpec = spec.Style is not (MicroBiomeStyle.OpenScenic or MicroBiomeStyle.DensePassableWoods);
                placedMicroInfos.Add(new PlacedMicroBiomeInfo(
                    mc.X, mc.Y, r, actualZoneId, usedEntry, keyColor.HasValue,
                    spec.GuardValue, isWalledSpec, spec.Name, spec.Style == MicroBiomeStyle.ForestMaze));
                placedMicro++;
            }
        }

        // 8c. True Graph-Based Surface Labyrinth (Growing Tree DFS + 24% loops, on Medium/Large/XL — independent of MicroBiomeCount!):
        if (size >= 152 && (mtnDensity > 0.20 || opts.ForestDensity > 0.25))
            {
                const int cellStep = 9; // 5-7 tile wide walkable corridors, 1-2 tile clean walls -> 100% passable!
                int originX = 10 + rng.Next(0, 4);
                int originY = 10 + rng.Next(0, 4);
                int cols = (size - 20) / cellStep;
                int rows = (size - 20) / cellStep;

                if (cols >= 6 && rows >= 6)
                {
                    double mazeAng = rng.NextDouble() * Math.PI * 2.0;
                    double mCos = Math.Cos(mazeAng), mSin = Math.Sin(mazeAng);
                    int halfS = size / 2;
                    int shapeSeed = rng.Next(100000);

                    var inMaze = new bool[cols, rows];
                    var visited = new bool[cols, rows];
                    var wallRight = new bool[cols, rows]; // wall between (gx, gy) and (gx+1, gy)
                    var wallDown  = new bool[cols, rows]; // wall between (gx, gy) and (gx, gy+1)

                    for (int gy = 0; gy < rows; gy++)
                    for (int gx = 0; gx < cols; gx++)
                    {
                        int cxCell = originX + gx * cellStep + cellStep / 2;
                        int cyCell = originY + gy * cellStep + cellStep / 2;
                        if (!geom.IsInsideWithMargin(cxCell, cyCell, 9)) continue;
                        // Organic half-map footprint with soft wavy boundary (~40% of map)
                        double proj = (cxCell - halfS) * mCos + (cyCell - halfS) * mSin;
                        double wave = (Fbm2D(cxCell * 0.03, cyCell * 0.03, shapeSeed) - 0.5) * size * 0.18;
                        if (proj + wave < size * 0.04) continue;

                        if (isWater[cxCell, cyCell] || blocked[cxCell, cyCell] || roadMask[cxCell, cyCell]) continue;
                        var t = geom.GetTile(layer, cxCell, cyCell).Terrain;
                        if (t is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;
                        if (townCentersForElevation.Any(tc => (tc.X - cxCell) * (tc.X - cxCell) + (tc.Y - cyCell) * (tc.Y - cyCell) < 256)) continue;
                        if (microCenters.Any(mc => (mc.X - cxCell) * (mc.X - cxCell) + (mc.Y - cyCell) * (mc.Y - cyCell) < (mc.R + 4) * (mc.R + 4))) continue;

                        inMaze[gx, gy] = true;
                        wallRight[gx, gy] = true;
                        wallDown[gx, gy] = true;
                    }

                    // Carve 100%-connected winding passages via Growing Tree (75% newest = long twisting corridors, 25% random = organic branches)
                    (int Dx, int Dy)[] mDirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];
                    for (int sy = 0; sy < rows; sy++)
                    for (int sx = 0; sx < cols; sx++)
                    {
                        if (!inMaze[sx, sy] || visited[sx, sy]) continue;
                        var active = new List<(int X, int Y)> { (sx, sy) };
                        visited[sx, sy] = true;
                        while (active.Count > 0)
                        {
                            int pickIdx = rng.NextDouble() < 0.75 ? active.Count - 1 : rng.Next(active.Count);
                            var cur = active[pickIdx];
                            var unvisitedNb = new List<(int NX, int NY, int Dir)>(4);
                            for (int d = 0; d < 4; d++)
                            {
                                int nx = cur.X + mDirs[d].Dx, ny = cur.Y + mDirs[d].Dy;
                                if (nx >= 0 && nx < cols && ny >= 0 && ny < rows && inMaze[nx, ny] && !visited[nx, ny])
                                    unvisitedNb.Add((nx, ny, d));
                            }
                            if (unvisitedNb.Count == 0)
                            {
                                active.RemoveAt(pickIdx);
                                continue;
                            }
                            var next = unvisitedNb[rng.Next(unvisitedNb.Count)];
                            if (next.Dir == 0) wallRight[cur.X, cur.Y] = false;
                            else if (next.Dir == 1) wallRight[next.NX, next.NY] = false;
                            else if (next.Dir == 2) wallDown[cur.X, cur.Y] = false;
                            else wallDown[next.NX, next.NY] = false;

                            visited[next.NX, next.NY] = true;
                            active.Add((next.NX, next.NY));
                        }
                    }

                    // Open ~24% of remaining internal walls to form tactical loops & forks (braided labyrinth!)
                    for (int gy = 0; gy < rows; gy++)
                    for (int gx = 0; gx < cols; gx++)
                    {
                        if (!inMaze[gx, gy]) continue;
                        if (gx + 1 < cols && inMaze[gx + 1, gy] && wallRight[gx, gy] && rng.NextDouble() < 0.24)
                            wallRight[gx, gy] = false;
                        if (gy + 1 < rows && inMaze[gx, gy + 1] && wallDown[gx, gy] && rng.NextDouble() < 0.24)
                            wallDown[gx, gy] = false;
                    }

                    // Pick ONE clean, homogeneous wall material per zone (respecting ForestDensity=0 & MountainDensity=0!)
                    var zoneWallKind = new Dictionary<int, (BiomeDecorKind Kind, bool IsMountain)>();
                    foreach (var z in tpl.Zones)
                    {
                        var zb = zoneBiomes[z.Id];
                        var zt = zoneTerrains[z.Id];
                        bool preferMtn = zt is H4Terrain.RoughRocky or H4Terrain.RoughSunBaked or H4Terrain.VolcanicHot
                            or H4Terrain.VolcanicCool or H4Terrain.ScorchedEarth or H4Terrain.SandDesert;
                        if ((preferMtn || opts.ForestDensity <= 0.05) && mtnDensity > 0.20)
                            zoneWallKind[z.Id] = (zb.MountainPools[0], true);
                        else if (opts.ForestDensity > 0.05)
                            zoneWallKind[z.Id] = (zb.TreePools[0], false);
                    }

                    void DrawCleanWallSegment(int x0, int y0, int x1, int y1)
                    {
                        int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
                        bool horizontal = Math.Abs(x1 - x0) >= Math.Abs(y1 - y0);
                        int stride = 2; // clean spaced wall posts without messy overlapping piles
                        for (int s = 0; s <= steps; s += stride)
                        {
                            double tFrac = steps == 0 ? 0.0 : (double)s / steps;
                            int wx = (int)Math.Round(x0 + (x1 - x0) * tFrac);
                            int wy = (int)Math.Round(y0 + (y1 - y0) * tFrac);
                            // Subtle natural organic wiggle (±1 tile perpendicular to wall) so corridors feel hand-crafted
                            if (s > 0 && s < steps && rng.NextDouble() < 0.45)
                            {
                                int jig = rng.Next(2) == 0 ? -1 : 1;
                                if (horizontal) wy += jig; else wx += jig;
                            }
                            if (!geom.IsInsideWithMargin(wx, wy, 7)) continue;
                            if (occupied[wx, wy] || blocked[wx, wy] || roadMask[wx, wy] || isWater[wx, wy]) continue;
                            if (NearRoad(roadMask, size, wx, wy)) continue;
                            var ter = geom.GetTile(layer, wx, wy).Terrain;
                            if (ter is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;
                            if (townCentersForElevation.Any(tc => (tc.X - wx) * (tc.X - wx) + (tc.Y - wy) * (tc.Y - wy) < 225)) continue;
                            if (microCenters.Any(mc => (mc.X - wx) * (mc.X - wx) + (mc.Y - wy) * (mc.Y - wy) < (mc.R + 3) * (mc.R + 3))) continue;

                            int zid = zoneGrid[wx, wy];
                            if (!zoneWallKind.TryGetValue(zid, out var info)) continue;
                            var (wk, isMtnWall) = info;
                            if (isMtnWall && !IsRectFree(geom, occupied, blocked, roadMask, isBorder, wx, wy, 2, 2, pad: 0))
                                continue;

                            map.Objects.Add(H4BiomeRegistry.InstantiateDecor(wk, rng, wx, wy));
                            if (isMtnWall)
                            {
                                MarkRect(blocked, size, wx, wy, wx + 1, wy + 1);
                                MarkRect(occupied, size, wx - 1, wy - 1, wx + 2, wy + 2);
                            }
                            else
                            {
                                blocked[wx, wy] = true;
                                occupied[wx, wy] = true;
                            }
                        }
                    }

                    // Render ONLY internal walls between two active maze cells (perimeter stays naturally open so players enter freely!)
                    bool balanceMazeLoot = balance.EnforceBalance && balance.BalanceArtifactsAndResources;
                    var mazeBasePickups = RmgSpawnWeights.Apply(H4ObjectCatalog.ClusterPickups, sharedSpawnWeights.Pickups);
                    var mazePocketPool = !hasAnyAllowedArtifact
                        ? mazeBasePickups.Where(p => p.TypeName is not ("random_artifact" or "magic_gem")).ToArray()
                        : mazeBasePickups;
                    for (int gy = 0; gy < rows; gy++)
                    for (int gx = 0; gx < cols; gx++)
                    {
                        if (!inMaze[gx, gy]) continue;
                        int xBase = originX + gx * cellStep;
                        int yBase = originY + gy * cellStep;
                        if (gx + 1 < cols && inMaze[gx + 1, gy] && wallRight[gx, gy])
                            DrawCleanWallSegment(xBase + cellStep, yBase, xBase + cellStep, yBase + cellStep);
                        if (gy + 1 < rows && inMaze[gx, gy + 1] && wallDown[gx, gy])
                            DrawCleanWallSegment(xBase, yBase + cellStep, xBase + cellStep, yBase + cellStep);

                        // Reward dead-end pockets (cells with 3 closed internal sides) with a treasure chest / resource pile!
                        int openSides = 0;
                        if (gx + 1 < cols && inMaze[gx + 1, gy] && !wallRight[gx, gy]) openSides++;
                        if (gx > 0 && inMaze[gx - 1, gy] && !wallRight[gx - 1, gy]) openSides++;
                        if (gy + 1 < rows && inMaze[gx, gy + 1] && !wallDown[gx, gy]) openSides++;
                        if (gy > 0 && inMaze[gx, gy - 1] && !wallDown[gx, gy - 1]) openSides++;
                        if (openSides == 1 && mazePocketPool.Length > 0)
                        {
                            int px = xBase + cellStep / 2, py = yBase + cellStep / 2;
                            if (geom.IsInsideWithMargin(px, py, 6) && !occupied[px, py] && !blocked[px, py] && !roadMask[px, py] && !isWater[px, py]
                                && geom.GetTile(layer, px, py).Terrain != H4Terrain.WaterRiver)
                            {
                                int pZoneId = zoneGrid[px, py];
                                if (balanceMazeLoot && zoneById.TryGetValue(pZoneId, out var pz) && pz.Type == ZoneType.PlayerStart)
                                    continue;
                                var pocketPick = mazePocketPool[rng.Next(mazePocketPool.Length)];
                                if (pocketPick.TypeName == "random_artifact")
                                {
                                    var pZoneType = zoneById.TryGetValue(pZoneId, out var pzz) ? pzz.Type : ZoneType.Neutral;
                                    var pProg = GetDistanceProgression(px, py, pZoneType);
                                    map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(geom.GetTile(layer, px, py).Terrain, null, pProg.MinArtTier, pProg.MaxArtTier, opts.AllowedArtifactIds, rng, px, py, z: 0, isEquilibris: isEquiProfile));
                                }
                                else
                                {
                                    map.Objects.Add(H4ObjectCatalog.Instantiate(pocketPick, px, py));
                                }
                                occupied[px, py] = true;
                            }
                        }
                    }
                }
            }

        // 9. Populate zones with Starter Pack, Creature Banks, Power-ups, Guarded Treasure Clusters, and Groves
        //    (Strictly respecting roadMask so ZERO objects ever spawn on a road!)
        var sgZone = opts.Starters ?? new StarterGuarantees();
        bool balancePowerUps = balance.EnforceBalance && balance.BalancePowerUps;
        bool balanceLoot = balance.EnforceBalance && balance.BalanceArtifactsAndResources;
        int equalizedStartBudget = tpl.Zones.Where(z => z.Type == ZoneType.PlayerStart).Select(z => z.TreasureBudget).DefaultIfEmpty(22000).Sum()
            / Math.Max(1, tpl.Zones.Count(z => z.Type == ZoneType.PlayerStart));

        // Pre-roll shared balanced lists for PlayerStart zones when Balance options are enabled
        var sharedStartPowerUps = new List<RmgObjectBlueprint>();
        var sharedStartLoosePiles = new List<RmgObjectBlueprint>();
        if (balancePowerUps || balanceLoot)
        {
            double tScaleInit = Math.Clamp(opts.TreasureMultiplier, 0.25, 10.0);
            var swInit = sharedSpawnWeights;
            if (balancePowerUps)
            {
                var gpInit = H4ObjectCatalog.PowerUpBuildings
                    .Where(b => b.Name is not ("Winter Lodge" or "Wet Log Inn" or "Desert Hut" or "Brimstone Lodge" or "Barbarian's Camp" or "Oasis"));
                var fbInit = opts.EnabledBuildings != null ? gpInit.Where(b => opts.EnabledBuildings.Contains(b.Name)) : gpInit;
                var abInit = RmgSpawnWeights.Apply(fbInit, swInit.PowerUpBuildings);
                int wSum = abInit.Sum(p => p.Weight);
                int puCnt = (int)Math.Round(3 * Math.Clamp(tScaleInit, 0.5, 6.0));
                for (int p = 0; p < puCnt && wSum > 0; p++)
                    sharedStartPowerUps.Add(PickWeighted(abInit, wSum, rng));
            }
            if (balanceLoot)
            {
                var purePilesInit = H4ObjectCatalog.ClusterPickups
                    .Where(p => p.IsMaterialPile || p.Name is "Treasure Chest" or "Campfire" or "Skeleton Corpse")
                    .ToArray();
                int lpCnt = Math.Clamp((int)Math.Round((size >= 228 ? 14 : size >= 152 ? 9 : 5) * Math.Pow(tScaleInit, 0.78)), 2, 60);
                for (int lp = 0; lp < lpCnt && purePilesInit.Length > 0; lp++)
                    sharedStartLoosePiles.Add(purePilesInit[rng.Next(purePilesInit.Length)]);
            }
        }

        foreach (var z in tpl.Zones)
        {
            var (cx, cy) = zoneCenters[z.Id];

            if (z.Type == ZoneType.PlayerStart)
            {
                bool StartBuildingOn(string name) => opts.EnabledBuildings == null || opts.EnabledBuildings.Contains(name);
                if (sgZone.LearningStone && StartBuildingOn("Learning Stone") && TryFindFootprintSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 5, 12, 2, 2, pad: 1, rng, out var ls))
                {
                    map.Objects.Add(H4ObjectCatalog.Instantiate(H4ObjectCatalog.LearningStone, ls.X, ls.Y));
                    MarkRect(blocked, size, ls.X, ls.Y, ls.X + 1, ls.Y + 1);
                    MarkRect(occupied, size, ls.X - 1, ls.Y - 1, ls.X + 2, ls.Y + 2);
                }
                if (sgZone.Windmill && StartBuildingOn("Windmill") && TryFindFootprintSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 7, 15, 2, 2, pad: 1, rng, out var wm))
                {
                    map.Objects.Add(H4ObjectCatalog.Instantiate(H4ObjectCatalog.Windmill, wm.X, wm.Y));
                    MarkRect(blocked, size, wm.X, wm.Y, wm.X + 1, wm.Y + 1);
                    MarkRect(occupied, size, wm.X - 1, wm.Y - 1, wm.X + 2, wm.Y + 2);
                }
                if (sgZone.Stables && StartBuildingOn("Stables") && TryFindFootprintSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 6, 15, 2, 2, pad: 1, rng, out var stb))
                {
                    map.Objects.Add(H4ObjectCatalog.Instantiate(H4ObjectCatalog.Stables, stb.X, stb.Y));
                    MarkRect(blocked, size, stb.X, stb.Y, stb.X + 1, stb.Y + 1);
                    MarkRect(occupied, size, stb.X - 1, stb.Y - 1, stb.X + 2, stb.Y + 2);
                }
                if (sgZone.BlacksmithOrMarket && TryFindFootprintSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 6, 16, 2, 2, pad: 1, rng, out var bmPos))
                {
                    string pickBm = rng.NextDouble() < 0.5 ? "Blacksmith" : "Trading Post";
                    if (!StartBuildingOn(pickBm)) pickBm = pickBm == "Blacksmith" ? "Trading Post" : "Blacksmith";
                    if (StartBuildingOn(pickBm))
                    {
                        var bmBp = H4ObjectCatalog.PowerUpBuildings.First(b => b.Name == pickBm);
                        map.Objects.Add(H4ObjectCatalog.Instantiate(bmBp, bmPos.X, bmPos.Y));
                        MarkRect(blocked, size, bmPos.X, bmPos.Y, bmPos.X + 1, bmPos.Y + 1);
                        MarkRect(occupied, size, bmPos.X - 1, bmPos.Y - 1, bmPos.X + 2, bmPos.Y + 2);
                    }
                }
                if (sgZone.StarterArtifact && hasAnyAllowedArtifact && TryFindFootprintSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 7, 16, 1, 1, pad: 1, rng, out var artPos))
                {
                    var artTerr = geom.GetTile(layer, artPos.X, artPos.Y).Terrain;
                    map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(artTerr, null, 0, 1, opts.AllowedArtifactIds, rng, artPos.X, artPos.Y, z: 0, isEquilibris: isEquiProfile));
                    occupied[artPos.X, artPos.Y] = true;
                    int agx = artPos.X, agy = antiSteal ? artPos.Y : artPos.Y + 1;
                    if (geom.IsInside(agx, agy) && (antiSteal || (!blocked[agx, agy] && !roadMask[agx, agy] && !occupied[agx, agy]))
                        && geom.GetTile(layer, agx, agy).Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep))
                    {
                        int stGuardVal = Math.Clamp((int)Math.Round(2200 * Math.Clamp(opts.GuardMultiplier, 0.25, 5.0)), Math.Max(1100, z.MinGuardValue), z.MaxGuardValue * 5);
                        map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, agx, agy, stGuardVal, artTerr));
                        occupied[agx, agy] = true;
                        guardsPlaced++;
                    }
                }

                if (sgZone.WoodAndOreMines && z.GuaranteedWoodAndOre)
                {
                    var starterPicks = new[] { "Wood Pile", "Wood Pile", "Ore Pile", "Ore Pile", "Gold Pile", "Gold Pile", "Treasure Chest", "Treasure Chest" };
                    foreach (var name in starterPicks)
                    {
                        var bp = H4ObjectCatalog.ClusterPickups.First(b => b.Name == name);
                        if (TryFindFootprintSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, 5, 14, 1, 1, pad: 0, rng, out var sp))
                        {
                            map.Objects.Add(H4ObjectCatalog.Instantiate(bp, sp.X, sp.Y));
                            occupied[sp.X, sp.Y] = true;
                        }
                    }
                }
            }

            // Creature Dwellings: respect EnabledBuildings & real 3x3 footprints for Lvl 2-4 dwellings!
            var myZoneCells = zoneCells[z.Id];
            H4PlayerColor? zonePlayer = z.Type == ZoneType.PlayerStart && z.OwnerPlayerIndex is int zpIdx ? (H4PlayerColor)zpIdx : null;
            int[] dwellingLevels = z.Type switch
            {
                ZoneType.PlayerStart => sgZone.StarterDwellings ? [1, 1, 2] : [],
                ZoneType.Neutral     => [2, 3],
                ZoneType.Treasure    => [3, 4],
                _                    => [1, 2]
            };
            bool anySurfaceDwelling = H4ObjectCatalog.HasAllowedDwelling(opts.EnabledBuildings);
            if (anySurfaceDwelling)
            {
                foreach (int lvl in dwellingLevels)
                {
                    var (dwW, dwH) = lvl <= 1 ? (2, 2) : (3, 3);
                    if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 8, dwW, dwH, pad: 1, rng, out var dwSpot))
                    {
                        double distToTown = Math.Sqrt((dwSpot.X - cx) * (dwSpot.X - cx) + (dwSpot.Y - cy) * (dwSpot.Y - cy));
                        var dwTerrain = geom.GetTile(layer, dwSpot.X, dwSpot.Y).Terrain;
                        if (zonePlayer.HasValue && distToTown <= 18.0 && opts.EnabledBuildings == null)
                        {
                            map.Objects.Add(new H4RandomDwellingObject
                            {
                                X = dwSpot.X, Y = dwSpot.Y, Z = 0,
                                Level = lvl,
                                Owner = H4PlayerColor.Neutral,
                                LinkedPlayer = zonePlayer
                            });
                        }
                        else
                        {
                            map.Objects.Add(H4ObjectCatalog.CreateBiomeDwelling(dwTerrain, null, Math.Max(1, lvl - 1), Math.Min(4, lvl + 1), rng, dwSpot.X, dwSpot.Y, z: 0, enabledBuildings: opts.EnabledBuildings));
                        }
                        MarkRect(blocked, size, dwSpot.X, dwSpot.Y, dwSpot.X + dwW - 1, dwSpot.Y + dwH - 1);
                        if (TryPickBuildingGuardSpot(geom, layer, blocked, occupied, roadMask, dwSpot.X, dwSpot.Y, dwW, dwH, dwSpot.X + 1, dwSpot.Y + dwH, out var dwGuardSpot))
                        {
                            var dwProg = GetDistanceProgression(dwGuardSpot.X, dwGuardSpot.Y, z.Type);
                            int gVal = Math.Clamp((int)Math.Round(lvl * 2500 * Math.Clamp(opts.GuardMultiplier, 0.25, 5.0) * dwProg.GuardScale), 950, dwProg.MaxGuardCap);
                            map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, dwGuardSpot.X, dwGuardSpot.Y, gVal, dwTerrain));
                            occupied[dwGuardSpot.X, dwGuardSpot.Y] = true;
                            guardsPlaced++;
                        }
                        MarkRect(occupied, size, dwSpot.X - 1, dwSpot.Y - 1, dwSpot.X + dwW, dwSpot.Y + dwH);
                    }
                }
            }

            // Magic Shrines (Level 1..3)
            int[] shrineLevels = z.Type switch
            {
                ZoneType.PlayerStart => sgZone.StarterShrines ? [1, 1, 2] : [],
                ZoneType.Neutral     => [2, 3],
                ZoneType.Treasure    => [3, 4, 5],
                _                    => [1, 2]
            };
            foreach (int slvl in shrineLevels)
            {
                if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 7, 2, 2, pad: 1, rng, out var shSpot))
                {
                    if (z.Type != ZoneType.PlayerStart && rng.NextDouble() < 0.65)
                    {
                        map.Objects.Add(H4ObjectCatalog.CreateShrine(zoneTerrains[z.Id], slvl, rng, shSpot.X, shSpot.Y, z: 0));
                    }
                    else
                    {
                        map.Objects.Add(new H4RandomShrineObject
                        {
                            X = shSpot.X, Y = shSpot.Y, Z = 0,
                            Level = slvl,
                            LinkedPlayer = zonePlayer
                        });
                    }
                    MarkRect(blocked, size, shSpot.X, shSpot.Y, shSpot.X + 1, shSpot.Y + 1);
                    MarkRect(occupied, size, shSpot.X - 1, shSpot.Y - 1, shSpot.X + 2, shSpot.Y + 2);
                }
            }

            // Creature Banks (filtered by Building Selector + weighted by spawn_weights.json + exact Width x Height!)
            double tScale = Math.Clamp(opts.TreasureMultiplier, 0.25, 10.0);
            var spawnWeights = sharedSpawnWeights;
            var bankPool = opts.EnabledBuildings != null
                ? H4ObjectCatalog.CreatureBanks.Where(b => opts.EnabledBuildings.Contains(b.Name))
                : H4ObjectCatalog.CreatureBanks;
            var activeBanks = RmgSpawnWeights.Apply(bankPool, spawnWeights.CreatureBanks);
            int bankWeightSum = activeBanks.Sum(b => b.Weight);
            int baseBanks = z.Type == ZoneType.Treasure ? 3 : z.Type == ZoneType.Neutral ? 2 : 1;
            int bankCount = Math.Clamp((int)Math.Round(baseBanks * Math.Sqrt(tScale)), 1, 10);
            for (int b = 0; b < bankCount && bankWeightSum > 0; b++)
            {
                var bankBp = PickWeighted(activeBanks, bankWeightSum, rng);
                if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 8, bankBp.Width, bankBp.Height, pad: 1, rng, out var bpSpot))
                {
                    map.Objects.Add(H4ObjectCatalog.Instantiate(bankBp, bpSpot.X, bpSpot.Y));
                    MarkRect(blocked, size, bpSpot.X, bpSpot.Y, bpSpot.X + bankBp.Width - 1, bpSpot.Y + bankBp.Height - 1);
                    MarkRect(occupied, size, bpSpot.X - 1, bpSpot.Y - 1, bpSpot.X + bankBp.Width, bpSpot.Y + bankBp.Height);
                }
            }

            // Weekly Resource Generators (Crystal Pool, Imp Pit, Leprechaun, Woodcutter's Cottage, Miner's Guild, Apprentice's Lab)
            bool LandmarkOn(string key) => opts.EnabledBuildings == null || opts.EnabledBuildings.Contains(key);
            int weeklyGenCount = LandmarkOn("Weekly Generators") ? (z.Type == ZoneType.Treasure ? 2 : 1) : 0;
            for (int wg = 0; wg < weeklyGenCount; wg++)
            {
                if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 8, 2, 2, pad: 1, rng, out var wgPos))
                {
                    map.Objects.Add(H4ObjectCatalog.CreateRandomWeeklyGenerator(rng, wgPos.X, wgPos.Y, z: 0));
                    MarkRect(blocked, size, wgPos.X, wgPos.Y, wgPos.X + 1, wgPos.Y + 1);
                    MarkRect(occupied, size, wgPos.X - 1, wgPos.Y - 1, wgPos.X + 2, wgPos.Y + 2);
                }
            }

            // Abandoned Mines (authentic guarded mines in Neutral & Treasure zones; deterministic when BalancePowerUps is ON!)
            if (z.Type != ZoneType.PlayerStart && (balancePowerUps || rng.NextDouble() < (z.Type == ZoneType.Treasure ? 0.75 : 0.45)))
            {
                if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 9, 3, 2, pad: 1, rng, out var amPos))
                {
                    map.Objects.Add(H4ObjectCatalog.CreateAbandonedMine(rng, amPos.X, amPos.Y, z: 0));
                    MarkRect(blocked, size, amPos.X, amPos.Y, amPos.X + 2, amPos.Y + 1);
                    MarkRect(occupied, size, amPos.X - 1, amPos.Y - 1, amPos.X + 3, amPos.Y + 2);
                }
            }

            // Resource Veins / Deposits (3x2 footprint matching Wood/Ore veins!)
            int veinCount = z.Type == ZoneType.Treasure ? 2 : 1;
            for (int vn = 0; vn < veinCount; vn++)
            {
                if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 7, 3, 2, pad: 1, rng, out var vnPos))
                {
                    map.Objects.Add(H4ObjectCatalog.CreateResourceVein(rng, vnPos.X, vnPos.Y, z: 0));
                    MarkRect(blocked, size, vnPos.X, vnPos.Y, vnPos.X + 2, vnPos.Y + 1);
                    MarkRect(occupied, size, vnPos.X - 1, vnPos.Y - 1, vnPos.X + 3, vnPos.Y + 2);
                }
            }

            // Skill Enhancer School (Magic University, War College, Library, Veteran's Guild, Witch's Hut)
            if (LandmarkOn("Skill Schools") && (z.Type != ZoneType.PlayerStart || sgZone.SkillSchool) && TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 9, 2, 2, pad: 1, rng, out var schPos))
            {
                string schTheme = H4ObjectCatalog.InferBiomeTheme(zoneTerrains[z.Id]);
                map.Objects.Add(H4ObjectCatalog.CreateSchool(schTheme, rng, schPos.X, schPos.Y, z: 0, experimentalSkills: opts.ExperimentalSchoolSkills));
                MarkRect(blocked, size, schPos.X, schPos.Y, schPos.X + 1, schPos.Y + 1);
                MarkRect(occupied, size, schPos.X - 1, schPos.Y - 1, schPos.X + 2, schPos.Y + 2);
            }

            // Outdoor Mage Guild / Conservatory (guaranteed per start zone when BalancePowerUps is ON!)
            if (LandmarkOn("Outdoor Mage Guilds") && (z.Type != ZoneType.PlayerStart || balancePowerUps || rng.NextDouble() < 0.55))
            {
                if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 10, 2, 2, pad: 1, rng, out var consPos))
                {
                    map.Objects.Add(H4ObjectCatalog.CreateConservatory(geom.GetTile(layer, consPos.X, consPos.Y).Terrain, rng, consPos.X, consPos.Y, z: 0));
                    MarkRect(blocked, size, consPos.X, consPos.Y, consPos.X + 1, consPos.Y + 1);
                    MarkRect(occupied, size, consPos.X - 1, consPos.Y - 1, consPos.X + 2, consPos.Y + 2);
                }
            }

            // Prison with DISTANCE-SCALED & MAP-SIZE-CAPPED Hero Level (guaranteed per zone when BalancePowerUps is ON!)
            // Small: lvl 2..7, Medium: lvl 3..12, Large: lvl 4..18, XL: lvl 5..20 (higher in far/hard zones!)
            if (LandmarkOn("Prisons") && (z.Type == ZoneType.Treasure || balancePowerUps || rng.NextDouble() < 0.65))
            {
                if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 11, 2, 2, pad: 1, rng, out var prPos)
                    || (balancePowerUps && TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 6, 2, 2, pad: 0, rng, out prPos)))
                {
                    double minDist = startTownCenters.Count > 0
                        ? startTownCenters.Min(sc => Math.Sqrt((sc.X - prPos.X) * (sc.X - prPos.X) + (sc.Y - prPos.Y) * (sc.Y - prPos.Y)))
                        : 25.0;
                    double distNorm = Math.Clamp((minDist - 12.0) / Math.Max(20.0, size * 0.34), 0.0, 1.0);
                    if (z.Type == ZoneType.Treasure) distNorm = Math.Min(1.0, distNorm + 0.25);
                    int minLvl = size >= 304 ? 5 : size >= 228 ? 4 : size >= 152 ? 3 : 2;
                    int maxLvl = size >= 304 ? 20 : size >= 228 ? 18 : size >= 152 ? 12 : 7;
                    ushort heroLvl = (ushort)Math.Clamp((int)Math.Round(minLvl + distNorm * (maxLvl - minLvl)), minLvl, maxLvl);
                    map.Objects.Add(new H4PrisonObject { X = prPos.X, Y = prPos.Y, Z = 0, HeroLevel = heroLvl, HeroClass = (byte)rng.Next(11) });
                    MarkRect(blocked, size, prPos.X, prPos.Y, prPos.X + 1, prPos.Y + 1);
                    if (TryPickBuildingGuardSpot(geom, layer, blocked, occupied, roadMask, prPos.X, prPos.Y, 2, 2, prPos.X + 1, prPos.Y + 2, out var pgSpot))
                    {
                        var prProg = GetDistanceProgression(pgSpot.X, pgSpot.Y, z.Type);
                        int pGuardVal = Math.Clamp((int)Math.Round(heroLvl * 1100 * Math.Clamp(opts.GuardMultiplier, 0.25, 4.0) * prProg.GuardScale), 1100, prProg.MaxGuardCap);
                        map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, pgSpot.X, pgSpot.Y, pGuardVal, geom.GetTile(layer, pgSpot.X, pgSpot.Y).Terrain));
                        occupied[pgSpot.X, pgSpot.Y] = true;
                        guardsPlaced++;
                    }
                    MarkRect(occupied, size, prPos.X - 1, prPos.Y - 1, prPos.X + 2, prPos.Y + 2);
                }
            }

            // Gold Obelisk (1 per zone! Always Gold so every Obelisk reveals the Gold Grail marker!)
            if (LandmarkOn("Obelisks") && TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 9, 1, 1, pad: 1, rng, out var obPos))
            {
                map.Objects.Add(H4ObjectCatalog.CreateObelisk(obPos.X, obPos.Y, black: false));
                occupied[obPos.X, obPos.Y] = true;
            }

            // Artifact Buyer Shop (Seer's hut.Shop) in every PlayerStart zone & Treasure zone!
            if (opts.EnableArtifactBuyerShop && z.Type is ZoneType.PlayerStart or ZoneType.Treasure)
            {
                int minD = z.Type == ZoneType.PlayerStart ? 6 : 8;
                int maxD = z.Type == ZoneType.PlayerStart ? 18 : 26;
                bool placedShop = TryFindFootprintSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, z.Id, cx, cy, minD, maxD, 2, 2, pad: 1, rng, out var shopPos)
                               || TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 7, 2, 2, pad: 1, rng, out shopPos);
                if (placedShop)
                {
                    bool equiProfile = opts.Profile == H4GameProfile.Equilibris351;
                    map.Objects.Add(H4ScriptBuilder.BuildArtifactBuyerHut(
                        shopPos.X, shopPos.Y, 0, _db.Artifacts, sharedPriceCfg, opts.Language, equiProfile));
                    MarkRect(blocked, size, shopPos.X, shopPos.Y, shopPos.X + 1, shopPos.Y + 1);
                    MarkRect(occupied, size, shopPos.X - 1, shopPos.Y - 1, shopPos.X + 2, shopPos.Y + 2);
                }
            }

            // Guarantee 1-2 local Stables + native Pathfinder Lodge (Wet Log Inn / Winter Lodge / Desert Hut + Oasis / Brimstone Lodge)
            // in large rough/slow-movement biomes so traversing swamps, snow, sand, and lava feels smooth and tactical!
            var zTerr = zoneTerrains[z.Id];
            bool isRoughTerrain = zTerr is H4Terrain.SwampDeep or H4Terrain.SwampShallow or H4Terrain.Snow or H4Terrain.Ice
                or H4Terrain.SandDesert or H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.RoughRocky or H4Terrain.RoughSunBaked;
            if (isRoughTerrain)
            {
                bool BuildingAllowed(string name) => opts.EnabledBuildings == null || opts.EnabledBuildings.Contains(name);
                int stablesToPlace = size >= 228 ? 2 : 1;
                if (BuildingAllowed("Stables"))
                {
                    for (int st = 0; st < stablesToPlace; st++)
                    {
                        if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 8, 2, 2, pad: 1, rng, out var stPos))
                        {
                            map.Objects.Add(H4ObjectCatalog.Instantiate(H4ObjectCatalog.Stables, stPos.X, stPos.Y));
                            MarkRect(blocked, size, stPos.X, stPos.Y, stPos.X + 1, stPos.Y + 1);
                            MarkRect(occupied, size, stPos.X - 1, stPos.Y - 1, stPos.X + 2, stPos.Y + 2);
                        }
                    }
                }
                RmgObjectBlueprint? pathfinderBp = zTerr switch
                {
                    H4Terrain.SwampDeep or H4Terrain.SwampShallow => H4ObjectCatalog.WetLogInn,
                    H4Terrain.Snow or H4Terrain.Ice               => H4ObjectCatalog.WinterLodge,
                    H4Terrain.SandDesert                          => rng.NextDouble() < 0.5 ? H4ObjectCatalog.Oasis : H4ObjectCatalog.DesertHut,
                    H4Terrain.VolcanicHot or H4Terrain.VolcanicCool => H4ObjectCatalog.BrimstoneLodge,
                    H4Terrain.RoughRocky or H4Terrain.RoughSunBaked => H4ObjectCatalog.BarbariansCamp,
                    _                                             => null
                };
                if (pathfinderBp != null && BuildingAllowed(pathfinderBp.Name))
                {
                    if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 10, 2, 2, pad: 1, rng, out var pfPos))
                    {
                        map.Objects.Add(H4ObjectCatalog.Instantiate(pathfinderBp, pfPos.X, pfPos.Y));
                        MarkRect(blocked, size, pfPos.X, pfPos.Y, pfPos.X + 1, pfPos.Y + 1);
                        MarkRect(occupied, size, pfPos.X - 1, pfPos.Y - 1, pfPos.X + 2, pfPos.Y + 2);
                    }
                }
            }

            // Power-up Buildings (filtered by Building Selector — including empty set = 0 buildings — + weighted by spawn_weights.json!)
            var genericPool = H4ObjectCatalog.PowerUpBuildings
                .Where(b => b.Name is not ("Winter Lodge" or "Wet Log Inn" or "Desert Hut" or "Brimstone Lodge" or "Barbarian's Camp" or "Oasis"));
            var filteredBuildings = opts.EnabledBuildings != null
                ? genericPool.Where(b => opts.EnabledBuildings.Contains(b.Name))
                : genericPool;
            var activeBuildings = RmgSpawnWeights.Apply(filteredBuildings, spawnWeights.PowerUpBuildings);
            int basePowerUps = z.Type == ZoneType.Treasure ? 5 : 3;
            int scaledPowerUps = (int)Math.Round(basePowerUps * Math.Clamp(tScale, 0.5, 6.0));
            int powerUpsCount = balancePowerUps
                ? scaledPowerUps
                : Math.Max(1, scaledPowerUps + rng.Next(-1, 4));
            int puWeight = activeBuildings.Sum(p => p.Weight);
            var shroudSpots = new List<(int X, int Y)>();
            for (int p = 0; p < powerUpsCount && puWeight > 0; p++)
            {
                var pu = (balancePowerUps && z.Type == ZoneType.PlayerStart && p < sharedStartPowerUps.Count)
                    ? sharedStartPowerUps[p]
                    : PickWeighted(activeBuildings, puWeight, rng);
                if (TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 7, pu.Width, pu.Height, pad: 1, rng, out var ps))
                {
                    // Never place Watch Towers / Redwood Trees / Ice Spires close to each other (>= 22 tiles apart);
                    // swap to a non-tower building so BalancePowerUps never loses a slot!
                    if (pu.TypeName == "tower" && shroudSpots.Any(s => (s.X - ps.X) * (s.X - ps.X) + (s.Y - ps.Y) * (s.Y - ps.Y) < 484))
                    {
                        var nonTowers = activeBuildings.Where(b => b.TypeName != "tower" && b.Width <= pu.Width && b.Height <= pu.Height).ToArray();
                        int ntW = nonTowers.Sum(b => b.Weight);
                        if (ntW <= 0) continue;
                        pu = PickWeighted(nonTowers, ntW, rng);
                    }
                    if (pu.TypeName == "tower") shroudSpots.Add(ps);
                    map.Objects.Add(H4ObjectCatalog.Instantiate(pu, ps.X, ps.Y));
                    MarkRect(blocked, size, ps.X, ps.Y, ps.X + pu.Width - 1, ps.Y + pu.Height - 1);
                    if (pu.Value >= 1800 && TryPickBuildingGuardSpot(geom, layer, blocked, occupied, roadMask, ps.X, ps.Y, pu.Width, pu.Height, ps.X + pu.GuardDx, ps.Y + pu.GuardDy, out var puGuardSpot))
                    {
                        var puProg = GetDistanceProgression(puGuardSpot.X, puGuardSpot.Y, z.Type);
                        int gVal = Math.Clamp((int)Math.Round(pu.Value * Math.Clamp(opts.GuardMultiplier, 0.25, 5.0) * puProg.GuardScale), 650, puProg.MaxGuardCap);
                        map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, puGuardSpot.X, puGuardSpot.Y, gVal, geom.GetTile(layer, puGuardSpot.X, puGuardSpot.Y).Terrain));
                        occupied[puGuardSpot.X, puGuardSpot.Y] = true;
                        guardsPlaced++;
                    }
                    MarkRect(occupied, size, ps.X - 1, ps.Y - 1, ps.X + pu.Width, ps.Y + pu.Height);
                }
            }

            // Guarded Treasure Clusters (equalized across PlayerStart zones when BalanceArtifactsAndResources is ON!)
            double zoneWealthJitter = balanceLoot
                ? 1.0
                : (0.80 + rng.NextDouble() * 0.50);
            int effectiveZoneBudget = (balanceLoot && z.Type == ZoneType.PlayerStart) ? equalizedStartBudget : z.TreasureBudget;
            double mapAreaScale = size >= 304 ? 2.75 : size >= 228 ? 2.00 : size >= 152 ? 1.40 : 0.95;
            int remainingBudget = (int)Math.Round(effectiveZoneBudget * 1.95 * mapAreaScale * tScale * zoneWealthJitter);
            double guardMult = Math.Clamp(opts.GuardMultiplier, 0.25, 5.0);
            double artMult = hasAnyAllowedArtifact ? Math.Clamp(opts.ArtifactMultiplier, 0.0, 10.0) : 0.0;
            var weightedPickups = RmgSpawnWeights.Apply(H4ObjectCatalog.ClusterPickups, spawnWeights.Pickups)
                .Select(p =>
                {
                    bool isArt = p.TypeName is "random_artifact" or "magic_gem";
                    int w = isArt ? (int)Math.Round(p.Weight * artMult) : p.Weight;
                    return p with { Weight = w };
                })
                .Where(p => p.Weight > 0)
                .ToArray();
            int pickupWeight = weightedPickups.Sum(p => p.Weight);
            int maxClusterAttempts = Math.Clamp((int)Math.Round(380 * mapAreaScale * Math.Max(1.0, tScale)), 300, 3000);
            int clusterAttempts = 0;

            // Dedicated Loose Resource Piles pass (weighted by spawn_weights.json!)
            var pureResourcePiles = RmgSpawnWeights.Apply(
                H4ObjectCatalog.ClusterPickups.Where(p => p.IsMaterialPile || p.Name is "Treasure Chest" or "Campfire" or "Skeleton Corpse"),
                spawnWeights.Pickups);
            int purePileWeight = pureResourcePiles.Sum(p => p.Weight);
            int loosePileCount = Math.Clamp((int)Math.Round((size >= 228 ? 14 : size >= 152 ? 9 : 5) * Math.Pow(tScale, 0.78)), 2, 60);
            for (int lp = 0; lp < loosePileCount && purePileWeight > 0; lp++)
            {
                if (!TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 6, 1, 1, pad: 0, rng, out var lpPos))
                    continue;
                var pbp = (balanceLoot && z.Type == ZoneType.PlayerStart && lp < sharedStartLoosePiles.Count)
                    ? sharedStartLoosePiles[lp]
                    : PickWeighted(pureResourcePiles, purePileWeight, rng);
                map.Objects.Add(H4ObjectCatalog.Instantiate(pbp, lpPos.X, lpPos.Y));
                occupied[lpPos.X, lpPos.Y] = true;
                // Guard 1/3 of loose piles (in Anti-Steal mode, place guard ON the pile instead of dropping guards!)
                bool guardLoose = balanceLoot ? (lp % 3 == 0) : (rng.NextDouble() < 0.35);
                if (guardLoose)
                {
                    int lgx = lpPos.X, lgy = antiSteal ? lpPos.Y : lpPos.Y + 1;
                    if (geom.IsInside(lgx, lgy) && (antiSteal || (!occupied[lgx, lgy] && !blocked[lgx, lgy] && !roadMask[lgx, lgy]))
                        && geom.GetTile(layer, lgx, lgy).Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep))
                    {
                        var prog = GetDistanceProgression(lpPos.X, lpPos.Y, z.Type);
                        int lgVal = Math.Clamp((int)Math.Round(950 * guardMult * prog.GuardScale), 450, prog.MaxGuardCap);
                        map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, lgx, lgy, lgVal, geom.GetTile(layer, lgx, lgy).Terrain));
                        occupied[lgx, lgy] = true;
                        guardsPlaced++;
                    }
                }
            }

            while (remainingBudget > 1000 && clusterAttempts < maxClusterAttempts && pickupWeight > 0)
            {
                clusterAttempts++;
                if (!TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 6, 3, 2, pad: 1, rng, out var center))
                    continue;

                int clusterSize = antiSteal ? 1 : rng.Next(2, 5);
                int clusterValue = 0;
                (int Dx, int Dy)[] offsets = [(0, 0), (1, 0), (2, 0), (1, 1)];

                for (int k = 0; k < clusterSize; k++)
                {
                    int ix = center.X + offsets[k].Dx;
                    int iy = center.Y + offsets[k].Dy;
                    if (!geom.IsInsideWithMargin(ix, iy, 3) || zoneGrid[ix, iy] != z.Id || occupied[ix, iy] || blocked[ix, iy] || roadMask[ix, iy])
                        continue;

                    var bp = PickWeighted(weightedPickups, pickupWeight, rng);
                    if (bp.Value > remainingBudget + 2000) continue;

                    if (bp.TypeName == "random_artifact")
                    {
                        var prog = GetDistanceProgression(ix, iy, z.Type);
                        var tileTerrain = geom.GetTile(layer, ix, iy).Terrain;
                        map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(tileTerrain, null, prog.MinArtTier, prog.MaxArtTier, opts.AllowedArtifactIds, rng, ix, iy, z: 0, isEquilibris: isEquiProfile));
                    }
                    else
                    {
                        map.Objects.Add(H4ObjectCatalog.Instantiate(bp, ix, iy));
                    }
                    occupied[ix, iy] = true;
                    clusterValue += bp.Value;
                    remainingBudget -= bp.Value;
                }

                if (clusterValue > 0)
                {
                    var prog = GetDistanceProgression(center.X, center.Y, z.Type);
                    int minG = Math.Max(450, (int)Math.Round(z.MinGuardValue * guardMult * prog.GuardScale));
                    int maxG = Math.Max(minG + 100, Math.Min(prog.MaxGuardCap, (int)Math.Round(z.MaxGuardValue * guardMult * prog.GuardScale)));
                    var cTerrain = geom.GetTile(layer, center.X, center.Y).Terrain;
                    if (antiSteal)
                    {
                        int gVal = Math.Clamp((int)(clusterValue * guardMult * prog.GuardScale * (0.85 + rng.NextDouble() * 0.40)), minG, maxG);
                        map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, center.X, center.Y, gVal, cTerrain));
                        guardsPlaced++;
                    }
                    else
                    {
                        int gx = center.X + 1, gy = center.Y + 2;
                        if (geom.IsInside(gx, gy) && !occupied[gx, gy] && !blocked[gx, gy] && !roadMask[gx, gy])
                        {
                            int gVal = Math.Clamp((int)(clusterValue * guardMult * prog.GuardScale * (0.75 + rng.NextDouble() * 0.45)), minG, maxG);
                            map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, gx, gy, gVal, cTerrain));
                            occupied[gx, gy] = true;
                            guardsPlaced++;
                        }
                    }
                    MarkRect(occupied, size, center.X - 1, center.Y - 1, center.X + 3, center.Y + 2);
                }
            }

            // Dedicated extra guarded Lore Artifact spawns scaled smoothly by ArtifactMultiplier & distance!
            if (artMult > 0.05)
            {
                int extraArts = Math.Max(artMult >= 0.4 ? 1 : 0, (int)Math.Round((z.Type == ZoneType.Treasure ? 4 : 2) * artMult));
                for (int ea = 0; ea < extraArts; ea++)
                {
                    if (!TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 7, 2, 2, pad: 1, rng, out var ap))
                        continue;
                    var prog = GetDistanceProgression(ap.X, ap.Y, z.Type);
                    var aTerrain = geom.GetTile(layer, ap.X, ap.Y).Terrain;
                    map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(aTerrain, null, prog.MinArtTier, prog.MaxArtTier, opts.AllowedArtifactIds, rng, ap.X, ap.Y, z: 0, isEquilibris: isEquiProfile));
                    occupied[ap.X, ap.Y] = true;
                    int gx = antiSteal ? ap.X : ap.X + 1;
                    int gy = antiSteal ? ap.Y : ap.Y + 1;
                    if (geom.IsInside(gx, gy) && (antiSteal || (!occupied[gx, gy] && !blocked[gx, gy] && !roadMask[gx, gy]))
                        && geom.GetTile(layer, gx, gy).Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep))
                    {
                        int gVal = Math.Clamp((int)((prog.MaxArtTier * 2700) * guardMult * prog.GuardScale), 950, prog.MaxGuardCap);
                        map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, gx, gy, gVal, aTerrain));
                        occupied[gx, gy] = true;
                        guardsPlaced++;
                    }
                }
            }

            // Optional Wandering Neutral Armies roaming this zone!
            if (opts.WanderingArmies)
            {
                int roamCount = z.Type == ZoneType.Treasure ? 3 : 2;
                for (int rw = 0; rw < roamCount; rw++)
                {
                    if (!TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 11, 1, 1, pad: 0, rng, out var wp))
                        continue;
                    var wTerrain = geom.GetTile(layer, wp.X, wp.Y).Terrain;
                    var wProg = GetDistanceProgression(wp.X, wp.Y, z.Type);
                    int wVal = Math.Clamp((int)Math.Round(rng.Next(z.MinGuardValue, Math.Max(z.MinGuardValue + 500, z.MaxGuardValue)) * guardMult * wProg.GuardScale * 0.90), 950, wProg.MaxGuardCap);
                    map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, wp.X, wp.Y, wVal, wTerrain, wandering: true));
                    occupied[wp.X, wp.Y] = true;
                    guardsPlaced++;
                }
            }

            // Decorative Biome Groves: spread across ENTIRE zone (controlled independently by ForestDensity up to 500%!)
            double forestScale = Math.Clamp(opts.ForestDensity, 0.0, 5.0);
            int groveCount = (int)Math.Round((size >= 152 ? 28 : 9) * forestScale);
            var treeAnchor = new bool[size, size];
            for (int gr = 0; gr < groveCount; gr++)
            {
                if (!TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 8, 2, 2, pad: 1, rng, out var gc))
                    continue;

                int treesInGrove = Math.Max(1, (int)Math.Round(rng.Next(4, 8) * Math.Clamp(opts.ForestDensity, 0.25, 2.0)));
                var groveCells = new List<(int X, int Y)>();
                for (int t = 0; t < treesInGrove; t++)
                {
                    int tx = gc.X + rng.Next(-2, 3);
                    int ty = gc.Y + rng.Next(-2, 3);
                    if (!geom.IsInsideWithMargin(tx, ty, 6) || treeAnchor[tx, ty]) continue;
                    // Check against existing buildings/water/roads (occupied), NOT against other trees in this grove!
                    if (!IsRectFree(geom, occupied, blocked, roadMask, isBorder, tx, ty, 2, 2, pad: 0))
                        continue;
                    if (zoneGrid[tx, ty] != z.Id || NearRoad(roadMask, size, tx, ty) || NearRoad(roadMask, size, tx + 1, ty + 1))
                        continue;
                    var terrain = geom.GetTile(layer, tx, ty).Terrain;
                    if (terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep)
                        continue;
                    map.Objects.Add(H4BiomeRegistry.CreateBiomeObstacle(zoneBiomes[z.Id], rng, tx, ty, preferMountain: false));
                    treeAnchor[tx, ty] = true;
                    groveCells.Add((tx, ty));
                }
                // After placing the whole lush overlapping grove, mark its cells occupied/blocked
                foreach (var (tx, ty) in groveCells)
                {
                    occupied[tx, ty] = true;
                    blocked[tx, ty] = true;
                }
            }

            // Thematic Biome Accent Decor pass (shrubs, stumps, logs, farms, ruins, flowers, skeletons, geysers, animals!)
            // Gives every biome — especially Dry Grass highlands & steppes — rich, lived-in visual detail!
            if (opts.DecorDensity > 0.05 && zoneBiomes[z.Id].AccentDecorPools.Length > 0)
            {
                var zbAccent = zoneBiomes[z.Id];
                double dScale = Math.Clamp(opts.DecorDensity, 0.15, 5.0);
                double dryBonus = zbAccent.PrimaryTerrain == H4Terrain.GrassDry ? 1.35 : 1.0;
                int baseAccents = size >= 228 ? 55 : size >= 152 ? 32 : 16;
                int accentCount = Math.Clamp((int)Math.Round(baseAccents * zbAccent.AccentChance * dScale * dryBonus), 4, 180);
                for (int ac = 0; ac < accentCount; ac++)
                {
                    var kind = zbAccent.AccentDecorPools[rng.Next(zbAccent.AccentDecorPools.Length)];
                    bool isLargeProp = kind is BiomeDecorKind.Farms or BiomeDecorKind.BurnedBuildings
                        or BiomeDecorKind.Walls or BiomeDecorKind.Columns or BiomeDecorKind.Gardens
                        or BiomeDecorKind.Dunes or BiomeDecorKind.Geysers or BiomeDecorKind.LavaFlows
                        or BiomeDecorKind.GrassRocks or BiomeDecorKind.RoughRocks or BiomeDecorKind.SnowRocks
                        or BiomeDecorKind.SwampRocks or BiomeDecorKind.LavaRocks or BiomeDecorKind.SandRocks
                        or BiomeDecorKind.SubterraneanRocks or BiomeDecorKind.CracksHoles;
                    int pw = isLargeProp ? 2 : 1;
                    int ph = isLargeProp ? 2 : 1;
                    if (!TryFindZoneCellSpot(geom, myZoneCells, occupied, blocked, roadMask, isBorder, cx, cy, 7, pw, ph, pad: isLargeProp ? 1 : 0, rng, out var acPos))
                        continue;
                    if (NearRoad(roadMask, size, acPos.X, acPos.Y)) continue;
                    var acTer = geom.GetTile(layer, acPos.X, acPos.Y).Terrain;
                    if (acTer is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;

                    map.Objects.Add(H4BiomeRegistry.InstantiateDecor(kind, rng, acPos.X, acPos.Y, z: 0, terrain: acTer));
                    occupied[acPos.X, acPos.Y] = true;
                    if (isLargeProp)
                    {
                        MarkRect(occupied, size, acPos.X, acPos.Y, acPos.X + 1, acPos.Y + 1);
                        MarkRect(blocked, size, acPos.X, acPos.Y, acPos.X + 1, acPos.Y + 1);
                    }
                    else if (kind is BiomeDecorKind.Logs or BiomeDecorKind.Cacti)
                    {
                        blocked[acPos.X, acPos.Y] = true;
                    }
                }
            }
        }

        // 9b0. Neutral Hero-Bosses guarding Treasure Vault caches (1 on Small, up to 2 on Medium/Large/XL!)
        if (opts.EnableBossHeroes)
        {
            int bossTarget = size >= 152 ? 2 : 1;
            int bossesPlaced = 0;
            var usedBossArchetypes = new HashSet<int>();
            var bossZones = tpl.Zones
                .Where(z => z.Type == ZoneType.Treasure)
                .Concat(tpl.Zones.Where(z => z.Type == ZoneType.Neutral).OrderBy(_ => rng.Next()))
                .ToList();
            if (bossZones.Count == 0 && !balance.EnforceBalance) bossZones = tpl.Zones.ToList();
            // In PvP Balance mode, only place Boss Heroes in symmetric Treasure/Neutral zones (or 1 in central Treasure)
            if (balance.EnforceBalance && bossZones.Count == 1) bossTarget = 1;

            var chestBpBoss = H4ObjectCatalog.ClusterPickups.First(b => b.Name == "Treasure Chest");
            foreach (var bz in bossZones)
            {
                if (bossesPlaced >= bossTarget) break;
                var bzc = zoneCenters[bz.Id];
                var bCells = zoneCells[bz.Id];
                bool foundSpot = TryFindZoneCellSpot(geom, bCells, occupied, blocked, roadMask, isBorder, bzc.X, bzc.Y, 10, 3, 3, pad: 0, rng, out var bSpot)
                    || TryFindZoneCellSpot(geom, bCells, occupied, blocked, roadMask, isBorder, bzc.X, bzc.Y, 9, 1, 1, pad: 0, rng, out bSpot);
                if (!foundSpot)
                {
                    foreach (var cell in bCells.OrderBy(_ => rng.Next()))
                    {
                        if (!geom.IsInsideWithMargin(cell.X, cell.Y, 6) || occupied[cell.X, cell.Y] || blocked[cell.X, cell.Y] || roadMask[cell.X, cell.Y] || isBorder[cell.X, cell.Y])
                            continue;
                        if (startTownCenters.Any(sc => (sc.X - cell.X) * (sc.X - cell.X) + (sc.Y - cell.Y) * (sc.Y - cell.Y) < 196))
                            continue;
                        var ct = geom.GetTile(layer, cell.X, cell.Y).Terrain;
                        if (ct is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;
                        bSpot = cell;
                        foundSpot = true;
                        break;
                    }
                }
                if (!foundSpot) continue;

                int bx = bSpot.X, by = bSpot.Y;
                var bTer = geom.GetTile(layer, bx, by).Terrain;
                int bossLvl = bz.Type == ZoneType.Treasure
                    ? (size >= 228 ? rng.Next(14, 19) : rng.Next(10, 15))
                    : (size >= 228 ? rng.Next(10, 14) : rng.Next(8, 12));

                var bossHero = H4ObjectCatalog.CreateNeutralBossHero(
                    _db, rng, bx, by, 0, bossLvl, opts.GuardMultiplier, bTer,
                    opts.AllowedArtifactIds, isEquiProfile, hasAnyAllowedArtifact ? opts.ArtifactMultiplier : 0.0, isRuDesc, usedBossArchetypes);
                map.Objects.Add(bossHero);
                occupied[bx, by] = true;
                guardsPlaced++;

                // Tuck 1-2 bonus treasures right beside the Boss Hero so defeating them feels like raiding a mini-pyramid!
                if (geom.IsInside(bx - 1, by - 1) && !occupied[bx - 1, by - 1] && !blocked[bx - 1, by - 1] && !roadMask[bx - 1, by - 1]
                    && geom.GetTile(layer, bx - 1, by - 1).Terrain is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver))
                {
                    if (hasAnyAllowedArtifact)
                        map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(bTer, null, 2, 4, opts.AllowedArtifactIds, rng, bx - 1, by - 1, z: 0, isEquilibris: isEquiProfile));
                    else
                        map.Objects.Add(H4ObjectCatalog.Instantiate(chestBpBoss, bx - 1, by - 1));
                    occupied[bx - 1, by - 1] = true;
                }
                if (geom.IsInside(bx + 1, by - 1) && !occupied[bx + 1, by - 1] && !blocked[bx + 1, by - 1] && !roadMask[bx + 1, by - 1]
                    && geom.GetTile(layer, bx + 1, by - 1).Terrain is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver))
                {
                    map.Objects.Add(H4ObjectCatalog.Instantiate(chestBpBoss, bx + 1, by - 1));
                    occupied[bx + 1, by - 1] = true;
                }
                bossesPlaced++;
            }
        }

        // 9b. Portal & Whirlpool Network (Two-Way Gateways, One-Way Teleporters, and Ocean Whirlpools!)
        //     Keep mandatory template portals alive on ANY Portal Arena whose zones aren't already sea-separated!
        bool hasMandatoryPortalArena = !(tpl.Geography is GeographyMode.FourIslands or GeographyMode.Archipelago)
            && !tpl.Connections.Any(c => !c.IsPortal) && tpl.Connections.Any(c => c.IsPortal);
        int nextGatewayChannel = 1;
        if (tpl.EnablePortals || hasMandatoryPortalArena)
        {
            double portalGuardMult = Math.Clamp(opts.GuardMultiplier, 0.25, 5.0);

            bool TryFindPortalSpot(int zoneId, out (int X, int Y) spot)
            {
                var c = zoneCenters[zoneId];
                var cells = zoneCells[zoneId];
                if (TryFindZoneCellSpot(geom, cells, occupied, blocked, roadMask, isBorder, c.X, c.Y, 9, 2, 2, pad: 1, rng, out spot))
                    return true;
                if (TryFindZoneCellSpot(geom, cells, occupied, blocked, roadMask, isBorder, c.X, c.Y, 6, 2, 2, pad: 0, rng, out spot))
                    return true;
                foreach (var cell in cells)
                {
                    if ((cell.X - c.X) * (cell.X - c.X) + (cell.Y - c.Y) * (cell.Y - c.Y) < 36) continue;
                    if (IsRectFree(geom, occupied, blocked, roadMask, isBorder, cell.X, cell.Y, 2, 2, pad: 0))
                    {
                        spot = cell;
                        return true;
                    }
                }
                spot = default;
                return false;
            }

            bool TryPlacePortalPair(int fromZoneId, int toZoneId, H4PortalKind inKind, H4PortalKind outKind, int channel, int guardVal)
            {
                if (!TryFindPortalSpot(fromZoneId, out var pA))
                    return false;
                if (!TryFindPortalSpot(toZoneId, out var pB))
                    return false;

                map.Objects.Add(new H4PortalObject { X = pA.X, Y = pA.Y, Z = 0, Kind = inKind, Channel = channel });
                MarkRect(blocked, size, pA.X, pA.Y, pA.X + 1, pA.Y + 1);
                if (guardVal > 0 && TryPickBuildingGuardSpot(geom, layer, blocked, occupied, roadMask, pA.X, pA.Y, 2, 2, pA.X + 1, pA.Y + 2, out var pGuardSpot))
                {
                    var pTer = geom.GetTile(layer, pGuardSpot.X, pGuardSpot.Y).Terrain;
                    int scaledG = Math.Clamp((int)Math.Round(guardVal * portalGuardMult), 1000, 45000);
                    map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, pGuardSpot.X, pGuardSpot.Y, scaledG, pTer));
                    occupied[pGuardSpot.X, pGuardSpot.Y] = true;
                    guardsPlaced++;
                }
                MarkRect(occupied, size, pA.X - 1, pA.Y - 1, pA.X + 2, pA.Y + 2);

                map.Objects.Add(new H4PortalObject { X = pB.X, Y = pB.Y, Z = 0, Kind = outKind, Channel = channel });
                MarkRect(blocked, size, pB.X, pB.Y, pB.X + 1, pB.Y + 1);
                MarkRect(occupied, size, pB.X - 1, pB.Y - 1, pB.X + 2, pB.Y + 2);
                return true;
            }

            // Explicit template portal connections (Two-Way Gateways 1..6)
            int explicitPortals = 0;
            foreach (var conn in tpl.Connections.Where(c => c.IsPortal))
            {
                if (nextGatewayChannel > 6) break;
                if (TryPlacePortalPair(conn.FromZoneId, conn.ToZoneId, H4PortalKind.TwoWayGateway, H4PortalKind.TwoWayGateway, nextGatewayChannel, conn.GuardValue))
                {
                    nextGatewayChannel++;
                    explicitPortals++;
                }
            }

            // Automatic tactical portals & whirlpools only when EnablePortals is explicitly ON
            if (tpl.EnablePortals && explicitPortals == 0 && tpl.Zones.Count >= 3)
            {
                var neutrals = tpl.Zones.Where(z => z.Type == ZoneType.Neutral).ToList();
                var treasures = tpl.Zones.Where(z => z.Type == ZoneType.Treasure).ToList();
                var starts = tpl.Zones.Where(z => z.Type == ZoneType.PlayerStart).ToList();

                // 1) Connect opposing side neutral zones (e.g. NE <-> SW) via a guarded Two-Way Gateway
                if (neutrals.Count >= 2 && nextGatewayChannel <= 6)
                {
                    if (TryPlacePortalPair(neutrals[0].Id, neutrals[1].Id, H4PortalKind.TwoWayGateway, H4PortalKind.TwoWayGateway, nextGatewayChannel, 7500))
                        nextGatewayChannel++;
                }
                // 2) On archipelago/island maps, add a guarded Two-Way Gateway connecting Treasure Atoll to an opposing flank
                else if (isOceanMap && treasures.Count >= 1 && starts.Count >= 2 && nextGatewayChannel <= 6)
                {
                    if (TryPlacePortalPair(starts[0].Id, starts[1].Id, H4PortalKind.TwoWayGateway, H4PortalKind.TwoWayGateway, nextGatewayChannel, 9000))
                        nextGatewayChannel++;
                }

                // 3) One-Way Teleporter (Blue = channel 2) from Treasure Zone back to a side zone / flank!
                if (treasures.Count >= 1 && (neutrals.Count >= 1 || starts.Count >= 1))
                {
                    int targetZ = neutrals.Count >= 1 ? neutrals[0].Id : starts[0].Id;
                    TryPlacePortalPair(treasures[0].Id, targetZ, H4PortalKind.OneWayIn, H4PortalKind.OneWayOut, channel: 2, guardVal: 6000);
                }
            }

            // Sea Whirlpools on ocean/island maps (2..3 whirlpools in deep interior water so ships can warp across!)
            if (tpl.EnablePortals && isOceanMap)
            {
                int whirlpoolTarget = size >= 228 ? 3 : 2;
                var whirlpools = new List<(int X, int Y)>();
                var deepCandidates = new List<(int X, int Y)>();
                foreach (var (x, y) in geom.EnumerateAllCells())
                {
                    if (!geom.IsInsideWithMargin(x, y, 8) || geom.GetTile(layer, x, y).Terrain != H4Terrain.WaterDeep) continue;
                    bool allDeep = true;
                    for (int dy = -2; dy <= 2 && allDeep; dy++)
                    for (int dx = -2; dx <= 2 && allDeep; dx++)
                        if (!geom.IsInside(x + dx, y + dy) || geom.GetTile(layer, x + dx, y + dy).Terrain != H4Terrain.WaterDeep)
                            allDeep = false;
                    if (allDeep) deepCandidates.Add((x, y));
                }
                for (int tries = 0; tries < 200 && whirlpools.Count < whirlpoolTarget && deepCandidates.Count > 0; tries++)
                {
                    var cand = deepCandidates[rng.Next(deepCandidates.Count)];
                    if (whirlpools.Any(w => (w.X - cand.X) * (w.X - cand.X) + (w.Y - cand.Y) * (w.Y - cand.Y) < 900)) continue;
                    if (waterPlaced.Any(w => (w.X - cand.X) * (w.X - cand.X) + (w.Y - cand.Y) * (w.Y - cand.Y) < 16)) continue;
                    map.Objects.Add(new H4WhirlpoolObject { X = cand.X, Y = cand.Y, Z = 0 });
                    whirlpools.Add(cand);
                    waterPlaced.Add(cand);
                }
            }
        }

        // 9b2. Place linked Hut of the Magi -> Eye of the Magi pairs (respecting Building Selector & PvP symmetry!):
        //      Eyes target real Major/Relic artifacts (Tier >= 3), Border Gates, or Obelisks!
        if (IsLandmarkEnabled(opts.EnabledBuildings, "Magi Hut & Eye") && tpl.Zones.Count >= 2)
        {
            var highTierArtIds = H4ArtifactCatalog.All.Where(a => a.Tier >= 3).Select(a => a.ArtifactId).ToHashSet();
            var magiTargets = map.Objects
                .Where(o => o.Z == 0 && o is H4AlignedObject ao && (ao.TypeName is "border_gate" or "obelisk" || (ao.TypeName == "artifact" && highTierArtIds.Contains(ao.SubTypeId))))
                .Select(o => (o.X, o.Y))
                .OrderBy(_ => rng.Next())
                .ToList();

            var hutZones = balance.EnforceBalance
                ? tpl.Zones.Where(z => z.Type == ZoneType.PlayerStart).ToList()
                : tpl.Zones.Take(2).ToList();
            int magiPairs = Math.Min(6, Math.Min(hutZones.Count, magiTargets.Count));
            for (int mp = 0; mp < magiPairs; mp++)
            {
                var hutZone = hutZones[mp];
                var hzc = zoneCenters[hutZone.Id];
                var target = magiTargets[mp];
                // Find a free dry tile right next to the rich landmark for the Eye of the Magi
                (int X, int Y)? eyeSpot = null;
                for (int rad = 1; rad <= 4 && eyeSpot == null; rad++)
                for (int dy = -rad; dy <= rad && eyeSpot == null; dy++)
                for (int dx = -rad; dx <= rad && eyeSpot == null; dx++)
                {
                    int ex = target.X + dx, ey = target.Y + dy;
                    if (geom.IsInsideWithMargin(ex, ey, 5) && !occupied[ex, ey] && !blocked[ex, ey] && !roadMask[ex, ey]
                        && geom.GetTile(layer, ex, ey).Terrain is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep))
                        eyeSpot = (ex, ey);
                }

                if (eyeSpot is { } es &&
                    TryFindZoneCellSpot(geom, zoneCells[hutZone.Id], occupied, blocked, roadMask, isBorder, hzc.X, hzc.Y, 9, 1, 1, pad: 1, rng, out var hutPos))
                {
                    var (hut, eye) = H4ObjectCatalog.CreateMagiPair(hutPos.X, hutPos.Y, es.X, es.Y, mp);
                    map.Objects.Add(hut);
                    map.Objects.Add(eye);
                    occupied[hutPos.X, hutPos.Y] = true;
                    occupied[es.X, es.Y] = true;
                }
            }
        }

        // 9c. Underground Level (Z=1) + paired Subterranean Gates + non-colliding Secret Portal Vaults!
        if (tpl.HasUnderground && map.Layers.Count >= 2)
        {
            bool useSepUg = opts.Underground?.UseSeparateSliders == true;
            double ugTreasure = useSepUg ? opts.Underground!.TreasureMultiplier : opts.TreasureMultiplier;
            double ugArtifact = useSepUg ? opts.Underground!.ArtifactMultiplier : opts.ArtifactMultiplier;
            double ugGuard    = useSepUg ? opts.Underground!.GuardMultiplier    : opts.GuardMultiplier;
            double ugDecor    = useSepUg ? opts.Underground!.DecorDensity       : opts.DecorDensity;
            bool allowUgTown  = opts.NeutralTownsOverride != 0;
            GenerateUndergroundLayer(
                map, map.Layers[1], geom, tpl, zoneCenters, zoneCells,
                occupied, blocked, roadMask, isBorder,
                antiSteal, ugTreasure, ugArtifact, ugGuard, ugDecor,
                opts.AllowedArtifactIds, opts.EnabledBuildings, isEquiProfile,
                opts.WanderingArmies, tpl.EnablePortals, opts.UndergroundStyle, rng, ref roadsPlaced, ref guardsPlaced,
                minUnusedGatewayChannel: nextGatewayChannel,
                allowNeutralTown: allowUgTown,
                biomeMatchedTowns: opts.BiomeMatchedTowns,
                spawnWeights: sharedSpawnWeights);
        }

        // === MULTI-PASS POST-GENERATION POLISH ===
        // (Coastline smoothing was already applied cleanly BEFORE water objects/shipyards/boats!)

        // Pass 2: Bridge & River Flow Clearance — remove stray decorative rock/tree/mountain blocking a bridge or river
        //         AND clear blocked[,] on freed dry tiles so Pass 5 BFS never hits phantom blocked tiles!
        var bridgeClearCells = new HashSet<(int X, int Y)>(bridgeWalkable);
        foreach (var o in map.Objects)
            if (o is H4AlignedObject ao && ao.TypeName == "bridge")
                bridgeClearCells.Add((ao.X, ao.Y));

        map.Objects.RemoveAll(o =>
        {
            if (o.Z != 0 || o is not H4AlignedObject ao || ao.TypeName != "decorative") return false;
            if (!geom.IsInside(ao.X, ao.Y)) return true;
            var t = geom.GetTile(layer, ao.X, ao.Y).Terrain;
            bool remove = false;
            if (t == H4Terrain.WaterRiver && ao.SubTypeName is "mountain" or "rock" or "tree" or "shrub")
                remove = true;
            else
            {
                foreach (var bc in bridgeClearCells)
                {
                    if (Math.Abs(ao.X - bc.X) <= 2 && Math.Abs(ao.Y - bc.Y) <= 2)
                    {
                        remove = true;
                        break;
                    }
                }
            }
            if (remove && t is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver))
            {
                blocked[ao.X, ao.Y] = false;
                occupied[ao.X, ao.Y] = false;
            }
            return remove;
        });

        // Pass 3: Guarantee NO road is ever painted on top of water/river tiles (roads stop cleanly at riverbanks & connect via bridges!)
        foreach (var (rx, ry) in geom.EnumerateAllCells())
        {
            var rt = geom.GetTile(layer, rx, ry);
            if (rt.Terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep)
                rt.Road = H4Road.None;
        }

        // Pass 4: Fair Start Equalization — top up PlayerStart zones when balanced/symmetric (strictly honoring ArtifactMultiplier & AllowedArtifacts!)
        var startZones = tpl.Zones.Where(z => z.Type == ZoneType.PlayerStart).ToList();
        var startObjCounts = new Dictionary<int, int>();
        foreach (var sz in startZones) startObjCounts[sz.Id] = 0;
        foreach (var o in map.Objects)
        {
            if (o.Z != 0 || !geom.IsInside(o.X, o.Y)) continue;
            if (o is H4AlignedObject ao && ao.TypeName == "decorative") continue;
            int zid = zoneGrid[o.X, o.Y];
            if (startObjCounts.ContainsKey(zid)) startObjCounts[zid]++;
        }
        bool isAsymOrSiege = tpl.Name.Contains("Asymmetric", StringComparison.OrdinalIgnoreCase)
            || tpl.Name.Contains("Асимметрия", StringComparison.OrdinalIgnoreCase)
            || tpl.Name.Contains("Siege", StringComparison.OrdinalIgnoreCase)
            || tpl.Name.Contains("Осада", StringComparison.OrdinalIgnoreCase);
        if (startObjCounts.Count >= 2 && (balance.EnforceBalance || !isAsymOrSiege))
        {
            var fairPool = RmgSpawnWeights.Apply(H4ObjectCatalog.ClusterPickups, sharedSpawnWeights.Pickups)
                .Where(p => hasAnyAllowedArtifact || p.TypeName is not ("random_artifact" or "magic_gem"))
                .ToArray();
            int fairW = fairPool.Sum(p => p.Weight);
            int maxStart = startObjCounts.Values.Max();
            foreach (var sz in startZones)
            {
                int deficit = maxStart - startObjCounts[sz.Id];
                int toAdd = Math.Min(4, deficit / 3);
                if (toAdd <= 0 || fairW <= 0 || !zoneCells.TryGetValue(sz.Id, out var scells) || !townGates.TryGetValue(sz.Id, out var sgate)) continue;
                for (int k = 0; k < toAdd; k++)
                {
                    if (TryFindZoneCellSpot(geom, scells, occupied, blocked, roadMask, isBorder, sgate.X, sgate.Y, 6, 1, 1, pad: 1, rng, out var bonusSpot))
                    {
                        var pickBp = PickWeighted(fairPool, fairW, rng);
                        var bTer = geom.GetTile(layer, bonusSpot.X, bonusSpot.Y).Terrain;
                        if (pickBp.TypeName == "random_artifact")
                            map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(bTer, null, 1, 2, opts.AllowedArtifactIds, rng, bonusSpot.X, bonusSpot.Y, z: 0, isEquilibris: isEquiProfile));
                        else
                            map.Objects.Add(H4ObjectCatalog.Instantiate(pickBp, bonusSpot.X, bonusSpot.Y));
                        occupied[bonusSpot.X, bonusSpot.Y] = true;
                        if (antiSteal)
                        {
                            var fProg = GetDistanceProgression(bonusSpot.X, bonusSpot.Y, sz.Type);
                            int fgVal = Math.Clamp((int)Math.Round(pickBp.Value * Math.Clamp(opts.GuardMultiplier, 0.25, 5.0) * fProg.GuardScale), 450, fProg.MaxGuardCap);
                            map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, bonusSpot.X, bonusSpot.Y, fgVal, bTer));
                            guardsPlaced++;
                        }
                        startObjCounts[sz.Id]++;
                    }
                }
            }
        }

        // Pass 4b: Artifact, Chest & Pickup Mountain/Rock Clearance (BOTH Z=0 and Z=1!)
        ResolveLootObstacleClearance(map, geom, blocked, zoneGrid, antiSteal);

        // Pass 5: BFS Unreachable Object Rescue/Prune (crosses ALL bridges via bridgeWalkable, boats, portals, and underground gates!)
        var playerStartGates = tpl.Zones
            .Where(z => z.Type == ZoneType.PlayerStart && townGates.ContainsKey(z.Id))
            .Select(z => townGates[z.Id])
            .ToList();
        var reachableMask = RescueOrPruneUnreachableObjects(map, layer, geom, blocked, playerStartGates, isOceanMap, bridgeWalkable);

        // Pass 6: Curated Sparse Dynamic Random Events (ONLY on guaranteed-reachable tiles!)
        if (opts.EnableRandomEvents)
            PopulateRandomEventsAndPandorasBoxes(map, layer, geom, tpl, occupied, blocked, roadMask, isBorder, townCentersForElevation, placedMicroInfos, opts, rng, reachableMask);

        // Pass 6a: Living World Events ("Month / Week of ...") — atmospheric global economy/realm timed events
        if (opts.EnableWorldWeeks)
            PopulateWorldWeekEvents(map, opts, rng);

        // Pass 6b: Independent Month-2 Dynamic Victory Condition (ONLY on guaranteed-reachable tiles!)
        if (opts.VictoryMode != DynamicVictoryMode.ClassicOnly)
            PopulateDynamicVictoryCondition(map, layer, geom, tpl, occupied, blocked, roadMask, isBorder, townCentersForElevation, opts, rng, reachableMask);

        // 10. Apply TerrainOverlays, RoadOverlays (using ONLY exact bridgeWalkable tiles — zero 3x3 halo bloat!)
        H4AutoTiler.ApplyAll(layer, geom, rng, townCentersForElevation, bridgeWalkable);

        // 11. Full-Connectivity Verification (honoring bridges, ships, portals & underground!) & 100-Point Map Quality Scorecard
        var allGates = townGates.Values.ToList();
        int reachableTowns = allGates.Count(g => geom.IsInside(g.X, g.Y) && reachableMask[g.X, g.Y]);

        int score = 0;
        // (a) Reachability (40 pts)
        score += allGates.Count > 0 ? (int)Math.Round(40.0 * reachableTowns / allGates.Count) : 40;
        // (b) Fair start balance (25 pts)
        if (startObjCounts.Count >= 2)
        {
            int spread = startObjCounts.Values.Max() - startObjCounts.Values.Min();
            score += Math.Max(0, 25 - spread * 2);
        }
        else score += 25;
        // (c) Adventure & Landmark richness (20 pts)
        int nonDecorCount = map.Objects.Count(o => o is not H4AlignedObject ao || ao.TypeName != "decorative");
        int ugGates = map.Objects.Count(o => o is H4SubterraneanGateObject);
        score += Math.Min(15, nonDecorCount / Math.Max(1, tpl.Zones.Count * 2));
        score += (!tpl.HasUnderground || ugGates >= 4) ? 5 : 0;
        // (d) Road & Bridge connectivity (15 pts)
        score += roadsPlaced >= tpl.Zones.Count * 15 ? 15 : Math.Min(15, roadsPlaced / Math.Max(1, tpl.Zones.Count));
        score = Math.Clamp(score, 0, 100);

        return new RmgGenerationResult(
            Map: map,
            Seed: opts.Seed,
            ZonesCount: tpl.Zones.Count,
            ObjectsPlaced: map.Objects.Count,
            RoadsPlaced: roadsPlaced,
            GuardsPlaced: guardsPlaced,
            ReachableTowns: reachableTowns,
            QualityScore: score,
            PassesEvaluated: totalPasses,
            MicroBiomes: placedMicroInfos
        );
    }

    private static bool NearRoad(bool[,] roadMask, int size, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int nx = x + dx, ny = y + dy;
            if (nx >= 0 && nx < size && ny >= 0 && ny < size && roadMask[nx, ny]) return true;
        }
        return false;
    }

    private static void MarkRect(bool[,] grid, int size, int x0, int y0, int x1, int y1)
    {
        for (int y = Math.Max(0, y0); y <= Math.Min(size - 1, y1); y++)
        for (int x = Math.Max(0, x0); x <= Math.Min(size - 1, x1); x++)
            grid[x, y] = true;
    }

    private static int CountReachablePoints(H4GridGeometry geom, bool[,] blocked, (int X, int Y) start, List<(int X, int Y)> targets)
    {
        var visited = new bool[geom.Size, geom.Size];
        var q = new Queue<(int X, int Y)>();
        if (geom.IsInside(start.X, start.Y)) { visited[start.X, start.Y] = true; q.Enqueue(start); }

        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            foreach (var (dx, dy) in H4GridGeometry.Dirs8)
            {
                int nx = x + dx, ny = y + dy;
                if (!geom.IsInside(nx, ny) || visited[nx, ny] || blocked[nx, ny]) continue;
                visited[nx, ny] = true;
                q.Enqueue((nx, ny));
            }
        }

        int count = 0;
        foreach (var t in targets)
            if (geom.IsInside(t.X, t.Y) && visited[t.X, t.Y]) count++;
        return count;
    }

    private static void SmoothZones(int[,] zoneGrid, H4GridGeometry geom, int passes)
    {
        int size = geom.Size;
        var next = new int[size, size];
        var counts = new Dictionary<int, int>(8);

        for (int pass = 0; pass < passes; pass++)
        {
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                counts.Clear();
                int selfZ = zoneGrid[x, y];
                counts[selfZ] = 1;
                foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                {
                    int nx = x + dx, ny = y + dy;
                    if (!geom.IsInside(nx, ny)) continue;
                    int nz = zoneGrid[nx, ny];
                    counts.TryGetValue(nz, out int c);
                    counts[nz] = c + 1;
                }
                int bestZ = selfZ, bestC = 0;
                foreach (var kv in counts)
                    if (kv.Value > bestC) { bestC = kv.Value; bestZ = kv.Key; }
                next[x, y] = bestC >= 5 ? bestZ : selfZ;
            }
            foreach (var (x, y) in geom.EnumerateAllCells())
                zoneGrid[x, y] = next[x, y];
        }
    }

    private static bool IsRectFree(
        H4GridGeometry geom, bool[,] occupied, bool[,] blocked, bool[,]? roadMask, bool[,]? isBorder,
        int x, int y, int w, int h, int pad)
    {
        for (int ty = y - pad; ty <= y + h - 1 + pad; ty++)
        for (int tx = x - pad; tx <= x + w - 1 + pad; tx++)
        {
            if (!geom.IsInsideWithMargin(tx, ty, 2)) return false;
            if (occupied[tx, ty] || blocked[tx, ty]) return false;
            if (isBorder != null && isBorder[tx, ty]) return false;
            if (roadMask != null && roadMask[tx, ty]) return false;
        }
        return true;
    }

    private static bool TryFindZoneCellSpot(
        H4GridGeometry geom, List<(int X, int Y)> cells, bool[,] occupied, bool[,] blocked, bool[,] roadMask, bool[,] isBorder,
        int cx, int cy, int minDist, int w, int h, int pad, Random rng, out (int X, int Y) spot)
    {
        if (cells.Count == 0) { spot = default; return false; }
        int minD2 = minDist * minDist;
        for (int tries = 0; tries < 180; tries++)
        {
            var (x, y) = cells[rng.Next(cells.Count)];
            int dx = x - cx, dy = y - cy;
            if (dx * dx + dy * dy < minD2) continue;
            if (!IsRectFree(geom, occupied, blocked, roadMask, isBorder, x, y, w, h, pad)) continue;
            if (NearRoad(roadMask, geom.Size, x, y) || NearRoad(roadMask, geom.Size, x + w - 1, y + h - 1)) continue;
            spot = (x, y);
            return true;
        }
        spot = default;
        return false;
    }

    private static bool TryFindFootprintSpot(
        H4GridGeometry geom, int[,] zoneGrid, bool[,] occupied, bool[,] blocked, bool[,] roadMask, bool[,] isBorder,
        int zoneId, int cx, int cy, int minDist, int maxDist, int w, int h, int pad, Random rng, out (int X, int Y) spot)
    {
        for (int tries = 0; tries < 140; tries++)
        {
            double angle = rng.NextDouble() * Math.PI * 2.0;
            double r = minDist + rng.NextDouble() * (maxDist - minDist);
            int x = cx + (int)Math.Round(Math.Cos(angle) * r);
            int y = cy + (int)Math.Round(Math.Sin(angle) * r);
            if (!geom.IsInsideWithMargin(x, y, 6) || zoneGrid[x, y] != zoneId) continue;
            if (!IsRectFree(geom, occupied, blocked, roadMask, isBorder, x, y, w, h, pad)) continue;
            if (NearRoad(roadMask, geom.Size, x, y) || NearRoad(roadMask, geom.Size, x + w - 1, y + h - 1)) continue;
            spot = (x, y);
            return true;
        }
        spot = default;
        return false;
    }

    private static bool TryFindSpot(
        H4GridGeometry geom, int[,] zoneGrid, bool[,] occupied, bool[,] blocked, bool[,] roadMask, bool[,] isBorder,
        int zoneId, int cx, int cy, int minDist, int maxDist, Random rng, out (int X, int Y) spot)
        => TryFindFootprintSpot(geom, zoneGrid, occupied, blocked, roadMask, isBorder, zoneId, cx, cy, minDist, maxDist, 3, 2, pad: 1, rng, out spot);

    private static (string Alignment, string DefRight, string DefLeft, H4AlignmentMask Mask) PickBiomeNativeTown(H4Terrain terrain, Random rng) => terrain switch
    {
        H4Terrain.GrassLush or H4Terrain.FieldOfGlory => H4ObjectCatalog.Towns[0], // Life (Haven)
        H4Terrain.GrassDry or H4Terrain.MagicGarden or H4Terrain.FieldOfLife => H4ObjectCatalog.Towns[4], // Nature (Preserve)
        H4Terrain.Snow or H4Terrain.Ice or H4Terrain.MagicPlains or H4Terrain.EnchantedStone => H4ObjectCatalog.Towns[1], // Order (Academy)
        H4Terrain.SwampDeep or H4Terrain.SwampShallow or H4Terrain.ScorchedEarth => H4ObjectCatalog.Towns[3], // Chaos (Asylum)
        H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.CursedGround or H4Terrain.SubterraneanRock => H4ObjectCatalog.Towns[2], // Death (Necropolis)
        H4Terrain.RoughRocky or H4Terrain.RoughSunBaked or H4Terrain.SandDesert or H4Terrain.SandBeach or H4Terrain.Dirt or H4Terrain.DirtMossy or H4Terrain.SubterraneanDirt
            => H4ObjectCatalog.Towns[5], // Might (Stronghold)
        _ => H4ObjectCatalog.Towns[rng.Next(H4ObjectCatalog.Towns.Length)]
    };

    private static double Hash2D(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        return (h & 0x00FFFFFFu) / 16777215.0;
    }

    private static double ValueNoise2D(double x, double y, int seed)
    {
        int ix = (int)Math.Floor(x);
        int iy = (int)Math.Floor(y);
        double fx = x - ix, fy = y - iy;
        double ux = fx * fx * (3.0 - 2.0 * fx);
        double uy = fy * fy * (3.0 - 2.0 * fy);
        double a = Hash2D(ix, iy, seed);
        double b = Hash2D(ix + 1, iy, seed);
        double c = Hash2D(ix, iy + 1, seed);
        double d = Hash2D(ix + 1, iy + 1, seed);
        return (a * (1.0 - ux) + b * ux) * (1.0 - uy) + (c * (1.0 - ux) + d * ux) * uy;
    }

    private static double Fbm2D(double x, double y, int seed)
    {
        double v = 0.0, amp = 0.55, freq = 1.0, norm = 0.0;
        for (int o = 0; o < 3; o++)
        {
            v += ValueNoise2D(x * freq, y * freq, seed + o * 1013) * amp;
            norm += amp;
            amp *= 0.5;
            freq *= 2.07;
        }
        return v / norm;
    }

    private static bool IsLandmarkEnabled(HashSet<string>? enabledBuildings, string key)
        => enabledBuildings == null || enabledBuildings.Contains(key);

    private static bool IsMineEnabled(HashSet<string>? enabledBuildings, RmgMineBlueprint mine)
    {
        if (enabledBuildings == null) return true;
        string key = mine.SubTypeId switch
        {
            0 => "Gold Mine",
            1 => "Sawmill",
            2 => "Ore Pit",
            3 => "Crystal Mine",
            4 => "Sulfur Mine",
            5 => "Alchemist Lab",
            6 => "Gem Mine",
            _ => ""
        };
        return key.Length == 0 || enabledBuildings.Contains(key);
    }

    private static RmgObjectBlueprint PickWeighted(RmgObjectBlueprint[] items, int totalWeight, Random rng)
    {
        int roll = rng.Next(totalWeight);
        int acc = 0;
        foreach (var item in items)
        {
            acc += item.Weight;
            if (roll < acc) return item;
        }
        return items[^1];
    }

    private static void ResolveLootObstacleClearance(H4Map map, H4GridGeometry geom, bool[,] surfBlocked, int[,]? zoneGrid = null, bool antiSteal = false)
    {
        int size = geom.Size;
        var toRemove = new HashSet<H4MapObject>();
        var bankFootprints = H4ObjectCatalog.CreatureBanks.ToDictionary(b => b.DefName, b => (b.Width, b.Height), StringComparer.OrdinalIgnoreCase);
        var powerUpFootprints = H4ObjectCatalog.PowerUpBuildings.ToDictionary(b => b.DefName, b => (b.Width, b.Height), StringComparer.OrdinalIgnoreCase);

        for (int z = 0; z < map.Layers.Count; z++)
        {
            var layer = map.Layers[z];
            var hazard = new bool[size, size];
            var taken = new bool[size, size];

            // Mark water & solid cave rock tiles as hazardous
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                var tile = geom.GetTile(layer, x, y);
                if (tile.Terrain is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver
                    || tile.CaveStone != H4CaveStone.None)
                {
                    hazard[x, y] = true;
                }
            }

            // Land loot objects (including Treasure Chest / Backpack / Mage's Chest with TypeName == "treasure",
            // excluding water-based Sea Chests!)
            static bool IsLandLootObject(H4MapObject o) => o switch
            {
                H4MaterialPileObject => true,
                H4AlignedObject ao when ao.TypeName == "treasure" && ao.SubTypeName != "sea_chest" => true,
                H4AlignedObject ao when ao.TypeName is "artifact" or "random_artifact" or "magic_gem"
                    or "medicine_wagon" or "campfire" or "corpse" => true,
                H4AlignedObject ao when ao.TypeId == 4 => true,
                _ => false
            };

            // Mark mountain, rock, wall, and ALL multi-tile building footprints so pickups NEVER clip into them!
            foreach (var o in map.Objects)
            {
                if (o.Z != z || !geom.IsInside(o.X, o.Y)) continue;

                if (o is H4AlignedObject ao && ao.TypeName is "decorative" or "system_object")
                {
                    string def = ao.DefName ?? "";
                    string sub = ao.SubTypeName ?? "";
                    bool isMountain = sub.Contains("mountain", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("mountain", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("volcano", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("crater", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("mesa", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("cliff", StringComparison.OrdinalIgnoreCase);
                    bool isRockOrWall = isMountain
                        || sub.Contains("rock", StringComparison.OrdinalIgnoreCase)
                        || sub.Contains("wall", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("rock", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("boulder", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("lava", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("geyser", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("cracks", StringComparison.OrdinalIgnoreCase)
                        || def.Contains("tree", StringComparison.OrdinalIgnoreCase);

                    if (isMountain)
                        // HoMM 4 mountains extend in +X, +Y from anchor (up to 5x5 / 6x5)
                        MarkRect(hazard, size, ao.X - 1, ao.Y - 1, ao.X + 4, ao.Y + 4);
                    else if (ao.TypeName == "system_object")
                        // Underground cave edge walls occupy their exact cell (don't inflate +-1 into narrow 2-tile corridors!)
                        hazard[ao.X, ao.Y] = true;
                    else if (isRockOrWall)
                        MarkRect(hazard, size, ao.X - 1, ao.Y - 1, ao.X + 1, ao.Y + 1);
                    continue;
                }

                taken[o.X, o.Y] = true;
                switch (o)
                {
                    case H4TownObject or H4RandomTownObject:
                        MarkRect(hazard, size, o.X - 1, o.Y - 1, o.X + 6, o.Y + 6);
                        break;
                    case H4MineObject or H4AbandonedMineObject:
                        MarkRect(hazard, size, o.X, o.Y, o.X + 2, o.Y + 2);
                        break;
                    case H4DwellingObject or H4RandomDwellingObject or H4ShipyardObject:
                        MarkRect(hazard, size, o.X, o.Y, o.X + 2, o.Y + 2);
                        break;
                    case H4SubterraneanGateObject or H4PortalObject or H4ShrineObject or H4RandomShrineObject
                         or H4SchoolObject or H4ConservatoryObject or H4PrisonObject or H4SeersHutObject
                         or H4LighthouseObject or H4WeeklyGeneratorObject:
                        MarkRect(hazard, size, o.X, o.Y, o.X + 1, o.Y + 1);
                        break;
                    case H4GarrisonObject gar:
                        if (gar.FaceRight) MarkRect(hazard, size, o.X, o.Y, o.X, o.Y + 2);
                        else MarkRect(hazard, size, o.X, o.Y, o.X + 2, o.Y);
                        break;
                    case H4AlignedObject ao2 when ao2.TypeName == "creature_bank":
                    {
                        var (bw, bh) = bankFootprints.TryGetValue(ao2.DefName ?? "", out var sz) ? sz : (3, 3);
                        MarkRect(hazard, size, o.X, o.Y, o.X + bw - 1, o.Y + bh - 1);
                        break;
                    }
                    case H4AlignedObject ao3 when powerUpFootprints.TryGetValue(ao3.DefName ?? "", out var psz):
                        MarkRect(hazard, size, o.X, o.Y, o.X + psz.Width - 1, o.Y + psz.Height - 1);
                        break;
                }
            }

            // Index neutral armies by (X, Y) so guards move cleanly alongside any rescued artifact/pickup!
            var armiesByCell = new Dictionary<(int X, int Y), List<H4ArmyObject>>();
            foreach (var o in map.Objects)
            {
                if (o.Z != z || o is not H4ArmyObject army || army.Owner != H4PlayerColor.Neutral || army.HasHero) continue;
                var key = (army.X, army.Y);
                if (!armiesByCell.TryGetValue(key, out var list))
                    armiesByCell[key] = list = new List<H4ArmyObject>();
                list.Add(army);
            }

            // Helper: ensures we never teleport loot across a wall/barrier (e.g. out of a walled mini-biome or across cave stone!)
            bool HasClearLocalLine(int x0, int y0, int x1, int y1)
            {
                int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
                if (steps <= 1) return true;
                for (int s = 1; s < steps; s++)
                {
                    int mx = (int)Math.Round(x0 + (x1 - x0) * (double)s / steps);
                    int my = (int)Math.Round(y0 + (y1 - y0) * (double)s / steps);
                    if (!geom.IsInside(mx, my)) return false;
                    var mt = geom.GetTile(layer, mx, my);
                    if (mt.CaveStone != H4CaveStone.None || mt.Terrain is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver)
                        return false;
                    if (z == 0 && surfBlocked[mx, my])
                        return false;
                }
                return true;
            }

            bool IsCleanGuardCell(int gx, int gy)
            {
                if (!geom.IsInsideWithMargin(gx, gy, 5)) return false;
                if (hazard[gx, gy] || taken[gx, gy]) return false;
                if (z == 0 && surfBlocked[gx, gy]) return false;
                var gt = geom.GetTile(layer, gx, gy);
                if (gt.CaveStone != H4CaveStone.None || gt.Road != H4Road.None) return false;
                if (gt.Terrain is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) return false;
                return true;
            }

            foreach (var o in map.Objects)
            {
                if (o.Z != z || !IsLandLootObject(o) || !geom.IsInside(o.X, o.Y)) continue;
                bool isClipped = hazard[o.X, o.Y] || (z == 0 && surfBlocked[o.X, o.Y]);
                if (!isClipped) continue;

                // Detect if this pickup has an adjacent non-anti-steal guard that also needs a clean adjacent tile!
                (int X, int Y)? adjGuardKey = null;
                List<H4ArmyObject>? adjGuardsToMove = null;
                int prefGdx = 1, prefGdy = 1;
                if (!antiSteal && !armiesByCell.ContainsKey((o.X, o.Y)))
                {
                    foreach (var (gdx, gdy) in new[] { (1, 1), (0, 1) })
                    {
                        var gk = (o.X + gdx, o.Y + gdy);
                        if (armiesByCell.TryGetValue(gk, out var ag))
                        {
                            adjGuardKey = gk;
                            adjGuardsToMove = ag;
                            prefGdx = gdx;
                            prefGdy = gdy;
                            break;
                        }
                    }
                }

                bool TryFindAdjacentGuardCell(int sx, int sy, out (int X, int Y) gSpot)
                {
                    if (IsCleanGuardCell(sx + prefGdx, sy + prefGdy))
                    {
                        gSpot = (sx + prefGdx, sy + prefGdy);
                        return true;
                    }
                    foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                    {
                        if (IsCleanGuardCell(sx + dx, sy + dy))
                        {
                            gSpot = (sx + dx, sy + dy);
                            return true;
                        }
                    }
                    gSpot = default;
                    return false;
                }

                int origZone = (z == 0 && zoneGrid != null) ? zoneGrid[o.X, o.Y] : -1;
                // Spiral outward (up to rad 6) to find nearest clean, open, dry tile in the SAME zone without crossing walls!
                // When !antiSteal and an adjacent guard exists, require a clean adjacent cell for the guard too so
                // guards NEVER get stacked directly onto the artifact/loot tile when Anti-Steal is OFF!
                (int X, int Y)? safeSpot = null;
                (int X, int Y)? safeGuardSpot = null;
                for (int rad = 1; rad <= 6 && safeSpot == null; rad++)
                for (int dy = -rad; dy <= rad && safeSpot == null; dy++)
                for (int dx = -rad; dx <= rad && safeSpot == null; dx++)
                {
                    if (Math.Abs(dx) != rad && Math.Abs(dy) != rad) continue;
                    int nx = o.X + dx, ny = o.Y + dy;
                    if (!geom.IsInsideWithMargin(nx, ny, 5)) continue;
                    if (hazard[nx, ny] || taken[nx, ny]) continue;
                    if (z == 0 && surfBlocked[nx, ny]) continue;
                    if (origZone >= 0 && zoneGrid![nx, ny] != origZone) continue;
                    var nt = geom.GetTile(layer, nx, ny);
                    if (nt.Road != H4Road.None || nt.CaveStone != H4CaveStone.None) continue;
                    if (nt.Terrain is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;
                    if (rad > 2 && !HasClearLocalLine(o.X, o.Y, nx, ny)) continue;
                    if (adjGuardsToMove != null)
                    {
                        if (!TryFindAdjacentGuardCell(nx, ny, out var gs)) continue;
                        safeGuardSpot = gs;
                    }
                    safeSpot = (nx, ny);
                }

                if (safeSpot is { } sp)
                {
                    int oldX = o.X, oldY = o.Y;
                    o.X = sp.X;
                    o.Y = sp.Y;
                    taken[sp.X, sp.Y] = true;
                    if (armiesByCell.TryGetValue((oldX, oldY), out var guards))
                    {
                        foreach (var g in guards) { g.X = sp.X; g.Y = sp.Y; }
                        armiesByCell.Remove((oldX, oldY));
                    }
                    else if (adjGuardsToMove != null && adjGuardKey is { } gk && safeGuardSpot is { } gs)
                    {
                        foreach (var g in adjGuardsToMove) { g.X = gs.X; g.Y = gs.Y; }
                        taken[gs.X, gs.Y] = true;
                        armiesByCell.Remove(gk);
                    }
                }
                else
                {
                    toRemove.Add(o);
                    if (armiesByCell.TryGetValue((o.X, o.Y), out var orphanGuards))
                    {
                        foreach (var g in orphanGuards) toRemove.Add(g);
                        armiesByCell.Remove((o.X, o.Y));
                    }
                    else if (adjGuardsToMove != null && adjGuardKey is { } gk)
                    {
                        foreach (var g in adjGuardsToMove) toRemove.Add(g);
                        armiesByCell.Remove(gk);
                    }
                }
            }
        }

        if (toRemove.Count > 0)
            map.Objects.RemoveAll(o => toRemove.Contains(o));
    }

    /// <summary>
    /// Picks a dry, unblocked, unoccupied, non-road guard tile adjacent to a building footprint
    /// [bx..bx+bw-1] x [by..by+bh-1]. MUST be called AFTER MarkRect(blocked) and BEFORE MarkRect(occupied)
    /// so the building's own occupied halo never blocks its own guard!
    /// </summary>
    private static bool TryPickBuildingGuardSpot(
        H4GridGeometry geom, H4TerrainLayer layer, bool[,] blocked, bool[,] occupied, bool[,] roadMask,
        int bx, int by, int bw, int bh, int prefX, int prefY, out (int X, int Y) spot)
    {
        bool IsValid(int x, int y)
        {
            if (!geom.IsInside(x, y) || blocked[x, y] || occupied[x, y] || roadMask[x, y]) return false;
            var ter = geom.GetTile(layer, x, y).Terrain;
            return ter is not (H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep);
        }

        if (IsValid(prefX, prefY))
        {
            spot = (prefX, prefY);
            return true;
        }

        (int X, int Y)? best = null;
        int bestD2 = int.MaxValue;
        for (int y = by - 1; y <= by + bh; y++)
        for (int x = bx - 1; x <= bx + bw; x++)
        {
            if (x >= bx && x < bx + bw && y >= by && y < by + bh) continue;
            if (!IsValid(x, y)) continue;
            int d2 = (x - prefX) * (x - prefX) + (y - prefY) * (y - prefY);
            if (d2 < bestD2)
            {
                bestD2 = d2;
                best = (x, y);
            }
        }
        if (best is { } b)
        {
            spot = b;
            return true;
        }
        spot = default;
        return false;
    }

    /// <summary>
    /// Generates visual Showcase Maps containing EVERY Base Biome (all 30 in a 6x5 grid)
    /// and EVERY Mini-Biome (in 6x6 grids across as many XL maps as needed), plus a text index guide.
    /// </summary>
}
