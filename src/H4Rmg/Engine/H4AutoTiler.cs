using System.Numerics;
using H4Core.Maps;

namespace H4Rmg.Engine;

/// <summary>
/// Generates official-quality HoMM4 TerrainOverlays (all 255 bitmasks learned from official maps),
/// continuous RoadOverlays (self + edge masks), and smooth rolling Elevation hills.
/// </summary>
public static class H4AutoTiler
{
    // Bitmask order: NW=1, N=2, NE=4, W=8, E=16, SW=32, S=64, SE=128
    private static readonly (int Dx, int Dy, int Bit)[] NeighborBits =
    [
        (-1, -1, 1), (0, -1, 2), (1, -1, 4),
        (-1,  0, 8),             (1,  0, 16),
        (-1,  1, 32),(0,  1, 64),(1,  1, 128)
    ];

    public static void ApplyAll(H4TerrainLayer layer, H4GridGeometry geom, Random rng, IReadOnlyList<(int X, int Y)> flatCenters, HashSet<(int X, int Y)>? bridgeTiles = null)
    {
        ApplyTerrainTransitions(layer, geom, rng);
        ApplyRoadOverlays(layer, geom, rng, bridgeTiles);
    }

    /// <summary>
    /// Generates the heightfield BEFORE object/road placement so lowlands become lakes,
    /// rivers flow downhill into lakes, and highlands get real mountain ranges!
    /// Returns per-tile height [x, y] and fills layer.Elevation.
    /// </summary>
    public static double[,] GenerateElevationAndHeightMap(
        H4TerrainLayer layer,
        H4GridGeometry geom,
        Random rng,
        IReadOnlyList<(int X, int Y)> flatCenters,
        out List<(int X, int Y)> peakCenters,
        out List<(int X, int Y)> lakeCenters)
    {
        int size = geom.Size;
        int half = size / 2;
        byte[] elev = layer.Elevation;
        peakCenters = new List<(int X, int Y)>();
        lakeCenters = new List<(int X, int Y)>();

        bool TooCloseToTown(double x, double y, double minDist)
        {
            foreach (var (fx, fy) in flatCenters)
            {
                double dx = x - fx, dy = y - fy;
                if (dx * dx + dy * dy < minDist * minDist) return true;
            }
            return false;
        }

        // 1. Random compact hills (positive height)
        int hillCount = size >= 152 ? 22 : 8;
        var features = new List<(double X, double Y, double Radius, double Height, bool Plateau)>();
        for (int i = 0; i < hillCount; i++)
        {
            double hy = 12 + rng.NextDouble() * (size - 24);
            var (rxMin, rxMax) = geom.GetRowBounds((int)hy);
            double hx = rxMin + 8 + rng.NextDouble() * Math.Max(4, rxMax - rxMin - 16);
            if (TooCloseToTown(hx, hy, 12.0)) continue;

            double radius = 4.5 + rng.NextDouble() * 5.0;
            double height = 22.0 + rng.NextDouble() * 34.0; // +22..+56 -> peaks at ~46..80
            bool plateau = rng.NextDouble() < 0.25;
            features.Add((hx, hy, radius, height, plateau));
            if (height >= 36.0) peakCenters.Add(((int)Math.Round(hx), (int)Math.Round(hy)));
        }

        // 2. Random organic (non-circular!) lowland basins for scenic lakes
        int lakeCount = size >= 152 ? 4 : 1;
        var lakeSpecs = new List<(double X, double Y, double Rx, double Ry, double Rot, double P1, double P2)>();
        for (int i = 0; i < lakeCount * 5 && lakeCenters.Count < lakeCount; i++)
        {
            double ly = 16 + rng.NextDouble() * (size - 32);
            var (rxMin, rxMax) = geom.GetRowBounds((int)ly);
            double lx = rxMin + 12 + rng.NextDouble() * Math.Max(4, rxMax - rxMin - 24);
            if (TooCloseToTown(lx, ly, 17.0)) continue;
            if (lakeCenters.Any(c => (c.X - lx) * (c.X - lx) + (c.Y - ly) * (c.Y - ly) < 480)) continue;

            double rx = 5.5 + rng.NextDouble() * 4.5;
            double ry = 3.5 + rng.NextDouble() * 3.0; // elongated, never a circle!
            double rot = rng.NextDouble() * Math.PI;
            lakeSpecs.Add((lx, ly, rx, ry, rot, rng.NextDouble() * 6.28, rng.NextDouble() * 6.28));
            lakeCenters.Add(((int)Math.Round(lx), (int)Math.Round(ly)));
        }

        double pWave1 = rng.NextDouble() * 6.28, pWave2 = rng.NextDouble() * 6.28;
        double EvalHeight(double vx, double vy)
        {
            // Broad natural rolling relief across plains & island interiors (prevents flat tabletop pancakes!)
            double broadRelief = Math.Sin(vx * 0.055 + pWave1) * Math.Cos(vy * 0.055 + pWave2) * 5.5
                               + Math.Sin((vx - vy) * 0.09 + pWave2) * 3.0;
            double h = 22.0 + broadRelief; // natural plain baseline with gentle broad hills & valleys
            foreach (var f in features)
            {
                double dx = vx - f.X, dy = vy - f.Y;
                double d2 = dx * dx + dy * dy;
                double r2 = f.Radius * f.Radius;
                if (d2 >= r2 * 4.5) continue;

                double contrib = f.Height * Math.Exp(-d2 / (2.0 * (r2 * 0.45)));
                if (f.Plateau && contrib > 0)
                    contrib = Math.Min(contrib, f.Height * 0.70);
                h += contrib;
            }

            // Gentle, organic multi-lobe lake basins dipping smoothly from 22 down to 14 (NOT a deep pit!)
            foreach (var lk in lakeSpecs)
            {
                double dx = vx - lk.X, dy = vy - lk.Y;
                double cosR = Math.Cos(lk.Rot), sinR = Math.Sin(lk.Rot);
                double lx = dx * cosR + dy * sinR;
                double ly = -dx * sinR + dy * cosR;
                double ang = Math.Atan2(ly, lx);
                double wobble = 1.0 + 0.24 * Math.Sin(ang * 2 + lk.P1) + 0.16 * Math.Cos(ang * 3 + lk.P2) + 0.10 * Math.Sin(ang * 5 + lk.P1);
                double nd = Math.Sqrt((lx / (lk.Rx * wobble)) * (lx / (lk.Rx * wobble)) + (ly / (lk.Ry * wobble)) * (ly / (lk.Ry * wobble)));
                if (nd < 2.2)
                {
                    double dip = -11.0 * Math.Exp(-(nd * nd) / 0.85);
                    h += dip;
                }
            }

            // Keep base plain smooth here; visible biome-aware micro-relief (dunes, knolls, flat swamps)
            // is applied in ApplyBiomeMicroRelief after zone terrains are painted!
            foreach (var (fx, fy) in flatCenters)
            {
                double dx = vx - (fx + 2.5), dy = vy - (fy + 2.5);
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < 13.0)
                {
                    double blend = Math.Clamp((dist - 4.5) / 8.5, 0.0, 1.0);
                    blend = blend * blend * (3.0 - 2.0 * blend);
                    h = 22.0 * (1.0 - blend) + h * blend;
                }
            }
            // Gentle flat lowland lake level = 14 (only 8 units below plain baseline 22!)
            if (h <= 15.2) return 14.0;
            return Math.Clamp(h, 14.0, 120.0);
        }

        // Fill exact HoMM4 elevation vertex diamond
        int totalRows = 2 * half + 1;
        int idx = 0;
        for (int r = 0; r < totalRows && idx < elev.Length; r++)
        {
            int w = r < half ? 2 * r + 3 :
                    r == half ? 2 * half + 1 :
                    2 * (totalRows - 1 - r) + 3;
            int xMin = (size + 1 - w) / 2;
            for (int c = 0; c < w && idx < elev.Length; c++)
            {
                double h = EvalHeight(xMin + c, r);
                elev[idx++] = (byte)Math.Round(h);
            }
        }

        // Also return per-tile height grid [x, y] for gameplay & geography placement
        var tileHeight = new double[size, size];
        foreach (var (x, y) in geom.EnumerateAllCells())
            tileHeight[x, y] = EvalHeight(x, y);

        return tileHeight;
    }

    /// <summary>
    /// Guarantees that ALL 4 corner vertices (and immediate shore vertices) of every water/lake tile
    /// are strictly at a single flat waterLevel (0 for sea/lowland lakes, e.g. 72 for a highland plateau lake)
    /// — zero sloped water!
    /// </summary>
    public static void FlattenWaterVertices(H4TerrainLayer layer, H4GridGeometry geom, bool[,] isWater, byte waterLevel = 0, double[,]? tileHeight = null)
    {
        int size = geom.Size;
        int half = size / 2;
        byte[] elev = layer.Elevation;
        int totalRows = 2 * half + 1;
        int idx = 0;

        for (int r = 0; r < totalRows && idx < elev.Length; r++)
        {
            int w = r < half ? 2 * r + 3 :
                    r == half ? 2 * half + 1 :
                    2 * (totalRows - 1 - r) + 3;
            int xMin = (size + 1 - w) / 2;
            for (int c = 0; c < w && idx < elev.Length; c++)
            {
                int vx = xMin + c;
                int vy = r;
                // Find minimum distance to any lake/ocean tile within 9 cells for mirror-flat water
                // + variable, organic coastal slope (4..9 tiles wide so shorelines NEVER form a uniform tabletop rim!)
                int minD2 = 999;
                for (int dy = -9; dy <= 9; dy++)
                for (int dx = -9; dx <= 9; dx++)
                {
                    int tx = vx + dx, ty = vy + dy;
                    if (tx >= 0 && tx < size && ty >= 0 && ty < size && isWater[tx, ty])
                    {
                        int d2 = dx * dx + dy * dy;
                        if (d2 < minD2) minD2 = d2;
                    }
                }
                // Noise-modulated coastal ramp width (4.0..9.0 tiles): gentle beaches in some bays, brisker slopes in others
                double slopeW = 6.5 + 2.5 * Math.Sin(vx * 0.14 + vy * 0.11);
                if (minD2 <= 2)
                {
                    elev[idx] = waterLevel; // strictly flat water surface for all lake/ocean tiles & immediate shoreline
                }
                else if (minD2 <= slopeW * slopeW)
                {
                    double t = (Math.Sqrt(minD2) - 1.414) / Math.Max(1.0, slopeW - 1.414);
                    t = Math.Clamp(t, 0.0, 1.0);
                    t = t * t * (3.0 - 2.0 * t);
                    elev[idx] = (byte)Math.Round(waterLevel * (1.0 - t) + elev[idx] * t);
                }
                if (tileHeight != null && geom.IsInside(vx, vy))
                    tileHeight[vx, vy] = elev[idx];
                idx++;
            }
        }
    }

    /// <summary>
    /// Raises a smooth central mountain plateau (for HighlandLake maps like 'Beyond the lake.h4c')
    /// so the central lake sits at a high flat elevation and rivers flow downhill into surrounding valleys.
    /// </summary>
    public static void ApplyHighlandPlateau(
        H4TerrainLayer layer, H4GridGeometry geom, double[,] tileHeight,
        double centerX, double centerY, double lakeRadius, double slopeWidth, byte plateauHeight)
    {
        int size = geom.Size;
        int half = size / 2;
        byte[] elev = layer.Elevation;
        int totalRows = 2 * half + 1;
        int idx = 0;

        double EvalPlateau(double vx, double vy, double baseH)
        {
            double d = Math.Sqrt((vx - centerX) * (vx - centerX) + (vy - centerY) * (vy - centerY));
            if (d <= lakeRadius + 1.5) return plateauHeight;
            if (d >= lakeRadius + 1.5 + slopeWidth) return baseH;
            double t = (d - (lakeRadius + 1.5)) / slopeWidth;
            t = t * t * (3.0 - 2.0 * t);
            return plateauHeight * (1.0 - t) + baseH * t;
        }

        for (int r = 0; r < totalRows && idx < elev.Length; r++)
        {
            int w = r < half ? 2 * r + 3 :
                    r == half ? 2 * half + 1 :
                    2 * (totalRows - 1 - r) + 3;
            int xMin = (size + 1 - w) / 2;
            for (int c = 0; c < w && idx < elev.Length; c++)
            {
                elev[idx] = (byte)Math.Clamp((int)Math.Round(EvalPlateau(xMin + c, r, elev[idx])), 0, 200);
                idx++;
            }
        }

        foreach (var (x, y) in geom.EnumerateAllCells())
            tileHeight[x, y] = EvalPlateau(x, y, tileHeight[x, y]);
    }

    /// <summary>
    /// Applies visible, biome-aware micro-relief at true HoMM4 elevation scale:
    /// - Swamps: strictly flat lowland (no hills!)
    /// - Sand/Desert: sculpted rolling sand dunes (+-14)
    /// - Rough/Volcanic/Snow: craggy ridges & dips (+-12)
    /// - Grass/Dirt: gentle visible rolling hills & hollows (+-9)
    /// Towns and water bodies remain strictly flat!
    /// </summary>
    public static void ApplyBiomeMicroRelief(
        H4TerrainLayer layer, H4GridGeometry geom, double[,] tileHeight,
        bool[,] isWater, IReadOnlyList<(int X, int Y)> flatCenters, int seed)
    {
        int size = geom.Size;
        int half = size / 2;
        byte[] elev = layer.Elevation;
        int totalRows = 2 * half + 1;

        static double Hash(int ix, int iy, int s)
        {
            uint h = (uint)(ix * 374761393 + iy * 668265263 + s * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return ((h & 0x00FFFFFFu) / 16777215.0) * 2.0 - 1.0; // -1..+1
        }
        static double Noise(double x, double y, int s)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            double fx = x - ix, fy = y - iy;
            double ux = fx * fx * (3.0 - 2.0 * fx), uy = fy * fy * (3.0 - 2.0 * fy);
            double a = Hash(ix, iy, s), b = Hash(ix + 1, iy, s), c = Hash(ix, iy + 1, s), d = Hash(ix + 1, iy + 1, s);
            return (a * (1.0 - ux) + b * ux) * (1.0 - uy) + (c * (1.0 - ux) + d * ux) * uy;
        }

        double EvalDelta(int vx, int vy, double curH)
        {
            int tx = Math.Clamp(vx, 0, size - 1), ty = Math.Clamp(vy, 0, size - 1);
            if (!geom.IsInside(tx, ty)) return 0.0;

            // Check ALL 4 tiles sharing vertex (vx, vy) so WaterRiver & lake shorelines stay completely flat!
            for (int dy = 0; dy <= 1; dy++)
            for (int dx = 0; dx <= 1; dx++)
            {
                int ix = vx - dx, iy = vy - dy;
                if (!geom.IsInside(ix, iy)) continue;
                if (isWater[ix, iy] || geom.GetTile(layer, ix, iy).Terrain == H4Terrain.WaterRiver)
                    return 0.0;
            }

            // Keep flat around full 6x6 towns (centered at fx+2.5, fy+2.5) & water
            double flatFactor = 1.0;
            foreach (var (fx, fy) in flatCenters)
            {
                double dx = vx - (fx + 2.5), dy = vy - (fy + 2.5);
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < 12.0) flatFactor = Math.Min(flatFactor, Math.Clamp((dist - 7.0) / 5.0, 0.0, 1.0));
            }
            if (flatFactor <= 0.01) return 0.0;

            var ter = geom.GetTile(layer, tx, ty).Terrain;
            if (ter is H4Terrain.SwampDeep or H4Terrain.SwampShallow)
            {
                // Swamps are flat lowlands — gently pull any stray hills down toward flat marsh level (18)!
                return (18.0 - curH) * 0.75 * flatFactor;
            }

            if (ter is H4Terrain.SandDesert or H4Terrain.SandBeach)
            {
                // Sculpted wind-blown sand dunes (visible +-15 ridges!)
                double dune = Math.Sin((vx * 0.42 + vy * 0.28) + Noise(vx * 0.08, vy * 0.08, seed) * 2.5) * 10.5
                            + Noise(vx * 0.14, vy * 0.14, seed + 77) * 6.5;
                return dune * flatFactor;
            }

            if (ter == H4Terrain.GrassDry)
            {
                // Dry Grass highlands & steppes: natural localized knolls, bumps & shallow hollows (4-6 tile diameter, +-8..14!)
                double localKnolls = Noise(vx * 0.20, vy * 0.20, seed + 29) * 8.5;
                double microBumps  = Noise(vx * 0.36, vy * 0.36, seed + 91) * 4.5;
                double gentleWave  = Noise(vx * 0.09, vy * 0.09, seed + 53) * 4.0;
                return (localKnolls + microBumps + gentleWave) * flatFactor;
            }

            double amp = ter is H4Terrain.RoughRocky or H4Terrain.RoughSunBaked or H4Terrain.VolcanicHot or H4Terrain.VolcanicCool or H4Terrain.Snow or H4Terrain.Ice
                ? 13.0
                : 9.5;
            double n = Noise(vx * 0.16, vy * 0.16, seed + 13) * 0.62 + Noise(vx * 0.30, vy * 0.30, seed + 59) * 0.38;
            return n * amp * flatFactor;
        }

        int idx = 0;
        for (int r = 0; r < totalRows && idx < elev.Length; r++)
        {
            int w = r < half ? 2 * r + 3 : (r == half ? 2 * half + 1 : 2 * (totalRows - 1 - r) + 3);
            int xMin = (size + 1 - w) / 2;
            for (int c = 0; c < w && idx < elev.Length; c++)
            {
                double h = elev[idx] + EvalDelta(xMin + c, r, elev[idx]);
                elev[idx] = (byte)Math.Clamp((int)Math.Round(h), 0, 180);
                idx++;
            }
        }
        foreach (var (x, y) in geom.EnumerateAllCells())
            tileHeight[x, y] = Math.Clamp(tileHeight[x, y] + EvalDelta(x, y, tileHeight[x, y]), 0.0, 180.0);
    }

    public static void ApplyTerrainTransitions(H4TerrainLayer layer, H4GridGeometry geom, Random rng)
    {
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            var tile = geom.GetTile(layer, x, y);
            tile.TerrainOverlays.Clear();
            ushort selfT = (ushort)tile.Terrain;

            Dictionary<ushort, int>? otherMasks = null;
            foreach (var (dx, dy, bit) in NeighborBits)
            {
                int nx = x + dx, ny = y + dy;
                if (!geom.IsInside(nx, ny)) continue;
                ushort nt = (ushort)geom.GetTile(layer, nx, ny).Terrain;
                if (nt == selfT) continue;

                otherMasks ??= new Dictionary<ushort, int>();
                otherMasks.TryGetValue(nt, out int m);
                otherMasks[nt] = m | bit;
            }

            if (otherMasks == null) continue;

            bool selfWaterOrRiver = IsWaterOrRiver(selfT);

            // 1) Water/River tile bordering land: merge ALL bordering land neighbors into ONE unified shore mask
            //    (including diagonal corners!) so shorelines & river bends NEVER have hard square notches
            //    even where two different land terrains meet on the same bank!
            if (selfWaterOrRiver)
            {
                int allLandMask = 0;
                ushort dominantLandT = 0;
                int dominantBits = -1;
                foreach (var (otherT, m) in otherMasks)
                {
                    if (IsWaterOrRiver(otherT)) continue;
                    allLandMask |= m;
                    int bc = BitOperations.PopCount((uint)m);
                    if (bc > dominantBits) { dominantBits = bc; dominantLandT = otherT; }
                }
                // Clear orphan diagonal land bits (e.g. NE=1 when both N=0 and E=0):
                // at a convex land cape, the LAND tile rounds its corner into water via TerrainLowMaskMap,
                // so the diagonal WATER tile MUST NOT paint a conflicting land corner back into the river/lake!
                if ((allLandMask & (2 | 8)) == 0)   allLandMask &= ~1;   // NW needs N or W
                if ((allLandMask & (2 | 16)) == 0)  allLandMask &= ~4;   // NE needs N or E
                if ((allLandMask & (64 | 8)) == 0)  allLandMask &= ~32;  // SW needs S or W
                if ((allLandMask & (64 | 16)) == 0) allLandMask &= ~128; // SE needs S or E

                if (allLandMask != 0 && dominantBits >= 0 &&
                    H4OverlayTables.TerrainHighMaskMap.TryGetValue(allLandMask, out ushort shoreOvMask))
                {
                    byte variant = (byte)(0x05 + rng.Next(5)); // 0x05..0x09: crisp editor shoreline/riverbank
                    tile.TerrainOverlays.Add(new H4TerrainOverlay(dominantLandT, shoreOvMask, variant));
                }

                // Also blend WaterShallow <-> WaterDeep / WaterRiver smoothly (clearing orphan diagonals so corners never invert!)
                foreach (var (otherT, rawNbMask) in otherMasks.OrderBy(kv => TerrainPriority(kv.Key)))
                {
                    if (!IsWaterOrRiver(otherT)) continue;
                    int nbMask = rawNbMask;
                    if ((nbMask & (2 | 8)) == 0)   nbMask &= ~1;
                    if ((nbMask & (2 | 16)) == 0)  nbMask &= ~4;
                    if ((nbMask & (64 | 8)) == 0)  nbMask &= ~32;
                    if ((nbMask & (64 | 16)) == 0) nbMask &= ~128;
                    if (nbMask == 0) continue;

                    bool higherPriority = TerrainPriority(otherT) > TerrainPriority(selfT);
                    bool n = (nbMask & 2) != 0, w = (nbMask & 8) != 0, e = (nbMask & 16) != 0, s = (nbMask & 64) != 0;
                    bool convexCorner = (n && w) || (n && e) || (s && w) || (s && e);
                    if (!higherPriority && !convexCorner) continue;

                    var table = higherPriority ? H4OverlayTables.TerrainHighMaskMap : H4OverlayTables.TerrainLowMaskMap;
                    byte wVar = higherPriority ? (byte)(0x05 + rng.Next(5)) : (byte)rng.Next(5);
                    if (table.TryGetValue(nbMask, out ushort waterOvMask))
                        tile.TerrainOverlays.Add(new H4TerrainOverlay(otherT, waterOvMask, wVar));
                }
                continue;
            }

            // 2) Land tile: merge any bordering Water/River neighbors for smooth convex cape rounding,
            //    and process land-to-land transitions normally!
            int allWaterMask = 0;
            ushort dominantWaterT = 0;
            int dominantWaterBits = -1;
            foreach (var (otherT, m) in otherMasks)
            {
                if (!IsWaterOrRiver(otherT)) continue;
                allWaterMask |= m;
                int bc = BitOperations.PopCount((uint)m);
                if (bc > dominantWaterBits) { dominantWaterBits = bc; dominantWaterT = otherT; }
            }
            if (allWaterMask != 0 && dominantWaterBits >= 0)
            {
                // NOTE: H4Terrain.WaterShallow == 0x0000, so NEVER check `dominantWaterT != 0`!
                bool wn = (allWaterMask & 2) != 0, ww = (allWaterMask & 8) != 0, we = (allWaterMask & 16) != 0, ws = (allWaterMask & 64) != 0;
                bool convexWaterCorner = (wn && ww) || (wn && we) || (ws && ww) || (ws && we);
                if (convexWaterCorner)
                {
                    // Canonicalize diagonal water bits to match exact convex corners only:
                    // strips orphan diagonals (like 0x54 -> 0x06 rotated 90 deg!) and normalizes S+E (0x50 -> 0xD0 = 0x05)
                    // so SandBeach / land capes NEVER get sharp inverted square water notches!
                    int cleanWaterMask = allWaterMask & (2 | 8 | 16 | 64);
                    if (wn && ww) cleanWaterMask |= 1;
                    if (wn && we) cleanWaterMask |= 4;
                    if (ws && ww) cleanWaterMask |= 32;
                    if (ws && we) cleanWaterMask |= 128;
                    ushort capeMask = LookupNearest(H4OverlayTables.TerrainLowMaskMap, cleanWaterMask, 0x05);
                    tile.TerrainOverlays.Add(new H4TerrainOverlay(dominantWaterT, capeMask, (byte)rng.Next(5)));
                }
            }

            foreach (var (otherT, rawNbMask) in otherMasks.OrderBy(kv => TerrainPriority(kv.Key)))
            {
                if (IsWaterOrRiver(otherT)) continue;
                bool n = (rawNbMask & 2) != 0, w = (rawNbMask & 8) != 0, e = (rawNbMask & 16) != 0, s = (rawNbMask & 64) != 0;
                if (!n && !w && !e && !s) continue;

                bool higherPriority = TerrainPriority(otherT) > TerrainPriority(selfT);
                bool convexCorner = (n && w) || (n && e) || (s && w) || (s && e);
                if (!higherPriority && !convexCorner) continue;

                // Clean orphan diagonal bits so multi-terrain junctions (e.g. Snow/Rough/River) NEVER emit
                // inverted triangular holes (like 0x50 -> 0x46 or 0x54 -> 0x06)!
                int nbMask = rawNbMask;
                if (!higherPriority)
                {
                    nbMask &= (2 | 8 | 16 | 64);
                    if (n && w) nbMask |= 1;
                    if (n && e) nbMask |= 4;
                    if (s && w) nbMask |= 32;
                    if (s && e) nbMask |= 128;
                }
                else
                {
                    if (!n && !w) nbMask &= ~1;
                    if (!n && !e) nbMask &= ~4;
                    if (!s && !w) nbMask &= ~32;
                    if (!s && !e) nbMask &= ~128;
                }

                var table = higherPriority ? H4OverlayTables.TerrainHighMaskMap : H4OverlayTables.TerrainLowMaskMap;
                if (table.TryGetValue(nbMask, out ushort ovMask))
                {
                    byte variant = (byte)(0x0F + rng.Next(5)); // 0x0F..0x13: smooth feathered land-to-land transition
                    tile.TerrainOverlays.Add(new H4TerrainOverlay(otherT, ovMask, variant));
                }
            }
        }
    }

    public static void ApplyRoadOverlays(H4TerrainLayer layer, H4GridGeometry geom, Random rng, HashSet<(int X, int Y)>? bridgeTiles = null)
    {
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            var tile = geom.GetTile(layer, x, y);
            tile.RoadOverlays.Clear();

            int rdMask = 0;
            byte dominantRoad = 0;
            foreach (var (dx, dy, bit) in NeighborBits)
            {
                int nx = x + dx, ny = y + dy;
                if (!geom.IsInside(nx, ny)) continue;
                byte nr = (byte)geom.GetTile(layer, nx, ny).Road;
                if (nr != 0)
                {
                    rdMask |= bit;
                    if (nr > dominantRoad) dominantRoad = nr;
                }
                else if (tile.Road != H4Road.None && bridgeTiles != null && bridgeTiles.Contains((nx, ny)))
                {
                    // Extend bank road cleanly right into the bridge ramp instead of drawing a rounded dead-end cap!
                    rdMask |= bit;
                }
            }

            byte variant = (byte)(0x0A + rng.Next(5)); // 0x0A..0x0E

            if (tile.Road != H4Road.None)
            {
                ushort m = LookupNearest(H4OverlayTables.RoadSelfMaskMap, rdMask, 0x42);
                tile.RoadOverlays.Add(new H4RoadOverlay(0, m, variant));
            }
            else if (dominantRoad != 0)
            {
                // NEVER bleed RoadEdge cobble corners onto Water/River tiles (except verified bridge cells)!
                if (IsWaterOrRiver((ushort)tile.Terrain) && !(bridgeTiles != null && bridgeTiles.Contains((x, y))))
                    continue;

                // RoadEdge overlays belong ONLY inside inner diagonal corners (N+E, W+S, N+W, E+S) —
                // NEVER along straight sides of a road (which produced floating triangles!).
                bool n = (rdMask & 2) != 0, w = (rdMask & 8) != 0, e = (rdMask & 16) != 0, s = (rdMask & 64) != 0;
                bool innerCorner = (n && e) || (w && s) || (n && w) || (e && s);
                if (innerCorner && H4OverlayTables.RoadEdgeMaskMap.TryGetValue(rdMask, out ushort edgeMask))
                    tile.RoadOverlays.Add(new H4RoadOverlay(dominantRoad, edgeMask, variant));
            }
        }
    }

    private static bool IsWaterOrRiver(ushort t)
    {
        int fam = t & 0xFF;
        return fam == 0x00 || fam == 0x09 || fam == 0x0A || fam == 0x0B;
    }

    /// <summary>
    /// Official HoMM4 terrain layering priority:
    /// Water (0x00) < Rivers (0x09..0x0B) < Grass (0x01) < Rough < Swamp < Volcanic < Snow < Sand < Dirt (0x07) < Special.
    /// Within each family, subtype 0x00 overlays subtype 0x01.
    /// </summary>
    private static int TerrainPriority(ushort t)
    {
        int fam = t & 0xFF;
        int rank = fam switch
        {
            0x00 => 0,                 // WaterShallow / WaterDeep (lowest)
            0x09 or 0x0A or 0x0B => 1, // WaterRiver / LavaRiver / IceRiver (above lake, BELOW all land!)
            _ => fam + 1               // Land families (Grass=2 .. Dirt=8 .. Special=13+)
        };
        return (rank << 8) | (0xFF - (t >> 8));
    }

    /// <summary>
    /// Exact official HoMM4 transition-mask variant byte ranges per OtherTerrain (learned from official maps).
    /// </summary>
    private static byte PickTerrainVariant(ushort otherTerrain, Random rng)
    {
        int baseVal = otherTerrain switch
        {
            0x0000 or 0x0100 or 0x0001 or 0x0003 or 0x0004 or 0x0009 or 0x000A => 0x00, // 0x00..0x04
            0x0101 or 0x0103 or 0x0104 or 0x0006 or 0x0106 or 0x000B           => 0x05, // 0x05..0x09
            _                                                                   => 0x0F  // 0x0F..0x13 (Snow, Dirt, Rough)
        };
        return (byte)(baseVal + rng.Next(5));
    }

    private static ushort LookupNearest(Dictionary<int, ushort> map, int mask, ushort fallback)
    {
        if (map.TryGetValue(mask, out ushort exact)) return exact;
        ushort bestVal = fallback;
        int bestDist = int.MaxValue;
        foreach (var kv in map)
        {
            int dist = BitOperations.PopCount((uint)(kv.Key ^ mask));
            if (dist < bestDist)
            {
                bestDist = dist;
                bestVal = kv.Value;
            }
        }
        return bestVal;
    }
}
