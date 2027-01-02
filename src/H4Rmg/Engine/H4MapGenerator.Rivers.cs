using H4Core.Data;
using H4Core.Maps;
using H4Rmg.Catalog;
using H4Rmg.Templates;

namespace H4Rmg.Engine;

public sealed partial class H4MapGenerator
{
    private static void CarveDownhillRiver(
        H4TerrainLayer layer, H4GridGeometry geom, double[,] tileHeight, bool[,] occupied,
        (int X, int Y) start, (int X, int Y) targetMouth, List<(int X, int Y)> townCenters, Random rng,
        int[,]? waterCompSize = null, int minMouthLakeTiles = 0)
    {
        // Realistic Watershed Hydrology:
        // 1) Trace the main river spine from mountain headwater to lake/sea mouth.
        // 2) Spawn 1..3 smaller 1-tile tributaries (and occasional feeder creeks) joining at natural acute upstream angles.
        // 3) Accumulate water flow downstream: each tributary confluence widens the main river (1 -> 2 -> 3 -> 4 tiles)!
        var carved = new HashSet<(int X, int Y)>();

        bool InsideAnyTownBox(int rx, int ry, int pad = 2)
        {
            foreach (var tc in townCenters)
                if (rx >= tc.X - pad && rx <= tc.X + 5 + pad && ry >= tc.Y - pad && ry <= tc.Y + 5 + pad)
                    return true;
            return false;
        }

        void PaintRiverDisc(int cx, int cy, double radius)
        {
            int rInt = (int)Math.Ceiling(radius);
            for (int dy = -rInt; dy <= rInt; dy++)
            for (int dx = -rInt; dx <= rInt; dx++)
            {
                if (dx * dx + dy * dy > radius * radius) continue;
                int rx = cx + dx, ry = cy + dy;
                if (!geom.IsInside(rx, ry)) continue;
                if (InsideAnyTownBox(rx, ry, pad: 2)) continue; // NEVER flood any 6x6 town or its gate!
                var rt = geom.GetTile(layer, rx, ry);
                if (rt.Terrain is H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;
                rt.Terrain = H4Terrain.WaterRiver;
                carved.Add((rx, ry));
                MarkRect(occupied, geom.Size, rx - 2, ry - 2, rx + 2, ry + 2);
            }
        }

        List<(int X, int Y)> TraceMeanderPath((int X, int Y) p0, (int X, int Y) p1, bool stopAtWater, double ampScale)
        {
            double dxTotal = p1.X - p0.X;
            double dyTotal = p1.Y - p0.Y;
            double totalLen = Math.Max(1.0, Math.Sqrt(dxTotal * dxTotal + dyTotal * dyTotal));
            double perpX = -dyTotal / totalLen;
            double perpY = dxTotal / totalLen;
            double phase = rng.NextDouble() * Math.PI * 2.0;
            double freq = 1.5 + rng.NextDouble() * 1.5;
            double amp = Math.Min(11.0, Math.Max(3.0, totalLen * 0.12)) * ampScale;
            int sampleSteps = Math.Max(48, (int)(totalLen * 2.3) + 18);

            var pts = new List<(int X, int Y)>(sampleSteps + 4);
            int lakeDepthSteps = 0;
            for (int s = 0; s <= sampleSteps; s++)
            {
                double t = (double)s / sampleSteps;
                double meander = Math.Sin(t * Math.PI * freq + phase) * amp * Math.Sin(t * Math.PI);
                double fx = p0.X + dxTotal * t + perpX * meander;
                double fy = p0.Y + dyTotal * t + perpY * meander;

                // Always steer smoothly around EVERY town's true 6x6 body center (tc.X+2.5, tc.Y+2.5)!
                foreach (var tc in townCenters)
                {
                    double vx = fx - (tc.X + 2.5), vy = fy - (tc.Y + 2.5);
                    double d = Math.Sqrt(vx * vx + vy * vy);
                    if (d < 13.5)
                    {
                        if (d < 0.1) { vx = perpX; vy = perpY; d = 1.0; }
                        double push = (13.5 - d);
                        fx += (vx / d) * push;
                        fy += (vy / d) * push;
                    }
                }

                int cx = Math.Clamp((int)Math.Round(fx), 5, geom.Size - 6);
                int cy = Math.Clamp((int)Math.Round(fy), 5, geom.Size - 6);
                if (!geom.IsInside(cx, cy)) continue;
                if (pts.Count == 0 || pts[^1].X != cx || pts[^1].Y != cy)
                    pts.Add((cx, cy));

                if (stopAtWater && geom.GetTile(layer, cx, cy).Terrain is H4Terrain.WaterShallow or H4Terrain.WaterDeep
                    && (waterCompSize == null || waterCompSize[cx, cy] >= minMouthLakeTiles))
                {
                    lakeDepthSteps++;
                    if (lakeDepthSteps >= 3) break;
                }
            }
            return pts;
        }

        // 1) Trace main river spine
        var spine = TraceMeanderPath(start, targetMouth, stopAtWater: true, ampScale: 1.0);
        if (spine.Count < 4) return;

        // Track accumulated flow volume at every step of the main spine (starts at 1 = narrow mountain stream!)
        var flow = new double[spine.Count];
        Array.Fill(flow, 1.0);

        // 2) Spawn 1..3 smaller tributaries joining at natural acute upstream angles (only on rivers >= 20 steps long!)
        int targetTribs = spine.Count >= 90 ? 3 : spine.Count >= 50 ? 2 : spine.Count >= 20 ? 1 : 0;
        var usedSides = new List<(int Idx, int Side)>();
        for (int ti = 0; ti < targetTribs; ti++)
        {
            double frac = 0.22 + (ti + 0.35 + rng.NextDouble() * 0.35) * (0.55 / targetTribs);
            int maxJoin = Math.Max(6, spine.Count - 10);
            if (maxJoin >= spine.Count) maxJoin = spine.Count - 1;
            int minJoin = Math.Min(6, maxJoin);
            int joinIdx = Math.Clamp((int)(spine.Count * frac), minJoin, maxJoin);
            int side = (ti % 2 == 0 ? 1 : -1) * (rng.NextDouble() < 0.75 ? 1 : -1);
            if (usedSides.Any(u => Math.Abs(u.Idx - joinIdx) < 12 && u.Side == side)) side = -side;
            usedSides.Add((joinIdx, side));

            var jp = spine[joinIdx];
            var upRef = spine[Math.Max(0, joinIdx - 6)];
            double fdx = jp.X - upRef.X, fdy = jp.Y - upRef.Y;
            double flen = Math.Max(1.0, Math.Sqrt(fdx * fdx + fdy * fdy));
            double dirX = fdx / flen, dirY = fdy / flen;
            double pX = -dirY * side, pY = dirX * side;

            // Tributary starts upstream & off to the side (~35-55 deg confluence angle!)
            double tribLen = Math.Clamp(14.0 + rng.NextDouble() * 18.0, 12.0, geom.Size * 0.22);
            int tsx = Math.Clamp((int)Math.Round(jp.X + pX * tribLen * 0.78 - dirX * tribLen * 0.62), 7, geom.Size - 8);
            int tsy = Math.Clamp((int)Math.Round(jp.Y + pY * tribLen * 0.78 - dirY * tribLen * 0.62), 7, geom.Size - 8);
            if (!geom.IsInsideWithMargin(tsx, tsy, 6)) continue;
            if (geom.GetTile(layer, tsx, tsy).Terrain is H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;
            if (townCenters.Any(tc => (tc.X - tsx) * (tc.X - tsx) + (tc.Y - tsy) * (tc.Y - tsy) < 144)) continue;

            var tribPts = TraceMeanderPath((tsx, tsy), jp, stopAtWater: false, ampScale: 0.70);
            if (tribPts.Count < 4) continue;
            // Skip tributaries that would get cut in half by a town or loop back onto the main spine!
            if (tribPts.Any(p => InsideAnyTownBox(p.X, p.Y, pad: 2))) continue;
            // Ensure tributary doesn't re-cross the main spine prematurely (prevents weird river loops/donuts!)
            bool prematureCross = false;
            for (int k = 0; k < tribPts.Count - 4 && !prematureCross; k++)
            {
                var tp = tribPts[k];
                for (int si = 0; si < spine.Count; si++)
                {
                    if (Math.Abs(si - joinIdx) <= 6) continue;
                    if ((spine[si].X - tp.X) * (spine[si].X - tp.X) + (spine[si].Y - tp.Y) * (spine[si].Y - tp.Y) <= 9)
                    {
                        prematureCross = true;
                        break;
                    }
                }
            }
            if (prematureCross) continue;

            // Optional tiny feeder creek into long tributaries on Large/XL maps!
            double tribFlowBoost = 1.0;
            int creekJoin = -1;
            if (tribPts.Count >= 22 && geom.Size >= 152 && rng.NextDouble() < 0.55)
            {
                creekJoin = tribPts.Count / 2;
                var cp = tribPts[creekJoin];
                var cup = tribPts[Math.Max(0, creekJoin - 4)];
                double cdx = cp.X - cup.X, cdy = cp.Y - cup.Y;
                double clen = Math.Max(1.0, Math.Sqrt(cdx * cdx + cdy * cdy));
                int cSide = rng.NextDouble() < 0.5 ? 1 : -1;
                double cLen = 9.0 + rng.NextDouble() * 8.0;
                int csx = Math.Clamp((int)Math.Round(cp.X + (-cdy / clen) * cSide * cLen * 0.75 - (cdx / clen) * cLen * 0.65), 7, geom.Size - 8);
                int csy = Math.Clamp((int)Math.Round(cp.Y + (cdx / clen) * cSide * cLen * 0.75 - (cdy / clen) * cLen * 0.65), 7, geom.Size - 8);
                if (geom.IsInsideWithMargin(csx, csy, 6) &&
                    geom.GetTile(layer, csx, csy).Terrain is not (H4Terrain.WaterShallow or H4Terrain.WaterDeep) &&
                    !townCenters.Any(tc => (tc.X - csx) * (tc.X - csx) + (tc.Y - csy) * (tc.Y - csy) < 121))
                {
                    var creekPts = TraceMeanderPath((csx, csy), cp, stopAtWater: false, ampScale: 0.6);
                    if (!creekPts.Any(p => InsideAnyTownBox(p.X, p.Y, pad: 2)))
                    {
                        for (int ci = 0; ci < creekPts.Count; ci++)
                        {
                            var pt = creekPts[ci];
                            if (ci > 0 && Math.Abs(pt.X - creekPts[ci - 1].X) == 1 && Math.Abs(pt.Y - creekPts[ci - 1].Y) == 1)
                                PaintRiverDisc(pt.X, creekPts[ci - 1].Y, 0.45);
                            PaintRiverDisc(pt.X, pt.Y, 0.45); // narrow 1-tile feeder creek!
                        }
                        tribFlowBoost = 1.45;
                    }
                }
            }

            // Carve tributary: starts as a 1-tile brook, widens slightly if a feeder creek joined!
            for (int k = 0; k < tribPts.Count; k++)
            {
                var pt = tribPts[k];
                if (k > 0 && Math.Abs(pt.X - tribPts[k - 1].X) == 1 && Math.Abs(pt.Y - tribPts[k - 1].Y) == 1)
                    PaintRiverDisc(pt.X, tribPts[k - 1].Y, 0.45);
                double tt = (double)k / Math.Max(1, tribPts.Count - 1);
                double tRadius = (creekJoin >= 0 && k >= creekJoin) ? (0.65 + 0.30 * tt) : (0.45 + 0.15 * tt);
                PaintRiverDisc(pt.X, pt.Y, tRadius);
            }

            // Accumulate tributary water into the main river downstream of the confluence!
            for (int s = joinIdx; s < spine.Count; s++)
                flow[s] += tribFlowBoost;
        }

        // 3) Carve main river spine with width proportional to accumulated flow (1 tile -> 2 -> 3 -> 4 tiles)!
        bool reachedWater = false;
        double widthPhase = rng.NextDouble() * Math.PI * 2.0;
        double widthFreq = 2.0 + rng.NextDouble() * 1.6;
        for (int s = 0; s < spine.Count; s++)
        {
            var (cx, cy) = spine[s];
            if (s > 0 && Math.Abs(cx - spine[s - 1].X) == 1 && Math.Abs(cy - spine[s - 1].Y) == 1)
                PaintRiverDisc(cx, spine[s - 1].Y, 0.45);

            var centerTile = geom.GetTile(layer, cx, cy);
            if (centerTile.Terrain is H4Terrain.WaterShallow or H4Terrain.WaterDeep)
            {
                reachedWater = true;
                PaintRiverDisc(cx, cy, Math.Clamp(1.05 + (flow[s] - 1.0) * 0.28, 1.15, 2.05));
                continue;
            }

            double t = (double)s / Math.Max(1, spine.Count - 1);
            // Smoothly ramp width over ~6 tiles after each confluence so widening looks completely natural!
            double smoothFlow = flow[s];
            if (s >= 4) smoothFlow = (flow[s] + flow[s - 2] + flow[s - 4]) / 3.0;
            double widthWave = Math.Sin(t * Math.PI * widthFreq + widthPhase) * 0.16;
            // Flow 1 -> ~0.48 (1 tile), Flow 2 -> ~0.95 (2 tiles), Flow 3 -> ~1.35 (3 tiles), Flow 4+ -> ~1.75 (3-4 tiles)!
            double baseR = 0.45 + (smoothFlow - 1.0) * 0.42 + t * 0.18 + widthWave;
            if (t > 0.88) baseR += (t - 0.88) * 2.2; // gentle estuary flare near lake/sea mouth!
            double brushR = Math.Clamp(baseR, 0.45, 2.05);
            PaintRiverDisc(cx, cy, brushR);
        }

        // 4) Guaranteed mouth connection: if the river hasn't touched WaterShallow/WaterDeep yet,
        //    locate the EXACT nearest actual water tile on the map and carve straight into it!
        var lastPt = spine[^1];
        int lastCx = lastPt.X, lastCy = lastPt.Y;
        double mouthR = Math.Clamp(0.95 + (flow[^1] - 1.0) * 0.35, 1.0, 1.95);
        if (!reachedWater)
        {
            (int X, int Y)? nearestWater = null;
            int bestD2 = int.MaxValue;
            foreach (var (wx, wy) in geom.EnumerateAllCells())
            {
                var wt = geom.GetTile(layer, wx, wy).Terrain;
                if (wt is not (H4Terrain.WaterShallow or H4Terrain.WaterDeep)) continue;
                if (waterCompSize != null && waterCompSize[wx, wy] < minMouthLakeTiles) continue;
                int d2 = (wx - lastCx) * (wx - lastCx) + (wy - lastCy) * (wy - lastCy);
                if (d2 < bestD2) { bestD2 = d2; nearestWater = (wx, wy); }
            }
            if (nearestWater is { } nw && bestD2 <= 1600)
            {
                // Use meandering town-avoiding path into the lake/sea instead of a straight laser line!
                var extPts = TraceMeanderPath((lastCx, lastCy), nw, stopAtWater: true, ampScale: 0.65);
                for (int ext = 0; ext < extPts.Count; ext++)
                {
                    var (ex, ey) = extPts[ext];
                    if (ext > 0 && Math.Abs(ex - extPts[ext - 1].X) == 1 && Math.Abs(ey - extPts[ext - 1].Y) == 1)
                        PaintRiverDisc(ex, extPts[ext - 1].Y, 0.45);
                    var tile = geom.GetTile(layer, ex, ey);
                    if (tile.Terrain is H4Terrain.WaterShallow or H4Terrain.WaterDeep)
                    {
                        PaintRiverDisc(ex, ey, Math.Min(2.05, mouthR + 0.15));
                        break;
                    }
                    PaintRiverDisc(ex, ey, mouthR);
                }
            }
        }

        // 1-pass river bend smoothing: fill any sharp 1-tile inner bend notches (land tile with >= 5 river neighbors)
        var toSmooth = new List<(int X, int Y)>();
        foreach (var (rx, ry) in carved)
        {
            foreach (var (dx, dy) in H4GridGeometry.Dirs4)
            {
                int nx = rx + dx, ny = ry + dy;
                if (!geom.IsInsideWithMargin(nx, ny, 5)) continue;
                if (InsideAnyTownBox(nx, ny, pad: 2)) continue;
                var nt = geom.GetTile(layer, nx, ny);
                if (nt.Terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) continue;
                int riverNb = 0;
                foreach (var (ddx, ddy) in H4GridGeometry.Dirs8)
                {
                    int nnx = nx + ddx, nny = ny + ddy;
                    if (geom.IsInside(nnx, nny) && geom.GetTile(layer, nnx, nny).Terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep)
                        riverNb++;
                }
                if (riverNb >= 5) toSmooth.Add((nx, ny));
            }
        }
        foreach (var (sx, sy) in toSmooth)
        {
            geom.GetTile(layer, sx, sy).Terrain = H4Terrain.WaterRiver;
            MarkRect(occupied, geom.Size, sx - 2, sy - 2, sx + 2, sy + 2);
        }
    }

    private static void PlaceMine(H4Map map, bool[,] blocked, bool[,] occupied, int size, RmgMineBlueprint bp, int x, int y, out (int X, int Y) entrance)
    {
        map.Objects.Add(new H4MineObject
        {
            X = x, Y = y, Z = 0,
            DefName = bp.DefName,
            TypeId = 44,
            SubTypeId = bp.SubTypeId,
            SubTypeName = bp.SubTypeName,
            OrientationId = bp.OrientationId,
            Orientation = bp.Orientation,
            Owner = H4PlayerColor.Neutral
        });
        // Exact mine footprints verified from adv_object.mine.*.h4d:
        // - Sawmill R (1) & Ore Pit R (2): 2X x 3Y ([x..x+1] x [y..y+2]), entrance (x+2, y+1)
        // - Gold R (0) & Gem R (6):        1X x 2Y ([x]      x [y..y+1]), entrance (x+1, y+1)
        // - Crystal R (3) & Sulfur R (4):  2X x 2Y ([x..x+1] x [y..y+1]), entrance (x+2, y+1)
        // - Alchemist's Lab (5, left):     2X x 2Y ([x..x+1] x [y..y+1]), entrance (x,   y+2)
        int mw, mh;
        if (bp.Orientation != "right")
        {
            mw = 2; mh = 2;
        }
        else if (bp.SubTypeId is 0 or 6)
        {
            mw = 1; mh = 2;
        }
        else if (bp.SubTypeId is 1 or 2)
        {
            mw = 2; mh = 3;
        }
        else
        {
            mw = 2; mh = 2;
        }
        MarkRect(blocked, size, x, y, x + mw - 1, y + mh - 1);
        MarkRect(occupied, size, x - 1, y - 1, x + mw, y + mh);
        int ex = bp.Orientation == "right" ? Math.Min(size - 5, x + mw) : Math.Max(4, x);
        int ey = bp.Orientation == "right" ? Math.Min(size - 5, y + 1) : Math.Min(size - 5, y + mh);
        entrance = (ex, ey);
        blocked[entrance.X, entrance.Y] = false;
        // Leave exact mine entrance tile unoccupied so Step 8 places the mine's guard directly on it!
        occupied[entrance.X, entrance.Y] = false;
    }

    private static void PlaceLakeShipyardsOrBoats(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom, bool[,] isWater,
        bool[,] blocked, bool[,] occupied, HashSet<(int X, int Y)> waterLootPlaced, int z, Random? rng = null)
    {
        int size = geom.Size;
        var visited = new bool[size, size];

        foreach (var (sx, sy) in geom.EnumerateAllCells())
        {
            if (!isWater[sx, sy] || visited[sx, sy]) continue;

            // Flood-fill this connected lake
            var lakeCells = new List<(int X, int Y)>();
            var q = new Queue<(int X, int Y)>();
            visited[sx, sy] = true;
            q.Enqueue((sx, sy));
            int lootCount = 0;

            while (q.Count > 0)
            {
                var (x, y) = q.Dequeue();
                lakeCells.Add((x, y));
                if (waterLootPlaced.Contains((x, y))) lootCount++;

                foreach (var (dx, dy) in H4GridGeometry.Dirs4)
                {
                    int nx = x + dx, ny = y + dy;
                    if (!geom.IsInside(nx, ny) || visited[nx, ny] || !isWater[nx, ny]) continue;
                    visited[nx, ny] = true;
                    q.Enqueue((nx, ny));
                }
            }

            if (lootCount == 0) continue; // decorative lake without loot needs neither shipyard nor boat!

            bool isLargeRichLake = lakeCells.Count >= 140 && lootCount >= 4;
            bool placedYard = false;
            if (isLargeRichLake)
            {
                // Place 1 Shipyard on a verified DRY 3x2 / 2x3 shore pad facing open lake water
                // (verified 1-to-1 from Cross Island.h4c & Death from Above.h4c so entrance is ALWAYS on dry land!)
                var checkedCandidates = new HashSet<(int X, int Y)>();
                foreach (var (wx, wy) in lakeCells)
                {
                    for (int dy = -4; dy <= 1 && !placedYard; dy++)
                    for (int dx = -4; dx <= 1 && !placedYard; dx++)
                    {
                        int lx = wx + dx, ly = wy + dy;
                        if (!checkedCandidates.Add((lx, ly))) continue;
                        if (!IsValidShipyardSpot(geom, layer, isWater, blocked, lx, ly, z, out bool faceRight, out var landEntry)) continue;
                        map.Objects.Add(new H4ShipyardObject { X = lx, Y = ly, Z = z, FaceRight = faceRight, Owner = H4PlayerColor.Neutral });
                        if (faceRight)
                        {
                            MarkRect(blocked, size, lx, ly, lx + 2, ly + 2);
                        }
                        else
                        {
                            MarkRect(blocked, size, lx, ly, lx + 2, ly + 1);
                            blocked[lx + 1, ly + 2] = true;
                        }
                        MarkRect(occupied, size, lx - 1, ly - 1, lx + 3, ly + 3);
                        blocked[landEntry.X, landEntry.Y] = false;
                        placedYard = true;
                    }
                    if (placedYard) break;
                }
            }
            if (!placedYard)
            {
                // Small lake (or lake without a flat 3-tile shore pad) -> place 1 ready-to-sail Boat on shallow water next to dry shore!
                foreach (var (wx, wy) in lakeCells)
                {
                    // Note: water cells have occupied[wx,wy]=true by default, so ONLY check waterLootPlaced!
                    if (waterLootPlaced.Contains((wx, wy))) continue;
                    bool touchesDryShore = false;
                    foreach (var (dx, dy) in H4GridGeometry.Dirs4)
                    {
                        int lx = wx + dx, ly = wy + dy;
                        if (!geom.IsInsideWithMargin(lx, ly, 4)) continue;
                        if (!isWater[lx, ly] && !blocked[lx, ly]
                            && geom.GetTile(layer, lx, ly).Terrain != H4Terrain.WaterRiver
                            && (z == 0 || geom.GetTile(layer, lx, ly).CaveStone == H4CaveStone.None))
                        {
                            touchesDryShore = true;
                            break;
                        }
                    }
                    if (!touchesDryShore) continue;

                    map.Objects.Add(H4ObjectCatalog.CreateShip(wx, wy, z, rng: rng));
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Verifies a Shipyard anchor (x, y) against the exact HoMM 4 footprint verified from Cross Island.h4c &amp; Death from Above.h4c:
    /// - Shipyard R (faceRight=true): dry land on [x..x+2] x [y..y+2] + approach (x-1, y+1); open water at x+3 (y..y+2) &amp; (x+4, y+1).
    /// - Shipyard   (faceRight=false): dry land on [x..x+2] x [y..y+1] + entrance (x+1, y+2) + approach (x+1, y-1); open water at y+3 (x..x+2) &amp; (x+1, y+4).
    /// Guarantees the Shipyard entrance tile is NEVER submerged in water!
    /// </summary>
    private static bool IsValidShipyardSpot(
        H4GridGeometry geom, H4TerrainLayer? layer, bool[,] isWater, bool[,] blocked,
        int x, int y, int z, out bool faceRight, out (int X, int Y) landEntry)
    {
        faceRight = true;
        landEntry = default;
        if (!geom.IsInsideWithMargin(x, y, 6)) return false;

        bool IsDryFree(int px, int py)
        {
            if (!geom.IsInsideWithMargin(px, py, 4)) return false;
            if (isWater[px, py] || blocked[px, py]) return false;
            if (layer != null)
            {
                var tile = geom.GetTile(layer, px, py);
                if (tile.Terrain is H4Terrain.WaterRiver or H4Terrain.WaterShallow or H4Terrain.WaterDeep) return false;
                if (z == 1 && tile.CaveStone != H4CaveStone.None) return false;
            }
            return true;
        }
        bool IsOpenWater(int px, int py) => geom.IsInsideWithMargin(px, py, 4) && isWater[px, py];

        // Orientation A: Shipyard R (FaceRight = true) -> water on +X side (dx = 3..4)
        bool rightLandOk = IsDryFree(x - 1, y + 1);
        for (int dy = 0; dy <= 2 && rightLandOk; dy++)
        for (int dx = 0; dx <= 2 && rightLandOk; dx++)
            if (!IsDryFree(x + dx, y + dy)) rightLandOk = false;
        if (rightLandOk && IsOpenWater(x + 3, y) && IsOpenWater(x + 3, y + 1) && IsOpenWater(x + 3, y + 2) && IsOpenWater(x + 4, y + 1))
        {
            faceRight = true;
            landEntry = (x - 1, y + 1);
            return true;
        }

        // Orientation B: Shipyard (FaceRight = false) -> water on +Y side (dy = 3..4)
        bool leftLandOk = IsDryFree(x + 1, y - 1) && IsDryFree(x + 1, y + 2);
        for (int dy = 0; dy <= 1 && leftLandOk; dy++)
        for (int dx = 0; dx <= 2 && leftLandOk; dx++)
            if (!IsDryFree(x + dx, y + dy)) leftLandOk = false;
        if (leftLandOk && IsOpenWater(x, y + 3) && IsOpenWater(x + 1, y + 3) && IsOpenWater(x + 2, y + 3) && IsOpenWater(x + 1, y + 4))
        {
            faceRight = false;
            landEntry = (x + 1, y - 1);
            return true;
        }

        return false;
    }

    private static bool TryFindCoastalShipyardSpot(
        H4GridGeometry geom, H4TerrainLayer? layer, int[,] zoneGrid, bool[,] isWater, bool[,] blocked,
        int zoneId, int cx, int cy, out (int X, int Y) shipPos, out (int X, int Y) landEntry, out bool faceRight,
        bool strictShipyardFootprint = true, Func<int, int, bool>? extraReject = null)
    {
        double bestDist = double.MaxValue;
        shipPos = default;
        landEntry = default;
        faceRight = true;
        bool found = false;

        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (!geom.IsInsideWithMargin(x, y, 6) || zoneGrid[x, y] != zoneId) continue;
            if (extraReject != null && extraReject(x, y)) continue;

            if (strictShipyardFootprint)
            {
                if (!IsValidShipyardSpot(geom, layer, isWater, blocked, x, y, 0, out bool fr, out var entry)) continue;
                double d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d2 < bestDist)
                {
                    bestDist = d2;
                    shipPos = (x, y);
                    landEntry = entry;
                    faceRight = fr;
                    found = true;
                }
            }
            else
            {
                // Full 2x2 dry shore pad for Lighthouses & Ferries so base + entrance door NEVER hang over water!
                bool padDry = true;
                for (int py = 0; py <= 1 && padDry; py++)
                for (int px = 0; px <= 1 && padDry; px++)
                {
                    int tx = x + px, ty = y + py;
                    if (!geom.IsInsideWithMargin(tx, ty, 5) || isWater[tx, ty] || blocked[tx, ty])
                        padDry = false;
                    else if (layer != null && geom.GetTile(layer, tx, ty).Terrain == H4Terrain.WaterRiver)
                        padDry = false;
                }
                if (!padDry) continue;

                // Must touch open lake/sea water along the outer perimeter of the 2x2 pad AND have a dry entrance approach!
                bool touchesWater = false;
                (int X, int Y)? dryNeighbor = null;
                for (int py = -1; py <= 2; py++)
                for (int px = -1; px <= 2; px++)
                {
                    if (px is 0 or 1 && py is 0 or 1) continue;
                    // Only cardinal perimeter neighbors of the 2x2 pad (skip far corners)
                    if ((px is -1 or 2) && (py is -1 or 2)) continue;
                    int nx = x + px, ny = y + py;
                    if (!geom.IsInside(nx, ny)) continue;
                    if (isWater[nx, ny])
                        touchesWater = true;
                    else if (!blocked[nx, ny] && (layer == null || geom.GetTile(layer, nx, ny).Terrain != H4Terrain.WaterRiver))
                    {
                        // Prefer bottom/right entrance side (py == 2 or px == 2) as dry approach
                        if (dryNeighbor == null || py == 2 || px == 2)
                            dryNeighbor = (nx, ny);
                    }
                }
                // Ensure the south entrance front (x+1, y+2) or (x, y+2) is dry land so the Lighthouse door never hovers over water!
                bool doorFrontDry = (geom.IsInside(x + 1, y + 2) && !isWater[x + 1, y + 2] && !blocked[x + 1, y + 2])
                                 || (geom.IsInside(x, y + 2) && !isWater[x, y + 2] && !blocked[x, y + 2]);
                if (!touchesWater || dryNeighbor == null || !doorFrontDry) continue;

                double d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d2 < bestDist)
                {
                    bestDist = d2;
                    shipPos = (x, y);
                    landEntry = dryNeighbor.Value;
                    found = true;
                }
            }
        }
        return found;
    }

    /// <summary>
    /// Finds a coastal spot and selects the EXACT matching Ferry orientation (1..4) verified from Conquest of Four lakes.h4c:
    ///   1 ("Ferry"):  anchor (x,y) on DRY LAND, dry shore -Y (y-1..y-2), open water +Y (y+1..y+2)
    ///   2 ("Ferry2"): anchor (x,y) on DRY LAND, dry shore -X (x-1..x-2), open water +X (x+1..x+2)
    ///   3 ("Ferry3"): anchor (x,y) on WATER,    open water -Y (y-1..y-2), dry shore +Y (y+1..y+2)
    ///   4 ("Ferry4"): anchor (x,y) on WATER,    open water -X (x-1..x-2), dry shore +X (x+1..x+2)
    /// Guarantees every Ferry pier ALWAYS has wooden posts on dry beach and splash/water end facing open sea!
    /// </summary>
    private static bool TryFindFerrySpot(
        H4GridGeometry geom, H4TerrainLayer? layer, int[,] zoneGrid, bool[,] isWater, bool[,] blocked,
        int zoneId, int cx, int cy, out (int X, int Y) ferryPos, out int orientation, Func<int, int, bool>? extraReject = null)
    {
        double bestDist = double.MaxValue;
        ferryPos = default;
        orientation = 1;
        bool found = false;

        bool IsDryShore(int px, int py)
        {
            if (!geom.IsInsideWithMargin(px, py, 5) || isWater[px, py] || blocked[px, py]) return false;
            if (layer != null && geom.GetTile(layer, px, py).Terrain == H4Terrain.WaterRiver) return false;
            return true;
        }
        bool IsOpenSea(int px, int py) => geom.IsInsideWithMargin(px, py, 4) && isWater[px, py];

        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            if (!geom.IsInsideWithMargin(x, y, 6) || zoneGrid[x, y] != zoneId) continue;
            if (extraReject != null && extraReject(x, y)) continue;

            // Evaluate the 4 cardinal orientations anchored at dry shore tile (x, y):
            //   ori=1: dry (x,y), (x,y-1), (x,y-2), sea (x,y+1), (x,y+2) -> place at (x, y)
            //   ori=2: dry (x,y), (x-1,y), (x-2,y), sea (x+1,y), (x+2,y) -> place at (x, y)
            //   ori=3: dry (x,y), (x,y+1), (x,y+2), sea (x,y-1), (x,y-2) -> place at water tile (x, y-1)
            //   ori=4: dry (x,y), (x+1,y), (x+2,y), sea (x-1,y), (x-2,y) -> place at water tile (x-1, y)
            if (!IsDryShore(x, y)) continue;

            int matchedOri = 0;
            (int X, int Y) anchor = default;

            if (IsDryShore(x, y - 1) && IsDryShore(x, y - 2)
                && IsDryShore(x - 1, y - 1) && IsDryShore(x + 1, y - 1)
                && IsOpenSea(x, y + 1) && IsOpenSea(x, y + 2)
                && IsOpenSea(x - 1, y + 1) && IsOpenSea(x + 1, y + 1))
            {
                matchedOri = 1;
                anchor = (x, y);
            }
            else if (IsDryShore(x - 1, y) && IsDryShore(x - 2, y)
                && IsDryShore(x - 1, y - 1) && IsDryShore(x - 1, y + 1)
                && IsOpenSea(x + 1, y) && IsOpenSea(x + 2, y)
                && IsOpenSea(x + 1, y - 1) && IsOpenSea(x + 1, y + 1))
            {
                matchedOri = 2;
                anchor = (x, y);
            }
            else if (IsDryShore(x, y + 1) && IsDryShore(x, y + 2)
                && IsDryShore(x - 1, y + 1) && IsDryShore(x + 1, y + 1)
                && IsOpenSea(x, y - 1) && IsOpenSea(x, y - 2)
                && IsOpenSea(x - 1, y - 1) && IsOpenSea(x + 1, y - 1))
            {
                matchedOri = 3;
                anchor = (x, y - 1);
            }
            else if (IsDryShore(x + 1, y) && IsDryShore(x + 2, y)
                && IsDryShore(x + 1, y - 1) && IsDryShore(x + 1, y + 1)
                && IsOpenSea(x - 1, y) && IsOpenSea(x - 2, y)
                && IsOpenSea(x - 1, y - 1) && IsOpenSea(x - 1, y + 1))
            {
                matchedOri = 4;
                anchor = (x - 1, y);
            }

            if (matchedOri == 0) continue;

            double d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
            if (d2 < bestDist)
            {
                bestDist = d2;
                ferryPos = anchor;
                orientation = matchedOri;
                found = true;
            }
        }
        return found;
    }

}
