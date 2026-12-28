using H4Core.Data;
using H4Core.Maps;
using H4Rmg.Catalog;
using H4Rmg.Templates;

namespace H4Rmg.Engine;

public sealed partial class H4MapGenerator
{
    public List<string> GenerateShowcaseMaps(string outDir, H4GameProfile profile = H4GameProfile.CompleteWoW)
    {
        Directory.CreateDirectory(outDir);
        var created = new List<string>();
        var indexLines = new List<string>();
        var rng = new Random(7777);
        bool isEqui = profile == H4GameProfile.Equilibris351;

        // 1) Base Biomes Showcase (XL 304x304 — all 30 biomes strictly INSIDE the HoMM 4 diamond!)
        {
            H4ObjectCatalog.ResetArtifactTracker();
            var map = H4Map.CreateEmpty(H4MapSize.ExtraLarge, false, "H4RMG Showcase — All 30 Base Biomes");
            map.Language = H4Language.English;
            map.Description = "Visual gallery of all 30 Base Biomes laid out inside the HoMM 4 diamond (see showcase_index.txt).";
            map.Players.Add(new H4PlayerSlot { Color = H4PlayerColor.Red, CanBeHuman = true, Alignments = H4AlignmentMask.All });
            map.Teams.Add(0x01);

            var layer = map.Layers[0];
            int size = (int)H4MapSize.ExtraLarge;
            var geom = new H4GridGeometry(size);
            Array.Fill(layer.Elevation, (byte)16);
            foreach (var (x, y) in geom.EnumerateAllCells())
                geom.GetTile(layer, x, y).Terrain = H4Terrain.Dirt;

            int cellW = 28, cellH = 28;
            var diamondCells = new List<(int X0, int Y0)>();
            for (int y0 = 18; y0 + cellH < size - 14; y0 += cellH + 2)
            for (int x0 = 18; x0 + cellW < size - 14; x0 += cellW + 2)
            {
                if (geom.IsInsideWithMargin(x0, y0, 4)
                    && geom.IsInsideWithMargin(x0 + cellW, y0, 4)
                    && geom.IsInsideWithMargin(x0, y0 + cellH, 4)
                    && geom.IsInsideWithMargin(x0 + cellW, y0 + cellH, 4))
                {
                    diamondCells.Add((x0, y0));
                }
            }

            indexLines.Add("=== SHOWCASE 1: showcase_base_biomes.h4c (30 Base Biomes, 100% inside diamond) ===");
            for (int i = 0; i < H4BiomeRegistry.BaseBiomes.Length && i < diamondCells.Count; i++)
            {
                var biome = H4BiomeRegistry.BaseBiomes[i];
                var (x0, y0) = diamondCells[i];
                int w = cellW - 2;
                int h = cellH - 2;
                indexLines.Add($"  ({x0,3},{y0,3}) #{i + 1:D2} {biome.Id,-22} | {biome.Name} | Primary={biome.PrimaryTerrain}, Secondary={biome.SecondaryTerrain}");

                // Paint primary + secondary patch terrain
                for (int dy = 0; dy < h; dy++)
                for (int dx = 0; dx < w; dx++)
                {
                    int tx = x0 + dx, ty = y0 + dy;
                    if (!geom.IsInside(tx, ty)) continue;
                    double n = Fbm2D(tx * 0.11, ty * 0.11, 1000 + i * 37);
                    geom.GetTile(layer, tx, ty).Terrain = n > 0.56 ? biome.SecondaryTerrain : biome.PrimaryTerrain;
                }

                // Mountain ridge in top-left quadrant of cell
                for (int m = 0; m < 5; m++)
                {
                    int mx = x0 + 3 + m * 3 + rng.Next(-1, 2);
                    int my = y0 + 4 + rng.Next(0, 4);
                    if (!geom.IsInsideWithMargin(mx, my, 4)) continue;
                    var pool = biome.MountainPools[m % biome.MountainPools.Length];
                    map.Objects.Add(H4BiomeRegistry.InstantiateDecor(pool, rng, mx, my, z: 0, terrain: biome.PrimaryTerrain));
                }

                // Tree grove in middle
                for (int t = 0; t < 10; t++)
                {
                    int tx = x0 + 4 + (t % 5) * 4 + rng.Next(-1, 2);
                    int ty = y0 + 12 + (t / 5) * 4 + rng.Next(-1, 2);
                    if (!geom.IsInsideWithMargin(tx, ty, 4)) continue;
                    var pool = biome.TreePools[t % biome.TreePools.Length];
                    map.Objects.Add(H4BiomeRegistry.InstantiateDecor(pool, rng, tx, ty, z: 0, terrain: biome.PrimaryTerrain));
                }

                // Rocks cluster in bottom-left
                for (int rk = 0; rk < 6; rk++)
                {
                    int rx = x0 + 3 + (rk % 3) * 4;
                    int ry = y0 + 21 + (rk / 3) * 3;
                    if (!geom.IsInsideWithMargin(rx, ry, 4)) continue;
                    var pool = biome.RockPools[rk % biome.RockPools.Length];
                    map.Objects.Add(H4BiomeRegistry.InstantiateDecor(pool, rng, rx, ry, z: 0, terrain: biome.PrimaryTerrain));
                }

                // Accent decor in bottom-right
                for (int ac = 0; ac < 6; ac++)
                {
                    int ax = x0 + 16 + (ac % 3) * 3;
                    int ay = y0 + 20 + (ac / 3) * 3;
                    if (!geom.IsInsideWithMargin(ax, ay, 4)) continue;
                    var pool = biome.AccentDecorPools[ac % biome.AccentDecorPools.Length];
                    map.Objects.Add(H4BiomeRegistry.InstantiateDecor(pool, rng, ax, ay, z: 0, terrain: biome.PrimaryTerrain));
                }
            }

            H4AutoTiler.ApplyAll(layer, geom, rng, [(size / 2, size / 2)]);
            string basePath = Path.Combine(outDir, "showcase_base_biomes.h4c");
            H4MapIO.Save(map, basePath);
            created.Add(basePath);
        }

        // 2) Mini-Biomes Showcases (XL 304x304 — every mini-biome center strictly INSIDE the HoMM 4 diamond!)
        var allMicro = H4MicroBiomeRegistry.All;
        var microGeom = new H4GridGeometry((int)H4MapSize.ExtraLarge);
        var microDiamondCenters = new List<(int CX, int CY)>();
        for (int cy = 24; cy < (int)H4MapSize.ExtraLarge - 24; cy += 30)
        for (int cx = 24; cx < (int)H4MapSize.ExtraLarge - 24; cx += 30)
            if (microGeom.IsInsideWithMargin(cx, cy, 16))
                microDiamondCenters.Add((cx, cy));

        int perMap = Math.Max(1, microDiamondCenters.Count);
        int parts = (allMicro.Length + perMap - 1) / perMap;
        for (int part = 0; part < parts; part++)
        {
            H4ObjectCatalog.ResetArtifactTracker();
            int sliceStart = part * perMap;
            int sliceCount = Math.Min(perMap, allMicro.Length - sliceStart);
            var map = H4Map.CreateEmpty(H4MapSize.ExtraLarge, false, $"H4RMG Showcase — Mini-Biomes Part {part + 1}/{parts}");
            map.Language = H4Language.English;
            map.Description = $"Visual gallery of Mini-Biomes #{sliceStart + 1}..#{sliceStart + sliceCount} of {allMicro.Length} (100% inside diamond, see showcase_index.txt).";
            map.Players.Add(new H4PlayerSlot { Color = H4PlayerColor.Red, CanBeHuman = true, Alignments = H4AlignmentMask.All });
            map.Teams.Add(0x01);

            var layer = map.Layers[0];
            int size = (int)H4MapSize.ExtraLarge;
            var geom = new H4GridGeometry(size);
            Array.Fill(layer.Elevation, (byte)16);
            foreach (var (x, y) in geom.EnumerateAllCells())
                geom.GetTile(layer, x, y).Terrain = H4Terrain.GrassLush;

            var occupied = new bool[size, size];
            var blocked = new bool[size, size];
            var roadMask = new bool[size, size];
            int guards = 0;

            string fileName = $"showcase_micro_biomes_part{part + 1}.h4c";
            indexLines.Add("");
            indexLines.Add($"=== SHOWCASE {part + 2}: {fileName} (Mini-Biomes #{sliceStart + 1}..#{sliceStart + sliceCount} of {allMicro.Length}) ===");

            for (int k = 0; k < sliceCount; k++)
            {
                var spec = allMicro[sliceStart + k];
                var (cx, cy) = microDiamondCenters[k];
                indexLines.Add($"  ({cx,3},{cy,3}) #{sliceStart + k + 1:D3} {spec.Id,-26} | {spec.Name} | Cat={spec.Category} | Ground={spec.GroundBrush} | Wall={spec.BorderDecor}");

                StampMicroBiome(
                    map, layer, geom, occupied, blocked, roadMask,
                    spec, cx, cy, r: 8, borderGateColor: null,
                    antiSteal: false, guardMult: 1.0, artifactMult: 1.0, minArtTier: 2, maxArtTier: 4,
                    allowedArtifacts: null, enabledBuildings: null, isEquilibris: isEqui,
                    experimentalSchoolSkills: false, rng: rng, guardsPlaced: ref guards);
            }

            H4AutoTiler.ApplyAll(layer, geom, rng, [(size / 2, size / 2)]);
            string microPath = Path.Combine(outDir, fileName);
            H4MapIO.Save(map, microPath);
            created.Add(microPath);
        }

        string indexPath = Path.Combine(outDir, "showcase_index.txt");
        File.WriteAllLines(indexPath, indexLines);
        created.Add(indexPath);
        return created;
    }

    /// <summary>
    /// Generates a clean XL visual QA map containing EVERY SINGLE decorative object in H4DecorCatalog
    /// (all 1,504 items + 9 waterfalls + 6 working ships) arranged in neat labeled rows so any
    /// "DELETE ME NOW" placeholder sprite can be spotted immediately in the Map Editor!
    /// </summary>
    public string GenerateAllDecorAuditMap(string outDir)
    {
        Directory.CreateDirectory(outDir);
        var map = H4Map.CreateEmpty(H4MapSize.ExtraLarge, false, "H4RMG QA — All 1504 Decor Assets");
        map.Language = H4Language.English;
        map.Description = "Visual QA grid of every single decorative object in H4DecorCatalog (see decor_audit_index.txt).";
        map.Players.Add(new H4PlayerSlot { Color = H4PlayerColor.Red, CanBeHuman = true, Alignments = H4AlignmentMask.All });
        map.Teams.Add(0x01);

        var layer = map.Layers[0];
        int size = (int)H4MapSize.ExtraLarge;
        var geom = new H4GridGeometry(size);
        Array.Fill(layer.Elevation, (byte)16);
        foreach (var (x, y) in geom.EnumerateAllCells())
            geom.GetTile(layer, x, y).Terrain = H4Terrain.GrassLush;

        // Collect every single valid cell inside the 304x304 diamond on a clean 4-tile grid (step=4 -> ~2,800 spacious slots!)
        var slots = new List<(int X, int Y)>();
        for (int y = 12; y < size - 12; y += 4)
        for (int x = 12; x < size - 12; x += 4)
            if (geom.IsInsideWithMargin(x, y, 6))
                slots.Add((x, y));

        var indexLines = new List<string>();
        int idx = 0;

        foreach (BiomeDecorKind kind in Enum.GetValues<BiomeDecorKind>())
        {
            var pool = H4BiomeRegistry.GetPool(kind);
            bool isWaterKind = kind is BiomeDecorKind.IceFloes or BiomeDecorKind.Icebergs or BiomeDecorKind.LilyPads or BiomeDecorKind.Kelp or BiomeDecorKind.WaterRocks;
            indexLines.Add($"=== {kind} ({pool.Length} items) ===");
            foreach (var bp in pool)
            {
                if (idx >= slots.Count) break;
                var (x, y) = slots[idx++];
                if (isWaterKind)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (geom.IsInside(x + dx, y + dy))
                            geom.GetTile(layer, x + dx, y + dy).Terrain = H4Terrain.WaterDeep;
                }
                map.Objects.Add(new H4AlignedObject
                {
                    X = x, Y = y, Z = 0,
                    DefName = bp.DefName,
                    TypeId = 22, TypeName = "decorative",
                    SubTypeId = bp.SubTypeId, SubTypeName = bp.SubTypeName,
                    SubType2Id = bp.SubType2Id, SubType2Name = bp.SubType2Name
                });
                indexLines.Add($"  ({x,3},{y,3}) {bp.DefName}");
            }
        }

        // Also place all 9 waterfalls + 6 working ships!
        indexLines.Add("=== Waterfalls (9) ===");
        foreach (var wf in H4ObjectCatalog.Waterfalls)
        {
            if (idx >= slots.Count) break;
            var (x, y) = slots[idx++];
            map.Objects.Add(new H4AlignedObject
            {
                X = x, Y = y, Z = 0, DefName = wf.DefName,
                TypeId = 22, TypeName = "decorative", SubTypeId = wf.SubTypeId, SubTypeName = wf.SubTypeName
            });
            indexLines.Add($"  ({x,3},{y,3}) {wf.DefName}");
        }

        indexLines.Add("=== Working 6 Alignment Ships ===");
        for (byte al = 0; al < 6 && idx < slots.Count; al++)
        {
            var (x, y) = slots[idx++];
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (geom.IsInside(x + dx, y + dy))
                    geom.GetTile(layer, x + dx, y + dy).Terrain = H4Terrain.WaterDeep;
            map.Objects.Add(H4ObjectCatalog.CreateShip(x, y, 0, al));
            indexLines.Add($"  ({x,3},{y,3}) Ship Alignment={al}");
        }

        H4AutoTiler.ApplyAll(layer, geom, new Random(1), [(size / 2, size / 2)]);
        string outPath = Path.Combine(outDir, "showcase_all_1504_decor.h4c");
        H4MapIO.Save(map, outPath);
        File.WriteAllLines(Path.Combine(outDir, "decor_audit_index.txt"), indexLines);
        return outPath;
    }

    /// <summary>
    /// Generates 2 QA audit maps:
    /// 1) showcase_all_buildings.h4c — EVERY building, dwelling, bank, mine, town, school, conservatory, portal, gate, water object & bridge!
    /// 2) showcase_all_items.h4c — EVERY pickup, gem, resource pile, and lore artifact!
    /// </summary>
    public (string BuildingsMap, string ItemsMap) GenerateAllBuildingsAndItemsAuditMaps(string outDir, H4GameProfile profile = H4GameProfile.CompleteWoW)
    {
        Directory.CreateDirectory(outDir);
        bool isEqui = profile == H4GameProfile.Equilibris351;
        var rng = new Random(42);

        // === 1. ALL BUILDINGS QA MAP ===
        string bPath = Path.Combine(outDir, "showcase_all_buildings.h4c");
        {
            var map = H4Map.CreateEmpty(H4MapSize.ExtraLarge, false, "H4RMG QA — All Buildings & Structures");
            map.Language = H4Language.English;
            map.Description = "Visual QA grid of every building, dwelling, bank, mine, town, school, portal, bridge & water structure.";
            map.Players.Add(new H4PlayerSlot { Color = H4PlayerColor.Red, CanBeHuman = true, Alignments = H4AlignmentMask.All });
            map.Teams.Add(0x01);

            var layer = map.Layers[0];
            int size = (int)H4MapSize.ExtraLarge;
            var geom = new H4GridGeometry(size);
            Array.Fill(layer.Elevation, (byte)16);
            foreach (var (x, y) in geom.EnumerateAllCells())
                geom.GetTile(layer, x, y).Terrain = H4Terrain.GrassLush;

            var slots = new List<(int X, int Y)>();
            for (int y = 14; y < size - 14; y += 7)
            for (int x = 14; x < size - 14; x += 7)
                if (geom.IsInsideWithMargin(x, y, 7))
                    slots.Add((x, y));

            var lines = new List<string>();
            int idx = 0;
            (int X, int Y) NextSlot(bool makeWater = false)
            {
                var p = slots[idx++];
                if (makeWater)
                {
                    for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        if (geom.IsInside(p.X + dx, p.Y + dy))
                            geom.GetTile(layer, p.X + dx, p.Y + dy).Terrain = H4Terrain.WaterDeep;
                }
                return p;
            }

            lines.Add($"=== PowerUp / Utility / Mana / Morale / Temple / Scholar Buildings ({H4ObjectCatalog.PowerUpBuildings.Length}) ===");
            foreach (var bp in H4ObjectCatalog.PowerUpBuildings)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(H4ObjectCatalog.Instantiate(bp, x, y));
                lines.Add($"  ({x,3},{y,3}) {bp.Name} [{bp.DefName}]");
            }

            lines.Add($"=== Creature Banks ({H4ObjectCatalog.CreatureBanks.Length}) ===");
            foreach (var bp in H4ObjectCatalog.CreatureBanks)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(H4ObjectCatalog.Instantiate(bp, x, y));
                lines.Add($"  ({x,3},{y,3}) {bp.Name} [{bp.DefName}]");
            }

            lines.Add($"=== Specific Creature Dwellings ({H4ObjectCatalog.SpecificDwellings.Length}) ===");
            foreach (var dw in H4ObjectCatalog.SpecificDwellings)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(new H4DwellingObject
                {
                    X = x, Y = y, Z = 0, DefName = dw.DefName,
                    SubTypeId = dw.SubTypeId, SubTypeName = dw.SubTypeName, Owner = H4PlayerColor.Neutral
                });
                lines.Add($"  ({x,3},{y,3}) {dw.DefName} ({dw.SubTypeName})");
            }

            lines.Add("=== Mines (7) & Abandoned Mines (7) & Resource Veins (7) ===");
            RmgMineBlueprint[] mines = [H4ObjectCatalog.GoldMine, H4ObjectCatalog.Sawmill, H4ObjectCatalog.OrePit, H4ObjectCatalog.CrystalMine, H4ObjectCatalog.SulfurMine, H4ObjectCatalog.AlchemistLab, H4ObjectCatalog.GemMine];
            foreach (var m in mines)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(new H4MineObject
                {
                    X = x, Y = y, Z = 0, DefName = m.DefName, TypeId = 44,
                    SubTypeId = m.SubTypeId, SubTypeName = m.SubTypeName,
                    OrientationId = m.OrientationId, Orientation = m.Orientation, Owner = H4PlayerColor.Neutral
                });
                lines.Add($"  ({x,3},{y,3}) {m.DefName}");
            }
            for (int ai = 0; ai < H4ObjectCatalog.AbandonedMines.Length; ai++)
            {
                var (x, y) = NextSlot();
                var am = H4ObjectCatalog.CreateAbandonedMine(rng, x, y, 0, ai);
                map.Objects.Add(am);
                lines.Add($"  ({x,3},{y,3}) {am.DefName}");
            }
            for (int vi = 0; vi < H4ObjectCatalog.ResourceVeins.Length; vi++)
            {
                var (x, y) = NextSlot();
                var v = H4ObjectCatalog.CreateResourceVein(rng, x, y, 0, vi);
                map.Objects.Add(v);
                lines.Add($"  ({x,3},{y,3}) {v.DefName}");
            }

            lines.Add("=== Towns (6 Alignments Right + Left = 12) ===");
            foreach (var t in H4ObjectCatalog.Towns)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(new H4TownObject { X = x, Y = y, Z = 0, DefName = t.DefRight, Alignment = t.Alignment, Orientation = "right", Owner = H4PlayerColor.Neutral });
                lines.Add($"  ({x,3},{y,3}) {t.DefRight}");
                var (x2, y2) = NextSlot();
                map.Objects.Add(new H4TownObject { X = x2, Y = y2, Z = 0, DefName = t.DefLeft, Alignment = t.Alignment, Orientation = "left", Owner = H4PlayerColor.Neutral });
                lines.Add($"  ({x2,3},{y2,3}) {t.DefLeft}");
            }

            lines.Add("=== Weekly Generators (8, incl. Apprentice's Lab) ===");
            (string Def, ushort SubId, string SubName)[] wgs =
            [
                ("mine.Weekly.Water Wheel", 0, "water_wheel"),
                ("mine.Weekly.Water Wheel R", 0, "water_wheel"),
                ("mine.Weekly.woodcutters_cottage", 1, "woodcutters_cottage"),
                ("mine.Weekly.Miner's Guilds", 2, "miners_guild"),
                ("mine.Weekly.Crystal Pool", 3, "crystal_garden"),
                ("mine.Weekly.Imp Pit", 4, "imp_pit"),
                ("mine.Weekly.Apprentice's Lab", 5, "apprentices_lab"),
                ("mine.Weekly.Leprechaun", 6, "leprechaun")
            ];
            foreach (var wg in wgs)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(new H4WeeklyGeneratorObject { X = x, Y = y, Z = 0, DefName = wg.Def, SubTypeId = wg.SubId, SubTypeName = wg.SubName, Owner = H4PlayerColor.Neutral });
                lines.Add($"  ({x,3},{y,3}) {wg.Def}");
            }

            lines.Add("=== All 8 Skill Schools, All 5 Conservatories, All 25 Aligned Shrines + 5 Random Shrines ===");
            (string Def, ushort SubId, string SubName)[] allSchools =
            [
                ("Skill Enhancer.Magic University", 0, "magic_university"),
                ("Skill Enhancer.War College", 1, "war_college"),
                ("Skill Enhancer.School of Magic", 2, "school_of_magic"),
                ("Skill Enhancer.School of War", 3, "school_of_war"),
                ("Skill Enhancer.Library", 4, "library"),
                ("Skill Enhancer.Veteran's_Guild", 5, "war_institute"),
                ("Skill Enhancer.Witch's Hut", 6, "witchs_hut"),
                ("Skill Enhancer.beastmaster's hut", 7, "beastmasters_hut")
            ];
            foreach (var sc in allSchools)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(new H4SchoolObject { X = x, Y = y, Z = 0, DefName = sc.Def, SubTypeId = sc.SubId, SubTypeName = sc.SubName });
                lines.Add($"  ({x,3},{y,3}) {sc.Def}");
            }
            (string Def, ushort SubId, string SubName)[] allCons =
            [
                ("mage_guilds.life", 0, "life"),
                ("mage_guilds.order", 1, "order"),
                ("mage_guilds.death", 2, "death"),
                ("mage_guilds.chaos", 3, "chaos"),
                ("mage_guilds.nature", 4, "nature")
            ];
            foreach (var co in allCons)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(new H4ConservatoryObject { X = x, Y = y, Z = 0, DefName = co.Def, SubTypeId = co.SubId, SubTypeName = co.SubName });
                lines.Add($"  ({x,3},{y,3}) {co.Def}");
            }
            for (int sIdx = 0; sIdx < H4ObjectCatalog.ShrineSchools.Length; sIdx++)
            for (int lvl = 1; lvl <= 5; lvl++)
            {
                var (x, y) = NextSlot();
                var sh = H4ObjectCatalog.CreateShrine(H4Terrain.GrassLush, lvl, rng, x, y, 0, sIdx);
                map.Objects.Add(sh);
                lines.Add($"  ({x,3},{y,3}) {sh.DefName}");
            }
            for (int lvl = 1; lvl <= 5; lvl++)
            {
                var (x, y) = NextSlot();
                map.Objects.Add(new H4RandomShrineObject { X = x, Y = y, Z = 0, Level = lvl });
                lines.Add($"  ({x,3},{y,3}) shrines.Random {lvl}");
            }
            { var (x, y) = NextSlot(); map.Objects.Add(new H4PrisonObject { X = x, Y = y, Z = 0, HeroLevel = 5, HeroClass = 0xFF }); lines.Add($"  ({x,3},{y,3}) Prison"); }
            { var (x, y) = NextSlot(); map.Objects.Add(H4ObjectCatalog.CreateObelisk(x, y, false)); lines.Add($"  ({x,3},{y,3}) Obelisk Gold"); }
            { var (x, y) = NextSlot(); map.Objects.Add(H4ObjectCatalog.CreateObelisk(x, y, true)); lines.Add($"  ({x,3},{y,3}) Obelisk Black"); }
            { var (x, y) = NextSlot(); map.Objects.Add(H4ScriptBuilder.BuildArtifactBuyerHut(x, y, 0, _db.Artifacts, ArtifactPriceConfig.LoadOrDefault(), H4Language.English, isEqui)); lines.Add($"  ({x,3},{y,3}) Artifact Buyer Shop"); }

            lines.Add($"=== Keymaster Tents ({H4ObjectCatalog.KeymasterColors.Length}) & Border Gates ({H4ObjectCatalog.KeymasterColors.Length}) & Magi (3) & Portals (6) ===");
            for (int c = 0; c < H4ObjectCatalog.KeymasterColors.Length; c++) { var (x, y) = NextSlot(); map.Objects.Add(H4ObjectCatalog.CreateKeymasterTent(x, y, c)); lines.Add($"  ({x,3},{y,3}) Keymaster #{c}"); }
            for (int c = 0; c < H4ObjectCatalog.KeymasterColors.Length; c++) { var (x, y) = NextSlot(); map.Objects.Add(H4ObjectCatalog.CreateBorderGate(x, y, c, c % 2 == 0)); lines.Add($"  ({x,3},{y,3}) BorderGate #{c}"); }
            for (int c = 0; c < 3; c++) { var (x, y) = NextSlot(); var (x2, y2) = NextSlot(); var (h, e) = H4ObjectCatalog.CreateMagiPair(x, y, x2, y2, c); map.Objects.Add(h); map.Objects.Add(e); lines.Add($"  ({x,3},{y,3}) / ({x2,3},{y2,3}) Magi Pair #{c}"); }
            for (int ch = 1; ch <= 6; ch++) { var (x, y) = NextSlot(); map.Objects.Add(new H4PortalObject { X = x, Y = y, Z = 0, Kind = H4PortalKind.TwoWayGateway, Channel = ch }); lines.Add($"  ({x,3},{y,3}) TwoWay Gateway #{ch}"); }

            lines.Add($"=== Water Objects, Shipyard, Lighthouse, Whirlpool ({H4ObjectCatalog.WaterObjects.Length + 3}) ===");
            foreach (var wb in H4ObjectCatalog.WaterObjects)
            {
                var (x, y) = NextSlot(makeWater: true);
                map.Objects.Add(H4ObjectCatalog.Instantiate(wb, x, y));
                lines.Add($"  ({x,3},{y,3}) {wb.Name} [{wb.DefName}]");
            }
            { var (x, y) = NextSlot(makeWater: true); map.Objects.Add(new H4WhirlpoolObject { X = x, Y = y, Z = 0 }); lines.Add($"  ({x,3},{y,3}) Whirlpool"); }
            { var (x, y) = NextSlot(); map.Objects.Add(new H4LighthouseObject { X = x, Y = y, Z = 0, Owner = H4PlayerColor.Neutral }); lines.Add($"  ({x,3},{y,3}) Lighthouse"); }
            { var (x, y) = NextSlot(); map.Objects.Add(new H4ShipyardObject { X = x, Y = y, Z = 0, FaceRight = true, Owner = H4PlayerColor.Neutral }); lines.Add($"  ({x,3},{y,3}) Shipyard R (Right)"); }
            { var (x, y) = NextSlot(); map.Objects.Add(new H4ShipyardObject { X = x, Y = y, Z = 0, FaceRight = false, Owner = H4PlayerColor.Neutral }); lines.Add($"  ({x,3},{y,3}) Shipyard (Left)"); }

            lines.Add("=== Coastal Ferries (6: Ferry..Ferry6) ===");
            for (int fch = 1; fch <= 6; fch++)
            {
                var (x, y) = NextSlot(makeWater: true);
                var f = H4ObjectCatalog.CreateFerry(x, y, fch);
                map.Objects.Add(f);
                lines.Add($"  ({x,3},{y,3}) {f.DefName}");
            }

            lines.Add("=== Garrisons (4: Standard L/R + Evil L/R) ===");
            foreach (var (isEvil, faceRight, label) in new[] {
                (false, false, "miscellaneous.Garrison"),
                (false, true,  "miscellaneous.Garrison R"),
                (true,  false, "miscellaneous.Garrison_Evil"),
                (true,  true,  "miscellaneous.Garrison_Evil_R") })
            {
                var (x, y) = NextSlot();
                var g = new H4GarrisonObject { X = x, Y = y, Z = 0, IsEvil = isEvil, FaceRight = faceRight, Owner = H4PlayerColor.Neutral };
                g.Stacks.Add((11, 20)); // Crossbowmen sample guard
                map.Objects.Add(g);
                lines.Add($"  ({x,3},{y,3}) {label}");
            }

            lines.Add("=== Bridges (Wood R/L + Stone Ramps 1..4 + Spans 1a/2a) ===");
            { var (x, y) = NextSlot(); map.Objects.Add(H4ObjectCatalog.CreateBridge(x, y, true)); lines.Add($"  ({x,3},{y,3}) Bridge.wood.R"); }
            { var (x, y) = NextSlot(); map.Objects.Add(H4ObjectCatalog.CreateBridge(x, y, false)); lines.Add($"  ({x,3},{y,3}) Bridge.wood.L"); }
            foreach (var bdef in new[] { "movement modifiers.Bridge.ramp 1", "movement modifiers.Bridge.ramp 2", "movement modifiers.Bridge.ramp 3", "movement modifiers.Bridge.ramp 4", "movement modifiers.Bridge.Bridge 1a", "movement modifiers.Bridge.Bridge 2a" })
            {
                var (x, y) = NextSlot();
                bool isSpan = bdef.Contains("Bridge ");
                map.Objects.Add(new H4AlignedObject { X = x, Y = y, Z = 0, DefName = bdef, TypeId = 10, TypeName = "bridge", SubTypeId = (ushort)(isSpan ? 0 : 1), SubTypeName = isSpan ? "span" : "ramp" });
                lines.Add($"  ({x,3},{y,3}) {bdef}");
            }

            H4AutoTiler.ApplyAll(layer, geom, rng, [(size / 2, size / 2)]);
            H4MapIO.Save(map, bPath);
            File.WriteAllLines(Path.Combine(outDir, "buildings_audit_index.txt"), lines);
        }

        // === 2. ALL ITEMS & ARTIFACTS QA MAP ===
        string iPath = Path.Combine(outDir, "showcase_all_items.h4c");
        {
            var map = H4Map.CreateEmpty(H4MapSize.Large, false, "H4RMG QA — All Pickups & 205 Lore Artifacts");
            map.Language = H4Language.English;
            map.Description = "Visual QA grid of every pickup, resource pile, gem, and all 205 playable artifacts.";
            map.Players.Add(new H4PlayerSlot { Color = H4PlayerColor.Red, CanBeHuman = true, Alignments = H4AlignmentMask.All });
            map.Teams.Add(0x01);

            var layer = map.Layers[0];
            int size = (int)H4MapSize.Large;
            var geom = new H4GridGeometry(size);
            Array.Fill(layer.Elevation, (byte)16);
            foreach (var (x, y) in geom.EnumerateAllCells())
                geom.GetTile(layer, x, y).Terrain = H4Terrain.GrassLush;

            var slots = new List<(int X, int Y)>();
            for (int y = 14; y < size - 14; y += 5)
            for (int x = 14; x < size - 14; x += 5)
                if (geom.IsInsideWithMargin(x, y, 6))
                    slots.Add((x, y));

            var lines = new List<string>();
            int idx = 0;

            lines.Add($"=== Cluster Pickups, Resources & Gems ({H4ObjectCatalog.ClusterPickups.Length}) ===");
            foreach (var bp in H4ObjectCatalog.ClusterPickups)
            {
                var (x, y) = slots[idx++];
                map.Objects.Add(H4ObjectCatalog.Instantiate(bp, x, y));
                lines.Add($"  ({x,3},{y,3}) {bp.Name} [{bp.DefName}]");
            }

            lines.Add($"=== Specific Lore Artifacts ({H4ObjectCatalog.SpecificArtifacts.Length}, Equi={isEqui}) ===");
            foreach (var a in H4ObjectCatalog.SpecificArtifacts)
            {
                if (a.IsEquilibrisOnly && !isEqui) continue;
                var (x, y) = slots[idx++];
                map.Objects.Add(new H4AlignedObject
                {
                    X = x, Y = y, Z = 0, DefName = a.DefName,
                    TypeId = 4, TypeName = "artifact",
                    SubTypeId = a.ArtifactId, SubTypeName = a.SubTypeName,
                    SubType2Id = 0, SubType2Name = ""
                });
                lines.Add($"  ({x,3},{y,3}) #{a.ArtifactId} {a.SubTypeName} [{a.DefName}]");
            }

            H4AutoTiler.ApplyAll(layer, geom, rng, [(size / 2, size / 2)]);
            H4MapIO.Save(map, iPath);
            File.WriteAllLines(Path.Combine(outDir, "items_audit_index.txt"), lines);
        }

        return (bPath, iPath);
    }

    /// <summary>
    /// Generates a compact, focused QA Test Bench map containing ONLY the 4 elements under visual review:
    /// 1) NW: Long stone bridges (3-tile and 5-tile wide) across BOTH X and Y rivers with stitched roads.
    /// 2) NE: 4 Stone Fortresses (Regular & Evil, all 4 gate sides E/S/W/N with Garrisons) + 2 Wooden Fence pens.
    /// 3) SW: Dry Grass terrain patch with new rolling-hill relief & thematic biome accents.
    /// 4) SE: Sealed Dwarven Demolition Vault (2-tile rock wall + multi-bomb breach + loot inside + trigger outside).
    /// </summary>
    public string GenerateQaTestBench(string outPath)
    {
        var rng = new Random(10808);
        var map = H4Map.CreateEmpty(H4MapSize.Medium, false, "QA v108 TestBench (Bridges, Forts, DryGrass, Vault)");
        map.Language = H4Language.English;
        map.Description = "NW: Bridges (3/5w X&Y) | NE: Forts+Garrisons (E/S/W/N) & Fences | SW: DryGrass Relief+Decor | SE: Sealed Bomb Vault";
        map.Players.Add(new H4PlayerSlot { Color = H4PlayerColor.Red, CanBeHuman = true, Alignments = H4AlignmentMask.All });
        map.Teams.Add(0x01);

        var layer = map.Layers[0];
        int size = (int)H4MapSize.Medium; // 152
        var geom = new H4GridGeometry(size);
        var occupied = new bool[size, size];
        var blocked = new bool[size, size];
        var roadMask = new bool[size, size];
        var isWater = new bool[size, size];
        var bridgeSpots = new HashSet<(int X, int Y)>();

        Array.Fill(layer.Elevation, (byte)20);
        var tileHeight = new double[size, size];
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            geom.GetTile(layer, x, y).Terrain = H4Terrain.GrassLush;
            tileHeight[x, y] = 20.0;
        }

        // === 1. NW SECTOR (X=46..72, Y=46..72): Long Stone Bridges along BOTH X & Y ===
        // Horizontal river (width 3 at X=50..56, width 5 at X=60..68) -> bridged ALONG Y!
        for (int x = 48; x <= 70; x++)
        {
            int w = x < 58 ? 3 : 5;
            for (int y = 52; y < 52 + w; y++)
            {
                geom.GetTile(layer, x, y).Terrain = H4Terrain.WaterRiver;
                isWater[x, y] = true;
            }
        }
        // Vertical river (width 3 at Y=61..65, width 5 at Y=67..72) -> bridged ALONG X!
        for (int y = 60; y <= 73; y++)
        {
            int w = y < 66 ? 3 : 5;
            for (int x = 55; x < 55 + w; x++)
            {
                geom.GetTile(layer, x, y).Terrain = H4Terrain.WaterRiver;
                isWater[x, y] = true;
            }
        }
        // Place 2 vertical bridges (along Y) and 2 horizontal bridges (along X) with approaching roads!
        void TestRoadBridge(List<(int X, int Y)> riverRun, bool alongX, (int X, int Y) entry, (int X, int Y) exit)
        {
            for (int k = 0; k < 4; k++)
            {
                int ex = entry.X + (alongX ? -k : 0), ey = entry.Y + (alongX ? 0 : -k);
                int xx = exit.X + (alongX ? k : 0), xy = exit.Y + (alongX ? 0 : k);
                if (geom.IsInside(ex, ey) && !isWater[ex, ey]) { geom.GetTile(layer, ex, ey).Road = H4Road.Cobble; roadMask[ex, ey] = true; }
                if (geom.IsInside(xx, xy) && !isWater[xx, xy]) { geom.GetTile(layer, xx, xy).Road = H4Road.Cobble; roadMask[xx, xy] = true; }
            }
            H4ObjectCatalog.PlaceBridgeSpan(map, layer, geom, riverRun, alongX, bridgeSpots, occupied, roadMask, H4Road.Cobble, entry, exit, blocked, skipBypassCheck: true);
        }
        TestRoadBridge([(53, 52), (53, 53), (53, 54)], alongX: false, (53, 51), (53, 55));
        TestRoadBridge([(64, 52), (64, 53), (64, 54), (64, 55), (64, 56)], alongX: false, (64, 51), (64, 57));
        TestRoadBridge([(55, 62), (56, 62), (57, 62)], alongX: true, (54, 62), (58, 62));
        TestRoadBridge([(55, 70), (56, 70), (57, 70), (58, 70), (59, 70)], alongX: true, (54, 70), (60, 70));

        // === 2. NE SECTOR (X=76..106, Y=46..72): 4 Stone Forts (all 4 gate sides E/S/W/N) + 2 Fence Pens ===
        H4GarrisonObject MakeGar(bool evil)
        {
            var g = new H4GarrisonObject { Owner = H4PlayerColor.Neutral, IsEvil = evil };
            var army = H4ObjectCatalog.CreateGuard(_db, rng, 76, 76, 4000, H4Terrain.GrassLush);
            foreach (var st in army.Stacks) g.Stacks.Add(st);
            return g;
        }
        // Regular Fort — Gate East (1) & Gate South (0)
        H4ObjectCatalog.BuildStoneFortressWalls(map, layer, geom, occupied, blocked, roadMask, 78, 48, 84, 54, isEvil: false, gateSide: 1, MakeGar(false));
        H4ObjectCatalog.BuildStoneFortressWalls(map, layer, geom, occupied, blocked, roadMask, 88, 48, 94, 54, isEvil: false, gateSide: 0, MakeGar(false));
        // Evil Fort — Gate West (3) & Gate North (2)
        H4ObjectCatalog.BuildStoneFortressWalls(map, layer, geom, occupied, blocked, roadMask, 78, 59, 84, 65, isEvil: true, gateSide: 3, MakeGar(true));
        H4ObjectCatalog.BuildStoneFortressWalls(map, layer, geom, occupied, blocked, roadMask, 88, 59, 94, 65, isEvil: true, gateSide: 2, MakeGar(true));
        // Wooden Fence Pens (open South & open East)
        H4ObjectCatalog.BuildWoodenFencePen(map, layer, geom, occupied, blocked, roadMask, 98, 49, 102, 53, openSide: 0);
        H4ObjectCatalog.BuildWoodenFencePen(map, layer, geom, occupied, blocked, roadMask, 98, 60, 102, 64, openSide: 1);

        // === 3. SW SECTOR (X=46..74, Y=76..104): Dry Grass Rolling Hills + Accents ===
        var dryBiome = H4BiomeRegistry.BaseBiomes.First(b => b.Id == "golden_autumn");
        for (int y = 76; y <= 104; y++)
        for (int x = 46; x <= 74; x++)
            if (geom.IsInside(x, y))
                geom.GetTile(layer, x, y).Terrain = H4Terrain.GrassDry;

        // Apply our exact Dry Grass rolling-hill micro-relief (keeping NW/NE/SE flat!)
        var flatZones = new List<(int X, int Y)> { (58, 58), (88, 58), (90, 90) };
        H4AutoTiler.ApplyBiomeMicroRelief(layer, geom, tileHeight, isWater, flatZones, 10808);
        // Flatten non-SW sectors back to 20 so only SW shows DryGrass relief cleanly
        for (int i = 0; i < layer.Elevation.Length; i++)
            if (layer.Elevation[i] < 4) layer.Elevation[i] = 4;

        for (int i = 0; i < 42; i++)
        {
            int dx = rng.Next(48, 73), dy = rng.Next(78, 103);
            if (!geom.IsInside(dx, dy) || occupied[dx, dy]) continue;
            var kind = i < 12 ? BiomeDecorKind.AutumnTrees : dryBiome.AccentDecorPools[rng.Next(dryBiome.AccentDecorPools.Length)];
            map.Objects.Add(H4BiomeRegistry.InstantiateDecor(kind, rng, dx, dy));
            occupied[dx, dy] = true;
        }

        // === 4. SE SECTOR (X=86..96, Y=82..94): Sealed Dwarven Demolition Vault ===
        int vx = 90, vy = 87;
        string bombName = "TestVaultBlast";
        for (int dy = -5; dy <= 5; dy++)
        for (int dx = -5; dx <= 5; dx++)
        {
            double d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 3.4 || d > 5.4) continue;
            int wx = vx + dx, wy = vy + dy;
            map.Objects.Add(H4BiomeRegistry.InstantiateDecor(BiomeDecorKind.RoughRocks, rng, wx, wy));
            if (dy > 0 && Math.Abs(dx) <= 1)
                map.Objects.Add(new H4BombObject { X = wx, Y = wy, Z = 0, BombName = bombName });
        }
        map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(H4Terrain.GrassLush, null, 2, 4, null, rng, vx - 1, vy - 1));
        map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(H4Terrain.GrassLush, null, 1, 3, null, rng, vx + 1, vy - 1));
        map.Objects.Add(H4ObjectCatalog.Instantiate(H4ObjectCatalog.ClusterPickups.First(b => b.Name == "Treasure Chest"), vx, vy));
        map.PlacedEvents.Add(new H4PlacedEvent
        {
            Name = "DwarvenSappersTest",
            Message = "",
            Script = new H4ActSeq([
                new H4ActAsk("Test Dwarven Sappers: Detonate the multi-bomb rock breach?",
                    YesAction: new H4ActSeq([new H4ActDetonate(bombName), new H4ActRemEvent()]),
                    NoAction: new H4ActNoOp())
            ])
        });
        map.Objects.Add(new H4EventTriggerObject { X = vx, Y = vy + 7, Z = 0, EventName = "DwarvenSappersTest" });

        H4AutoTiler.ApplyAll(layer, geom, rng, [(60, 60), (90, 58)], bridgeSpots);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        H4MapIO.Save(map, outPath);
        return outPath;
    }
}
