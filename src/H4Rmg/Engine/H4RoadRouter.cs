using H4Core.Maps;

namespace H4Rmg.Engine;

/// <summary>
/// A* road router that routes roads cleanly around towns, mines, and obstacles,
/// preferring to reuse existing roads so natural branching road networks form.
/// </summary>
public static class H4RoadRouter
{
    public static List<(int X, int Y)>? FindRoadPath(
        H4GridGeometry geom,
        bool[,] impassable,
        bool[,] existingRoad,
        (int X, int Y) start,
        (int X, int Y) goal,
        double[,]? tileHeight = null,
        H4TerrainLayer? layer = null)
    {
        int size = geom.Size;
        if (!geom.IsInside(start.X, start.Y) || !geom.IsInside(goal.X, goal.Y))
            return null;

        bool IsLakeOrSea(int x, int y)
        {
            if (layer == null || !geom.IsInside(x, y)) return false;
            var t = geom.GetTile(layer, x, y).Terrain;
            return t is H4Terrain.WaterShallow or H4Terrain.WaterDeep;
        }

        var gScore = new double[size, size];
        var cameFrom = new (int X, int Y)[size, size];
        var closed = new bool[size, size];

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                gScore[x, y] = double.MaxValue;

        var open = new PriorityQueue<(int X, int Y), double>();
        gScore[start.X, start.Y] = 0;
        cameFrom[start.X, start.Y] = (-1, -1);
        open.Enqueue(start, Heuristic(start.X, start.Y, goal.X, goal.Y));

        while (open.Count > 0)
        {
            var cur = open.Dequeue();
            if (closed[cur.X, cur.Y]) continue;
            closed[cur.X, cur.Y] = true;

            if (cur == goal)
            {
                var path = new List<(int X, int Y)>();
                var p = cur;
                while (p.X >= 0)
                {
                    path.Add(p);
                    p = cameFrom[p.X, p.Y];
                }
                path.Reverse();
                return path;
            }

            foreach (var (dx, dy) in H4GridGeometry.Dirs8)
            {
                int nx = cur.X + dx, ny = cur.Y + dy;
                if (!geom.IsInsideWithMargin(nx, ny, 3) || closed[nx, ny]) continue;
                // Allow stepping onto goal even if marked, but NEVER through other impassable objects
                if ((nx != goal.X || ny != goal.Y) && impassable[nx, ny]) continue;

                // Prevent diagonal corner-cutting between two impassable walls/mountains/lakes!
                if (dx != 0 && dy != 0)
                {
                    bool sideA = !geom.IsInside(cur.X + dx, cur.Y) || impassable[cur.X + dx, cur.Y] || IsLakeOrSea(cur.X + dx, cur.Y);
                    bool sideB = !geom.IsInside(cur.X, cur.Y + dy) || impassable[cur.X, cur.Y + dy] || IsLakeOrSea(cur.X, cur.Y + dy);
                    if (sideA && sideB) continue;
                }

                // Prefer clean 4-way steps, hug elevation contours (stay on same height level!),
                // and add subtle organic terrain resistance so roads curve naturally instead of ruler-straight lines
                double step = (dx != 0 && dy != 0) ? 1.45 : 1.0;

                // River-aware routing: heavily penalize stepping into WaterRiver so roads stay on dry riverbanks
                // instead of clipping river bends or lake mouths, and cross rivers perpendicularly at narrow spots!
                if (layer != null && geom.GetTile(layer, nx, ny).Terrain == H4Terrain.WaterRiver)
                {
                    step += (dx != 0 && dy != 0) ? 16.0 : 7.5;
                    // Extra penalty if adjacent to a lake/ocean mouth so roads NEVER try to bridge across a lake edge!
                    bool nearLake = false;
                    for (int ly = -2; ly <= 2 && !nearLake; ly++)
                    for (int lx = -2; lx <= 2 && !nearLake; lx++)
                        if (IsLakeOrSea(nx + lx, ny + ly))
                            nearLake = true;
                    if (nearLake) step += 28.0;
                }

                if (tileHeight != null)
                {
                    double dh = Math.Abs(tileHeight[nx, ny] - tileHeight[cur.X, cur.Y]);
                    step += dh * 0.95; // strongly prefers staying on one elevation contour around hills!
                    if (tileHeight[nx, ny] > 34.0) step += (tileHeight[nx, ny] - 34.0) * 0.25;
                }
                // Deterministic gentle organic meander so even flat plains produce curved natural roads
                uint h = (uint)(nx * 374761393 + ny * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                step += ((h & 0xFF) / 255.0) * 0.55;

                if (existingRoad[nx, ny]) step *= 0.38; // Strongly encourage clean branching off existing roads!

                double tentative = gScore[cur.X, cur.Y] + step;
                if (tentative < gScore[nx, ny])
                {
                    gScore[nx, ny] = tentative;
                    cameFrom[nx, ny] = cur;
                    open.Enqueue((nx, ny), tentative + Heuristic(nx, ny, goal.X, goal.Y));
                }
            }
        }

        return null;
    }

    private static double Heuristic(int x1, int y1, int x2, int y2)
    {
        int dx = Math.Abs(x1 - x2);
        int dy = Math.Abs(y1 - y2);
        return Math.Max(dx, dy) + 0.15 * Math.Min(dx, dy);
    }
}
