using H4Core.Data;
using H4Core.Maps;
using H4Rmg.Catalog;
using H4Rmg.Templates;

namespace H4Rmg.Engine;

public sealed partial class H4MapGenerator
{
    private void GenerateUndergroundLayer(
        H4Map map, H4TerrainLayer ugLayer, H4GridGeometry geom, RmgTemplate tpl,
        Dictionary<int, (int X, int Y)> surfaceZoneCenters,
        Dictionary<int, List<(int X, int Y)>> surfaceZoneCells,
        bool[,] surfOccupied, bool[,] surfBlocked, bool[,] surfRoadMask, bool[,] surfBorder,
        bool antiSteal, double treasureMult, double artifactMult, double guardMult, double decorMult,
        HashSet<int>? allowedArtifactIds, HashSet<string>? enabledBuildings, bool isEquilibris,
        bool wanderingArmies, bool enablePortals, UndergroundStyle ugStyleOption, Random rng, ref int roadsPlaced, ref int guardsPlaced,
        int minUnusedGatewayChannel = 1, bool allowNeutralTown = true, bool biomeMatchedTowns = false, RmgSpawnWeights? spawnWeights = null)
    {
        int size = geom.Size;
        var ugWalkable = new bool[size, size];
        var ugBlocked = new bool[size, size];
        var ugOccupied = new bool[size, size];
        var ugRoadMask = new bool[size, size];
        var ugIsWater = new bool[size, size];

        // 1. Place paired Subterranean Gates (Down on Z=0, Up on Z=1 at EXACT same X,Y) in EVERY PlayerStart zone!
        //    Uses a 3-tier fallback (random free spot -> spiral non-blocked -> spiral any dry land near town)
        //    so island/archipelago/ring/dense maps NEVER end up with an empty underground!
        var surfLayer = map.Layers[0];
        bool IsDryLandTile(int x, int y)
        {
            if (!geom.IsInsideWithMargin(x, y, 5)) return false;
            var t = geom.GetTile(surfLayer, x, y).Terrain;
            return t is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver);
        }

        var gateAnchors = new List<(int X, int Y, int ZoneId)>();
        foreach (var z in tpl.Zones.Where(z => z.Type == ZoneType.PlayerStart))
        {
            var sc = surfaceZoneCenters[z.Id];
            (int X, int Y)? chosen = null;

            // Tier 1: ideal padded open spot in zone
            if (TryFindZoneCellSpot(geom, surfaceZoneCells[z.Id], surfOccupied, surfBlocked, surfRoadMask, surfBorder, sc.X, sc.Y, 9, 2, 2, pad: 1, rng, out var gSpot)
                && IsDryLandTile(gSpot.X, gSpot.Y) && IsDryLandTile(gSpot.X + 1, gSpot.Y + 1))
            {
                chosen = gSpot;
            }

            // Tier 2: spiral around town for any non-blocked, non-occupied, non-road 2x2 dry land
            if (chosen == null)
            {
                for (int rad = 7; rad <= 28 && chosen == null; rad++)
                for (int dy = -rad; dy <= rad && chosen == null; dy++)
                for (int dx = -rad; dx <= rad && chosen == null; dx++)
                {
                    if (Math.Abs(dx) != rad && Math.Abs(dy) != rad) continue;
                    int gx = sc.X + dx, gy = sc.Y + dy;
                    if (!IsDryLandTile(gx, gy) || !IsDryLandTile(gx + 1, gy) || !IsDryLandTile(gx, gy + 1) || !IsDryLandTile(gx + 1, gy + 1)) continue;
                    if (surfBlocked[gx, gy] || surfBlocked[gx + 1, gy] || surfBlocked[gx, gy + 1] || surfBlocked[gx + 1, gy + 1]) continue;
                    if (surfOccupied[gx, gy] || surfOccupied[gx + 1, gy] || surfOccupied[gx, gy + 1] || surfOccupied[gx + 1, gy + 1]) continue;
                    if (surfRoadMask[gx, gy] || surfRoadMask[gx + 1, gy] || surfRoadMask[gx, gy + 1] || surfRoadMask[gx + 1, gy + 1]) continue;
                    chosen = (gx, gy);
                }
            }

            // Tier 3: guaranteed fallback — non-blocked 2x2 dry land outside the 6x6 starting castle body
            if (chosen == null)
            {
                for (int rad = 8; rad <= 34 && chosen == null; rad++)
                for (int dy = -rad; dy <= rad && chosen == null; dy++)
                for (int dx = -rad; dx <= rad && chosen == null; dx++)
                {
                    if (Math.Abs(dx) != rad && Math.Abs(dy) != rad) continue;
                    int gx = sc.X + dx, gy = sc.Y + dy;
                    if (!IsDryLandTile(gx, gy) || !IsDryLandTile(gx + 1, gy) || !IsDryLandTile(gx, gy + 1) || !IsDryLandTile(gx + 1, gy + 1)) continue;
                    if (surfBlocked[gx, gy] || surfBlocked[gx + 1, gy] || surfBlocked[gx, gy + 1] || surfBlocked[gx + 1, gy + 1]) continue;
                    if (surfRoadMask[gx, gy] || surfRoadMask[gx + 1, gy] || surfRoadMask[gx, gy + 1] || surfRoadMask[gx + 1, gy + 1]) continue;
                    chosen = (gx, gy);
                }
            }

            if (chosen is { } gs)
            {
                map.Objects.Add(new H4SubterraneanGateObject { X = gs.X, Y = gs.Y, Z = 0, IsUp = false });
                MarkRect(surfBlocked, size, gs.X, gs.Y, gs.X + 1, gs.Y + 1);
                MarkRect(surfOccupied, size, gs.X - 1, gs.Y - 1, gs.X + 2, gs.Y + 2);
                gateAnchors.Add((gs.X, gs.Y, z.Id));
            }
        }
        // Resolve effective Underground layout style:
        //   0 = Branching Labyrinth (winding corridors, forks, loops & dead-end treasure alcoves!)
        //   1 = Pocket Caves (many small caves + 45% lucky chance to link into a rich Mega-Dungeon!)
        //   2 = Cellular Automata Natural Caverns (organic irregular rooms & pillars!)
        //   3 = Grand Rift Canyon (sweeping diagonal cavern valley + branching alcoves!)
        int ugStyle = ugStyleOption switch
        {
            UndergroundStyle.BranchingLabyrinth => 0,
            UndergroundStyle.PocketCaves        => 1,
            _ => rng.Next(4) // AutoMixed
        };
        bool isPocketMode = ugStyle == 1;
        bool luckyMegaCavern = isPocketMode && rng.NextDouble() < 0.45; // 45% lucky breakthrough into rich Mega-Dungeon!
        bool hasCentralVault = !isPocketMode || luckyMegaCavern;

        // In Pocket Caves mode, also place 2..5 EXTRA Subterranean Gates in Neutral/Treasure zones for more caves!
        if (isPocketMode)
        {
            var extraZones = tpl.Zones.Where(z => z.Type != ZoneType.PlayerStart).OrderBy(_ => rng.Next()).Take(size >= 228 ? 5 : 3);
            foreach (var ez in extraZones)
            {
                var ezc = surfaceZoneCenters[ez.Id];
                if (TryFindZoneCellSpot(geom, surfaceZoneCells[ez.Id], surfOccupied, surfBlocked, surfRoadMask, surfBorder, ezc.X, ezc.Y, 9, 2, 2, pad: 1, rng, out var eSpot)
                    && IsDryLandTile(eSpot.X, eSpot.Y) && IsDryLandTile(eSpot.X + 1, eSpot.Y + 1)
                    && !gateAnchors.Any(g => (g.X - eSpot.X) * (g.X - eSpot.X) + (g.Y - eSpot.Y) * (g.Y - eSpot.Y) < 256))
                {
                    map.Objects.Add(new H4SubterraneanGateObject { X = eSpot.X, Y = eSpot.Y, Z = 0, IsUp = false });
                    MarkRect(surfBlocked, size, eSpot.X, eSpot.Y, eSpot.X + 1, eSpot.Y + 1);
                    MarkRect(surfOccupied, size, eSpot.X - 1, eSpot.Y - 1, eSpot.X + 2, eSpot.Y + 2);
                    gateAnchors.Add((eSpot.X, eSpot.Y, ez.Id));
                }
            }
        }
        if (gateAnchors.Count == 0) return;

        // 2. Initialize underground as solid cave rock (CaveNoEdge) + flat elevation
        Array.Fill(ugLayer.Elevation, (byte)16);
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            var t = geom.GetTile(ugLayer, x, y);
            t.Terrain = H4Terrain.SubterraneanDirt;
            t.CaveStone = H4CaveStone.CaveNoEdge;
            ugBlocked[x, y] = true;
            ugOccupied[x, y] = true;
        }

        double pA = rng.NextDouble() * 6.28, pB = rng.NextDouble() * 6.28;
        int ugShapeSeed = rng.Next(100000);
        void CarveCircle(int cx, int cy, double radius)
        {
            int rMax = (int)Math.Ceiling(radius + 4);
            for (int dy = -rMax; dy <= rMax; dy++)
            for (int dx = -rMax; dx <= rMax; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if (!geom.IsInsideWithMargin(x, y, 5)) continue;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                double warp = (Fbm2D(x * 0.12, y * 0.12, ugShapeSeed) - 0.5) * radius * 0.55;
                if (dist <= radius + warp)
                {
                    ugWalkable[x, y] = true;
                    ugBlocked[x, y] = false;
                    ugOccupied[x, y] = false;
                }
            }
        }

        void CarveBrush(int px, int py, int halfW)
        {
            for (int dy = -halfW; dy <= halfW; dy++)
            for (int dx = -halfW; dx <= halfW; dx++)
            {
                if (dx * dx + dy * dy > halfW * halfW + 1) continue;
                int nx = px + dx, ny = py + dy;
                if (!geom.IsInsideWithMargin(nx, ny, 6)) continue;
                if (ugIsWater[nx, ny]) continue;
                ugWalkable[nx, ny] = true;
                ugBlocked[nx, ny] = false;
                ugOccupied[nx, ny] = false;
            }
        }

        var tunnelMidpoints = new List<(int X, int Y)>();
        var alcoveCenters = new List<(int X, int Y)>();

        void CarveWindingTunnel(int x0, int y0, int x1, int y1, int halfWidth, bool recordMid)
        {
            int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            double phaseT = rng.NextDouble() * 6.28;
            double phaseT2 = rng.NextDouble() * 6.28;
            double ampT = 7.0 + rng.NextDouble() * 8.0;
            for (int s = 0; s <= steps; s++)
            {
                double t = steps == 0 ? 0 : (double)s / steps;
                double env = Math.Sin(t * Math.PI);
                double bend = (Math.Sin(t * Math.PI * 2.5 + phaseT) * ampT + Math.Cos(t * Math.PI * 4.0 + phaseT2) * (ampT * 0.35)) * env;
                int px = (int)Math.Round(x0 + (x1 - x0) * t + bend * 0.65);
                int py = (int)Math.Round(y0 + (y1 - y0) * t - bend * 0.65);
                if (recordMid && s == steps / 2) tunnelMidpoints.Add((px, py));
                int wHere = halfWidth + (rng.NextDouble() < 0.22 ? 1 : 0);
                CarveBrush(px, py, wHere);
            }
        }

        // Recursive/meandering labyrinth branch carver ending in a dead-end treasure alcove!
        void CarveLabyrinthSpur(int sx, int sy, double startAngle, int length, int depth)
        {
            double cx = sx, cy = sy;
            double ang = startAngle;
            for (int step = 0; step < length; step++)
            {
                // Sharp organic meander turns (creates real cave maze feel!)
                ang += (rng.NextDouble() - 0.5) * 0.72;
                if (step > 4 && step % 7 == 0 && rng.NextDouble() < 0.45)
                    ang += (rng.NextDouble() < 0.5 ? 1 : -1) * (0.65 + rng.NextDouble() * 0.55);

                double nx = cx + Math.Cos(ang) * 1.4;
                double ny = cy + Math.Sin(ang) * 1.4;
                int ix = (int)Math.Round(nx), iy = (int)Math.Round(ny);
                if (!geom.IsInsideWithMargin(ix, iy, 8)) break;
                cx = nx; cy = ny;
                CarveBrush(ix, iy, halfW: rng.NextDouble() < 0.20 ? 2 : 1);

                // Fork a sub-branch mid-corridor!
                if (depth > 0 && step == length / 2 && rng.NextDouble() < 0.68)
                {
                    double forkAng = ang + (rng.NextDouble() < 0.5 ? 1 : -1) * (0.85 + rng.NextDouble() * 0.55);
                    CarveLabyrinthSpur(ix, iy, forkAng, Math.Max(8, (int)(length * 0.65)), depth - 1);
                }
            }
            int ex = (int)Math.Round(cx), ey = (int)Math.Round(cy);
            if (geom.IsInsideWithMargin(ex, ey, 8))
            {
                CarveCircle(ex, ey, 3.8 + rng.NextDouble() * 1.6);
                alcoveCenters.Add((ex, ey));
            }
        }

        // 3. Carve selected Underground Cavern Layout!
        int vcx = size / 2, vcy = size / 2;

        if (ugStyle == 2)
        {
            // Cellular Automata Natural Caverns: random open floor smoothed 3 passes -> organic chambers & stone pillars!
            var ca = new bool[size, size];
            int caSeed = rng.Next(100000);
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                if (!geom.IsInsideWithMargin(x, y, 7)) continue;
                ca[x, y] = Fbm2D(x * 0.075, y * 0.075, caSeed) > 0.44;
            }
            for (int pass = 0; pass < 3; pass++)
            {
                var next = new bool[size, size];
                foreach (var (x, y) in geom.EnumerateAllCells())
                {
                    if (!geom.IsInsideWithMargin(x, y, 7)) continue;
                    int openNb = 0;
                    foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                        if (geom.IsInside(x + dx, y + dy) && ca[x + dx, y + dy]) openNb++;
                    next[x, y] = openNb >= 4;
                }
                ca = next;
            }
            foreach (var (x, y) in geom.EnumerateAllCells())
                if (ca[x, y]) { ugWalkable[x, y] = true; ugBlocked[x, y] = false; ugOccupied[x, y] = false; }
        }
        else if (ugStyle == 3)
        {
            // Grand Rift Canyon: wide sweeping wavy valley across the entire underground + side grottos!
            double ang = rng.NextDouble() * Math.PI;
            double cosA = Math.Cos(ang), sinA = Math.Sin(ang);
            double riftHalfW = size >= 228 ? 17.0 : 12.0;
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                if (!geom.IsInsideWithMargin(x, y, 7)) continue;
                double rx = (x - vcx) * cosA + (y - vcy) * sinA;
                double ry = -(x - vcx) * sinA + (y - vcy) * cosA;
                double wave = Math.Sin(rx * 0.07 + pA) * 9.0 + Math.Cos(rx * 0.13 + pB) * 4.0;
                if (Math.Abs(ry - wave) <= riftHalfW)
                {
                    ugWalkable[x, y] = true; ugBlocked[x, y] = false; ugOccupied[x, y] = false;
                }
            }
        }

        // Carve Central Vault (unless PocketCaves stayed isolated) & every Subterranean Gate chamber
        double vaultR = luckyMegaCavern
            ? (size >= 228 ? 20.0 : (size >= 152 ? 15.0 : 11.0))
            : (size >= 228 ? 14.5 : (size >= 152 ? 11.5 : 8.5));
        double chamberR = isPocketMode
            ? (size >= 228 ? 9.5 : 7.5)
            : (size >= 228 ? 8.5 : (size >= 152 ? 7.5 : 6.0));
        if (hasCentralVault)
            CarveCircle(vcx, vcy, vaultR);
        foreach (var (gx, gy, _) in gateAnchors)
            CarveCircle(gx, gy, chamberR);

        // 4. Carve branching labyrinth tunnels & spurs!
        if (ugStyle == 0)
        {
            // BRANCHING LABYRINTH: winding corridors from gates to center + outer maze loops + recursive branching dead-end alcoves!
            foreach (var (gx, gy, _) in gateAnchors)
            {
                CarveWindingTunnel(gx, gy, vcx, vcy, halfWidth: 2, recordMid: true);
                // 2 branching spurs per gate!
                double baseA = Math.Atan2(vcy - gy, vcx - gx);
                int spurLen = size >= 228 ? 26 : (size >= 152 ? 19 : 13);
                CarveLabyrinthSpur(gx, gy, baseA + 0.95 + rng.NextDouble() * 0.6, spurLen, depth: 2);
                CarveLabyrinthSpur(gx, gy, baseA - 0.95 - rng.NextDouble() * 0.6, spurLen, depth: 1);
            }
            if (gateAnchors.Count >= 2)
            {
                for (int i = 0; i < gateAnchors.Count; i++)
                {
                    var a = gateAnchors[i];
                    var b = gateAnchors[(i + 1) % gateAnchors.Count];
                    CarveWindingTunnel(a.X, a.Y, b.X, b.Y, halfWidth: 2, recordMid: false);
                }
            }
            // Radial maze arms out from central vault
            int vaultArms = size >= 228 ? 5 : 4;
            for (int arm = 0; arm < vaultArms; arm++)
            {
                double aAng = (arm * Math.PI * 2.0 / vaultArms) + rng.NextDouble() * 0.6;
                CarveLabyrinthSpur(vcx, vcy, aAng, size >= 228 ? 24 : 16, depth: 1);
            }
        }
        else if (ugStyle == 1)
        {
            // POCKET CAVES: each cave gets 1-2 short crooked spurs; if luckyMegaCavern rolled true, pockets break into a massive rich Mega-Dungeon!
            foreach (var (gx, gy, _) in gateAnchors)
            {
                double a1 = rng.NextDouble() * Math.PI * 2.0;
                CarveLabyrinthSpur(gx, gy, a1, size >= 228 ? 14 : 10, depth: luckyMegaCavern ? 1 : 0);
                if (rng.NextDouble() < 0.65)
                    CarveLabyrinthSpur(gx, gy, a1 + 2.2 + rng.NextDouble() * 1.4, size >= 228 ? 11 : 8, depth: 0);
            }

            if (luckyMegaCavern)
            {
                // Lucky breakthrough! Connect pocket caves into the rich central Mega-Dungeon (guaranteeing >= 1 tunnel!)
                int connectedToMega = 0;
                foreach (var (gx, gy, _) in gateAnchors)
                {
                    if (rng.NextDouble() < 0.85)
                    {
                        CarveWindingTunnel(gx, gy, vcx, vcy, halfWidth: 2, recordMid: true);
                        connectedToMega++;
                    }
                }
                if (connectedToMega == 0 && gateAnchors.Count > 0)
                    CarveWindingTunnel(gateAnchors[0].X, gateAnchors[0].Y, vcx, vcy, halfWidth: 2, recordMid: true);
                int megaArms = size >= 228 ? 6 : 4;
                for (int arm = 0; arm < megaArms; arm++)
                {
                    double aAng = (arm * Math.PI * 2.0 / megaArms) + rng.NextDouble() * 0.5;
                    CarveLabyrinthSpur(vcx, vcy, aAng, size >= 228 ? 22 : 15, depth: 1);
                }
            }
            else if (gateAnchors.Count >= 2)
            {
                // Independent pockets — 1..2 adjacent pairs may still randomly connect via a narrow fissure!
                for (int i = 0; i < gateAnchors.Count; i++)
                {
                    var a = gateAnchors[i];
                    var b = gateAnchors[(i + 1) % gateAnchors.Count];
                    double d = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
                    if (d < size * 0.42 && rng.NextDouble() < 0.35)
                        CarveWindingTunnel(a.X, a.Y, b.X, b.Y, halfWidth: 2, recordMid: true);
                }
            }
        }
        else
        {
            // Cellular Automata or Grand Rift: connect gates to central vault + add 4 side alcoves!
            foreach (var (gx, gy, _) in gateAnchors)
            {
                CarveWindingTunnel(gx, gy, vcx, vcy, halfWidth: 3, recordMid: true);
                CarveLabyrinthSpur(gx, gy, rng.NextDouble() * Math.PI * 2.0, size >= 228 ? 16 : 11, depth: 1);
            }
        }

        // 5. Assign 6 rare Underground Biomes to chambers & vault + carve Underground Lakes/Seas + 2-tile Cave/Stone walls!
        // Rare Underground Themes:
        //   0 = Грибное подземелье, 1 = Драконье логово, 2 = Обиталище Некроманта,
        //   3 = Логово Вампира,     4 = Кристальный грот, 5 = Подземное озеро / Затопленный грот
        var ugChambers = new List<(int X, int Y, int Theme)>();
        ugChambers.Add((vcx, vcy, rng.Next(5))); // Central vault gets one of the rich land/lair themes
        int themeCursor = rng.Next(6);
        foreach (var (gx, gy, _) in gateAnchors)
        {
            ugChambers.Add((gx, gy, themeCursor % 6));
            themeCursor++;
        }

        // Carve 1..2 scenic Organic Underground Lakes in off-center caverns (strictly clear of Central Vault Town & Up-Gates!)
        int ugLakeCount = hasCentralVault && size >= 100 ? (size >= 152 ? 2 : 1) : 0;
        for (int li = 0; li < ugLakeCount; li++)
        {
            double lr = size >= 228 ? 9.5 : 6.5;
            double lStretch = 1.15 + rng.NextDouble() * 0.55;
            double maxWaterReach = lr * 0.90 * lStretch + lr * 0.40;
            double minVaultDist = maxWaterReach + 9.0;
            double minGateDist = maxWaterReach + 7.0;

            (int X, int Y)? lakeCenter = null;
            for (int lTry = 0; lTry < 24 && lakeCenter == null; lTry++)
            {
                double ang = rng.NextDouble() * Math.PI * 2.0;
                double dist = Math.Max(minVaultDist, size * (0.18 + rng.NextDouble() * 0.12));
                int candX = Math.Clamp(vcx + (int)Math.Round(Math.Cos(ang) * dist), 14, size - 15);
                int candY = Math.Clamp(vcy + (int)Math.Round(Math.Sin(ang) * dist), 14, size - 15);
                if (!geom.IsInsideWithMargin(candX, candY, 10)) continue;
                if ((candX - vcx) * (candX - vcx) + (candY - vcy) * (candY - vcy) < minVaultDist * minVaultDist) continue;
                if (gateAnchors.Any(g => (g.X - candX) * (g.X - candX) + (g.Y - candY) * (g.Y - candY) < minGateDist * minGateDist)) continue;
                lakeCenter = (candX, candY);
            }
            if (lakeCenter is not { } lc) continue;
            int lcx = lc.X, lcy = lc.Y;

            double lRot = rng.NextDouble() * Math.PI;
            double lCos = Math.Cos(lRot), lSin = Math.Sin(lRot);
            int lSeed = rng.Next(100000);
            // Carve cavern around lake + organic FBM-shaped lake water basin (never flooding town or gates!)
            CarveCircle(lcx, lcy, lr + 3.5);
            int lim = (int)Math.Ceiling(lr * lStretch + 4);
            for (int dy = -lim; dy <= lim; dy++)
            for (int dx = -lim; dx <= lim; dx++)
            {
                int wx = lcx + dx, wy = lcy + dy;
                if (!geom.IsInsideWithMargin(wx, wy, 6)) continue;
                if (hasCentralVault && (wx - vcx) * (wx - vcx) + (wy - vcy) * (wy - vcy) <= 64) continue;
                if (gateAnchors.Any(g => (g.X - wx) * (g.X - wx) + (g.Y - wy) * (g.Y - wy) <= 36)) continue;
                double rx = (dx * lCos - dy * lSin) / lStretch;
                double ry = dx * lSin + dy * lCos;
                double d = Math.Sqrt(rx * rx + ry * ry);
                double warp = (Fbm2D(wx * 0.11, wy * 0.11, lSeed) - 0.5) * lr * 0.72;
                if (d <= lr * 0.85 + warp)
                {
                    ugIsWater[wx, wy] = true;
                    ugWalkable[wx, wy] = true;
                    ugBlocked[wx, wy] = true;
                    ugOccupied[wx, wy] = true;
                }
            }
        }

        // Break up ANY straight cave wall edges by organically nibbling/protruding 1 tile along the rim
        // so cave boundaries are ALWAYS jagged & natural (zero ruler-straight lines!)
        var jagged = (bool[,])ugWalkable.Clone();
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (!geom.IsInsideWithMargin(x, y, 7) || ugIsWater[x, y]) continue;
            if (ugWalkable[x, y]) continue;
            bool nW = ugWalkable[x, y - 1], sW = ugWalkable[x, y + 1];
            bool eW = ugWalkable[x + 1, y], wW = ugWalkable[x - 1, y];
            int cardOpen = (nW ? 1 : 0) + (sW ? 1 : 0) + (eW ? 1 : 0) + (wW ? 1 : 0);
            if (cardOpen == 1 && rng.NextDouble() < 0.34)
            {
                jagged[x, y] = true;
                ugBlocked[x, y] = false;
                ugOccupied[x, y] = false;
            }
        }
        ugWalkable = jagged;

        // 5b. Underground Connectivity Guarantee:
        //     BFS from Central Vault + all Subterranean Gates to find main reachable cavern.
        //     Any disconnected pocket >= 24 tiles becomes a SECRET RICH VAULT linked to Surface via guarded Two-Way Portal!
        //     Tiny isolated specks (< 24 tiles) are sealed back into solid cave rock so ZERO unreachable pockets exist!
        var mainReachable = new bool[size, size];
        var ugBfs = new Queue<(int X, int Y)>();
        void SeedMain(int sx, int sy)
        {
            if (geom.IsInside(sx, sy) && ugWalkable[sx, sy] && !ugIsWater[sx, sy] && !mainReachable[sx, sy])
            {
                mainReachable[sx, sy] = true;
                ugBfs.Enqueue((sx, sy));
            }
        }
        // Seed ONLY from actual Subterranean Gates and run BFS FIRST so we accurately detect disconnected Central Vaults!
        void RunUgBfs()
        {
            while (ugBfs.Count > 0)
            {
                var (bx, by) = ugBfs.Dequeue();
                foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                {
                    int nx = bx + dx, ny = by + dy;
                    if (geom.IsInside(nx, ny) && ugWalkable[nx, ny] && !ugIsWater[nx, ny] && !mainReachable[nx, ny])
                    {
                        mainReachable[nx, ny] = true;
                        ugBfs.Enqueue((nx, ny));
                    }
                }
            }
        }
        foreach (var (gx, gy, _) in gateAnchors) SeedMain(gx, gy);
        RunUgBfs();
        if (hasCentralVault && !mainReachable[vcx, vcy] && gateAnchors.Count > 0)
        {
            CarveWindingTunnel(gateAnchors[0].X, gateAnchors[0].Y, vcx, vcy, halfWidth: 2, recordMid: false);
            SeedMain(gateAnchors[0].X, gateAnchors[0].Y);
            SeedMain(vcx, vcy);
            RunUgBfs();
        }

        // Only keep disconnected caverns as Secret Portal Vaults when portals are enabled AND free Gateway channels (<= 6) exist!
        int maxSecretVaults = enablePortals ? Math.Clamp(7 - Math.Max(1, minUnusedGatewayChannel), 0, 2) : 0;
        var secretVaults = new List<(int CX, int CY, List<(int X, int Y)> Cells, (int X, int Y) SurfPortal, (int X, int Y)? SurfGuard, int Channel)>();
        var compSeen = new bool[size, size];
        foreach (var (sx, sy) in geom.EnumerateAllCells())
        {
            if (!ugWalkable[sx, sy] || ugIsWater[sx, sy] || mainReachable[sx, sy] || compSeen[sx, sy]) continue;
            var comp = new List<(int X, int Y)>();
            var cq = new Queue<(int X, int Y)>();
            compSeen[sx, sy] = true;
            cq.Enqueue((sx, sy));
            while (cq.Count > 0)
            {
                var (bx, by) = cq.Dequeue();
                comp.Add((bx, by));
                foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                {
                    int nx = bx + dx, ny = by + dy;
                    if (geom.IsInside(nx, ny) && ugWalkable[nx, ny] && !ugIsWater[nx, ny] && !mainReachable[nx, ny] && !compSeen[nx, ny])
                    {
                        compSeen[nx, ny] = true;
                        cq.Enqueue((nx, ny));
                    }
                }
            }

            bool linkedVault = false;
            if (comp.Count >= 24 && secretVaults.Count < maxSecretVaults)
            {
                int avgX = (int)Math.Round(comp.Average(c => c.X));
                int avgY = (int)Math.Round(comp.Average(c => c.Y));
                var center = comp
                    .Where(c => IsRectFree(geom, ugOccupied, ugBlocked, ugRoadMask, null, c.X, c.Y, 2, 2, pad: 0))
                    .OrderBy(c => (c.X - avgX) * (c.X - avgX) + (c.Y - avgY) * (c.Y - avgY))
                    .FirstOrDefault();

                var surfZone = tpl.Zones.OrderByDescending(z => z.Type == ZoneType.Treasure ? 2 : z.Type == ZoneType.Neutral ? 1 : 0).ToList()[secretVaults.Count % tpl.Zones.Count];
                var szc = surfaceZoneCenters[surfZone.Id];
                if (center != default && TryFindZoneCellSpot(geom, surfaceZoneCells[surfZone.Id], surfOccupied, surfBlocked, surfRoadMask, surfBorder, szc.X, szc.Y, 10, 2, 2, pad: 1, rng, out var surfPortal))
                {
                    int portalCh = Math.Max(1, minUnusedGatewayChannel) + secretVaults.Count;
                    MarkRect(surfBlocked, size, surfPortal.X, surfPortal.Y, surfPortal.X + 1, surfPortal.Y + 1);
                    (int X, int Y)? surfGuardSpot = TryPickBuildingGuardSpot(geom, surfLayer, surfBlocked, surfOccupied, surfRoadMask, surfPortal.X, surfPortal.Y, 2, 2, surfPortal.X + 1, surfPortal.Y + 2, out var sgPicked)
                        ? sgPicked
                        : null;
                    MarkRect(surfOccupied, size, surfPortal.X - 1, surfPortal.Y - 1, surfPortal.X + 2, surfPortal.Y + 2);
                    if (surfGuardSpot is { } sgp) surfOccupied[sgp.X, sgp.Y] = true;
                    MarkRect(ugBlocked, size, center.X, center.Y, center.X + 1, center.Y + 1);
                    MarkRect(ugOccupied, size, center.X - 1, center.Y - 1, center.X + 2, center.Y + 2);
                    secretVaults.Add((center.X, center.Y, comp, surfPortal, surfGuardSpot, portalCh));
                    linkedVault = true;
                }
            }
            if (!linkedVault)
            {
                // Seal unreachable pocket back into solid rock so ZERO unreachable populated caverns exist!
                foreach (var (rx, ry) in comp)
                {
                    ugWalkable[rx, ry] = false;
                    ugBlocked[rx, ry] = true;
                    ugOccupied[rx, ry] = true;
                }
            }
        }

        // Verified 53 cavern wall sprite variants from heroes4.h4r (exact capitalization!)
        var cavernVariants = new Dictionary<string, string[]>
        {
            ["01"] = ["Cavern.01", "cavern.01a", "cavern.01b", "cavern.01c", "cavern.01d"],
            ["02"] = ["Cavern.02", "Cavern.02a", "Cavern.02b", "cavern.02c", "cavern.02d"],
            ["03"] = ["Cavern.03", "cavern.03a", "cavern.03b", "cavern.03c", "cavern.03d"],
            ["04"] = ["Cavern.04", "Cavern.04a", "Cavern.04b", "Cavern.04c", "cavern.04d"],
            ["05"] = ["Cavern.05", "cavern.05a", "cavern.05b", "cavern.05c", "cavern.05d"],
            ["06"] = ["Cavern.06", "cavern.06a", "Cavern.06b", "cavern.06c", "cavern.06d"],
            ["07"] = ["Cavern.07", "cavern.07a", "cavern.07b", "cavern.07c", "cavern.07d"],
            ["08"] = ["Cavern.08", "Cavern.08a", "Cavern.08b", "cavern.08c", "cavern.08d"],
            ["09"] = ["Cavern.09", "cavern.09a", "cavern.09b"],
            ["10"] = ["Cavern.10", "cavern.10a", "cavern.10b", "cavern.10c"],
            ["11"] = ["Cavern.11", "cavern.11a", "cavern.11b"],
            ["12"] = ["Cavern.12", "cavern.12a", "cavern.12b"]
        };

        // Always use consistent Cave walls (0x0101 CaveEdge on exact 1-tile rim, 0x0001 CaveNoEdge in interior)
        // AND place randomized 3D wall sprites from all 53 official variants!
        var walkableCells = new List<(int X, int Y)>();
        int ugNoiseSeed = rng.Next(100000);
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            var tile = geom.GetTile(ugLayer, x, y);
            if (ugIsWater[x, y])
            {
                tile.CaveStone = H4CaveStone.None;
                bool allWaterNb = H4GridGeometry.Dirs8.All(d => geom.IsInside(x + d.Dx, y + d.Dy) && ugIsWater[x + d.Dx, y + d.Dy]);
                tile.Terrain = allWaterNb ? H4Terrain.WaterDeep : H4Terrain.WaterShallow;
                MarkRect(ugOccupied, size, x - 2, y - 2, x + 2, y + 2);
                continue;
            }

            if (ugWalkable[x, y])
            {
                tile.CaveStone = H4CaveStone.None;
                int bestTheme = 0;
                double bestD2 = double.MaxValue;
                foreach (var ch in ugChambers)
                {
                    double d2 = (x - ch.X) * (x - ch.X) + (y - ch.Y) * (y - ch.Y);
                    if (d2 < bestD2) { bestD2 = d2; bestTheme = ch.Theme; }
                }
                double n = Fbm2D(x * 0.10, y * 0.10, ugNoiseSeed);
                tile.Terrain = bestTheme switch
                {
                    0 => n > 0.52 ? H4Terrain.MagicGarden : H4Terrain.SubterraneanDirt,      // Грибное подземелье
                    1 => n > 0.48 ? H4Terrain.ScorchedEarth : H4Terrain.VolcanicHot,         // Драконье логово
                    2 => n > 0.50 ? H4Terrain.CursedGround : H4Terrain.SubterraneanRock,     // Обиталище Некроманта
                    3 => n > 0.52 ? H4Terrain.CursedGround : H4Terrain.SubterraneanDirt,     // Логово Вампира
                    4 => n > 0.50 ? H4Terrain.EnchantedStone : H4Terrain.Ice,                // Кристальный грот
                    _ => n > 0.55 ? H4Terrain.SubterraneanRock : H4Terrain.SubterraneanDirt  // Классическая пещера
                };
                walkableCells.Add((x, y));
            }
            else
            {
                // Exact 1-tile CaveEdge (0x0101) rim touching walkable caverns + exact 3D Cavern wall sprite (01..12)!
                bool nW = geom.IsInside(x, y - 1) && ugWalkable[x, y - 1];
                bool eW = geom.IsInside(x + 1, y) && ugWalkable[x + 1, y];
                bool sW = geom.IsInside(x, y + 1) && ugWalkable[x, y + 1];
                bool wW = geom.IsInside(x - 1, y) && ugWalkable[x - 1, y];
                bool neW = geom.IsInside(x + 1, y - 1) && ugWalkable[x + 1, y - 1];
                bool seW = geom.IsInside(x + 1, y + 1) && ugWalkable[x + 1, y + 1];
                bool swW = geom.IsInside(x - 1, y + 1) && ugWalkable[x - 1, y + 1];
                bool nwW = geom.IsInside(x - 1, y - 1) && ugWalkable[x - 1, y - 1];

                bool touchesWalkable = nW || eW || sW || wW || neW || seW || swW || nwW;
                tile.CaveStone = touchesWalkable ? H4CaveStone.CaveEdge : H4CaveStone.CaveNoEdge;

                if (touchesWalkable)
                {
                    int cardMask = (nW ? 1 : 0) | (eW ? 2 : 0) | (sW ? 4 : 0) | (wW ? 8 : 0);
                    string wallPiece = cardMask switch
                    {
                        4 => "01", // S walkable
                        2 => "03", // E walkable
                        1 => "05", // N walkable
                        8 => "07", // W walkable
                        6 => "09", // E+S walkable
                        3 => "10", // N+E walkable
                        9 => "11", // N+W walkable
                        12 => "12", // S+W walkable
                        0 => seW ? "02" : neW ? "04" : nwW ? "06" : "08", // inner diagonal corner
                        _ => "01"
                    };
                    var pool = cavernVariants[wallPiece];
                    string chosenWall = pool[rng.Next(pool.Length)];
                    map.Objects.Add(new H4AlignedObject
                    {
                        X = x, Y = y, Z = 1,
                        DefName = $"internal.Walls.{chosenWall}",
                        TypeId = 87, TypeName = "system_object",
                        SubTypeId = 0, SubTypeName = "wall",
                        SubType2Id = 0, SubType2Name = ""
                    });
                }
            }
        }

        // Keep rock flat at 0 (matches Ice Age.h4c!) and underground lakes flat at 0
        Array.Fill(ugLayer.Elevation, (byte)0);

        // Sprinkle sea chests/flotsam/kelp on underground lakes (respecting spawn_weights.json + Underground sliders!)
        var ugWaterPlaced = new List<(int X, int Y)>();
        var ugWaterLootPlaced = new HashSet<(int X, int Y)>();
        var activeUgWater = spawnWeights != null
            ? RmgSpawnWeights.Apply(H4ObjectCatalog.WaterObjects, spawnWeights.WaterObjects)
            : H4ObjectCatalog.WaterObjects;
        int ugWaterObjWeight = activeUgWater.Sum(w => w.Weight);
        double ugWaterLootChance = Math.Clamp(0.14 * Math.Pow(Math.Clamp(treasureMult, 0.25, 6.0), 0.55), 0.03, 0.35);
        double ugWaterDecorChance = Math.Clamp(0.16 * Math.Clamp(decorMult, 0.0, 2.5), 0.0, 0.40);
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (geom.GetTile(ugLayer, x, y).Terrain != H4Terrain.WaterDeep) continue;
            if (ugWaterPlaced.Any(p => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < 16)) continue;
            double roll = rng.NextDouble();
            if (ugWaterObjWeight > 0 && roll < ugWaterLootChance)
            {
                var wObj = H4ObjectCatalog.Instantiate(PickWeighted(activeUgWater, ugWaterObjWeight, rng), x, y);
                wObj.Z = 1;
                map.Objects.Add(wObj);
                ugWaterPlaced.Add((x, y));
                ugWaterLootPlaced.Add((x, y));
            }
            else if (roll < ugWaterLootChance + ugWaterDecorChance)
            {
                var dObj = H4ObjectCatalog.CreateWaterDecoration(rng, x, y);
                dObj.Z = 1;
                map.Objects.Add(dObj);
                ugWaterPlaced.Add((x, y));
            }
        }

        // Large underground lakes with rich loot get a Shipyard; smaller underground pools get a ready Boat!
        if (ugWaterLootPlaced.Count > 0)
            PlaceLakeShipyardsOrBoats(map, ugLayer, geom, ugIsWater, ugBlocked, ugOccupied, ugWaterLootPlaced, z: 1, rng: rng);

        // 6. Place paired Up-Gates on Z=1 + Central Underground Neutral Town + Stone Roads *BEFORE* Underground Biome Decor
        //    so rocks/trees/columns NEVER spawn inside Up-Gate exits, inside the town body, or across stone roads!
        foreach (var (gx, gy, _) in gateAnchors)
        {
            map.Objects.Add(new H4SubterraneanGateObject { X = gx, Y = gy, Z = 1, IsUp = true });
            MarkRect(ugBlocked, size, gx, gy, gx + 1, gy + 1);
            MarkRect(ugOccupied, size, gx - 1, gy - 1, gx + 2, gy + 2);
        }

        if (hasCentralVault)
        {
            var vaultGate = (X: vcx, Y: vcy);
            if (allowNeutralTown)
            {
                int townX = vcx - 3, townY = vcy - 3;
                if (biomeMatchedTowns)
                {
                    var ugTownTer = geom.GetTile(ugLayer, vcx, vcy).Terrain;
                    var nativeTown = PickBiomeNativeTown(ugTownTer, rng);
                    map.Objects.Add(new H4TownObject
                    {
                        X = townX, Y = townY, Z = 1,
                        DefName = nativeTown.DefRight,
                        Alignment = nativeTown.Alignment,
                        Orientation = "right",
                        Owner = H4PlayerColor.Neutral
                    });
                }
                else
                {
                    map.Objects.Add(new H4RandomTownObject
                    {
                        X = townX, Y = townY, Z = 1,
                        DefName = "castle.Random Town R",
                        Orientation = "right",
                        Owner = H4PlayerColor.Neutral,
                        LinkedPlayer = null
                    });
                }
                MarkRect(ugBlocked, size, townX - 1, townY - 1, townX + 6, townY + 6);
                MarkRect(ugOccupied, size, townX - 2, townY - 2, townX + 7, townY + 7);
                vaultGate = (X: Math.Min(size - 6, townX + 7), Y: Math.Min(size - 6, townY + 2));
                for (int gy = townY + 2; gy <= townY + 3; gy++)
                for (int dx = townX + 5; dx <= townX + 6; dx++)
                {
                    if (!geom.IsInside(dx, gy)) continue;
                    if (dx >= townX + 6) ugBlocked[dx, gy] = false;
                    geom.GetTile(ugLayer, dx, gy).Road = H4Road.Stone;
                    ugRoadMask[dx, gy] = true;
                }
                if (geom.IsInside(vaultGate.X, vaultGate.Y))
                {
                    ugBlocked[vaultGate.X, vaultGate.Y] = false;
                    geom.GetTile(ugLayer, vaultGate.X, vaultGate.Y).Road = H4Road.Stone;
                    ugRoadMask[vaultGate.X, vaultGate.Y] = true;
                }
            }

            // 7. Route Stone Underground Roads from each Up-Gate to the Central Vault + guard tunnel midpoints
            foreach (var (gx, gy, _) in gateAnchors)
            {
                var startPt = (X: gx, Y: Math.Min(size - 5, gy + 2));
                if (!geom.IsInside(startPt.X, startPt.Y) || !ugWalkable[startPt.X, startPt.Y] || ugIsWater[startPt.X, startPt.Y])
                {
                    // Find nearest dry walkable exit tile around the Up-Gate!
                    (int X, int Y)[] altOffsets = [(0, 2), (1, 2), (2, 0), (2, 1), (-1, 0), (-1, 1), (0, -1), (1, -1)];
                    foreach (var (odx, ody) in altOffsets)
                    {
                        int ax = gx + odx, ay = gy + ody;
                        if (geom.IsInside(ax, ay) && ugWalkable[ax, ay] && !ugIsWater[ax, ay])
                        {
                            startPt = (ax, ay);
                            break;
                        }
                    }
                }
                if (geom.IsInside(startPt.X, startPt.Y) && ugWalkable[startPt.X, startPt.Y] && !ugIsWater[startPt.X, startPt.Y])
                    ugBlocked[startPt.X, startPt.Y] = false;
                var path = H4RoadRouter.FindRoadPath(geom, ugBlocked, ugRoadMask, startPt, vaultGate);
                if (path != null)
                {
                    foreach (var (px, py) in path)
                    {
                        var t = geom.GetTile(ugLayer, px, py);
                        if (t.Road == H4Road.None && t.Terrain is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver))
                        {
                            t.Road = H4Road.Stone;
                            roadsPlaced++;
                        }
                        ugRoadMask[px, py] = true;
                    }
                }
            }
        }

        // Sprinkle thematic Underground Biome Decor AFTER Up-Gates, Central Town & Stone Roads (so exits are NEVER blocked!)
        int ugDecorCount = (int)Math.Round((walkableCells.Count / 14.0) * Math.Clamp(decorMult, 0.0, 5.0));
        for (int di = 0; di < ugDecorCount && walkableCells.Count > 0; di++)
        {
            var (dx, dy) = walkableCells[rng.Next(walkableCells.Count)];
            if (ugOccupied[dx, dy] || ugBlocked[dx, dy] || ugRoadMask[dx, dy] || ugIsWater[dx, dy]) continue;
            if (NearRoad(ugRoadMask, size, dx, dy)) continue;
            // Don't choke narrow 1-tile corridors with impassable decor
            int openNb = 0;
            foreach (var (ox, oy) in H4GridGeometry.Dirs4)
                if (geom.IsInside(dx + ox, dy + oy) && ugWalkable[dx + ox, dy + oy] && !ugBlocked[dx + ox, dy + oy])
                    openNb++;
            if (openNb < 3) continue;
            var ter = geom.GetTile(ugLayer, dx, dy).Terrain;
            BiomeDecorKind dk = ter switch
            {
                H4Terrain.MagicGarden => rng.NextDouble() < 0.6 ? BiomeDecorKind.Mushrooms : BiomeDecorKind.SubterraneanTrees,
                H4Terrain.VolcanicHot or H4Terrain.ScorchedEarth => rng.NextDouble() < 0.35 ? BiomeDecorKind.Geysers : (rng.NextDouble() < 0.5 ? BiomeDecorKind.LavaFlows : BiomeDecorKind.LavaRocks),
                H4Terrain.CursedGround => rng.NextDouble() < 0.65 ? BiomeDecorKind.Skeletons : BiomeDecorKind.Columns,
                H4Terrain.EnchantedStone or H4Terrain.Ice => rng.NextDouble() < 0.6 ? BiomeDecorKind.SnowRocks : BiomeDecorKind.Columns,
                _ => rng.Next(4) switch
                {
                    0 => BiomeDecorKind.SubterraneanTrees,
                    1 => BiomeDecorKind.SubterraneanRocks,
                    2 => BiomeDecorKind.Mushrooms,
                    _ => BiomeDecorKind.Moss
                }
            };

            // Keep multi-tile underground props (especially large Dragon/Dino Skeletons!) strictly inside open cavern floor
            // so sprites NEVER poke through cavern walls into the black CaveNoEdge void!
            int wallClearance = dk == BiomeDecorKind.Skeletons ? 2 : (dk is BiomeDecorKind.Mushrooms or BiomeDecorKind.Moss ? 0 : 1);
            if (wallClearance > 0)
            {
                bool clearOfWalls = true;
                for (int cy = -wallClearance; cy <= wallClearance && clearOfWalls; cy++)
                for (int cx = -wallClearance; cx <= wallClearance && clearOfWalls; cx++)
                {
                    int nx = dx + cx, ny = dy + cy;
                    if (!geom.IsInside(nx, ny) || !ugWalkable[nx, ny] || ugIsWater[nx, ny])
                        clearOfWalls = false;
                }
                if (!clearOfWalls) continue;
            }

            map.Objects.Add(H4BiomeRegistry.InstantiateDecor(dk, rng, dx, dy, z: 1, terrain: ter));
            ugOccupied[dx, dy] = true;
            ugBlocked[dx, dy] = true;
            if (dk == BiomeDecorKind.Skeletons)
                MarkRect(ugOccupied, size, dx - 1, dy - 1, dx + 1, dy + 1);
        }
        double megaGuardBoost = luckyMegaCavern ? 1.35 : 1.0;
        foreach (var (mx, my) in tunnelMidpoints)
        {
            if (geom.IsInside(mx, my) && ugWalkable[mx, my] && !ugBlocked[mx, my])
            {
                int gVal = (int)Math.Round(10000 * megaGuardBoost * Math.Clamp(guardMult, 0.25, 3.0));
                var gObj = H4ObjectCatalog.CreateGuard(_db, rng, mx, my, gVal);
                gObj.Z = 1;
                map.Objects.Add(gObj);
                ugOccupied[mx, my] = true;
                guardsPlaced++;
            }
        }

        // 7b. Populate every Labyrinth Dead-End Alcove with a guarded Lore Artifact (Tier 2..4), Shrine, or Relic!
        bool hasUgAllowedArt = artifactMult > 0.001 && H4ObjectCatalog.HasAllowedArtifact(allowedArtifactIds, isEquilibris);
        foreach (var (ax, ay) in alcoveCenters)
        {
            if (!geom.IsInsideWithMargin(ax, ay, 7) || ugBlocked[ax, ay] || ugOccupied[ax, ay] || ugIsWater[ax, ay]) continue;
            var aTer = geom.GetTile(ugLayer, ax, ay).Terrain;
            int minT = luckyMegaCavern ? 3 : 2;
            if (hasUgAllowedArt)
            {
                map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(aTer, null, minT, 4, allowedArtifactIds, rng, ax, ay, z: 1, isEquilibris: isEquilibris));
            }
            else
            {
                var chestBp = H4ObjectCatalog.ClusterPickups.First(p => p.Name == "Treasure Chest");
                var chObj = H4ObjectCatalog.Instantiate(chestBp, ax, ay);
                chObj.Z = 1;
                map.Objects.Add(chObj);
            }
            ugOccupied[ax, ay] = true;
            int agx = antiSteal ? ax : ax + 1;
            int agy = antiSteal ? ay : ay + 1;
            if (geom.IsInside(agx, agy) && ugWalkable[agx, agy] && !ugIsWater[agx, agy] && (antiSteal || (!ugOccupied[agx, agy] && !ugBlocked[agx, agy])))
            {
                int gVal = Math.Clamp((int)Math.Round((luckyMegaCavern ? 15000 : 9500) * guardMult), 4000, 26000);
                map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, agx, agy, gVal, aTer, z: 1));
                ugOccupied[agx, agy] = true;
                guardsPlaced++;
            }
            MarkRect(ugOccupied, size, ax - 1, ay - 1, ax + 2, ay + 2);
        }

        // 8. Populate Underground with Rare/Gold Mines, High-Tier Dwellings, Banks, Shrines, and Guarded Treasures
        bool TryFindUgSpot(int w, int h, out (int X, int Y) spot)
        {
            for (int tries = 0; tries < 140 && walkableCells.Count > 0; tries++)
            {
                var (x, y) = walkableCells[rng.Next(walkableCells.Count)];
                if (!IsRectFree(geom, ugOccupied, ugBlocked, ugRoadMask, null, x, y, w, h, pad: 1)) continue;
                spot = (x, y);
                return true;
            }
            spot = default;
            return false;
        }

        // Gold + Rare mines (exact per-mine footprints + guard door offsets!)
        double ugTScale = Math.Clamp(treasureMult * (luckyMegaCavern ? 1.55 : 1.0), 0.25, 10.0);
        double ugAScale = hasUgAllowedArt ? Math.Clamp(artifactMult * (luckyMegaCavern ? 1.65 : 1.0), 0.0, 10.0) : 0.0;
        int extraGoldMines = (size >= 228 ? 1 : 0) + (ugTScale >= 1.8 ? 1 : 0) + (luckyMegaCavern ? 1 : 0);
        var ugMines = new List<RmgMineBlueprint> { H4ObjectCatalog.GoldMine, H4ObjectCatalog.GoldMine };
        for (int gm = 0; gm < extraGoldMines; gm++) ugMines.Add(H4ObjectCatalog.GoldMine);
        ugMines.AddRange(H4ObjectCatalog.RareMines);
        if (luckyMegaCavern || size >= 152 || ugTScale >= 1.4)
            ugMines.AddRange(H4ObjectCatalog.RareMines.OrderBy(_ => rng.Next()).Take(ugTScale >= 2.0 ? 4 : 2));
        foreach (var mbp in ugMines)
        {
            if (!IsMineEnabled(enabledBuildings, mbp)) continue;
            int mw = mbp.Orientation != "right" ? 2 : (mbp.SubTypeId is 0 or 6 ? 1 : 2);
            int mh = mbp.Orientation == "right" && mbp.SubTypeId is 1 or 2 ? 3 : 2;
            if (!TryFindUgSpot(mw, mh, out var mp)) continue;
            map.Objects.Add(new H4MineObject
            {
                X = mp.X, Y = mp.Y, Z = 1,
                DefName = mbp.DefName, TypeId = 44, SubTypeId = mbp.SubTypeId, SubTypeName = mbp.SubTypeName,
                OrientationId = mbp.OrientationId, Orientation = mbp.Orientation, Owner = H4PlayerColor.Neutral
            });
            MarkRect(ugBlocked, size, mp.X, mp.Y, mp.X + mw - 1, mp.Y + mh - 1);
            MarkRect(ugOccupied, size, mp.X - 1, mp.Y - 1, mp.X + mw, mp.Y + mh);
            int gx = mbp.Orientation == "right" ? Math.Min(size - 5, mp.X + mw) : Math.Max(4, mp.X);
            int gy = mbp.Orientation == "right" ? Math.Min(size - 5, mp.Y + 1) : Math.Min(size - 5, mp.Y + mh);
            if (geom.IsInside(gx, gy) && ugWalkable[gx, gy] && !ugBlocked[gx, gy] && !ugIsWater[gx, gy])
            {
                var gObj = H4ObjectCatalog.CreateGuard(_db, rng, gx, gy, (int)Math.Round(9000 * megaGuardBoost * guardMult));
                gObj.Z = 1;
                map.Objects.Add(gObj);
                ugOccupied[gx, gy] = true;
                guardsPlaced++;
            }
        }

        // High-tier biome dwellings (Lvl 3-4) + Shrines (Lvl 2-3) + Creature Banks (all respecting Building Selector!)
        int[] ugDwLvls = luckyMegaCavern || size >= 228 ? [3, 3, 4, 4] : [3, 3, 4];
        bool anyDwellingAllowed = enabledBuildings == null || H4ObjectCatalog.SpecificDwellings.Any(d => enabledBuildings.Contains(d.DefName));
        if (anyDwellingAllowed)
        {
            foreach (int lvl in ugDwLvls)
            {
                if (!TryFindUgSpot(3, 3, out var dp)) continue;
                var dTer = geom.GetTile(ugLayer, dp.X, dp.Y).Terrain;
                map.Objects.Add(H4ObjectCatalog.CreateBiomeDwelling(dTer, null, Math.Max(2, lvl - 1), lvl, rng, dp.X, dp.Y, z: 1, enabledBuildings: enabledBuildings));
                MarkRect(ugBlocked, size, dp.X, dp.Y, dp.X + 2, dp.Y + 2);
                MarkRect(ugOccupied, size, dp.X - 1, dp.Y - 1, dp.X + 3, dp.Y + 3);
            }
        }
        foreach (int slvl in new[] { 2, 3, 3 })
        {
            if (!TryFindUgSpot(2, 2, out var sp)) continue;
            map.Objects.Add(new H4RandomShrineObject { X = sp.X, Y = sp.Y, Z = 1, Level = slvl });
            MarkRect(ugBlocked, size, sp.X, sp.Y, sp.X + 1, sp.Y + 1);
            MarkRect(ugOccupied, size, sp.X - 1, sp.Y - 1, sp.X + 2, sp.Y + 2);
        }
        var ugBankPool = enabledBuildings != null
            ? H4ObjectCatalog.CreatureBanks.Where(b => enabledBuildings.Contains(b.Name))
            : H4ObjectCatalog.CreatureBanks;
        var ugAllowedBanks = spawnWeights != null
            ? RmgSpawnWeights.Apply(ugBankPool, spawnWeights.CreatureBanks)
            : ugBankPool.ToArray();
        int ugBankWeight = ugAllowedBanks.Sum(b => b.Weight);
        int ugBankCount = Math.Clamp((int)Math.Round((luckyMegaCavern ? 6 : (size >= 228 ? 5 : 3)) * Math.Sqrt(Math.Max(0.5, ugTScale))), 1, 14);
        for (int b = 0; b < ugBankCount && ugBankWeight > 0; b++)
        {
            var bankBp = PickWeighted(ugAllowedBanks, ugBankWeight, rng);
            if (!TryFindUgSpot(bankBp.Width, bankBp.Height, out var bp)) continue;
            var obj = H4ObjectCatalog.Instantiate(bankBp, bp.X, bp.Y);
            obj.Z = 1;
            map.Objects.Add(obj);
            MarkRect(ugBlocked, size, bp.X, bp.Y, bp.X + bankBp.Width - 1, bp.Y + bankBp.Height - 1);
            MarkRect(ugOccupied, size, bp.X - 1, bp.Y - 1, bp.X + bankBp.Width, bp.Y + bankBp.Height);
        }

        // Guarded underground treasure & Lore Artifact clusters (weighted by spawn_weights.json + Underground sliders!)
        var ugBasePickups = spawnWeights != null
            ? RmgSpawnWeights.Apply(H4ObjectCatalog.ClusterPickups, spawnWeights.Pickups)
            : H4ObjectCatalog.ClusterPickups;
        var ugPickups = ugBasePickups
            .Select(p => p.TypeName is "random_artifact" or "magic_gem" ? p with { Weight = (int)Math.Round(p.Weight * ugAScale) } : p)
            .Where(p => p.Weight > 0)
            .ToArray();
        int baseUgBudget = size >= 228 ? 155000 : (size >= 152 ? 105000 : (size >= 100 ? 74000 : 44000));
        int ugBudget = (int)Math.Round(baseUgBudget * ugTScale);
        int pickupWeight = ugPickups.Sum(p => p.Weight);
        int maxUgAttempts = Math.Clamp((int)Math.Round((size >= 152 ? 220 : 140) * Math.Max(1.0, ugTScale)), 120, 1600);
        for (int attempt = 0; attempt < maxUgAttempts && ugBudget > 1500 && pickupWeight > 0; attempt++)
        {
            if (!TryFindUgSpot(2, 2, out var cp)) continue;
            var bp = PickWeighted(ugPickups, pickupWeight, rng);
            var cTer = geom.GetTile(ugLayer, cp.X, cp.Y).Terrain;
            if (bp.TypeName == "random_artifact")
            {
                map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(cTer, null, 2, 4, allowedArtifactIds, rng, cp.X, cp.Y, z: 1, isEquilibris: isEquilibris));
            }
            else
            {
                var item = H4ObjectCatalog.Instantiate(bp, cp.X, cp.Y);
                item.Z = 1;
                map.Objects.Add(item);
            }
            ugOccupied[cp.X, cp.Y] = true;
            ugBudget -= bp.Value;

            int gx = antiSteal ? cp.X : cp.X + 1;
            int gy = antiSteal ? cp.Y : cp.Y + 1;
            if (geom.IsInside(gx, gy) && ugWalkable[gx, gy] && (antiSteal || (!ugOccupied[gx, gy] && !ugBlocked[gx, gy])))
            {
                int gVal = Math.Clamp((int)(bp.Value * 1.25 * guardMult), 4000, 22000);
                var gObj = H4ObjectCatalog.CreateGuard(_db, rng, gx, gy, gVal, cTer, z: 1);
                map.Objects.Add(gObj);
                ugOccupied[gx, gy] = true;
                guardsPlaced++;
            }
            MarkRect(ugOccupied, size, cp.X - 1, cp.Y - 1, cp.X + 2, cp.Y + 2);
        }

        // Dedicated Underground Lore Artifact spawns (scaled directly by Underground Artifact slider!)
        if (ugAScale > 0.05)
        {
            int baseUgArts = size >= 228 ? 10 : (size >= 152 ? 7 : 4);
            int extraUgArts = Math.Clamp((int)Math.Round(baseUgArts * ugAScale), 1, 45);
            for (int ea = 0; ea < extraUgArts; ea++)
            {
                if (!TryFindUgSpot(2, 2, out var ap)) continue;
                var aTer = geom.GetTile(ugLayer, ap.X, ap.Y).Terrain;
                int minT = ea % 3 == 0 ? 3 : 2;
                map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(aTer, null, minT, 4, allowedArtifactIds, rng, ap.X, ap.Y, z: 1, isEquilibris: isEquilibris));
                ugOccupied[ap.X, ap.Y] = true;
                int agx = antiSteal ? ap.X : ap.X + 1;
                int agy = antiSteal ? ap.Y : ap.Y + 1;
                if (geom.IsInside(agx, agy) && ugWalkable[agx, agy] && !ugIsWater[agx, agy] && (antiSteal || (!ugOccupied[agx, agy] && !ugBlocked[agx, agy])))
                {
                    int gVal = Math.Clamp((int)Math.Round((minT >= 3 ? 12000 : 7500) * guardMult), 3500, 24000);
                    map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, agx, agy, gVal, aTer, z: 1));
                    ugOccupied[agx, agy] = true;
                    guardsPlaced++;
                }
                MarkRect(ugOccupied, size, ap.X - 1, ap.Y - 1, ap.X + 2, ap.Y + 2);
            }
        }

        // Loose Underground Resource Piles & Chests (weighted by spawn_weights.json!)
        var ugLoosePiles = ugBasePickups
            .Where(p => p.IsMaterialPile || p.Name is "Treasure Chest" or "Campfire" or "Skeleton Corpse")
            .ToArray();
        int ugLooseWeight = ugLoosePiles.Sum(p => p.Weight);
        int baseLoose = size >= 228 ? 24 : (size >= 152 ? 16 : 10);
        int looseTarget = Math.Clamp((int)Math.Round(baseLoose * Math.Pow(ugTScale, 0.85)), 4, 90);
        for (int lp = 0; lp < looseTarget && ugLooseWeight > 0; lp++)
        {
            if (!TryFindUgSpot(1, 1, out var pp)) continue;
            var bp = PickWeighted(ugLoosePiles, ugLooseWeight, rng);
            var item = H4ObjectCatalog.Instantiate(bp, pp.X, pp.Y);
            item.Z = 1;
            map.Objects.Add(item);
            ugOccupied[pp.X, pp.Y] = true;
        }

        // Optional Underground Wandering Neutral Patrols!
        if (wanderingArmies)
        {
            int ugRoamCount = luckyMegaCavern ? 4 : 2;
            for (int rw = 0; rw < ugRoamCount; rw++)
            {
                if (!TryFindUgSpot(1, 1, out var wp)) continue;
                var wTer = geom.GetTile(ugLayer, wp.X, wp.Y).Terrain;
                int wVal = (int)Math.Round(rng.Next(7000, 15000) * guardMult);
                map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, wp.X, wp.Y, wVal, wTer, z: 1, wandering: true));
                ugOccupied[wp.X, wp.Y] = true;
                guardsPlaced++;
            }
        }

        // 8b. Secret Underground Portal Vaults: pre-reserved non-colliding Two-Way Gateways (strictly unused channels <= 6!)
        for (int vi = 0; vi < secretVaults.Count; vi++)
        {
            var vault = secretVaults[vi];
            int portalCh = vault.Channel;
            var surfPortal = vault.SurfPortal;

            // Surface Portal (Z=0) + tough Guard (pre-reserved before MarkRect(surfOccupied) so its own halo never blocks it!)
            map.Objects.Add(new H4PortalObject { X = surfPortal.X, Y = surfPortal.Y, Z = 0, Kind = H4PortalKind.TwoWayGateway, Channel = portalCh });
            if (vault.SurfGuard is { } sg)
            {
                map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, sg.X, sg.Y, (int)Math.Round(13000 * guardMult), H4Terrain.VolcanicHot, z: 0));
                surfOccupied[sg.X, sg.Y] = true;
                guardsPlaced++;
            }

            // Underground Portal (Z=1) inside the secret vault (already reserved in ugBlocked/ugOccupied before Step 8!)
            map.Objects.Add(new H4PortalObject { X = vault.CX, Y = vault.CY, Z = 1, Kind = H4PortalKind.TwoWayGateway, Channel = portalCh });

            // Pack the secret vault with Major/Relic Lore Artifacts & Treasure Chests!
            var vTer = geom.GetTile(ugLayer, vault.CX, vault.CY).Terrain;
            int placedVaultLoot = 0;
            foreach (var (lx, ly) in vault.Cells.OrderBy(_ => rng.Next()))
            {
                if (placedVaultLoot >= 5) break;
                if (!IsRectFree(geom, ugOccupied, ugBlocked, ugRoadMask, null, lx, ly, 1, 1, pad: 0)) continue;
                if (placedVaultLoot < 3 && hasUgAllowedArt)
                {
                    map.Objects.Add(H4ObjectCatalog.CreateLoreArtifact(vTer, "Dragon", 3, 4, allowedArtifactIds, rng, lx, ly, z: 1, isEquilibris: isEquilibris));
                }
                else
                {
                    var chestBp = H4ObjectCatalog.ClusterPickups.First(p => p.Name == "Treasure Chest");
                    var chObj = H4ObjectCatalog.Instantiate(chestBp, lx, ly);
                    chObj.Z = 1;
                    map.Objects.Add(chObj);
                }
                ugOccupied[lx, ly] = true;
                placedVaultLoot++;
            }
            // Boss guard inside secret vault
            var bossCell = vault.Cells.FirstOrDefault(c => !ugOccupied[c.X, c.Y] && !ugBlocked[c.X, c.Y]);
            if (bossCell != default)
            {
                map.Objects.Add(H4ObjectCatalog.CreateGuard(_db, rng, bossCell.X, bossCell.Y, (int)Math.Round(18000 * guardMult), vTer, "Dragon", z: 1));
                ugOccupied[bossCell.X, bossCell.Y] = true;
                guardsPlaced++;
            }
        }

        // Apply Underground Terrain & Road Auto-Tiling
        H4AutoTiler.ApplyTerrainTransitions(ugLayer, geom, rng);
        H4AutoTiler.ApplyRoadOverlays(ugLayer, geom, rng);
    }

}
