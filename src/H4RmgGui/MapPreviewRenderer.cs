using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using H4Core.Maps;
using H4Rmg.Engine;

namespace H4RmgGui;

/// <summary>
/// Fast, high-contrast 2D SQUARE (45-degree rotated) preview renderer for any generated H4Map,
/// matching the in-game HoMM 4 square minimap orientation, with portal links, boss markers & hover inspection.
/// </summary>
public static class MapPreviewRenderer
{
    public const float PreviewMargin = 14f;

    public static Bitmap Render(H4Map map, int canvasSize = 960, int level = 0)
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

        float margin = PreviewMargin;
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

        // 2a. Draw semi-transparent dashed lines linking paired portals on the same level!
        var portalsOnLevel = map.Objects.OfType<H4PortalObject>().Where(p => p.Z == level).ToList();
        foreach (var grp in portalsOnLevel.Where(p => p.Kind == H4PortalKind.TwoWayGateway).GroupBy(p => p.Channel))
        {
            var pts = grp.Select(p => ToScreen(p.X + 0.5f, p.Y + 0.5f)).ToList();
            if (pts.Count < 2) continue;
            using var pen = new Pen(Color.FromArgb(130, 255, 100, 255), 1.8f) { DashStyle = DashStyle.Dash };
            for (int i = 0; i < pts.Count - 1; i++)
                g.DrawLine(pen, pts[i], pts[i + 1]);
        }
        foreach (var grp in portalsOnLevel.Where(p => p.Kind != H4PortalKind.TwoWayGateway).GroupBy(p => p.Channel))
        {
            var ins = grp.Where(p => p.Kind == H4PortalKind.OneWayIn).ToList();
            var outs = grp.Where(p => p.Kind == H4PortalKind.OneWayOut).ToList();
            if (ins.Count == 0 || outs.Count == 0) continue;
            using var pen = new Pen(Color.FromArgb(135, 80, 225, 255), 1.8f) { DashStyle = DashStyle.Dot };
            foreach (var pIn in ins)
            foreach (var pOut in outs)
                g.DrawLine(pen, ToScreen(pIn.X + 0.5f, pIn.Y + 0.5f), ToScreen(pOut.X + 0.5f, pOut.Y + 0.5f));
        }

        // Group demolition bombs by BombName so each blast shortcut draws one crisp marker
        var drawnBombNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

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
                case H4BombObject bomb when drawnBombNames.Add(bomb.BombName):
                    DrawDiamond(g, pt.X, pt.Y, Math.Max(4.2f, scale * 1.35f), Color.OrangeRed, Color.Yellow);
                    break;
                case H4ArmyObject army when army.HasHero && army.Owner == H4PlayerColor.Neutral:
                    DrawBossStar(g, pt.X, pt.Y, Math.Max(6.5f, scale * 2.1f));
                    break;
                case H4ArmyObject:
                    using (var b = new SolidBrush(Color.FromArgb(205, 255, 70, 70)))
                        g.FillEllipse(b, pt.X - 1.8f, pt.Y - 1.8f, 3.6f, 3.6f);
                    break;
            }
        }

        return bmp;
    }

    public static bool TryImagePixelToTile(float imgX, float imgY, int canvasSize, int mapSize, out int tx, out int ty)
    {
        float drawSize = canvasSize - PreviewMargin * 2f;
        double u = (imgX - PreviewMargin) / drawSize;
        double v = (imgY - PreviewMargin) / drawSize;
        if (u < 0 || u > 1 || v < 0 || v > 1)
        {
            tx = ty = -1;
            return false;
        }
        int half = mapSize / 2;
        tx = (int)Math.Floor((u + v) * half);
        ty = (int)Math.Floor((1.0 - u + v) * half);
        var geom = new H4GridGeometry(mapSize);
        return geom.IsInside(tx, ty);
    }

    public static string BuildHoverInfo(RmgGenerationResult result, int level, int tx, int ty, bool en)
    {
        var map = result.Map;
        if (level < 0 || level >= map.Layers.Count) level = 0;
        var layer = map.Layers[level];
        var geom = new H4GridGeometry(map.MapSize);
        if (!geom.IsInside(tx, ty)) return "";

        var tile = geom.GetTile(layer, tx, ty);
        string terText = tile.CaveStone != H4CaveStone.None
            ? (en ? "Cave Wall" : "Стена пещеры")
            : FormatTerrainName(tile.Terrain, en);

        var parts = new List<string> { $"({tx}, {ty})", terText };

        // Check if inside a placed Mini-Biome on surface
        if (level == 0 && result.MicroBiomes != null)
        {
            foreach (var mb in result.MicroBiomes)
            {
                int dx = tx - mb.X, dy = ty - mb.Y;
                if (dx * dx + dy * dy <= (mb.R + 2) * (mb.R + 2))
                {
                    parts.Add(en ? $"Mini-Biome: {mb.Name}" : $"Мини-биом: {mb.Name}");
                    break;
                }
            }
        }

        // Find the most notable gameplay object within 3.5 tiles
        H4MapObject? bestObj = null;
        int bestPriority = -1;
        double bestDist2 = 16.0;
        foreach (var o in map.Objects)
        {
            if (o.Z != level) continue;
            if (o is H4AlignedObject ao && ao.TypeName == "decorative") continue;
            int ox = o is H4TownObject or H4RandomTownObject ? o.X + 2 : o.X;
            int oy = o is H4TownObject or H4RandomTownObject ? o.Y + 2 : o.Y;
            double d2 = (ox - tx) * (ox - tx) + (oy - ty) * (oy - ty);
            if (d2 > 14.0) continue;

            int pri = o switch
            {
                H4TownObject or H4RandomTownObject => 100,
                H4ArmyObject a when a.HasHero => 95,
                H4SubterraneanGateObject => 90,
                H4PortalObject => 88,
                H4BombObject => 85,
                H4SeersHutObject => 82,
                H4PrisonObject => 80,
                H4ShipyardObject => 78,
                H4MineObject or H4AbandonedMineObject => 72,
                H4AlignedObject s when s.TypeName is "creature_bank" or "border_gate" or "keymaster_tent" or "artifact" => 70,
                H4RandomDwellingObject or H4RandomShrineObject or H4ShrineObject or H4SchoolObject or H4ConservatoryObject => 60,
                H4PandorasBoxObject or H4EventTriggerObject => 55,
                H4ArmyObject => 40,
                _ => 25
            };
            if (pri > bestPriority || (pri == bestPriority && d2 < bestDist2))
            {
                bestPriority = pri;
                bestDist2 = d2;
                bestObj = o;
            }
        }

        if (bestObj != null)
            parts.Add(DescribeObject(bestObj, en));

        return string.Join("  |  ", parts);
    }

    private static string DescribeObject(H4MapObject obj, bool en) => obj switch
    {
        H4TownObject t => en
            ? $"Town ({t.Alignment}, {t.Owner})"
            : $"Город ({t.Alignment}, {FormatOwnerRu(t.Owner)})",
        H4RandomTownObject rt => en
            ? $"Random Town ({rt.Owner})"
            : $"Случайный город ({FormatOwnerRu(rt.Owner)})",
        H4ArmyObject a when a.HasHero => en
            ? $"Hero-Boss: {a.HeroCustomName ?? "Champion"} (Lv.{a.HeroLevel})"
            : $"Герой-босс: {a.HeroCustomName ?? "Чемпион"} (Ур.{a.HeroLevel})",
        H4SubterraneanGateObject g => en
            ? (g.IsUp ? "Subterranean Gate (Up)" : "Subterranean Gate (Down)")
            : (g.IsUp ? "Выход на поверхность" : "Вход в подземелье"),
        H4PortalObject p => p.Kind switch
        {
            H4PortalKind.TwoWayGateway => en ? $"Two-Way Portal #{p.Channel}" : $"Двусторонний портал #{p.Channel}",
            H4PortalKind.OneWayIn      => en ? $"One-Way Entrance #{p.Channel}" : $"Односторонний вход #{p.Channel}",
            _                          => en ? $"One-Way Exit #{p.Channel}" : $"Односторонний выход #{p.Channel}"
        },
        H4BombObject b => en ? $"Blast Point ({b.BombName})" : $"Взрывной проход ({b.BombName})",
        H4SeersHutObject sh => string.IsNullOrWhiteSpace(sh.CustomName)
            ? (en ? "Seer's Hut" : "Хижина провидца")
            : sh.CustomName,
        H4MineObject m => en ? $"Mine: {m.SubTypeName}" : $"Шахта: {m.SubTypeName}",
        H4AbandonedMineObject am => en ? $"Abandoned Mine ({am.SubTypeName})" : $"Заброшенная шахта ({am.SubTypeName})",
        H4ShipyardObject => en ? "Shipyard" : "Верфь",
        H4PrisonObject pr => en ? $"Prison (Hero Lv.{pr.HeroLevel})" : $"Тюрьма (герой ур.{pr.HeroLevel})",
        H4RandomDwellingObject dw => en ? $"Dwelling (Tier {dw.Level})" : $"Жилище (ур.{dw.Level})",
        H4RandomShrineObject rs => en ? $"Magic Shrine (Lv.{rs.Level})" : $"Святилище магии (ур.{rs.Level})",
        H4ShrineObject sh => en ? $"Shrine ({sh.SchoolName} Lv.{sh.Level})" : $"Святилище ({sh.SchoolName}, ур.{sh.Level})",
        H4SchoolObject sc => sc.SubTypeName,
        H4ConservatoryObject co => en ? $"Mage Guild ({co.SubTypeName})" : $"Гильдия магов ({co.SubTypeName})",
        H4PandorasBoxObject => en ? "Pandora's Box" : "Шкатулка Пандоры",
        H4EventTriggerObject et => en ? $"RPG Event ({et.EventName})" : $"RPG-событие ({et.EventName})",
        H4WhirlpoolObject => en ? "Whirlpool" : "Водоворот",
        H4AlignedObject ao => string.IsNullOrEmpty(ao.SubTypeName) ? ao.TypeName : $"{ao.TypeName}: {ao.SubTypeName}",
        H4ArmyObject a => en ? $"Neutral Guard ({a.Stacks.Count} stack(s))" : $"Охрана ({a.Stacks.Count} отр.)",
        _ => obj.GetType().Name
    };

    private static string FormatOwnerRu(H4PlayerColor c) => c switch
    {
        H4PlayerColor.Red => "Красный",
        H4PlayerColor.Blue => "Синий",
        H4PlayerColor.Green => "Зелёный",
        H4PlayerColor.Orange => "Оранжевый",
        H4PlayerColor.Purple => "Фиолетовый",
        H4PlayerColor.Teal => "Бирюзовый",
        _ => "Нейтральный"
    };

    private static string FormatTerrainName(H4Terrain t, bool en) => (t, en) switch
    {
        (H4Terrain.WaterDeep, false) => "Глубокое море",
        (H4Terrain.WaterShallow, false) => "Мелководье",
        (H4Terrain.WaterRiver, false) => "Река",
        (H4Terrain.GrassLush, false) => "Сочная трава",
        (H4Terrain.GrassDry, false) => "Степь / сухая трава",
        (H4Terrain.Snow, false) => "Снег",
        (H4Terrain.Ice, false) => "Лёд",
        (H4Terrain.SandDesert, false) => "Пустыня",
        (H4Terrain.SandBeach, false) => "Пляж",
        (H4Terrain.SwampDeep or H4Terrain.SwampShallow, false) => "Болото",
        (H4Terrain.VolcanicHot or H4Terrain.VolcanicCool, false) => "Вулканическая земля",
        (H4Terrain.RoughRocky or H4Terrain.RoughSunBaked, false) => "Каменистые пустоши",
        (H4Terrain.SubterraneanDirt or H4Terrain.SubterraneanRock, false) => "Подземелье",
        (H4Terrain.CursedGround, false) => "Проклятая земля",
        (H4Terrain.MagicPlains, false) => "Магические равнины",
        (H4Terrain.FieldOfLife, false) => "Поля Жизни",
        (H4Terrain.Dirt or H4Terrain.DirtMossy, false) => "Земля / грязь",
        _ => t.ToString()
    };

    private static void DrawBossStar(Graphics g, float cx, float cy, float r)
    {
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double ang = -Math.PI / 2.0 + i * Math.PI / 5.0;
            float rad = i % 2 == 0 ? r : r * 0.45f;
            pts[i] = new PointF(cx + (float)(Math.Cos(ang) * rad), cy + (float)(Math.Sin(ang) * rad));
        }
        using var b = new SolidBrush(Color.FromArgb(255, 215, 0));
        using var p = new Pen(Color.FromArgb(180, 20, 20), 1.6f);
        g.FillPolygon(b, pts);
        g.DrawPolygon(p, pts);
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
