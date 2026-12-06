using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using H4Core.Maps;

namespace H4RmgGui;

/// <summary>
/// Fast, high-contrast 2D SQUARE (45-degree rotated) preview renderer for any generated H4Map,
/// matching the in-game HoMM 4 square minimap orientation.
/// </summary>
public static class MapPreviewRenderer
{
    public static Bitmap Render(H4Map map, int canvasSize = 720, int level = 0)
    {
        var bmp = new Bitmap(canvasSize, canvasSize, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(18, 22, 30));

        if (level < 0 || level >= map.Layers.Count) level = 0;
        var layer = map.Layers[level];
        int size = map.MapSize;
        int half = size / 2;
        var geom = new H4GridGeometry(size);

        float margin = 14f;
        float drawSize = canvasSize - margin * 2f;

        // Precompute elevation row offsets
        byte[] elev = layer.Elevation;
        int[] elevRowStart = new int[size + 1];
        int acc = 0;
        for (int r = 0; r <= size; r++)
        {
            elevRowStart[r] = acc;
            int w = r < half ? 2 * r + 3 : (r == half ? 2 * half + 1 : 2 * (size - r) + 3);
            acc += w;
        }

        byte GetElev(int x, int y)
        {
            if (elev.Length == 0 || y < 0 || y > size) return 22;
            int w = y < half ? 2 * y + 3 : (y == half ? 2 * half + 1 : 2 * (size - y) + 3);
            int xMin = (size + 1 - w) / 2;
            int c = Math.Clamp(x - xMin, 0, w - 1);
            int idx = elevRowStart[y] + c;
            return idx >= 0 && idx < elev.Length ? elev[idx] : (byte)22;
        }

        // 1. Render 45-degree rotated SQUARE terrain matching HoMM 4 in-game minimap orientation:
        //    +X goes down-right, +Y goes down-left:
        //    u = (x - y + half) / size,  v = (x + y - half) / size
        //    Inverse: x = (u + v) * half, y = (1 - u + v) * half
        int gridRes = Math.Max(size, 256);
        using var sqBmp = new Bitmap(gridRes, gridRes, PixelFormat.Format32bppArgb);
        for (int py = 0; py < gridRes; py++)
        {
            double v = (py + 0.5) / gridRes;
            for (int px = 0; px < gridRes; px++)
            {
                double u = (px + 0.5) / gridRes;
                int x = (int)Math.Floor((u + v) * half);
                int y = (int)Math.Floor((1.0 - u + v) * half);
                if (!geom.IsInside(x, y))
                {
                    sqBmp.SetPixel(px, py, Color.FromArgb(18, 22, 30));
                    continue;
                }

                var tile = geom.GetTile(layer, x, y);
                Color c;
                if (tile.CaveStone != H4CaveStone.None)
                {
                    c = tile.CaveStone is H4CaveStone.CaveEdge or H4CaveStone.StoneEdge
                        ? Color.FromArgb(52, 46, 56)
                        : Color.FromArgb(24, 22, 28);
                }
                else
                {
                    c = GetTerrainColor(tile.Terrain);
                    if (tile.Terrain is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow))
                    {
                        int h0 = GetElev(x, y);
                        int hNW = GetElev(x - 1, y - 1);
                        int delta = Math.Clamp((h0 - hNW) * 4 + (h0 - 22) / 3, -32, 36);
                        c = ShiftColor(c, delta);
                    }
                }

                if (tile.Road != H4Road.None)
                {
                    c = tile.Road switch
                    {
                        H4Road.Cobble => Color.FromArgb(215, 206, 185),
                        H4Road.Stone  => Color.FromArgb(185, 185, 190),
                        _             => Color.FromArgb(168, 134, 92)
                    };
                }

                sqBmp.SetPixel(px, py, c);
            }
        }

        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(sqBmp, margin, margin, drawSize, drawSize);

        // Draw subtle square map frame
        using (var borderPen = new Pen(Color.FromArgb(75, 88, 110), 1.5f))
            g.DrawRectangle(borderPen, margin, margin, drawSize, drawSize);

        // 2. Overlay gameplay objects using the exact same 45-degree square projection
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        float scale = drawSize / size;

        PointF ToScreen(float x, float y)
        {
            float u = (x - y + half) / size;
            float v = (x + y - half) / size;
            return new PointF(margin + u * drawSize, margin + v * drawSize);
        }

        foreach (var obj in map.Objects)
        {
            if (obj.Z != level) continue;
            var pt = ToScreen(obj.X + 0.5f, obj.Y + 0.5f);

            switch (obj)
            {
                case H4SubterraneanGateObject:
                    DrawDiamond(g, pt.X, pt.Y, Math.Max(5.5f, scale * 1.9f), Color.LimeGreen, Color.White);
                    break;
                case H4RandomTownObject rt:
                {
                    var tp = ToScreen(rt.X + 2.5f, rt.Y + 2.5f);
                    DrawTownMarker(g, tp.X, tp.Y, GetPlayerColor(rt.Owner), scale);
                    break;
                }
                case H4TownObject t:
                {
                    var tp = ToScreen(t.X + 2.5f, t.Y + 2.5f);
                    DrawTownMarker(g, tp.X, tp.Y, GetPlayerColor(t.Owner), scale);
                    break;
                }
                case H4MineObject:
                    DrawDot(g, pt.X, pt.Y, Math.Max(3.2f, scale * 1.1f), Color.Gold, Color.Black);
                    break;
                case H4ShipyardObject:
                    DrawDiamond(g, pt.X, pt.Y, Math.Max(4.6f, scale * 1.5f), Color.FromArgb(120, 220, 255), Color.Navy);
                    break;
                case H4PortalObject p:
                    Color pc = p.Kind == H4PortalKind.TwoWayGateway
                        ? Color.FromArgb(255, 80, 255)
                        : (p.Kind == H4PortalKind.OneWayIn ? Color.Cyan : Color.DeepSkyBlue);
                    DrawRing(g, pt.X, pt.Y, Math.Max(4.6f, scale * 1.5f), pc);
                    break;
                case H4WhirlpoolObject:
                    DrawRing(g, pt.X, pt.Y, Math.Max(4.0f, scale * 1.3f), Color.White);
                    break;
                case H4RandomDwellingObject:
                    DrawDot(g, pt.X, pt.Y, Math.Max(2.8f, scale * 0.9f), Color.FromArgb(255, 165, 60), Color.Black);
                    break;
                case H4RandomShrineObject:
                    DrawDot(g, pt.X, pt.Y, Math.Max(2.6f, scale * 0.85f), Color.FromArgb(170, 120, 255), Color.Black);
                    break;
                case H4AlignedObject s when s.TypeName == "creature_bank":
                    DrawDiamond(g, pt.X, pt.Y, Math.Max(3.8f, scale * 1.2f), Color.Crimson, Color.Gold);
                    break;
                case H4AlignedObject s when s.TypeName == "bridge":
                    DrawDot(g, pt.X, pt.Y, Math.Max(2.8f, scale * 0.9f), Color.SaddleBrown, Color.Wheat);
                    break;
                case H4AlignedObject s when s.TypeName == "decorative":
                    bool isMtn = s.DefName.Contains("mountain", StringComparison.OrdinalIgnoreCase);
                    Color dc = isMtn ? Color.FromArgb(155, 72, 66, 60) : Color.FromArgb(150, 22, 64, 28);
                    float ds = Math.Max(2.0f, scale * 1.25f);
                    using (var b = new SolidBrush(dc))
                        g.FillRectangle(b, pt.X - ds * 0.5f, pt.Y - ds * 0.5f, ds, ds);
                    break;
                case H4ArmyObject:
                    using (var b = new SolidBrush(Color.FromArgb(205, 255, 70, 70)))
                        g.FillEllipse(b, pt.X - 1.8f, pt.Y - 1.8f, 3.6f, 3.6f);
                    break;
            }
        }

        return bmp;
    }

    private static void DrawTownMarker(Graphics g, float x, float y, Color fill, float scale)
    {
        float r = Math.Max(6.5f, scale * 2.2f);
        using var b = new SolidBrush(fill);
        using var p = new Pen(Color.White, 2f);
        g.FillRectangle(b, x - r, y - r, r * 2, r * 2);
        g.DrawRectangle(p, x - r, y - r, r * 2, r * 2);
    }

    private static void DrawDot(Graphics g, float x, float y, float r, Color fill, Color border)
    {
        using var b = new SolidBrush(fill);
        using var p = new Pen(border, 1f);
        g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
        g.DrawEllipse(p, x - r, y - r, r * 2, r * 2);
    }

    private static void DrawDiamond(Graphics g, float x, float y, float r, Color fill, Color border)
    {
        PointF[] pts = [new(x, y - r), new(x + r, y), new(x, y + r), new(x - r, y)];
        using var b = new SolidBrush(fill);
        using var p = new Pen(border, 1.3f);
        g.FillPolygon(b, pts);
        g.DrawPolygon(p, pts);
    }

    private static void DrawRing(Graphics g, float x, float y, float r, Color color)
    {
        using var p = new Pen(color, 2.2f);
        g.DrawEllipse(p, x - r, y - r, r * 2, r * 2);
    }

    private static Color GetPlayerColor(H4PlayerColor owner) => owner switch
    {
        H4PlayerColor.Red    => Color.FromArgb(225, 45, 45),
        H4PlayerColor.Blue   => Color.FromArgb(45, 120, 245),
        H4PlayerColor.Green  => Color.FromArgb(45, 195, 70),
        H4PlayerColor.Orange => Color.FromArgb(245, 145, 30),
        H4PlayerColor.Purple => Color.FromArgb(175, 70, 230),
        H4PlayerColor.Teal   => Color.FromArgb(45, 200, 200),
        _                    => Color.FromArgb(190, 190, 195)
    };

    private static Color GetTerrainColor(H4Terrain t) => t switch
    {
        H4Terrain.WaterDeep        => Color.FromArgb(24, 68, 132),
        H4Terrain.WaterShallow     => Color.FromArgb(52, 118, 178),
        H4Terrain.WaterRiver       => Color.FromArgb(65, 148, 210),
        H4Terrain.LavaRiver        => Color.FromArgb(235, 92, 24),
        H4Terrain.IceRiver         => Color.FromArgb(140, 212, 240),
        H4Terrain.GrassLush        => Color.FromArgb(72, 132, 58),
        H4Terrain.GrassDry         => Color.FromArgb(104, 146, 68),
        H4Terrain.Snow             => Color.FromArgb(215, 226, 236),
        H4Terrain.Ice              => Color.FromArgb(175, 205, 228),
        H4Terrain.SandDesert       => Color.FromArgb(204, 174, 112),
        H4Terrain.SandBeach        => Color.FromArgb(224, 204, 148),
        H4Terrain.Dirt             => Color.FromArgb(128, 98, 68),
        H4Terrain.DirtMossy        => Color.FromArgb(106, 108, 66),
        H4Terrain.RoughRocky       => Color.FromArgb(148, 118, 86),
        H4Terrain.RoughSunBaked    => Color.FromArgb(168, 132, 92),
        H4Terrain.SwampDeep        => Color.FromArgb(48, 92, 74),
        H4Terrain.SwampShallow     => Color.FromArgb(64, 112, 86),
        H4Terrain.VolcanicHot      => Color.FromArgb(92, 52, 48),
        H4Terrain.VolcanicCool     => Color.FromArgb(74, 62, 66),
        H4Terrain.MagicPlains      => Color.FromArgb(128, 178, 198),
        H4Terrain.FieldOfLife      => Color.FromArgb(118, 196, 112),
        H4Terrain.EnchantedStone   => Color.FromArgb(142, 136, 168),
        H4Terrain.CursedGround     => Color.FromArgb(84, 66, 94),
        H4Terrain.ScorchedEarth    => Color.FromArgb(112, 62, 44),
        H4Terrain.MagicGarden      => Color.FromArgb(136, 184, 108),
        H4Terrain.FieldOfGlory     => Color.FromArgb(172, 152, 96),
        H4Terrain.SubterraneanDirt => Color.FromArgb(98, 82, 72),
        H4Terrain.SubterraneanRock => Color.FromArgb(118, 108, 102),
        _                          => Color.FromArgb(95, 125, 75)
    };

    private static Color ShiftColor(Color c, int delta) => Color.FromArgb(
        Math.Clamp(c.R + delta, 0, 255),
        Math.Clamp(c.G + delta, 0, 255),
        Math.Clamp(c.B + delta, 0, 255));
}
