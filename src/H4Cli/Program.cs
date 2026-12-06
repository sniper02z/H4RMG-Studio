using System.IO.Compression;
using System.Text;
using H4Core.Archives;
using H4Core.Data;
using H4Core.Maps;
using H4Core.Tables;
using H4Rmg.Engine;
using H4Rmg.Templates;

if (args.Length == 0)
{
    Console.WriteLine("H4Cli - Heroes of Might and Magic IV / Equilibris 3.51 Tool");
    Console.WriteLine("Commands:");
    Console.WriteLine("  h4r-list <path.h4r> [filter]          List entries in an .h4r archive");
    Console.WriteLine("  h4r-hex  <path.h4r> <name> [bytes]    Hex dump start of an .h4r entry");
    Console.WriteLine("  h4r-table <path.h4r> <name> [maxRows] Parse and print a table.*.h4d file");
    Console.WriteLine("  h4c-info <path.h4c>                   Decompress and inspect an .h4c map header");
    Console.WriteLine("  h4c-compare <map1.h4c> <map2.h4c>     Compare decompressed headers of two .h4c maps");
    return 0;
}

switch (args[0])
{
    case "inspect-rivers":
    {
        (int Dx, int Dy, int Bit)[] nbDirs = [(-1,-1,1),(0,-1,2),(1,-1,4),(-1,0,8),(1,0,16),(-1,1,32),(0,1,64),(1,1,128)];
        foreach (string path in args.Skip(1))
        {
            Console.WriteLine($"=== {Path.GetFileName(path)} ===");
            byte[] raw = DecompressH4C(path, out _);
            ushort ver = BitConverter.ToUInt16(raw, 0);
            ushort mapSize = ver == 27 ? BitConverter.ToUInt16(raw, 2) : BitConverter.ToUInt16(raw, 4);
            int tileCount = H4TerrainLayer.GetTileCount(mapSize);
            int elevLen = H4TerrainLayer.GetElevationByteCount(mapSize);
            int tilesEnd = raw.Length - elevLen;
            int startPos = -1;
            int minStart = Math.Max(64, tilesEnd - tileCount * 28);
            int maxStart = tilesEnd - tileCount * 11;
            for (int candidate = maxStart; candidate >= minStart; candidate--)
            {
                if (raw[candidate + 5] != 0 || raw[candidate + 6] != 0 || raw[candidate + 7] != 8 || raw[candidate + 8] != 0) continue;
                int p = candidate; bool ok = true;
                for (int i = 0; i < tileCount; i++)
                {
                    if (p + 11 > tilesEnd || raw[p + 7] != 8 || raw[p + 8] != 0) { ok = false; break; }
                    byte c1 = raw[p + 9]; if (c1 > 8) { ok = false; break; }
                    p += 10 + 5 * c1;
                    if (p >= tilesEnd) { ok = false; break; }
                    byte c2 = raw[p]; if (c2 > 8) { ok = false; break; }
                    p += 1 + 4 * c2;
                }
                if (ok && p == tilesEnd) { startPos = candidate; break; }
            }
            if (startPos < 0) { Console.WriteLine("  Could not locate tile stream"); continue; }
            var tiles = new H4Tile[tileCount];
            int pos = startPos;
            for (int i = 0; i < tileCount; i++)
            {
                var t = new H4Tile { Terrain = (H4Terrain)BitConverter.ToUInt16(raw, pos), Road = (H4Road)raw[pos + 2] };
                byte c1 = raw[pos + 9]; pos += 10;
                for (int k = 0; k < c1; k++) { t.TerrainOverlays.Add(new H4TerrainOverlay(BitConverter.ToUInt16(raw, pos), BitConverter.ToUInt16(raw, pos + 2), raw[pos + 4])); pos += 5; }
                byte c2 = raw[pos++];
                for (int k = 0; k < c2; k++) { t.RoadOverlays.Add(new H4RoadOverlay(raw[pos], BitConverter.ToUInt16(raw, pos + 1), raw[pos + 3])); pos += 4; }
                tiles[i] = t;
            }
            var layer = new H4TerrainLayer(mapSize, tiles, Array.Empty<byte>());
            var geom = new H4GridGeometry(mapSize);
            var terHist = new Dictionary<ushort, int>();
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                ushort tv = (ushort)geom.GetTile(layer, x, y).Terrain;
                terHist[tv] = terHist.GetValueOrDefault(tv) + 1;
            }
            Console.WriteLine($"  MapSize={mapSize}, Terrains: " + string.Join(", ", terHist.OrderByDescending(k => k.Value).Select(k => $"0x{k.Key:X4}({(H4Terrain)k.Key})={k.Value}")));
            // Print variant ranges by (selfIsWaterOrRiver, otherIsWaterOrRiver)
            var varByPair = new Dictionary<string, HashSet<byte>>();
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                var t = geom.GetTile(layer, x, y);
                static string Fam(H4Terrain tr) => ((ushort)tr & 0xFF) switch { 0 => "Lake", 9 => "River", _ => "Land" };
                foreach (var o in t.TerrainOverlays)
                {
                    string k = $"{Fam(t.Terrain)} <- {Fam((H4Terrain)o.OtherTerrain)}";
                    if (!varByPair.TryGetValue(k, out var set)) varByPair[k] = set = new();
                    set.Add(o.Variant);
                }
            }
            foreach (var kv in varByPair.OrderBy(k => k.Key))
                Console.WriteLine($"  Variants [{kv.Key}]: {string.Join(",", kv.Value.OrderBy(v => v).Select(v => $"0x{v:X2}"))}");
            int rivCount = 0;
            var selfSummary = new Dictionary<string, int>();
            var adjSummary = new Dictionary<string, int>();
            var adjMaskMap = new Dictionary<int, Dictionary<ushort, int>>();
            foreach (var (x, y) in geom.EnumerateAllCells())
            {
                var t = geom.GetTile(layer, x, y);
                if (t.Terrain == H4Terrain.WaterRiver)
                {
                    rivCount++;
                    int nbRiv = 0;
                    foreach (var (dx, dy, bit) in nbDirs)
                        if (geom.IsInside(x + dx, y + dy) && geom.GetTile(layer, x + dx, y + dy).Terrain == H4Terrain.WaterRiver) nbRiv |= bit;
                    if (rivCount <= 10)
                        Console.WriteLine($"  RIVER({x},{y}) nbRiv=0x{nbRiv:X2} ov=[{string.Join(", ", t.TerrainOverlays.Select(o => $"T=0x{o.OtherTerrain:X4} M=0x{o.Mask:X4} V=0x{o.Variant:X2}"))}]");
                    foreach (var o in t.TerrainOverlays)
                    {
                        string k = $"onRiver: other=0x{o.OtherTerrain:X4} V=0x{o.Variant:X2}";
                        selfSummary[k] = selfSummary.GetValueOrDefault(k) + 1;
                    }
                }
                else
                {
                    foreach (var o in t.TerrainOverlays.Where(o => o.OtherTerrain == (ushort)H4Terrain.WaterRiver))
                    {
                        int nbRiv = 0;
                        foreach (var (dx, dy, bit) in nbDirs)
                            if (geom.IsInside(x + dx, y + dy) && geom.GetTile(layer, x + dx, y + dy).Terrain == H4Terrain.WaterRiver) nbRiv |= bit;
                        string k = $"onLand({t.Terrain}): V=0x{o.Variant:X2}";
                        adjSummary[k] = adjSummary.GetValueOrDefault(k) + 1;
                        if (!adjMaskMap.TryGetValue(nbRiv, out var mm)) adjMaskMap[nbRiv] = mm = new();
                        mm[o.Mask] = mm.GetValueOrDefault(o.Mask) + 1;
                    }
                }
            }
            Console.WriteLine($"  Total WaterRiver tiles: {rivCount}");
            foreach (var kv in selfSummary.OrderByDescending(k => k.Value).Take(8)) Console.WriteLine($"    {kv.Key} x{kv.Value}");
            foreach (var kv in adjSummary.OrderByDescending(k => k.Value).Take(8)) Console.WriteLine($"    {kv.Key} x{kv.Value}");
            Console.WriteLine($"  Adj-to-river nbRiv->Mask samples ({adjMaskMap.Count} unique masks):");
            foreach (var kv in adjMaskMap.OrderBy(k => k.Key).Take(16))
                Console.WriteLine($"    nbRiv=0x{kv.Key:X2} => {string.Join("/", kv.Value.OrderByDescending(x=>x.Value).Select(x=>$"0x{x.Key:X4}({x.Value})"))}");
        }
        return 0;
    }

    case "h4r-list":
    {
        string path = args[1];
        string? filter = args.Length > 2 ? args[2] : null;
        using var arc = H4RArchive.Open(path);
        Console.WriteLine($"Archive: {path} ({arc.Entries.Count} entries)");
        int shown = 0;
        foreach (var e in arc.Entries)
        {
            if (filter != null && !e.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                continue;
            Console.WriteLine($"  off=0x{e.Offset:X8} comp={e.CompressedSize,8} raw={e.UncompressedSize,8} flags=0x{e.Flags:X8}  {e.Name}");
            shown++;
        }
        Console.WriteLine($"Shown: {shown}");
        return 0;
    }

    case "h4r-hex":
    {
        string path = args[1];
        string name = args[2];
        int maxBytes = args.Length > 3 ? int.Parse(args[3]) : 64;
        using var arc = H4RArchive.Open(path);
        if (!arc.TryGetEntry(name, out var entry) || entry == null)
        {
            Console.Error.WriteLine($"Entry not found: {name}");
            return 1;
        }
        var data = arc.ReadFile(entry);
        Console.WriteLine($"=== {entry.Name} ({data.Length} bytes) ===");
        Console.WriteLine(BitConverter.ToString(data, 0, Math.Min(maxBytes, data.Length)));
        return 0;
    }

    case "h4r-table":
    {
        string path = args[1];
        string name = args[2];
        int maxRows = args.Length > 3 ? int.Parse(args[3]) : 15;
        using var arc = H4RArchive.Open(path);
        if (!arc.TryGetEntry(name, out var entry) || entry == null)
        {
            Console.Error.WriteLine($"Entry not found: {name}");
            return 1;
        }
        var data = arc.ReadFile(entry);
        var table = H4Table.Parse(data);
        Console.WriteLine($"=== {entry.Name}: {table.Rows.Count} rows ===");
        for (int r = 0; r < Math.Min(maxRows, table.Rows.Count); r++)
        {
            var cols = table.Rows[r];
            Console.WriteLine($"[{r,3}] ({cols.Length} cols): {string.Join(" | ", cols.Take(10))}");
        }
        return 0;
    }

    case "h4c-info":
    {
        InspectH4C(args[1]);
        return 0;
    }

    case "h4c-compare":
    {
        for (int i = 1; i < args.Length; i++)
        {
            InspectH4C(args[i]);
            Console.WriteLine();
        }
        return 0;
    }

    case "h4c-diff":
    {
        DiffH4C(args[1], args[2]);
        return 0;
    }

    case "h4c-dump-empty":
    {
        DumpFullH4C(args[1]);
        return 0;
    }

    case "h4c-roundtrip":
    {
        string path = args[1];
        byte[] origRaw = DecompressH4C(path, out _);
        var map = H4MapIO.ReadTerrainAndHeader(path);
        byte[] reserRaw = H4MapIO.SerializeInner(map);
        bool equal = origRaw.SequenceEqual(reserRaw);
        Console.WriteLine($"Round-trip {Path.GetFileName(path)}: orig={origRaw.Length}B, reser={reserRaw.Length}B, EXACT_MATCH={equal}");
        if (!equal)
        {
            int min = Math.Min(origRaw.Length, reserRaw.Length);
            for (int i = 0; i < min; i++)
            {
                if (origRaw[i] != reserRaw[i])
                {
                    Console.WriteLine($"  First diff at 0x{i:X6}: orig=0x{origRaw[i]:X2}, reser=0x{reserRaw[i]:X2}");
                    break;
                }
            }
            return 1;
        }
        return 0;
    }

    case "h4c-verify-03":
    {
        return Verify03(args[1]);
    }

    case "db-info":
    {
        var dbComp = H4GameDatabase.Load(@"D:\games\HoMM 4 Complete\Data", H4GameProfile.CompleteWoW);
        var dbEqui = H4GameDatabase.Load(@"D:\games\HoMM 4+equilibris\Data", H4GameProfile.Equilibris351);
        Console.WriteLine($"CompleteWoW  : {dbComp.Creatures.Count} creatures, {dbComp.Artifacts.Count} artifacts");
        Console.WriteLine($"Equilibris351: {dbEqui.Creatures.Count} creatures, {dbEqui.Artifacts.Count} artifacts");
        // Show a couple of Equilibris balance differences
        foreach (var eq in dbEqui.Creatures)
        {
            var co = dbComp.Creatures.FirstOrDefault(x => x.Id == eq.Id);
            if (co != null && (co.GoldCost != eq.GoldCost || co.HitPoints != eq.HitPoints || co.WeeklyGrowth != eq.WeeklyGrowth))
                Console.WriteLine($"  Diff {eq.Name,-18}: Comp(HP={co.HitPoints},Cost={co.GoldCost},Gr={co.WeeklyGrowth}) -> Equi(HP={eq.HitPoints},Cost={eq.GoldCost},Gr={eq.WeeklyGrowth})");
        }
        return 0;
    }

    case "h4c-ascii":
    {
        return PrintAscii(args[1]);
    }

    case "export-templates":
    {
        string outDir = args.Length > 1 ? args[1] : @"d:\Downloads\h4project\templates";
        Directory.CreateDirectory(outDir);
        foreach (var (key, tpl) in RmgTemplates.GetAllBuiltInTemplates())
        {
            string filePath = Path.Combine(outDir, $"{key}.json");
            File.WriteAllText(filePath, tpl.ToJson());
            Console.WriteLine($"Exported: {filePath} ({tpl.MapSize}, {tpl.Geography}, {tpl.PlayerCount}P)");
        }
        return 0;
    }

    case "generate":
    {
        string profileArg = args.Length > 1 ? args[1] : "equi";
        string tplArg = args.Length > 2 ? args[2] : "jebus";
        int seed = args.Length > 3 ? int.Parse(args[3]) : 42;
        string outPath = args.Length > 4 ? args[4] : @"d:\Downloads\h4project\out\generated.h4c";
        bool? antiStealOpt = args.Any(a => a.Equals("--anti-steal", StringComparison.OrdinalIgnoreCase)) ? true : null;
        bool enableUg = args.Any(a => a.Equals("--underground", StringComparison.OrdinalIgnoreCase));
        bool noScripts = args.Any(a => a.Equals("--no-scripts", StringComparison.OrdinalIgnoreCase));
        var teamMode = args.Any(a => a.Equals("--coop2v2", StringComparison.OrdinalIgnoreCase))
            ? TeamMode.Coop2v2VsAi
            : TeamMode.FreeForAll;

        var profile = profileArg.Equals("complete", StringComparison.OrdinalIgnoreCase)
            ? H4GameProfile.CompleteWoW
            : H4GameProfile.Equilibris351;

        string dataDir = profile == H4GameProfile.Equilibris351
            ? @"D:\games\HoMM 4+equilibris\Data"
            : @"D:\games\HoMM 4 Complete\Data";

        RmgTemplate template;
        if (File.Exists(tplArg))
        {
            template = RmgTemplate.FromJson(File.ReadAllText(tplArg));
        }
        else
        {
            var builtIns = RmgTemplates.GetAllBuiltInTemplates();
            if (!builtIns.TryGetValue(tplArg, out template!))
                template = RmgTemplates.CreateJebus1v1Medium();
        }

        if (enableUg) template.HasUnderground = true;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);

        var db = H4GameDatabase.Load(dataDir, profile);
        var gen = new H4MapGenerator(db);
        var result = gen.Generate(new RmgGenerationOptions(template, profile, seed, AntiStealGuards: antiStealOpt, TeamMode: teamMode, EnableAiBoostScripts: !noScripts));

        H4MapIO.Save(result.Map, outPath);
        var fi = new FileInfo(outPath);
        Console.WriteLine($"Generated: {outPath} ({fi.Length} bytes)");
        Console.WriteLine($"  Profile : {profile}");
        Console.WriteLine($"  Template: {template.Name} ({template.MapSize}, {template.Geography}{(antiStealOpt == true || template.AntiStealGuards ? ", Anti-Steal" : "")})");
        Console.WriteLine($"  Seed    : {result.Seed}");
        Console.WriteLine($"  Zones   : {result.ZonesCount}, Objects: {result.ObjectsPlaced}, Guards: {result.GuardsPlaced}, Road tiles: {result.RoadsPlaced}, Reachable towns: {result.ReachableTowns}/{result.ZonesCount}");
        return 0;
    }

    case "diag":
    {
        return RunDiag();
    }

    case "showcase":
    {
        string outDir = args.Length > 1 ? args[1] : @"d:\Downloads\h4project\Samples\Showcases";
        string dataDir = @"d:\games\HoMM 4 Complete\Data";
        var db = H4GameDatabase.Load(dataDir, H4GameProfile.CompleteWoW);
        var gen = new H4MapGenerator(db);
        var files = gen.GenerateShowcaseMaps(outDir, H4GameProfile.CompleteWoW);
        foreach (var f in files)
            Console.WriteLine($"Created: {f} ({new FileInfo(f).Length} bytes)");
        return 0;
    }

    case "decor-audit":
    {
        string outDir = args.Length > 1 ? args[1] : @"d:\Downloads\h4project\Samples\Showcases";
        string dataDir = @"d:\games\HoMM 4 Complete\Data";
        var db = H4GameDatabase.Load(dataDir, H4GameProfile.CompleteWoW);
        var gen = new H4MapGenerator(db);
        string p = gen.GenerateAllDecorAuditMap(outDir);
        Console.WriteLine($"Created: {p} ({new FileInfo(p).Length} bytes)");
        return 0;
    }

    case "qa-bench":
    {
        string outPath = args.Length > 1 ? args[1] : @"d:\Downloads\h4project\Samples\QA_v108_TestBench.h4c";
        var db = H4GameDatabase.Load(@"D:\games\HoMM 4 Complete\Data", H4GameProfile.CompleteWoW);
        var gen = new H4MapGenerator(db);
        string saved = gen.GenerateQaTestBench(outPath);
        Console.WriteLine($"Generated QA TestBench: {saved} ({new FileInfo(saved).Length} bytes)");
        return 0;
    }
    case "qa-buildings-items":
    {
        string outDir = args.Length > 1 ? args[1] : @"d:\Downloads\h4project\Samples\Showcases";
        string dataDir = @"d:\games\HoMM 4 Complete\Data";
        var db = H4GameDatabase.Load(dataDir, H4GameProfile.CompleteWoW);
        var gen = new H4MapGenerator(db);
        var (bMap, iMap) = gen.GenerateAllBuildingsAndItemsAuditMaps(outDir, H4GameProfile.CompleteWoW);
        Console.WriteLine($"Created: {bMap} ({new FileInfo(bMap).Length} bytes)");
        Console.WriteLine($"Created: {iMap} ({new FileInfo(iMap).Length} bytes)");
        return 0;
    }

    case "extract-valid-artifacts":
    {
        string dataDir = @"d:\games\HoMM 4 Complete\Data";
        string outJson = @"C:\Users\Vadim\.gemini\antigravity\brain\bd6cf9e0-bc6c-468b-8cbf-ab80a88f93b9\scratch\pure_artifacts.json";
        var db = H4GameDatabase.Load(dataDir, H4GameProfile.CompleteWoW);
        var tierByKw = db.Artifacts.ToDictionary(a => a.Keyword, a => a.Tier, StringComparer.OrdinalIgnoreCase);

        var needle = new byte[] { 0x08, 0x00, (byte)'a', (byte)'r', (byte)'t', (byte)'i', (byte)'f', (byte)'a', (byte)'c', (byte)'t' };
        var byId = new Dictionary<ushort, (string DefName, ushort Id, string SubName, int Tier)>();
        foreach (string h4rName in new[] { "heroes4.h4r", "x2_override.h4r" })
        {
            string p = Path.Combine(dataDir, h4rName);
            if (!File.Exists(p)) continue;
            using var arc = H4RArchive.Open(p);
            foreach (var e in arc.Entries)
            {
                if (!e.Name.StartsWith("adv_object.artifacts.", StringComparison.OrdinalIgnoreCase) || !e.Name.EndsWith(".h4d", StringComparison.OrdinalIgnoreCase)) continue;
                if (e.UncompressedSize <= 32) continue;
                byte[] data;
                try { data = arc.ReadFile(e); } catch { continue; }
                int pos = -1;
                int lim = Math.Min(data.Length - needle.Length - 8, 96);
                for (int i = 0; i < lim; i++)
                {
                    bool ok = true;
                    for (int j = 0; j < needle.Length; j++) if (data[i + j] != needle[j]) { ok = false; break; }
                    if (ok) { pos = i; break; }
                }
                if (pos < 0) continue;
                int off = pos + needle.Length;
                ushort artId = BitConverter.ToUInt16(data, off); off += 2;
                ushort sLen = BitConverter.ToUInt16(data, off); off += 2;
                if (artId >= 248 || sLen == 0 || sLen > 64 || off + sLen > data.Length) continue;
                string subName = System.Text.Encoding.ASCII.GetString(data, off, sLen);
                if (artId is 124 or 166 || subName.Equals("grail", StringComparison.OrdinalIgnoreCase)) continue;
                if (subName.StartsWith("blank_", StringComparison.OrdinalIgnoreCase) || subName.StartsWith("chapter_", StringComparison.OrdinalIgnoreCase)) continue;
                string tierStr = tierByKw.TryGetValue(subName, out var ts) ? ts : "Minor";
                if (tierStr.Equals("Fragment", StringComparison.OrdinalIgnoreCase) || tierStr.Equals("Divine", StringComparison.OrdinalIgnoreCase)) continue;
                int tierNum = tierStr.ToLowerInvariant() switch { "item" => 1, "treasure" => 1, "minor" => 2, "major" => 3, "relic" => 4, _ => 2 };
                string defName = e.Name.Substring("adv_object.".Length, e.Name.Length - "adv_object.".Length - ".h4d".Length);
                if (!byId.ContainsKey(artId))
                    byId[artId] = (defName, artId, subName, tierNum);
            }
        }
        var sorted = byId.Values.OrderBy(v => v.Id).Select(v => new { v.DefName, v.Id, v.SubName, v.Tier }).ToList();
        File.WriteAllText(outJson, System.Text.Json.JsonSerializer.Serialize(sorted, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Extracted {sorted.Count} 100% PURE playable artifacts from heroes4.h4r + x2_override.h4r!");
        return 0;
    }

    case "extract-valid-decor":
    {
        string h4rPath = @"d:\games\HoMM 4 Complete\Data\heroes4.h4r";
        string outJson = args.Length > 1 ? args[1] : @"C:\Users\Vadim\.gemini\antigravity\brain\bd6cf9e0-bc6c-468b-8cbf-ab80a88f93b9\scratch\pure_decor.json";
        using var arc = H4RArchive.Open(h4rPath);
        var needle = new byte[] { 0x0A, 0x00, (byte)'d', (byte)'e', (byte)'c', (byte)'o', (byte)'r', (byte)'a', (byte)'t', (byte)'i', (byte)'v', (byte)'e' };
        var valid = new List<object>();
        int skippedNothing = 0;
        foreach (var e in arc.Entries)
        {
            if (!e.Name.StartsWith("adv_object.", StringComparison.OrdinalIgnoreCase) || !e.Name.EndsWith(".h4d", StringComparison.OrdinalIgnoreCase)) continue;
            if (e.UncompressedSize <= 32) { skippedNothing++; continue; }
            byte[] data;
            try { data = arc.ReadFile(e); } catch { continue; }
            int pos = -1;
            int lim = Math.Min(data.Length - needle.Length - 8, 96);
            for (int i = 0; i < lim; i++)
            {
                bool ok = true;
                for (int j = 0; j < needle.Length; j++) if (data[i + j] != needle[j]) { ok = false; break; }
                if (ok) { pos = i; break; }
            }
            if (pos < 0) { skippedNothing++; continue; }
            int off = pos + needle.Length;
            ushort s1Id = BitConverter.ToUInt16(data, off); off += 2;
            ushort s1Len = BitConverter.ToUInt16(data, off); off += 2;
            if (s1Len > 64 || off + s1Len + 4 > data.Length) continue;
            string s1 = s1Len > 0 ? System.Text.Encoding.ASCII.GetString(data, off, s1Len) : ""; off += s1Len;
            ushort s2Id = BitConverter.ToUInt16(data, off); off += 2;
            ushort s2Len = BitConverter.ToUInt16(data, off); off += 2;
            if (s2Len > 64 || off + s2Len > data.Length) continue;
            string s2 = s2Len > 0 ? System.Text.Encoding.ASCII.GetString(data, off, s2Len) : "";
            string defName = e.Name.Substring("adv_object.".Length, e.Name.Length - "adv_object.".Length - ".h4d".Length);
            valid.Add(new { DefName = defName, Sub1Id = s1Id, Sub1Name = s1, Sub2Id = s2Id, Sub2Name = s2 });
        }
        File.WriteAllText(outJson, System.Text.Json.JsonSerializer.Serialize(valid, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Extracted {valid.Count} 100% pure 'decorative' entries from heroes4.h4r (skipped {skippedNothing} non-decorative/'nothing'/empty entries)!");
        return 0;
    }

    case "learn-overlays":
    {
        return LearnOverlays(args.Skip(1).ToArray());
    }

    default:
        Console.Error.WriteLine($"Unknown command: {args[0]}");
        return 1;
}

static int RunDiag()
{
    var db = H4GameDatabase.Load(@"D:\games\HoMM 4+equilibris\Data", H4GameProfile.Equilibris351);
    var gen = new H4MapGenerator(db);
    var res = gen.Generate(new RmgGenerationOptions(RmgTemplates.CreateJebus1v1Medium(), H4GameProfile.Equilibris351, 2026));
    H4MapIO.Save(res.Map, @"d:\Downloads\h4project\out\H4Rmg_Jebus1v1_Equi.h4c");
    Console.WriteLine($"Saved full ({res.Map.Objects.Count} objs).");
    return 0;
}

static int LearnOverlays(string[] paths)
{
    // (selfHasRoad, nbMask8) -> histogram of overlay Mask
    var roadSelfMasks = new Dictionary<int, Dictionary<ushort, int>>();
    var roadEdgeMasks = new Dictionary<int, Dictionary<ushort, int>>();
    // nbMask8 -> histogram of terrain overlay Mask
    var terrainHighMasks = new Dictionary<int, Dictionary<ushort, int>>();
    var terrainLowMasks = new Dictionary<int, Dictionary<ushort, int>>();
    var terrainPairs = new Dictionary<(ushort Self, ushort Other), int>();
    var terrainVariants = new Dictionary<ushort, Dictionary<byte, int>>();

    static int TPriority(ushort t) => ((t & 0xFF) << 8) | (0xFF - (t >> 8));

    (int Dx, int Dy, int Bit)[] nbDirs = [(-1,-1,1),(0,-1,2),(1,-1,4),(-1,0,8),(1,0,16),(-1,1,32),(0,1,64),(1,1,128)];

    foreach (var path in paths)
    {
        byte[] raw = DecompressH4C(path, out _);
        ushort ver = BitConverter.ToUInt16(raw, 0);
        ushort mapSize = ver == 27 ? BitConverter.ToUInt16(raw, 2) : BitConverter.ToUInt16(raw, 4);
        byte levels = ver == 27 ? raw[4] : raw[6];
        if (levels != 1) continue;

        int tileCount = H4TerrainLayer.GetTileCount(mapSize);
        int elevLen = H4TerrainLayer.GetElevationByteCount(mapSize);
        int tilesEnd = raw.Length - elevLen;

        // Locate exact start of the tile stream by scanning backwards from tilesEnd - tileCount*11
        int startPos = -1;
        int minStart = Math.Max(64, tilesEnd - tileCount * 28);
        int maxStart = tilesEnd - tileCount * 11;
        for (int candidate = maxStart; candidate >= minStart; candidate--)
        {
            // Fast check: bytes [candidate+5..candidate+8] must be 00 00 08 00
            if (raw[candidate + 5] != 0 || raw[candidate + 6] != 0 || raw[candidate + 7] != 8 || raw[candidate + 8] != 0)
                continue;
            int p = candidate;
            bool ok = true;
            for (int i = 0; i < tileCount; i++)
            {
                if (p + 11 > tilesEnd || raw[p + 7] != 8 || raw[p + 8] != 0) { ok = false; break; }
                byte c1 = raw[p + 9];
                if (c1 > 8) { ok = false; break; }
                p += 10 + 5 * c1;
                if (p >= tilesEnd) { ok = false; break; }
                byte c2 = raw[p];
                if (c2 > 8) { ok = false; break; }
                p += 1 + 4 * c2;
            }
            if (ok && p == tilesEnd)
            {
                startPos = candidate;
                break;
            }
        }

        if (startPos < 0)
        {
            Console.WriteLine($"Could not locate tile stream in {Path.GetFileName(path)}");
            continue;
        }

        Console.WriteLine($"Parsed {tileCount} tiles from {Path.GetFileName(path)} (start=0x{startPos:X5}, end=0x{tilesEnd:X5})");
        var geom = new H4GridGeometry(mapSize);
        var tiles = new H4Tile[tileCount];
        int pos = startPos;
        for (int i = 0; i < tileCount; i++)
        {
            var t = new H4Tile
            {
                Terrain = (H4Terrain)BitConverter.ToUInt16(raw, pos),
                Road = (H4Road)raw[pos + 2],
                CaveStone = (H4CaveStone)BitConverter.ToUInt16(raw, pos + 3),
                UnknownFlags = BitConverter.ToUInt32(raw, pos + 5)
            };
            byte c1 = raw[pos + 9];
            pos += 10;
            for (int k = 0; k < c1; k++)
            {
                t.TerrainOverlays.Add(new H4TerrainOverlay(BitConverter.ToUInt16(raw, pos), BitConverter.ToUInt16(raw, pos + 2), raw[pos + 4]));
                pos += 5;
            }
            byte c2 = raw[pos++];
            for (int k = 0; k < c2; k++)
            {
                t.RoadOverlays.Add(new H4RoadOverlay(raw[pos], BitConverter.ToUInt16(raw, pos + 1), raw[pos + 3]));
                pos += 4;
            }
            tiles[i] = t;
        }

        var layer = new H4TerrainLayer(mapSize, tiles, Array.Empty<byte>());
        foreach (var (x, y) in geom.EnumerateAllCells())
        {
            var t = geom.GetTile(layer, x, y);
            // Road overlays
            if (t.RoadOverlays.Count > 0)
            {
                int rMask = 0;
                foreach (var (dx, dy, bit) in nbDirs)
                    if (geom.IsInside(x + dx, y + dy) && geom.GetTile(layer, x + dx, y + dy).Road != H4Road.None)
                        rMask |= bit;

                var dict = t.Road != H4Road.None ? roadSelfMasks : roadEdgeMasks;
                if (!dict.TryGetValue(rMask, out var h)) dict[rMask] = h = new();
                foreach (var rov in t.RoadOverlays)
                {
                    h.TryGetValue(rov.Mask, out int cnt);
                    h[rov.Mask] = cnt + 1;
                }
            }
            // Terrain overlays
            foreach (var tov in t.TerrainOverlays)
            {
                var pair = ((ushort)t.Terrain, tov.OtherTerrain);
                terrainPairs.TryGetValue(pair, out int pcnt);
                terrainPairs[pair] = pcnt + 1;
                if (!terrainVariants.TryGetValue(tov.OtherTerrain, out var vh)) terrainVariants[tov.OtherTerrain] = vh = new();
                vh.TryGetValue(tov.Variant, out int vcnt);
                vh[tov.Variant] = vcnt + 1;

                int tMask = 0;
                foreach (var (dx, dy, bit) in nbDirs)
                    if (geom.IsInside(x + dx, y + dy) && (ushort)geom.GetTile(layer, x + dx, y + dy).Terrain == tov.OtherTerrain)
                        tMask |= bit;
                if (tMask == 0) continue;
                var targetDict = TPriority(tov.OtherTerrain) > TPriority((ushort)t.Terrain) ? terrainHighMasks : terrainLowMasks;
                if (!targetDict.TryGetValue(tMask, out var h)) targetDict[tMask] = h = new();
                h.TryGetValue(tov.Mask, out int cnt);
                h[tov.Mask] = cnt + 1;
            }
        }
    }

    // Write learned C# dictionary source to stdout summary + file
    var sb = new StringBuilder();
    sb.AppendLine($"// Auto-learned from official HoMM4 maps: high={terrainHighMasks.Count}, low={terrainLowMasks.Count}, roadSelf={roadSelfMasks.Count}, roadEdge={roadEdgeMasks.Count}");
    sb.AppendLine("namespace H4Rmg.Engine;");
    sb.AppendLine("internal static class H4OverlayTables");
    sb.AppendLine("{");
    void EmitDict(string name, Dictionary<int, Dictionary<ushort, int>> d)
    {
        sb.AppendLine($"    public static readonly Dictionary<int, ushort> {name} = new()");
        sb.AppendLine("    {");
        foreach (var kv in d.OrderBy(k => k.Key))
        {
            ushort best = kv.Value.OrderByDescending(v => v.Value).First().Key;
            sb.AppendLine($"        [0x{kv.Key:X2}] = 0x{best:X2},");
        }
        sb.AppendLine("    };");
    }
    EmitDict("TerrainHighMaskMap", terrainHighMasks);
    EmitDict("TerrainLowMaskMap", terrainLowMasks);
    EmitDict("RoadSelfMaskMap", roadSelfMasks);
    EmitDict("RoadEdgeMaskMap", roadEdgeMasks);
    sb.AppendLine("}");
    File.WriteAllText(@"d:\Downloads\h4project\src\H4Rmg\Engine\H4OverlayTables.cs", sb.ToString());
    Console.WriteLine($"Wrote H4OverlayTables.cs: high={terrainHighMasks.Count}, low={terrainLowMasks.Count}, roadSelf={roadSelfMasks.Count}, roadEdge={roadEdgeMasks.Count}");
    return 0;
}

static int PrintAscii(string path)
{
    var map = H4MapIO.ReadTerrainAndHeader(path);
    var tiles = map.Layers[0].Tiles;
    int n = map.MapSize;
    Console.WriteLine($"=== Diamond view (rows 0..{n - 1}) ===");
    int idx = 0;
    for (int r = 0; r < n; r++)
    {
        int half = n / 2;
        int w = r < half ? 2 * (r + 1) : 2 * (n - r);
        int pad = (n - w) / 2;
        bool interesting = false;
        var line = new char[n];
        Array.Fill(line, ' ');
        for (int c = 0; c < w; c++)
        {
            var t = tiles[idx++];
            char ch = t.Road != H4Road.None ? '#' :
                      t.Terrain == H4Terrain.GrassDry || t.Terrain == H4Terrain.GrassLush ? '.' :
                      t.Terrain == H4Terrain.WaterDeep || t.Terrain == H4Terrain.WaterShallow ? '~' :
                      t.Terrain == H4Terrain.Snow || t.Terrain == H4Terrain.Ice ? 'S' :
                      t.Terrain == H4Terrain.SandBeach || t.Terrain == H4Terrain.SandDesert ? 's' : '*';
            if (ch != '.') interesting = true;
            line[pad + c] = ch;
        }
        if (interesting)
            Console.WriteLine($"r={r,2} (w={w,2}): {new string(line)}");
    }
    Console.WriteLine($"Total consumed: {idx} / {tiles.Length}");
    return 0;
}

static int Verify03(string path)
{
    byte[] origRaw = DecompressH4C(path, out _);
    var map = H4Map.CreateEmpty(H4MapSize.Small, hasUnderground: false, title: "01_empty_s");
    map.Players.Add(new H4PlayerSlot
    {
        Color = H4PlayerColor.Red,
        CanBeHuman = true,
        CustomAlignments = false,
        Alignments = H4AlignmentMask.Life
    });
    map.Teams.Add(0x01);
    map.Objects.Add(new H4TownObject { X = 8, Y = 37, Z = 0, DefName = "castle.Haven.Fort R", Alignment = "life", Orientation = "right", Owner = H4PlayerColor.Red });
    map.Objects.Add(new H4MineObject { X = 17, Y = 32, Z = 0, DefName = "mine.Sawmill R", TypeId = 44, SubTypeId = 1, SubTypeName = "sawmill", OrientationId = 1, Orientation = "right", Owner = H4PlayerColor.Neutral });
    map.Objects.Add(new H4MaterialPileObject { X = 20, Y = 39, Z = 0, DefName = "Resources.Gold", TypeId = 41, TypeName = "material_pile", SubTypeId = 0, SubTypeName = "gold_pile", Amount = 0 });
    var army = new H4ArmyObject { X = 19, Y = 43, Z = 0, Owner = H4PlayerColor.Neutral };
    army.Stacks.Add((3, 0));
    map.Objects.Add(army);

    byte[] genRaw = H4MapIO.SerializeInner(map);
    bool equal = origRaw.SequenceEqual(genRaw);
    Console.WriteLine($"Verify 03_objects: orig={origRaw.Length}B, gen={genRaw.Length}B, EXACT_MATCH={equal}");
    return equal ? 0 : 1;
}

static void InspectH4C(string path)
{
    byte[] fileBytes = File.ReadAllBytes(path);
    Console.WriteLine($"=== {Path.GetFileName(path)} (file={fileBytes.Length} bytes) ===");
    int gzIdx = -1;
    for (int i = 0; i < Math.Min(64, fileBytes.Length - 2); i++)
    {
        if (fileBytes[i] == 0x1F && fileBytes[i + 1] == 0x8B && fileBytes[i + 2] == 0x08)
        {
            gzIdx = i;
            break;
        }
    }
    if (gzIdx < 0)
    {
        Console.Error.WriteLine("GZip header not found!");
        return;
    }
    Console.WriteLine($"Outer header (0..{gzIdx}): {BitConverter.ToString(fileBytes, 0, gzIdx)}");

    using var ms = new MemoryStream(fileBytes, gzIdx, fileBytes.Length - gzIdx);
    using var gz = new GZipStream(ms, CompressionMode.Decompress);
    using var outMs = new MemoryStream();
    gz.CopyTo(outMs);
    byte[] raw = outMs.ToArray();
    Console.WriteLine($"Decompressed size: {raw.Length} bytes");

    using var rms = new MemoryStream(raw);
    using var br = new BinaryReader(rms, Encoding.Latin1);
    ushort u0 = br.ReadUInt16();
    ushort u1 = br.ReadUInt16();
    Console.WriteLine($"  [0x00] u16={u0} (0x{u0:X4}), u16={u1} (0x{u1:X4})");
    Console.WriteLine($"  [0x04..0x24]: {BitConverter.ToString(raw, 4, Math.Min(32, raw.Length - 4))}");

    // Print readable strings and their offsets in first 2048 bytes
    var sb = new StringBuilder();
    for (int i = 0; i < Math.Min(1024, raw.Length); i++)
        sb.Append(raw[i] >= 32 && raw[i] <= 126 ? (char)raw[i] : '.');
    Console.WriteLine($"  ASCII (0..512): {sb.ToString(0, Math.Min(512, sb.Length))}");
}

static byte[] DecompressH4C(string path, out byte[] outerHeader)
{
    byte[] fileBytes = File.ReadAllBytes(path);
    int gzIdx = -1;
    for (int i = 0; i < Math.Min(64, fileBytes.Length - 2); i++)
    {
        if (fileBytes[i] == 0x1F && fileBytes[i + 1] == 0x8B && fileBytes[i + 2] == 0x08)
        {
            gzIdx = i;
            break;
        }
    }
    if (gzIdx < 0) throw new InvalidDataException($"GZip header not found in {path}");
    outerHeader = fileBytes[..gzIdx];
    using var ms = new MemoryStream(fileBytes, gzIdx, fileBytes.Length - gzIdx);
    using var gz = new GZipStream(ms, CompressionMode.Decompress);
    using var outMs = new MemoryStream();
    gz.CopyTo(outMs);
    return outMs.ToArray();
}

static void DumpFullH4C(string path)
{
    byte[] raw = DecompressH4C(path, out byte[] outer);
    Console.WriteLine($"=== {Path.GetFileName(path)}: outer={outer.Length}B, raw={raw.Length}B ===");
    Console.WriteLine($"Outer: {BitConverter.ToString(outer)}");
    // Find non-zero runs
    int i = 0;
    while (i < raw.Length)
    {
        // Skip long runs of identical bytes (>= 32)
        int runEnd = i + 1;
        while (runEnd < raw.Length && raw[runEnd] == raw[i]) runEnd++;
        if (runEnd - i >= 32)
        {
            Console.WriteLine($"  [0x{i:X6}..0x{runEnd:X6}] ({runEnd - i} bytes) repeated 0x{raw[i]:X2}");
            i = runEnd;
        }
        else
        {
            int chunkStart = i;
            int chunkEnd = Math.Min(raw.Length, i + 32);
            // Stop early if a long repeated run starts
            for (int j = i; j < chunkEnd; j++)
            {
                int r = j + 1;
                while (r < raw.Length && raw[r] == raw[j]) r++;
                if (r - j >= 32) { chunkEnd = j; break; }
            }
            if (chunkEnd == chunkStart) chunkEnd = Math.Min(raw.Length, chunkStart + 1);
            var hex = BitConverter.ToString(raw, chunkStart, chunkEnd - chunkStart).Replace('-', ' ');
            var asc = new StringBuilder();
            for (int k = chunkStart; k < chunkEnd; k++)
                asc.Append(raw[k] >= 32 && raw[k] <= 126 ? (char)raw[k] : '.');
            Console.WriteLine($"  [0x{chunkStart:X6}] {hex,-96} | {asc}");
            i = chunkEnd;
        }
    }
}

static void DiffH4C(string pathA, string pathB)
{
    byte[] a = DecompressH4C(pathA, out byte[] outerA);
    byte[] b = DecompressH4C(pathB, out byte[] outerB);
    Console.WriteLine($"=== DIFF {Path.GetFileName(pathA)} ({a.Length}B) vs {Path.GetFileName(pathB)} ({b.Length}B) ===");
    if (!outerA.SequenceEqual(outerB))
        Console.WriteLine($"  Outer differs:\n    A: {BitConverter.ToString(outerA)}\n    B: {BitConverter.ToString(outerB)}");
    else
        Console.WriteLine("  Outer headers identical.");

    // Find common prefix and common suffix
    int prefix = 0;
    int minLen = Math.Min(a.Length, b.Length);
    while (prefix < minLen && a[prefix] == b[prefix]) prefix++;

    int suffix = 0;
    while (suffix < minLen - prefix && a[a.Length - 1 - suffix] == b[b.Length - 1 - suffix]) suffix++;

    Console.WriteLine($"  Common prefix: 0..0x{prefix:X6} ({prefix} bytes)");
    Console.WriteLine($"  Common suffix: {suffix} bytes (A[0x{a.Length - suffix:X6}..], B[0x{b.Length - suffix:X6}..])");
    Console.WriteLine($"  Middle A: 0x{prefix:X6}..0x{a.Length - suffix:X6} ({a.Length - suffix - prefix} bytes)");
    Console.WriteLine($"  Middle B: 0x{prefix:X6}..0x{b.Length - suffix:X6} ({b.Length - suffix - prefix} bytes)");

    if (a.Length == b.Length)
    {
        Console.WriteLine("  Same length! Listing changed byte regions (up to 40):");
        int regions = 0;
        int idx = 0;
        while (idx < a.Length && regions < 40)
        {
            if (a[idx] == b[idx]) { idx++; continue; }
            int start = idx;
            while (idx < a.Length && (a[idx] != b[idx] || (idx + 1 < a.Length && a[idx + 1] != b[idx + 1]))) idx++;
            int len = idx - start;
            int show = Math.Min(len, 24);
            Console.WriteLine($"    [0x{start:X6}] len={len}: A={BitConverter.ToString(a, start, show)} | B={BitConverter.ToString(b, start, show)}");
            regions++;
        }
    }
    else
    {
        int midStart = prefix;
        int midLenB = b.Length - suffix - prefix;
        Console.WriteLine($"  Middle B dump (first {Math.Min(midLenB, 1024)} bytes):");
        for (int off = 0; off < Math.Min(midLenB, 1024); off += 32)
        {
            int cnt = Math.Min(32, midLenB - off);
            var hex = BitConverter.ToString(b, midStart + off, cnt).Replace('-', ' ');
            var asc = new StringBuilder();
            for (int k = 0; k < cnt; k++)
            {
                byte ch = b[midStart + off + k];
                asc.Append(ch >= 32 && ch <= 126 ? (char)ch : '.');
            }
            Console.WriteLine($"    [0x{midStart + off:X6}] {hex,-96} | {asc}");
        }
    }
}
