using H4Core.Data;
using H4Core.Maps;
using H4Rmg.Catalog;
using H4Rmg.Templates;

namespace H4Rmg.Engine;

public sealed partial class H4MapGenerator
{
    private int StampMicroBiome(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom,
        bool[,] occupied, bool[,] blocked, bool[,] roadMask,
        H4MicroBiomeSpec spec, int cx, int cy, int r, int? borderGateColor,
        bool antiSteal, double guardMult, double artifactMult, int minArtTier, int maxArtTier,
        HashSet<int>? allowedArtifacts, HashSet<string>? enabledBuildings, bool isEquilibris,
        bool experimentalSchoolSkills, Random rng, ref int guardsPlaced, int maxGuardCap = 35000,
        RmgSpawnWeights? spawnWeights = null)
    {
        int size = geom.Size;
        double phase = rng.NextDouble() * 6.28;
        double rot = rng.NextDouble() * Math.PI;
        double cosR = Math.Cos(rot), sinR = Math.Sin(rot);
        // Pick an entrance sector facing OPEN ground (away from adjacent chained mini-biome walls!)
        int entryAngleSector = rng.Next(4); // 0=S, 1=E, 2=N, 3=W
        var openSectors = new List<int>(4);
        (int Dx, int Dy)[] sectorDirs = [(0, 1), (1, 0), (0, -1), (-1, 0)];
        for (int s = 0; s < 4; s++)
        {
            int ex = cx + sectorDirs[s].Dx * (r + 2);
            int ey = cy + sectorDirs[s].Dy * (r + 2);
            if (geom.IsInsideWithMargin(ex, ey, 5) && !blocked[ex, ey] && !occupied[ex, ey] &&
                geom.GetTile(layer, ex, ey).Terrain is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver))
                openSectors.Add(s);
        }
        if (openSectors.Count > 0)
            entryAngleSector = openSectors[rng.Next(openSectors.Count)];

        // Pick 1 of 5 distinct procedural shapes so mini-biomes NEVER look like identical circles!
        // 0 = Rotated Oval Valley, 1 = Fortified Bastion Courtyard, 2 = Multi-Lobe Clover Glade,
        // 3 = Crescent/Asymmetric Cove, 4 = Organic Irregular Valley / Forest Maze
        int shapeKind = spec.Style == MicroBiomeStyle.ForestMaze ? 4
            : (spec.Category is "Arcane" or "Market" or "Vault" or "War") ? (rng.NextDouble() < 0.6 ? 1 : 0)
            : rng.Next(5);
        int scanR = (int)Math.Ceiling(r * 1.25);

        double ShapeNormDist(int dx, int dy)
        {
            double rx = dx * cosR - dy * sinR;
            double ry = dx * sinR + dy * cosR;
            double ang = Math.Atan2(dy, dx);
            return shapeKind switch
            {
                0 => Math.Sqrt((rx / (r * 1.18)) * (rx / (r * 1.18)) + (ry / (r * 0.82)) * (ry / (r * 0.82))),
                1 => (Math.Abs(rx) + Math.Abs(ry)) / (r * 1.28) * 0.65 + Math.Max(Math.Abs(rx), Math.Abs(ry)) / (r * 0.96) * 0.35,
                2 => Math.Sqrt(dx * dx + dy * dy) / (r * (0.94 + 0.20 * Math.Sin(ang * 3.0 + phase) + 0.08 * Math.Cos(ang * 2.0 - phase))),
                3 => Math.Sqrt((rx / (r * 1.16)) * (rx / (r * 1.16)) + ((ry + r * 0.16 * Math.Sin(rx * 0.22)) / (r * 0.84)) * ((ry + r * 0.16 * Math.Sin(rx * 0.22)) / (r * 0.84))),
                _ => Math.Sqrt(dx * dx + dy * dy) / (r * (0.96 + 0.15 * Math.Sin(ang * 3.0 + phase) + 0.10 * Math.Cos(ang * 5.0 + phase * 0.7)))
            };
        }

        // 1. Paint distinct signature terrain inside the shaped clearing (UNLESS KeepHostTerrain is set — blends seamlessly!)
        if (!spec.KeepHostTerrain)
        {
            for (int dy = -scanR; dy <= scanR; dy++)
            for (int dx = -scanR; dx <= scanR; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if (!geom.IsInsideWithMargin(x, y, 4) || roadMask[x, y]) continue;
                var tile = geom.GetTile(layer, x, y);
                if (tile.Terrain is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;

                if (ShapeNormDist(dx, dy) <= 1.0)
                    tile.Terrain = spec.GroundBrush;
            }
        }

        // 2. Open Scenic / Dense Passable Woods vs Stone Fortress Walls vs Walled Treasure Vaults:
        bool isOpenScenic = spec.Style is MicroBiomeStyle.DensePassableWoods or MicroBiomeStyle.OpenScenic;
        bool placedFortressGarrison = false;
        (int X, int Y)? exactEntrySpot = null;
        if (isOpenScenic && spec.BorderDecor == BiomeDecorKind.Walls)
        {
            // Clean rectangular Wooden Fence Pasture (Walls.Fence.Top/Right/Left/Bottom + NE/SW/SE/NW)!
            int halfW = Math.Clamp(r - 1, 3, 5);
            int halfH = Math.Clamp(r - 1, 3, 5);
            H4ObjectCatalog.BuildWoodenFencePen(
                map, layer, geom, occupied, blocked, roadMask,
                cx - halfW, cy - halfH, cx + halfW, cy + halfH, openSide: entryAngleSector);
            // Sprinkle a few thematic accents (animals/flowers) inside the pasture
            for (int dy = -halfH + 1; dy <= halfH - 1; dy++)
            for (int dx = -halfW + 1; dx <= halfW - 1; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if (!geom.IsInsideWithMargin(x, y, 5) || occupied[x, y] || blocked[x, y] || roadMask[x, y]) continue;
                if (rng.NextDouble() < 0.22)
                {
                    map.Objects.Add(H4BiomeRegistry.InstantiateDecor(spec.AccentDecor, rng, x, y));
                    occupied[x, y] = true;
                }
            }
        }
        else if (isOpenScenic)
        {
            // NO impassable 2-tile perimeter wall! Populate lush, natural, PASSABLE groves, farms, gardens, ruins, or dunes!
            bool isWoods = spec.Style == MicroBiomeStyle.DensePassableWoods;
            double trailAngle = rng.NextDouble() * Math.PI;
            double tCos = Math.Cos(trailAngle), tSin = Math.Sin(trailAngle);

            for (int dy = -scanR; dy <= scanR; dy++)
            for (int dx = -scanR; dx <= scanR; dx++)
            {
                double nd = ShapeNormDist(dx, dy);
                if (nd > 1.05) continue;
                int x = cx + dx, y = cy + dy;
                if (!geom.IsInsideWithMargin(x, y, 5) || roadMask[x, y] || occupied[x, y] || blocked[x, y]) continue;
                var tile = geom.GetTile(layer, x, y);
                if (tile.Terrain is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;

                // Keep a natural 2-tile-wide walkable trail/clearing through the middle so heroes ALWAYS ride freely through!
                double distFromTrail = Math.Abs(dx * (-tSin) + dy * tCos);
                if (distFromTrail < 1.6 || (dx * dx + dy * dy) <= 6) continue;

                if (isWoods)
                {
                    // Dense passable forest canopy (42% trees in natural clusters with walkable glades + undergrowth!)
                    double cluster = Math.Sin((x + y) * 0.45 + phase) * Math.Cos((x - y) * 0.35 - phase);
                    if (cluster > -0.15 && rng.NextDouble() < 0.46)
                    {
                        map.Objects.Add(H4BiomeRegistry.InstantiateDecor(spec.BorderDecor, rng, x, y));
                        occupied[x, y] = true;
                        blocked[x, y] = true;
                    }
                    else if (rng.NextDouble() < 0.22)
                    {
                        map.Objects.Add(H4BiomeRegistry.InstantiateDecor(spec.AccentDecor, rng, x, y));
                        occupied[x, y] = true;
                    }
                }
                else
                {
                    // Open living landmark (farmhouses + animals, gardens + flowers, ruined columns, geysers, dunes)
                    if (nd >= 0.55 && rng.NextDouble() < 0.28)
                    {
                        map.Objects.Add(H4BiomeRegistry.InstantiateDecor(spec.BorderDecor, rng, x, y));
                        occupied[x, y] = true;
                        if (spec.BorderDecor is BiomeDecorKind.Farms or BiomeDecorKind.BurnedBuildings or BiomeDecorKind.Walls or BiomeDecorKind.RoughRocks)
                            blocked[x, y] = true;
                    }
                    else if (rng.NextDouble() < 0.24)
                    {
                        map.Objects.Add(H4BiomeRegistry.InstantiateDecor(spec.AccentDecor, rng, x, y));
                        occupied[x, y] = true;
                    }
                }
            }
        }
        else if (spec.BorderDecor == BiomeDecorKind.Walls)
        {
            // True Straight-Lined Stone Fortress Courtyard (4 corner towers .03, straight .01/.02 walls,
            // and a clean 3-tile entrance gap with optional real Garrison or Border Gate!)
            int halfW = Math.Clamp(r, 3, 6);
            int halfH = Math.Clamp(r, 3, 6);
            bool isEvilWall = spec.GroundBrush is H4Terrain.CursedGround or H4Terrain.VolcanicHot
                or H4Terrain.VolcanicCool or H4Terrain.ScorchedEarth or H4Terrain.SwampDeep;

            H4GarrisonObject? gateGarrison = null;
            if (borderGateColor == null && spec.GuardValue >= 4500)
            {
                int gVal = Math.Clamp((int)Math.Round(spec.GuardValue * guardMult), 1000, Math.Max(1500, maxGuardCap));
                var guardArmy = H4ObjectCatalog.CreateGuard(_db, rng, cx, cy, gVal, spec.GroundBrush);
                gateGarrison = new H4GarrisonObject { Owner = H4PlayerColor.Neutral, IsEvil = isEvilWall };
                foreach (var st in guardArmy.Stacks) gateGarrison.Stacks.Add(st);
            }

            H4ObjectCatalog.BuildStoneFortressWalls(
                map, layer, geom, occupied, blocked, roadMask,
                cx - halfW, cy - halfH, cx + halfW, cy + halfH,
                isEvilWall, entryAngleSector, gateGarrison);
            if (gateGarrison != null && map.Objects.Contains(gateGarrison))
            {
                placedFortressGarrison = true;
                guardsPlaced++;
            }

            int fortGx = entryAngleSector switch { 1 => cx + halfW, 3 => cx - halfW, _ => cx };
            int fortGy = entryAngleSector switch { 0 => cy + halfH, 2 => cy - halfH, _ => cy };
            exactEntrySpot = (fortGx, fortGy);
            if (borderGateColor is int kc)
            {
                if (geom.IsInsideWithMargin(fortGx, fortGy, 5) && !roadMask[fortGx, fortGy])
                {
                    bool fr = entryAngleSector is 1 or 3;
                    int outDx = entryAngleSector == 1 ? 1 : entryAngleSector == 3 ? -1 : 0;
                    int outDy = entryAngleSector == 0 ? 1 : entryAngleSector == 2 ? -1 : 0;
                    // Clear any stray mountains/rocks/trees choking the Border Gate approach!
                    map.Objects.RemoveAll(o => o.Z == 0 && o is H4AlignedObject ao && ao.TypeName == "decorative"
                        && ao.SubTypeName is "mountain" or "rock" or "tree" or "shrub"
                        && Math.Abs(ao.X - fortGx) <= 2 && Math.Abs(ao.Y - fortGy) <= 2);
                    for (int step = -1; step <= 2; step++)
                    {
                        int ax = fortGx + outDx * step, ay = fortGy + outDy * step;
                        if (geom.IsInside(ax, ay)) blocked[ax, ay] = false;
                    }
                    map.Objects.Add(H4ObjectCatalog.CreateBorderGate(fortGx, fortGy, kc, faceRight: fr));
                    for (int gi = -1; gi <= 1; gi++)
                    {
                        int bx = fr ? fortGx : fortGx + gi;
                        int by = fr ? fortGy + gi : fortGy;
                        if (geom.IsInside(bx, by)) occupied[bx, by] = true;
                    }
                }
            }
        }
        else
        {
        // Walled Adventure Vault: 100% LEAK-PROOF 2-tile-thick topological perimeter wall hugging its exact geometry,
        // with a clean 5-tile guarded entrance (or colored Border Gate!).
        bool isMaze = spec.Style == MicroBiomeStyle.ForestMaze;
        BiomeDecorKind wallKind = spec.BorderDecor switch
        {
            BiomeDecorKind.Flowers or BiomeDecorKind.Mushrooms or BiomeDecorKind.Stumps or BiomeDecorKind.Skeletons or BiomeDecorKind.Cacti
                => spec.GroundBrush switch
                {
                    H4Terrain.Snow or H4Terrain.Ice => BiomeDecorKind.SnowRocks,
                    H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.ScorchedEarth => BiomeDecorKind.LavaRocks,
                    H4Terrain.CursedGround => BiomeDecorKind.DeadTrees,
                    H4Terrain.SwampDeep or H4Terrain.SwampShallow => BiomeDecorKind.SwampTrees,
                    H4Terrain.SandDesert => BiomeDecorKind.DesertTrees,
                    _ => BiomeDecorKind.GrassTrees
                },
            _ => spec.BorderDecor
        };

        int maskR = scanR + 3;
        int maskDim = maskR * 2 + 1;
        var insideMask = new bool[maskDim, maskDim];
        var ring1 = new bool[maskDim, maskDim];
        var ring2 = new bool[maskDim, maskDim];
        for (int dy = -maskR; dy <= maskR; dy++)
        for (int dx = -maskR; dx <= maskR; dx++)
            insideMask[dx + maskR, dy + maskR] = ShapeNormDist(dx, dy) <= 1.0;

        // Ring 1: exact 8-connected exterior boundary (mathematically 4-connected -> ZERO diagonal leaks!)
        for (int dy = -maskR + 1; dy <= maskR - 1; dy++)
        for (int dx = -maskR + 1; dx <= maskR - 1; dx++)
        {
            if (insideMask[dx + maskR, dy + maskR]) continue;
            foreach (var (nx, ny) in H4GridGeometry.Dirs8)
            {
                if (insideMask[dx + nx + maskR, dy + ny + maskR])
                {
                    ring1[dx + maskR, dy + maskR] = true;
                    break;
                }
            }
        }
        // Ring 2: outer reinforcement (4-connected to Ring 1) so no thin tree/rock edge can ever be squeezed through
        for (int dy = -maskR + 1; dy <= maskR - 1; dy++)
        for (int dx = -maskR + 1; dx <= maskR - 1; dx++)
        {
            if (insideMask[dx + maskR, dy + maskR] || ring1[dx + maskR, dy + maskR]) continue;
            foreach (var (nx, ny) in H4GridGeometry.Dirs4)
            {
                if (ring1[dx + nx + maskR, dy + ny + maskR])
                {
                    ring2[dx + maskR, dy + maskR] = true;
                    break;
                }
            }
        }

        for (int dy = -maskR + 1; dy <= maskR - 1; dy++)
        for (int dx = -maskR + 1; dx <= maskR - 1; dx++)
        {
            int x = cx + dx, y = cy + dy;
            if (!geom.IsInsideWithMargin(x, y, 5) || roadMask[x, y] || blocked[x, y] || occupied[x, y]) continue;
            var tile = geom.GetTile(layer, x, y);
            if (tile.Terrain is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;

            double nd = ShapeNormDist(dx, dy);
            bool onOuterRim = ring1[dx + maskR, dy + maskR] || ring2[dx + maskR, dy + maskR];
            bool onInnerMazeRing = isMaze && r >= 7 && nd >= 0.46 && nd <= 0.64;
            if (!onOuterRim && !onInnerMazeRing) continue;

            int gapSector = onInnerMazeRing ? (entryAngleSector + 2) % 4 : entryAngleSector;
            // Tight 3-tile entrance gap (|offset| <= 1) so a Border Gate or Guard's 3x3 ZoC genuinely seals the entrance!
            bool isGap = gapSector switch
            {
                0 => dy > 0 && Math.Abs(dx) <= 1,
                1 => dx > 0 && Math.Abs(dy) <= 1,
                2 => dy < 0 && Math.Abs(dx) <= 1,
                _ => dx < 0 && Math.Abs(dy) <= 1
            };
            if (isGap) continue;

            map.Objects.Add(H4BiomeRegistry.InstantiateDecor(wallKind, rng, x, y, z: 0, terrain: tile.Terrain));
            occupied[x, y] = true;
            blocked[x, y] = true;
        }

        // Raycast along entryAngleSector to find the EXACT perimeter gap position for ovals/clovers/crescents!
        int rayDx = entryAngleSector == 1 ? 1 : entryAngleSector == 3 ? -1 : 0;
        int rayDy = entryAngleSector == 0 ? 1 : entryAngleSector == 2 ? -1 : 0;
        int wallStep = Math.Max(2, r - 1);
        for (int step = 2; step <= scanR + 2; step++)
        {
            if (ShapeNormDist(rayDx * step, rayDy * step) > 1.0)
            {
                wallStep = step;
                break;
            }
        }
        int entryGx = cx + rayDx * wallStep;
        int entryGy = cy + rayDy * wallStep;
        exactEntrySpot = (entryGx, entryGy);

        // Place colored Border Gate right in the 3-tile entrance gap if this mini-biome is keymaster-locked!
        if (borderGateColor is int kc)
        {
            if (geom.IsInsideWithMargin(entryGx, entryGy, 5) && !roadMask[entryGx, entryGy])
            {
                bool faceRight = entryAngleSector is 1 or 3;
                // Clear any existing mountains/rocks/trees inside the gate opening & 2-tile approach so gates are NEVER buried in rocks!
                map.Objects.RemoveAll(o => o.Z == 0 && o is H4AlignedObject ao && ao.TypeName == "decorative"
                    && ao.SubTypeName is "mountain" or "rock" or "tree" or "shrub"
                    && Math.Abs(ao.X - entryGx) <= 2 && Math.Abs(ao.Y - entryGy) <= 2);
                for (int step = -1; step <= 2; step++)
                {
                    int ax = entryGx + rayDx * step, ay = entryGy + rayDy * step;
                    if (geom.IsInside(ax, ay)) blocked[ax, ay] = false;
                }
                map.Objects.Add(H4ObjectCatalog.CreateBorderGate(entryGx, entryGy, kc, faceRight));
                for (int gi = -1; gi <= 1; gi++)
                {
                    int bx = faceRight ? entryGx : entryGx + gi;
                    int by = faceRight ? entryGy + gi : entryGy;
                    if (geom.IsInside(bx, by)) occupied[bx, by] = true;
                }
            }
        }
        } // end else (Walled Adventure Vault)

        // 3. Place the lore buildings, treasures, artifacts, shrines, banks, or dwellings inside
        //    with FULL footprint collision checks + interior fallback search so walled vaults are NEVER empty!
        int spread = r >= 8 ? 4 : 3;
        (int Dx, int Dy)[] slots = [(0, 0), (-spread, -2), (spread, -2), (-spread, 2), (spread, 2), (0, -spread), (0, spread)];
        bool TryPickInteriorRect(int prefX, int prefY, int w, int h, int pad, out (int X, int Y) pos)
        {
            if (IsRectFree(geom, occupied, blocked, roadMask, null, prefX, prefY, w, h, pad: pad))
            {
                pos = (prefX, prefY);
                return true;
            }
            // Fallback: scan interior clearing cells within ShapeNormDist <= 0.78!
            for (int tryPad = pad; tryPad >= 0; tryPad--)
            {
                for (int rad = 1; rad <= Math.Max(3, r - 2); rad++)
                for (int dy = -rad; dy <= rad; dy++)
                for (int dx = -rad; dx <= rad; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != rad) continue;
                    if (ShapeNormDist(dx, dy) > 0.78) continue;
                    int tx = cx + dx, ty = cy + dy;
                    if (IsRectFree(geom, occupied, blocked, roadMask, null, tx, ty, w, h, pad: tryPad))
                    {
                        pos = (tx, ty);
                        return true;
                    }
                }
            }
            pos = default;
            return false;
        }
        int slotIdx = 0;
        (int X, int Y)? primaryLootPos = null;
        foreach (string tag in spec.BuildingTags)
        {
            if (slotIdx >= slots.Length) break;
            var (sdx, sdy) = slots[slotIdx++];
            int bx = cx + sdx, by = cy + sdy;

            switch (tag)
            {
                case "shrine1":
                case "shrine2":
                case "shrine3":
                case "shrine4":
                case "shrine5":
                    if (!TryPickInteriorRect(bx, by, 2, 2, pad: 1, out var shP)) continue;
                    bx = shP.X; by = shP.Y;
                    int slvl = tag[^1] - '0';
                    map.Objects.Add(H4ObjectCatalog.CreateShrine(spec.GroundBrush, slvl, rng, bx, by, z: 0));
                    MarkRect(blocked, size, bx, by, bx + 1, by + 1);
                    MarkRect(occupied, size, bx - 1, by - 1, bx + 2, by + 2);
                    break;
                case "conservatory":
                    if (!IsLandmarkEnabled(enabledBuildings, "Outdoor Mage Guilds")) continue;
                    if (!TryPickInteriorRect(bx, by, 2, 2, pad: 1, out var coP)) continue;
                    bx = coP.X; by = coP.Y;
                    map.Objects.Add(H4ObjectCatalog.CreateConservatory(spec.GroundBrush, rng, bx, by, z: 0));
                    MarkRect(blocked, size, bx, by, bx + 1, by + 1);
                    MarkRect(occupied, size, bx - 1, by - 1, bx + 2, by + 2);
                    break;
                case "beastmaster":
                    if (!IsLandmarkEnabled(enabledBuildings, "Skill Schools")) continue;
                    if (!TryPickInteriorRect(bx, by, 2, 2, pad: 1, out var bmP)) continue;
                    bx = bmP.X; by = bmP.Y;
                    byte[] bmMask = experimentalSchoolSkills
                        ? [0x00, 0x0F, 0xFE, 0x1F, 0x00, 0x00]
                        : [0x00, 0x0F, 0x00, 0x00, 0x00, 0x00];
                    map.Objects.Add(new H4SchoolObject { X = bx, Y = by, Z = 0, DefName = "Skill Enhancer.beastmaster's hut", SubTypeId = 7, SubTypeName = "beastmasters_hut", SkillMask = bmMask });
                    MarkRect(blocked, size, bx, by, bx + 1, by + 1);
                    MarkRect(occupied, size, bx - 1, by - 1, bx + 2, by + 2);
                    break;
                case "abandoned_mine":
                    if (!TryPickInteriorRect(bx, by, 3, 2, pad: 1, out var amP)) continue;
                    bx = amP.X; by = amP.Y;
                    map.Objects.Add(H4ObjectCatalog.CreateAbandonedMine(rng, bx, by, z: 0));
                    MarkRect(blocked, size, bx, by, bx + 2, by + 1);
                    MarkRect(occupied, size, bx - 1, by - 1, bx + 3, by + 2);
                    break;
                case "vein":
                    if (!TryPickInteriorRect(bx, by, 3, 2, pad: 1, out var vnP)) continue;
                    bx = vnP.X; by = vnP.Y;
                    map.Objects.Add(H4ObjectCatalog.CreateResourceVein(rng, bx, by, z: 0));
                    MarkRect(blocked, size, bx, by, bx + 2, by + 1);
                    MarkRect(occupied, size, bx - 1, by - 1, bx + 3, by + 2);
                    break;
                case "dwelling3":
                case "dwelling4":
                    if (!H4ObjectCatalog.HasAllowedDwelling(enabledBuildings)) continue;
                    if (!TryPickInteriorRect(bx, by, 3, 3, pad: 1, out var dwP)) continue;
                    bx = dwP.X; by = dwP.Y;
                    int dlvl = tag[^1] - '0';
                    map.Objects.Add(H4ObjectCatalog.CreateBiomeDwelling(spec.GroundBrush, spec.Category, Math.Max(2, dlvl - 1), dlvl, rng, bx, by, z: 0, enabledBuildings: enabledBuildings));
                    MarkRect(blocked, size, bx, by, bx + 2, by + 2);
                    MarkRect(occupied, size, bx - 1, by - 1, bx + 3, by + 3);
                    break;
                case "bank":
                {
                    var allowedBankPool = enabledBuildings != null
                        ? H4ObjectCatalog.CreatureBanks.Where(b => enabledBuildings.Contains(b.Name))
                        : H4ObjectCatalog.CreatureBanks;
                    var weightedBanks = spawnWeights != null
                        ? RmgSpawnWeights.Apply(allowedBankPool, spawnWeights.CreatureBanks)
                        : allowedBankPool.ToArray();
                    int bwSum = weightedBanks.Sum(b => b.Weight);
                    if (bwSum <= 0) continue;
                    var bankBp = PickWeighted(weightedBanks, bwSum, rng);
                    if (!TryPickInteriorRect(bx, by, bankBp.Width, bankBp.Height, pad: 1, out var bkP)) continue;
                    bx = bkP.X; by = bkP.Y;
                    map.Objects.Add(H4ObjectCatalog.Instantiate(bankBp, bx, by));
                    MarkRect(blocked, size, bx, by, bx + bankBp.Width - 1, by + bankBp.Height - 1);
                    MarkRect(occupied, size, bx - 1, by - 1, bx + bankBp.Width, by + bankBp.Height);
                    break;
                }
                case "mine_rare":
                {
                    var allowedMines = H4ObjectCatalog.RareMines.Where(m => IsMineEnabled(enabledBuildings, m)).ToArray();
                    if (allowedMines.Length == 0) continue;
                    if (!TryPickInteriorRect(bx, by, 3, 2, pad: 1, out var mnP)) continue;
                    bx = mnP.X; by = mnP.Y;
                    var mbp = allowedMines[rng.Next(allowedMines.Length)];
                    PlaceMine(map, blocked, occupied, size, mbp, bx, by, out _);
                    break;
                }
                case "tree_knowledge":
                case "learning_stone":
                case "windmill":
                case "blacksmith":
                case "arena":
                case "merc_camp":
                case "fountain":
                case "redwood":
                case "ice_spire":
                case "clover":
                case "coliseum_might":
                case "coliseum_magic":
                case "temple":
                case "mana_well":
                {
                    string match = tag switch
                    {
                        "tree_knowledge" => "Tree of Knowledge",
                        "learning_stone" => "Learning Stone",
                        "windmill"       => "Windmill",
                        "blacksmith"     => "Blacksmith",
                        "arena"          => "Arena",
                        "coliseum_might" => "Coliseum of Might",
                        "coliseum_magic" => "Coliseum of Magic",
                        "merc_camp"      => "Mercenary Camp",
                        "redwood"        => "Redwood Tree",
                        "ice_spire"      => "Spires of Ice",
                        "clover"         => "Clover Field",
                        "mana_well"      => "Magic Well",
                        "temple"         => spec.GroundBrush switch
                        {
                            H4Terrain.CursedGround or H4Terrain.SubterraneanRock => "Temple of Death",
                            H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.SwampDeep => "Temple of Chaos",
                            H4Terrain.Snow or H4Terrain.Ice or H4Terrain.MagicPlains => "Temple of Order",
                            H4Terrain.GrassDry or H4Terrain.MagicGarden => "Temple of Nature",
                            _ => "Temple of Life"
                        },
                        _                => "Fountain of Fortune"
                    };
                    if (enabledBuildings != null && !enabledBuildings.Contains(match)) continue;
                    var pu = H4ObjectCatalog.PowerUpBuildings.FirstOrDefault(p => p.Name == match) ?? H4ObjectCatalog.LearningStone;
                    if (!TryPickInteriorRect(bx, by, pu.Width, pu.Height, pad: 1, out var puP)) continue;
                    bx = puP.X; by = puP.Y;
                    map.Objects.Add(H4ObjectCatalog.Instantiate(pu, bx, by));
                    MarkRect(blocked, size, bx, by, bx + pu.Width - 1, by + pu.Height - 1);
                    MarkRect(occupied, size, bx - 1, by - 1, bx + pu.Width, by + pu.Height);
                    break;
                }
                default:
                {
                    if (!TryPickInteriorRect(bx, by, 1, 1, pad: 0, out var ltP)) continue;
                    bx = ltP.X; by = ltP.Y;
                    if (tag is "artifact_major" or "artifact_minor" && artifactMult > 0.001)
                    {
                        // Strictly respect distance-scaled [minArtTier..maxArtTier] so Relics never drop next to starting towns!
                        int minT = Math.Clamp(tag == "artifact_major" ? Math.Min(maxArtTier, Math.Max(minArtTier, 2)) : minArtTier, 1, 4);
                        int maxT = Math.Clamp(maxArtTier, minT, 4);
                        map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(spec.GroundBrush, spec.Category, minT, maxT, allowedArtifacts, rng, bx, by, z: 0, isEquilibris: isEquilibris));
                    }
                    else
                    {
                        string pickName = tag switch
                        {
                            "chest" or "artifact_major" or "artifact_minor" => "Treasure Chest",
                            "campfire" => "Campfire",
                            "wood"     => "Wood Pile",
                            "corpse"   => "Skeleton Corpse",
                            "wagon"    => "Medicine Wagon",
                            "gem"      => spec.Category is "Arcane" or "Magic" ? "Opal of Magic" : "Ruby of Offense",
                            _          => "Gold Pile"
                        };
                        var bp = H4ObjectCatalog.ClusterPickups.FirstOrDefault(p => p.Name == pickName) ?? H4ObjectCatalog.ClusterPickups[0];
                        map.Objects.Add(H4ObjectCatalog.Instantiate(bp, bx, by));
                    }
                    occupied[bx, by] = true;
                    primaryLootPos ??= (bx, by);
                    break;
                }
            }
        }

        // 3b. Extra Rich Thematic Bonus inside GUARDED Walled Mini-Biomes only
        //     (Never drops free unguarded Relics/Gems inside OpenScenic or DensePassableWoods!)
        if (!isOpenScenic && spec.GuardValue > 0)
        {
            (int Dx, int Dy)[] bonusSlots = [(2, 1), (-2, 1), (1, -2), (-1, 2), (2, -2), (-2, -2)];
            string microTheme = H4ObjectCatalog.InferBiomeTheme(spec.GroundBrush, spec.Category);
            int bonusPlaced = 0;
            foreach (var (bdx, bdy) in bonusSlots)
            {
                if (bonusPlaced >= 3) break;
                int lx = cx + bdx, ly = cy + bdy;
                if (!geom.IsInsideWithMargin(lx, ly, 5) || roadMask[lx, ly]) continue;

                if (bonusPlaced == 0 && microTheme == "Magic" && IsRectFree(geom, occupied, blocked, roadMask, null, lx, ly, 2, 2, pad: 0))
                {
                    bool allowSch = IsLandmarkEnabled(enabledBuildings, "Skill Schools");
                    bool allowCons = IsLandmarkEnabled(enabledBuildings, "Outdoor Mage Guilds");
                    if (allowSch || allowCons)
                    {
                        bool pickSch = allowSch && (!allowCons || rng.NextDouble() < 0.5);
                        map.Objects.Add(pickSch
                            ? (H4MapObject)H4ObjectCatalog.CreateSchool("Magic", rng, lx, ly, z: 0, experimentalSkills: experimentalSchoolSkills)
                            : H4ObjectCatalog.CreateConservatory(spec.GroundBrush, rng, lx, ly, z: 0));
                        MarkRect(blocked, size, lx, ly, lx + 1, ly + 1);
                        MarkRect(occupied, size, lx, ly, lx + 1, ly + 1);
                        bonusPlaced++;
                    }
                }
                else if (bonusPlaced == 0 && (spec.Category.Contains("Рын") || spec.Category == "Market") && IsLandmarkEnabled(enabledBuildings, "Trading Post") && IsRectFree(geom, occupied, blocked, roadMask, null, lx, ly, 2, 2, pad: 0))
                {
                    var tp = H4ObjectCatalog.PowerUpBuildings.First(p => p.Name == "Trading Post");
                    map.Objects.Add(H4ObjectCatalog.Instantiate(tp, lx, ly));
                    MarkRect(blocked, size, lx, ly, lx + 1, ly + 1);
                    MarkRect(occupied, size, lx, ly, lx + 1, ly + 1);
                    bonusPlaced++;
                }
                else if (IsRectFree(geom, occupied, blocked, roadMask, null, lx, ly, 1, 1, pad: 0))
                {
                    if (bonusPlaced == 1 && artifactMult > 0.001)
                    {
                        int bMinT = Math.Clamp(Math.Min(maxArtTier, Math.Max(minArtTier, 2)), 1, 4);
                        int bMaxT = Math.Clamp(maxArtTier, bMinT, 4);
                        map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(spec.GroundBrush, spec.Category, bMinT, bMaxT, allowedArtifacts, rng, lx, ly, z: 0, isEquilibris: isEquilibris));
                    }
                    else if (artifactMult > 0.001)
                    {
                        string gemName = microTheme switch
                        {
                            "Magic" => "Opal of Magic",
                            "Forest" => "Emerald of Speed",
                            "Life" or "Snow" => "Sapphire of Health",
                            _ => "Ruby of Offense"
                        };
                        var gbp = H4ObjectCatalog.ClusterPickups.First(p => p.Name == gemName);
                        map.Objects.Add(H4ObjectCatalog.Instantiate(gbp, lx, ly));
                    }
                    else
                    {
                        var chestBp = H4ObjectCatalog.ClusterPickups.First(p => p.Name == "Treasure Chest");
                        map.Objects.Add(H4ObjectCatalog.Instantiate(chestBp, lx, ly));
                    }
                    occupied[lx, ly] = true;
                    primaryLootPos ??= (lx, ly);
                    bonusPlaced++;
                }
            }
        }

        // 4. Guard the micro-biome entrance with BIOME/LORE-MATCHED creatures!
        //    - Skip if Stone Fortress already placed a Garrison in the entrance.
        //    - In WALLED mini-biomes, ALWAYS keep the guard in the entrance (1 tile inside if Border Gate occupies the exact gap)
        //      so AntiSteal=ON NEVER leaves the entrance wide open to loot the buildings inside!
        if (spec.GuardValue > 0 && !placedFortressGarrison)
        {
            int gVal = Math.Clamp((int)Math.Round(spec.GuardValue * Math.Clamp(guardMult, 0.25, 3.0)), 650, Math.Max(1200, maxGuardCap));
            int gx, gy;
            if (!isOpenScenic && exactEntrySpot is { } es)
            {
                int inDx = entryAngleSector == 1 ? -1 : entryAngleSector == 3 ? 1 : 0;
                int inDy = entryAngleSector == 0 ? -1 : entryAngleSector == 2 ? 1 : 0;
                gx = borderGateColor.HasValue ? es.X + inDx : es.X;
                gy = borderGateColor.HasValue ? es.Y + inDy : es.Y;
            }
            else if (antiSteal && primaryLootPos is { } lp)
            {
                gx = lp.X;
                gy = lp.Y;
            }
            else
            {
                gx = cx + (entryAngleSector == 1 ? r - 1 : entryAngleSector == 3 ? -(r - 1) : 0);
                gy = cy + (entryAngleSector == 0 ? r - 1 : entryAngleSector == 2 ? -(r - 1) : 1);
            }

            bool IsDryValidGuardCell(int x, int y, bool requireUnoccupied)
            {
                if (!geom.IsInside(x, y) || blocked[x, y] || roadMask[x, y]) return false;
                if (requireUnoccupied && occupied[x, y]) return false;
                if (geom.GetTile(layer, x, y).Terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) return false;
                if (!requireUnoccupied && map.Objects.Any(o => o.Z == 0 && o.X == x && o.Y == y && !(o is H4AlignedObject ao && ao.TypeName == "decorative")))
                    return false;
                return true;
            }

            (int X, int Y)? finalGuardSpot = null;
            if (IsDryValidGuardCell(gx, gy, requireUnoccupied: borderGateColor.HasValue))
            {
                finalGuardSpot = (gx, gy);
            }
            else if (borderGateColor.HasValue && !isOpenScenic && exactEntrySpot is { } es2)
            {
                // For compact/oval Border-Gated mini-biomes, try adjacent interior cells before falling back to ignoring building halos!
                int inDx = entryAngleSector == 1 ? -1 : entryAngleSector == 3 ? 1 : 0;
                int inDy = entryAngleSector == 0 ? -1 : entryAngleSector == 2 ? 1 : 0;
                int perpDx = -inDy, perpDy = inDx;
                (int X, int Y)[] fallbacks =
                [
                    (es2.X + inDx + perpDx, es2.Y + inDy + perpDy),
                    (es2.X + inDx - perpDx, es2.Y + inDy - perpDy),
                    (es2.X + inDx * 2, es2.Y + inDy * 2),
                    (gx, gy)
                ];
                foreach (var fb in fallbacks)
                    if (IsDryValidGuardCell(fb.X, fb.Y, requireUnoccupied: true)) { finalGuardSpot = fb; break; }
                if (finalGuardSpot == null)
                    foreach (var fb in fallbacks)
                        if (IsDryValidGuardCell(fb.X, fb.Y, requireUnoccupied: false)) { finalGuardSpot = fb; break; }
            }

            if (finalGuardSpot is { } fgs)
            {
                map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, fgs.X, fgs.Y, gVal, spec.GroundBrush, spec.Category));
                occupied[fgs.X, fgs.Y] = true;
                guardsPlaced++;
            }
        }

        // 5. Sprinkle a few thematic accent decorations (bones, flowers, mushrooms, stumps) around the clearing
        for (int a = 0; a < 4; a++)
        {
            int ax = cx + rng.Next(-r + 1, r);
            int ay = cy + rng.Next(-r + 1, r);
            if (!geom.IsInsideWithMargin(ax, ay, 5) || occupied[ax, ay] || blocked[ax, ay] || roadMask[ax, ay]) continue;
            var aTer = geom.GetTile(layer, ax, ay).Terrain;
            map.Objects.Add(H4BiomeRegistry.InstantiateDecor(spec.AccentDecor, rng, ax, ay, z: 0, terrain: aTer));
            occupied[ax, ay] = true;
        }
        return entryAngleSector;
    }

}
