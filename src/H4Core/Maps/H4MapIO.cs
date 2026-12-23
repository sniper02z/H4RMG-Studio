using System.IO.Compression;
using System.Text;

namespace H4Core.Maps;

public sealed class H4Map
{
    public ushort Version { get; set; } = 29;      // 0x001D = Winds of War / Equilibris 3.51
    public ushort SubVersion { get; set; } = 2;    // 0x0002
    public ushort MapSize { get; set; } = (ushort)H4MapSize.Small;
    public byte Levels { get; set; } = 1;          // 1 = surface only, 2 = surface + underground
    public uint MapSeedOrId { get; set; } = 0x00002040;

    public List<H4PlayerSlot> Players { get; } = new();
    public string Title { get; set; } = "Untitled";
    public H4Difficulty Difficulty { get; set; } = H4Difficulty.Intermediate;
    public string Description { get; set; } = "";
    public H4Language Language { get; set; } = H4Language.Russian;
    public List<byte> Teams { get; } = new();
    public bool EnableStandardVictory { get; set; } = true;
    public bool IntendedForMultiplayer { get; set; } = false;
    /// <summary>
    /// Optional 31-byte (248-bit) artifact availability bitmask (1 = allowed in random spawns, 0 = banned).
    /// Setting this allows unbanning campaign/expansion artifacts or blacklisting unwanted artifacts!
    /// </summary>
    public byte[]? CustomArtifactMask { get; set; }
    /// <summary>Optional 24-byte (188-bit, 0x00BC) map-wide spell availability mask (1=allowed, 0=banned).</summary>
    public byte[]? CustomSpellMask { get; set; }

    public List<H4MapTimedEvent> TimedEvents { get; } = new();
    public List<H4MapContinuousEvent> ContinuousEvents { get; } = new();
    public List<H4PlacedEvent> PlacedEvents { get; } = new();
    public List<H4MapObject> Objects { get; } = new();
    public List<H4TerrainLayer> Layers { get; } = new();

    public static H4Map CreateEmpty(H4MapSize size, bool hasUnderground = false, string title = "Generated Map")
    {
        var map = new H4Map
        {
            MapSize = (ushort)size,
            Levels = (byte)(hasUnderground ? 2 : 1),
            Title = title
        };
        map.Layers.Add(new H4TerrainLayer((ushort)size));
        if (hasUnderground)
            map.Layers.Add(new H4TerrainLayer((ushort)size));
        return map;
    }
}

public static class H4MapIO
{
    private static readonly byte[] OuterHeaderSingleScenario =
    [
        (byte)'H', (byte)'4', (byte)'C', (byte)'A', (byte)'M', (byte)'P', (byte)'A', (byte)'I', (byte)'G', (byte)'N',
        0x16, 0x00, 0x00, 0x00, 0x00
    ];

    // Standard empty "seq" event block (43 bytes) used by towns, mines, armies
    private static readonly byte[] EmptySeqEvent =
    [
        0x02, 0x00, 0x03, 0x00, (byte)'s', (byte)'e', (byte)'q',
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x7F, 0x03, 0x00, 0x00
    ];

    private static void WriteTownEventSlot(BinaryWriter bw, H4ActSeq? script)
    {
        if (script == null || script.Actions.Count == 0)
        {
            bw.Write(EmptySeqEvent);
            return;
        }
        bw.Write((ushort)2); // 02 00 header verified byte-for-byte from Beebee and the Three Pigs.h4c!
        H4ScriptWriter.WriteAction(bw, script, WriteH4String);
        for (int i = 0; i < 30; i++) bw.Write((byte)0);
        bw.Write((byte)0x7F);
        bw.Write((byte)0x03);
        bw.Write((ushort)0);
    }

    public static void Save(H4Map map, string path)
    {
        byte[] raw = SerializeInner(map);
        using var fs = File.Create(path);
        fs.Write(OuterHeaderSingleScenario);
        using var gz = new GZipStream(fs, CompressionLevel.Optimal, leaveOpen: false);
        gz.Write(raw);
    }

    public static byte[] SerializeInner(H4Map map)
    {
        using var ms = new MemoryStream(65536);
        using var bw = new BinaryWriter(ms, Encoding.Latin1, leaveOpen: true);

        // Header
        bw.Write(map.Version);
        bw.Write(map.SubVersion);
        bw.Write(map.MapSize);
        bw.Write(map.Levels);
        bw.Write(map.MapSeedOrId);

        // Players
        bw.Write((byte)map.Players.Count);
        foreach (var p in map.Players)
        {
            bw.Write((byte)p.Color);
            bw.Write((byte)(p.CanBeHuman ? 1 : 0));
            bw.Write((byte)(p.CustomAlignments ? 1 : 0));
            bw.Write(p.Unknown);
            bw.Write((byte)p.Alignments);
        }

        WriteH4String(bw, map.Title);
        bw.Write((byte)map.Difficulty);
        WriteH4String(bw, map.Description);

        // Teams
        bw.Write((ushort)0);
        bw.Write((byte)map.Teams.Count);
        foreach (byte teamMask in map.Teams)
            bw.Write(teamMask);

        // Victory/Loss/Prologue/Epilogue/Carryover/MP
        bw.Write((byte)0); // hasLossDesc
        bw.Write((byte)0); // hasVictoryDesc
        bw.Write((byte)(map.EnableStandardVictory ? 1 : 0));
        bw.Write((byte)0); // hasPrologue
        bw.Write((byte)0); // hasEpilogue
        bw.Write((ushort)0); // carryoverDescLen
        bw.Write((byte)(map.IntendedForMultiplayer ? 1 : 0));

        // Global map events (timed, triggered, continuous, placed)
        bw.Write((ushort)map.TimedEvents.Count);
        foreach (var te in map.TimedEvents)
        {
            bw.Write((ushort)0);              // event header
            bw.Write((ushort)2);              // seq marker
            H4ScriptWriter.WriteAction(bw, te.Script ?? H4ScriptAction.EmptySeq, WriteH4String);
            WriteH4String(bw, te.Message);
            bw.Write(te.Gold);
            bw.Write(te.Wood);
            bw.Write(te.Ore);
            bw.Write(te.Crystal);
            bw.Write(te.Sulfur);
            bw.Write(te.Mercury);
            bw.Write(te.Gems);
            WriteH4String(bw, te.Name);
            bw.Write(te.FirstDay);
            bw.Write(te.RepeatInterval);
            bw.Write(te.PlayerMask);
            bw.Write(te.HumanAiFlags);
        }
        bw.Write((ushort)0); // triggered
        bw.Write((ushort)map.ContinuousEvents.Count);
        foreach (var ce in map.ContinuousEvents)
        {
            bw.Write((ushort)0);              // event header
            bw.Write((ushort)2);              // seq marker
            H4ScriptWriter.WriteAction(bw, ce.Script, WriteH4String);
            WriteH4String(bw, ce.Name);
        }
        bw.Write((ushort)map.PlacedEvents.Count);
        foreach (var pe in map.PlacedEvents)
        {
            bw.Write((ushort)1);              // placed event header = 01 00 (verified from Three Queens.h4c & Dungeon Crawl.h4c!)
            bw.Write((ushort)2);              // seq marker
            H4ScriptWriter.WriteAction(bw, pe.Script, WriteH4String);
            WriteH4String(bw, pe.Message);
            bw.Write(pe.Gold);
            bw.Write(pe.Wood);
            bw.Write(pe.Ore);
            bw.Write(pe.Crystal);
            bw.Write(pe.Sulfur);
            bw.Write(pe.Mercury);
            bw.Write(pe.Gems);
            bw.Write(pe.PlayerMask);
            bw.Write(pe.HumanAiFlags);
            WriteH4String(bw, pe.Name);
        }

        // Custom oracle settings: 12 default oracles (00 00 00 FF FF)
        for (int i = 0; i < 12; i++)
        {
            bw.Write((ushort)0);
            bw.Write((byte)0);
            bw.Write((ushort)0xFFFF);
        }

        // Additional player info (3 bytes per player when HasMaxLevel == false)
        foreach (var p in map.Players)
        {
            bw.Write((byte)p.Color);
            bw.Write((byte)(p.HasMaxLevel ? 1 : 0));
            if (p.HasMaxLevel) bw.Write(p.MaxLevel);
            bw.Write(p.AiImportance);
        }

        // Custom artifacts (0 = default, 1 = 00 00 F8 00 + 31-byte bitmask)
        if (map.CustomArtifactMask is { Length: 31 } artMask)
        {
            bw.Write((byte)1);
            bw.Write((ushort)0);
            bw.Write((ushort)0x00F8);
            bw.Write(artMask);
        }
        else
        {
            bw.Write((byte)0);
        }
        // Custom heroes / skills (default = 0)
        bw.Write((byte)0);
        bw.Write((byte)0);
        // Custom spells (0 = default, 1 = BC 00 + 24-byte bitmask verified from 5 official maps!)
        if (map.CustomSpellMask is { Length: 24 } spellMask)
        {
            bw.Write((byte)1);
            bw.Write((ushort)0x00BC);
            bw.Write(spellMask);
        }
        else
        {
            bw.Write((byte)0);
        }

        // Artifact carryover IN (00 00 + bit count = 248 = 0x00F8, followed by 31 bytes of 0xFF)
        bw.Write((ushort)0);
        bw.Write((ushort)0x00F8);
        for (int i = 0; i < 31; i++) bw.Write((byte)0xFF);

        // Artifact carryover OUT (00 00 + bit count = 248 = 0x00F8, followed by 31 bytes of 0x00)
        bw.Write((ushort)0);
        bw.Write((ushort)0x00F8);
        for (int i = 0; i < 31; i++) bw.Write((byte)0x00);

        // AI properties (artifacts, parchments, scrolls: all 0)
        bw.Write((ushort)0); bw.Write((ushort)0);
        bw.Write((ushort)0); bw.Write((ushort)0);
        bw.Write((ushort)0); bw.Write((ushort)0);

        // Objects
        bw.Write((uint)map.Objects.Count);
        foreach (var obj in map.Objects)
            WriteObject(bw, obj, map.CustomSpellMask);

        // Terrain tiles for each level
        foreach (var layer in map.Layers)
        {
            foreach (var tile in layer.Tiles)
            {
                bw.Write((ushort)tile.Terrain);
                bw.Write((byte)tile.Road);
                bw.Write((ushort)tile.CaveStone);
                bw.Write(tile.UnknownFlags);

                bw.Write((byte)tile.TerrainOverlays.Count);
                foreach (var ov in tile.TerrainOverlays)
                {
                    bw.Write(ov.OtherTerrain);
                    bw.Write(ov.Mask);
                    bw.Write(ov.Variant);
                }

                bw.Write((byte)tile.RoadOverlays.Count);
                foreach (var rov in tile.RoadOverlays)
                {
                    bw.Write(rov.RoadCode);
                    bw.Write(rov.Mask);
                    bw.Write(rov.Variant);
                }
            }
        }

        // Elevation for each level
        foreach (var layer in map.Layers)
            bw.Write(layer.Elevation);

        bw.Flush();
        return ms.ToArray();
    }

    private static void WriteObject(BinaryWriter bw, H4MapObject obj, byte[]? mapSpellMask = null)
    {
        // HoMM4 binary format stores ROW (Y) first, then COLUMN (X), then LEVEL (Z)!
        bw.Write(obj.Y);
        bw.Write(obj.X);
        bw.Write(obj.Z);
        bw.Write((byte)(obj.IsArmy ? 1 : 0));

        switch (obj)
        {
            case H4RawObject raw:
                bw.Write(raw.RawPayload);
                break;

            case H4TownObject town:
                WriteH4String(bw, town.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)95); // 0x5F = town
                WriteH4String(bw, "town");
                bw.Write(GetAlignmentId(town.Alignment));
                WriteH4String(bw, town.Alignment);
                bw.Write((ushort)(town.Orientation == "right" ? 1 : 0));
                WriteH4String(bw, town.Orientation);
                // Town payload matching 03_objects.h4c byte-for-byte
                bw.Write((ushort)4); // 04 00
                bw.Write((byte)2);   // must-appear spells marker
                for (int i = 0; i < 24; i++) bw.Write((byte)0);
                bw.Write((byte)2);   // may-appear spells marker
                if (mapSpellMask is { Length: 24 })
                {
                    bw.Write(mapSpellMask);
                }
                else
                {
                    for (int i = 0; i < 23; i++) bw.Write((byte)0xFF);
                    bw.Write((byte)0x0F);
                }
                bw.Write((ushort)8); // 08 00
                bw.Write((byte)town.Owner);
                WriteH4String(bw, town.CustomName);
                bw.Write((byte)0);   // custom garrison = 0
                bw.Write((byte)0);   // custom buildings = 0
                bw.Write((byte)1);   // unknown (matches 01 00 00 before 4 seq events)
                bw.Write((ushort)0);
                WriteTownEventSlot(bw, null);               // slot 0: begin_combat
                WriteTownEventSlot(bw, town.EnteredEvent);  // slot 1: entered (verified from Beebee & Danger in the Trees!)
                WriteTownEventSlot(bw, null);               // slot 2: lose_combat
                WriteTownEventSlot(bw, null);               // slot 3: win_combat
                bw.Write((ushort)0); // timed
                bw.Write((ushort)0); // triggerable
                bw.Write((ushort)0); // continuous
                break;

            case H4RandomTownObject rtown:
                WriteH4String(bw, rtown.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)72); // 0x48 = random_town in v29
                WriteH4String(bw, "random_town");
                bw.Write((ushort)(rtown.Orientation == "right" ? 1 : 0));
                WriteH4String(bw, rtown.Orientation);
                bw.Write((uint)0);
                bw.Write((uint)7);
                if (rtown.LinkedPlayer is { } lp)
                {
                    WriteH4String(bw, "player");
                    bw.Write((byte)lp);
                }
                else
                {
                    WriteH4String(bw, "none");
                }
                bw.Write((ushort)8); // 08 00
                bw.Write((byte)rtown.Owner);
                WriteH4String(bw, rtown.CustomName);
                bw.Write((byte)0); // custom garrison = 0
                bw.Write((byte)0); // custom buildings = 0
                bw.Write((byte)1);
                bw.Write((ushort)0);
                WriteTownEventSlot(bw, null);                // slot 0: begin_combat
                WriteTownEventSlot(bw, rtown.EnteredEvent);  // slot 1: entered
                WriteTownEventSlot(bw, null);                // slot 2: lose_combat
                WriteTownEventSlot(bw, null);                // slot 3: win_combat
                bw.Write((ushort)0); // timed
                bw.Write((ushort)0); // triggerable
                bw.Write((ushort)0); // continuous
                break;

            case H4RandomDwellingObject rdw:
                string dwDef = rdw.Level switch
                {
                    1 => "creature generators.Random Creature 2x1",
                    2 => "creature generators.Random Creature 2x2",
                    3 => "creature generators.Random Creature 2x3",
                    _ => "creature generators.Random Creature 3x3"
                };
                WriteH4String(bw, dwDef);
                bw.Write((ushort)0);
                bw.Write((ushort)61); // 0x3D = random_creature_dwelling in v29
                WriteH4String(bw, "random_creature_dwelling");
                bw.Write((ushort)(rdw.Level - 1));
                WriteH4String(bw, $"level_{rdw.Level}_dwelling");
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)3); // 03 00
                bw.Write((byte)rdw.Owner);
                bw.Write((ushort)0); // triggerable events
                bw.Write((ushort)0);
                if (rdw.LinkedPlayer is { } dlp)
                {
                    WriteH4String(bw, "player");
                    bw.Write((byte)dlp);
                }
                else
                {
                    WriteH4String(bw, "none");
                }
                break;

            case H4DwellingObject dw:
                WriteH4String(bw, dw.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)21); // 0x15 = creature_dwelling in v29
                WriteH4String(bw, "creature_dwelling");
                bw.Write(dw.SubTypeId);
                WriteH4String(bw, dw.SubTypeName);
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)2);
                bw.Write((byte)dw.Owner);
                bw.Write((ushort)0);
                break;

            case H4WeeklyGeneratorObject wg:
                WriteH4String(bw, wg.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)102); // 0x66 = weekly_material_generator in v29
                WriteH4String(bw, "weekly_material_generator");
                bw.Write(wg.SubTypeId);
                WriteH4String(bw, wg.SubTypeName);
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)2);
                bw.Write((byte)wg.Owner);
                bw.Write((ushort)0);
                break;

            case H4SchoolObject sch:
                WriteH4String(bw, sch.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)76); // 0x4C = school in v29
                WriteH4String(bw, "school");
                bw.Write(sch.SubTypeId);
                WriteH4String(bw, sch.SubTypeName);
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)1);
                bw.Write(sch.SkillMask.Length == 6 ? sch.SkillMask : new byte[] { 0x00, 0x00, 0x00, 0xE0, 0xFF, 0x0F });
                bw.Write((uint)0);
                bw.Write((ushort)0);
                break;

            case H4ConservatoryObject cons:
                WriteH4String(bw, cons.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)18); // 0x12 = conservatory in v29
                WriteH4String(bw, "conservatory");
                bw.Write(cons.SubTypeId);
                WriteH4String(bw, cons.SubTypeName);
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)1);
                bw.Write((byte)2);
                if (mapSpellMask is { Length: 24 })
                {
                    bw.Write(mapSpellMask);
                }
                else
                {
                    for (int i = 0; i < 23; i++) bw.Write((byte)0xFF);
                    bw.Write((byte)0x0F);
                }
                bw.Write((byte)2);
                for (int i = 0; i < 24; i++) bw.Write((byte)0);
                break;

            case H4PrisonObject prison:
                WriteH4String(bw, "miscellaneous.Prison");
                bw.Write((ushort)0);
                bw.Write((ushort)56); // 0x38 = prison in v29
                WriteH4String(bw, "prison");
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)1); // has prisoner
                WriteDefaultHero(bw, prison.HeroClass, prison.HeroLevel);
                break;

            case H4LighthouseObject lh:
                WriteH4String(bw, "movement modifiers.Lighthouse");
                bw.Write((ushort)0);
                bw.Write((ushort)38); // 0x26 = lighthouse in v29
                WriteH4String(bw, "lighthouse");
                bw.Write((ulong)0);
                bw.Write((ushort)2);
                bw.Write((byte)lh.Owner);
                bw.Write((ushort)0);
                break;

            case H4ShipyardObject ship:
                WriteH4String(bw, ship.FaceRight ? "miscellaneous.Shipyard R" : "miscellaneous.Shipyard");
                bw.Write((ushort)0);
                bw.Write((ushort)81); // 0x51 = shipyard in WoW/Equilibris v29
                WriteH4String(bw, "shipyard");
                bw.Write((ulong)0);
                bw.Write((ushort)2);
                bw.Write((byte)ship.Owner);
                bw.Write((ushort)0);
                break;

            case H4PandorasBoxObject pb:
                WriteH4String(bw, "Resources.Pandoras Box");
                bw.Write((ushort)0);
                bw.Write((ushort)52); // 0x34 = pandoras_box in v29 (verified from Three Queens.h4c)
                WriteH4String(bw, "pandoras_box");
                bw.Write((ulong)0);
                bw.Write((ushort)1);
                WriteH4String(bw, pb.EventName);
                break;

            case H4EventTriggerObject et:
                WriteH4String(bw, "Editor.Event Trigger");
                bw.Write((ushort)0);
                bw.Write((ushort)25); // 0x19 = event_trigger in v29 (verified from Dungeon Crawl.h4c)
                WriteH4String(bw, "event_trigger");
                bw.Write((ulong)0);
                bw.Write((ushort)1);
                WriteH4String(bw, et.EventName);
                break;

            case H4BombObject bomb:
                WriteH4String(bw, "Editor.Bomb");
                bw.Write((ushort)0);
                bw.Write((ushort)23); // 0x17 = deletion_marker in v29 (verified from Dungeon Crawl.h4c)
                WriteH4String(bw, "deletion_marker");
                bw.Write((ulong)0);
                bw.Write((ushort)1);
                WriteH4String(bw, bomb.BombName);
                break;

            case H4ObeliskMarkerObject om:
                WriteH4String(bw, "miscellaneous.obelisks.markers.Gold");
                bw.Write((ushort)0);
                bw.Write((ushort)48); // 0x30 = obelisk_marker in v29 (verified from winCondition.h4c)
                WriteH4String(bw, "obelisk_marker");
                bw.Write(om.ColorId);
                WriteH4String(bw, om.ColorName);
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)1);
                bw.Write((ushort)0); // standard Grail!
                break;

            case H4GarrisonObject gar:
                string garDef = (gar.IsEvil, gar.FaceRight) switch
                {
                    (false, false) => "miscellaneous.Garrison",
                    (false, true)  => "miscellaneous.Garrison R",
                    (true,  false) => "miscellaneous.Garrison_Evil",
                    (true,  true)  => "miscellaneous.Garrison_Evil_R"
                };
                WriteH4String(bw, garDef);
                bw.Write((ushort)0);
                bw.Write((ushort)32); // 0x20 = garrison in WoW/Equilibris v29
                WriteH4String(bw, "garrison");
                bw.Write((ushort)(gar.FaceRight ? 1 : 0));
                WriteH4String(bw, gar.FaceRight ? "right" : "left");
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)2);
                bw.Write((byte)gar.Owner);
                if (gar.Owner != H4PlayerColor.Neutral)
                    bw.Write((byte)0); // can remove creatures
                bw.Write((ushort)0);
                for (int i = 0; i < 4; i++) bw.Write(EmptySeqEvent);
                bw.Write((ushort)0); // continuous
                bw.Write((ushort)0); // triggerable
                if (gar.Stacks.Count == 0)
                {
                    bw.Write((byte)0); // no custom garrison
                }
                else
                {
                    bw.Write((byte)1); // has custom garrison
                    bw.Write((ushort)0);
                    int sIdx = 0;
                    for (int slot = 0; slot < 7; slot++)
                    {
                        if (sIdx < gar.Stacks.Count)
                        {
                            var (cid, cnt) = gar.Stacks[sIdx++];
                            bw.Write((byte)0x00); // creature stack
                            bw.Write((ushort)1);
                            bw.Write(cid);
                            bw.Write(cnt);
                            bw.Write((ushort)0);
                        }
                        else
                        {
                            bw.Write((byte)0xFF); // empty slot
                        }
                    }
                }
                break;

            case H4PortalObject portal:
            {
                int ch = Math.Clamp(portal.Channel, 1, 6);
                string defName;
                ushort typeId;
                string typeName;
                if (portal.Kind == H4PortalKind.TwoWayGateway)
                {
                    defName = $"movement modifiers.Gateways.Gateway {ch}";
                    typeId = 33; // 0x21 = gateway in WoW v29
                    typeName = "gateway";
                }
                else
                {
                    // Verified WoW channels: 2=Blue, 3=Red, 5=Purple
                    string color = ch switch { 2 => "Blue", 3 => "Red", _ => "Purple" };
                    if (ch != 2 && ch != 3) ch = 5;
                    bool isIn = portal.Kind == H4PortalKind.OneWayIn;
                    defName = $"movement modifiers.Teleporters.{(isIn ? "In" : "Out")}.{color}";
                    typeId = isIn ? (ushort)90 : (ushort)91; // 0x5A / 0x5B in WoW v29
                    typeName = isIn ? "teleporter_entrance" : "teleporter_exit";
                }
                WriteH4String(bw, defName);
                bw.Write((ushort)0);
                bw.Write(typeId);
                WriteH4String(bw, typeName);
                bw.Write((ushort)(ch - 1));
                WriteH4String(bw, ch.ToString());
                bw.Write((uint)0);
                bw.Write((ushort)1);
                bw.Write((ushort)0);
                break;
            }

            case H4WhirlpoolObject:
                WriteH4String(bw, "movement modifiers.whirlpool");
                bw.Write((ushort)0);
                bw.Write((ushort)104); // 0x68 = whirlpool in WoW/Equilibris v29
                WriteH4String(bw, "whirlpool");
                bw.Write((ulong)0);
                bw.Write((ushort)0);
                break;

            case H4SubterraneanGateObject gate:
                WriteH4String(bw, gate.IsUp ? "movement modifiers.Evil_Tunnel_Up" : "movement modifiers.Evil_Tunnel_Down");
                bw.Write((ushort)0);
                bw.Write((ushort)86); // 0x56 = subterranean_gate in WoW/Equilibris v29
                WriteH4String(bw, "subterranean_gate");
                bw.Write((ushort)(gate.IsUp ? 1 : 0));
                WriteH4String(bw, gate.IsUp ? "up" : "down");
                bw.Write((uint)0);
                bw.Write((ushort)0);
                break;

            case H4RandomShrineObject rsh:
                WriteH4String(bw, $"shrines.Random {rsh.Level}");
                bw.Write((ushort)0);
                bw.Write((ushort)67); // 0x43 = random_shrine in v29
                WriteH4String(bw, "random_shrine");
                bw.Write((ushort)(rsh.Level - 1));
                WriteH4String(bw, $"level_{rsh.Level}");
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)3); // 03 00
                bw.Write((byte)2);   // spell bitmask marker
                if (mapSpellMask is { Length: 24 })
                {
                    bw.Write(mapSpellMask);
                }
                else
                {
                    for (int i = 0; i < 23; i++) bw.Write((byte)0xFF);
                    bw.Write((byte)0x02);
                }
                bw.Write((ushort)0);
                if (rsh.LinkedPlayer is { } slp)
                {
                    WriteH4String(bw, "player");
                    bw.Write((byte)slp);
                }
                else
                {
                    WriteH4String(bw, "none");
                }
                break;

            case H4ShrineObject sh:
                WriteH4String(bw, sh.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)82); // 0x52 = shrine in v29 (verified from Bandits of the Rifen Maze.h4c)
                WriteH4String(bw, "shrine");
                bw.Write((ushort)(sh.Level - 1));
                WriteH4String(bw, $"level_{sh.Level}");
                bw.Write(sh.SchoolId);
                WriteH4String(bw, sh.SchoolName);
                bw.Write((ushort)2); // 02 00
                bw.Write((byte)2);   // allowed-spells bitmask marker
                if (mapSpellMask is { Length: 24 })
                {
                    bw.Write(mapSpellMask);
                }
                else
                {
                    for (int i = 0; i < 23; i++) bw.Write((byte)0xFF);
                    bw.Write((byte)0x0F);
                }
                break;

            case H4AbandonedMineObject amine:
                WriteH4String(bw, amine.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)0); // 0x00 = abandoned_mine in v29 (verified from Fire and Ice.h4c)
                WriteH4String(bw, "abandoned_mine");
                bw.Write(amine.SubTypeId);
                WriteH4String(bw, amine.SubTypeName);
                bw.Write(amine.OrientationId);
                WriteH4String(bw, amine.Orientation);
                bw.Write((ushort)1);
                bw.Write((ushort)0);
                for (int i = 0; i < 4; i++) bw.Write(EmptySeqEvent);
                bw.Write((ushort)0); // continuous
                bw.Write((ushort)0); // triggerable
                bw.Write((byte)0);   // custom garrison (0 = game auto-generates guards)
                break;

            case H4MineObject mine:
                WriteH4String(bw, mine.DefName);
                bw.Write((ushort)0);
                bw.Write(mine.TypeId);
                WriteH4String(bw, "mine");
                bw.Write(mine.SubTypeId);
                WriteH4String(bw, mine.SubTypeName);
                bw.Write(mine.OrientationId);
                WriteH4String(bw, mine.Orientation);
                bw.Write((ushort)2);
                bw.Write((byte)mine.Owner);
                if (mine.Owner != H4PlayerColor.Neutral)
                    bw.Write((byte)0); // can remove creatures
                bw.Write((ushort)0);
                for (int i = 0; i < 4; i++) bw.Write(EmptySeqEvent);
                bw.Write((ushort)0); // continuous
                bw.Write((ushort)0); // triggerable
                bw.Write((byte)0);   // custom garrison
                break;

            case H4MaterialPileObject pile:
                WriteH4String(bw, pile.DefName);
                bw.Write((ushort)0);
                bw.Write(pile.TypeId);
                WriteH4String(bw, pile.TypeName);
                bw.Write(pile.SubTypeId);
                WriteH4String(bw, pile.SubTypeName);
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write(pile.Amount);
                break;

            case H4ArmyObject army:
                bw.Write((ushort)9); // 09 00
                bw.Write((byte)army.Owner);
                bw.Write((ushort)0);
                // Write 7 slots (0xFF = empty, 0x00 = creature stack, 0x01 = hero)
                int stackIdx = 0;
                for (int s = 0; s < 7; s++)
                {
                    if (s == 0 && army.HasHero)
                    {
                        bw.Write((byte)1); // hero slot!
                        WriteHero(bw, army);
                    }
                    else if (stackIdx < army.Stacks.Count)
                    {
                        bw.Write((byte)0); // creature stack
                        bw.Write((ushort)1); // unknown short (01 00)
                        bw.Write(army.Stacks[stackIdx].CreatureId);
                        bw.Write(army.Stacks[stackIdx].Count);
                        bw.Write((ushort)0); // artifacts
                        stackIdx++;
                    }
                    else
                    {
                        bw.Write((byte)0xFF);
                    }
                }
                bw.Write((byte)(army.CustomPatrol ? 1 : 0));
                if (army.CustomPatrol)
                {
                    bw.Write(army.PatrolType);
                    bw.Write(army.PatrolRadius);
                }
                bw.Write((ushort)0);
                for (int i = 0; i < 3; i++) bw.Write(EmptySeqEvent);
                bw.Write((ushort)0); // timed
                bw.Write((ushort)0); // triggerable
                bw.Write(army.ShipAlignment);
                bw.Write(army.AiImportance);
                bw.Write((byte)(army.GiveStartingTroops ? 1 : 0));
                break;

            case H4AlignedObject aligned:
                WriteH4String(bw, aligned.DefName);
                bw.Write((ushort)0);
                bw.Write(aligned.TypeId);
                WriteH4String(bw, aligned.TypeName);
                bw.Write(aligned.SubTypeId);
                WriteH4String(bw, aligned.SubTypeName);
                bw.Write(aligned.SubType2Id);
                WriteH4String(bw, aligned.SubType2Name);
                bw.Write((ushort)0);
                break;

            case H4SeersHutObject hut:
                // Exact v29 binary layout verified byte-for-byte against Samples/trader.h4c!
                WriteH4String(bw, hut.DefName);
                bw.Write((ushort)0);
                bw.Write((ushort)77); // 0x4D = seers_hut
                WriteH4String(bw, "seers_hut");
                bw.Write(hut.SubTypeId);
                WriteH4String(bw, hut.SubTypeName);
                bw.Write((ushort)0);
                WriteH4String(bw, "");
                bw.Write((ushort)2); // seers_hut version = 2
                WriteH4String(bw, hut.CustomName);
                WriteH4String(bw, hut.QuestMessage);
                WriteH4String(bw, ""); // refuse / repeat text 1
                WriteH4String(bw, ""); // refuse / repeat text 2
                // Encountered Script (version 2 + Action AST)
                bw.Write((ushort)2);
                H4ScriptWriter.WriteAction(bw, hut.EncounteredAction, WriteH4String);
                // Quest Completion Condition (version 2 + Condition AST; "false" = infinite repeatable shop!)
                bw.Write((ushort)2);
                H4ScriptWriter.WriteCondition(bw, hut.QuestCondition, WriteH4String);
                WriteH4String(bw, ""); // reminder text
                // Completion Script (version 2 + Action AST)
                bw.Write((ushort)2);
                H4ScriptWriter.WriteAction(bw, hut.CompletionAction, WriteH4String);
                WriteH4String(bw, ""); // completed / closed text
                break;

            default:
                throw new NotSupportedException($"Unsupported object type: {obj.GetType().Name}");
        }
    }

    private static void WriteHero(BinaryWriter bw, H4ArmyObject army)
    {
        bw.Write((ushort)10);         // hero struct version 10
        bw.Write((ushort)0xFFFF);     // random hero portrait/preset
        bw.Write(army.HeroClass);     // class (0..10 or 0xFF = random)
        bw.Write((byte)0xFF);         // random gender
        bw.Write((byte)Math.Clamp((int)army.HeroLevel, 1, 70)); // exact starting level (1 byte!)
        // 4 hero stat bonuses (attack, defense, speed, spell points)
        bw.Write(army.HeroBonusAtk);
        bw.Write(army.HeroBonusDef);
        bw.Write(army.HeroBonusSpd);
        bw.Write(army.HeroBonusSp);
        // Custom name & bio strings
        WriteH4String(bw, army.HeroCustomName);
        WriteH4String(bw, "");
        // Custom skills (0 = default, 1 = 36 bytes where 0xFF = unlearned, 0..4 = Basic..Grandmaster)
        if (army.HeroCustomSkills is { Length: 36 } sk)
        {
            bw.Write((byte)1);
            bw.Write(sk);
        }
        else
        {
            bw.Write((byte)0);
        }
        // Known spells (0x02 marker + 24-byte 188-bit mask)
        bw.Write((byte)2);
        if (army.HeroSpellMask is { Length: 24 } spm)
            bw.Write(spm);
        else
            for (int i = 0; i < 24; i++) bw.Write((byte)0);
        // 14 equipped artifact slots (0 = empty, 1 + ushort artifactId = equipped)
        for (int slot = 0; slot < 14; slot++)
        {
            ushort? artId = army.HeroEquippedArtifacts != null && slot < army.HeroEquippedArtifacts.Length
                ? army.HeroEquippedArtifacts[slot]
                : null;
            if (artId.HasValue)
            {
                bw.Write((byte)1);
                bw.Write(artId.Value);
            }
            else
            {
                bw.Write((byte)0);
            }
        }
        // Backpack (0 items) + 2 zero bytes, then 3 EmptySeqEvents + 5 tail bytes (verified byte-for-byte!)
        bw.Write((ushort)0);
        bw.Write((ushort)0);
        for (int i = 0; i < 3; i++) bw.Write(EmptySeqEvent);
        for (int i = 0; i < 5; i++) bw.Write((byte)0);
    }

    private static void WriteDefaultHero(BinaryWriter bw, byte heroClass, ushort heroLevel)
    {
        bw.Write((ushort)10);         // hero struct version 10
        bw.Write((ushort)0xFFFF);     // random hero portrait/preset
        bw.Write(heroClass);          // class (0..10 or 0xFF = random)
        bw.Write((byte)0xFF);         // random gender
        bw.Write(heroLevel);          // exact level
        // Exact verified clean 0-artifact hero tail from Bandits of the Rifen Maze.h4c (seq at +63!)
        for (int i = 0; i < 8; i++) bw.Write((byte)0);
        bw.Write((byte)2);
        for (int i = 0; i < 42; i++) bw.Write((byte)0);
        for (int i = 0; i < 3; i++) bw.Write(EmptySeqEvent);
        for (int i = 0; i < 5; i++) bw.Write((byte)0);
    }

    public static H4Map ReadTerrainAndHeader(string path)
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

        using var ms = new MemoryStream(fileBytes, gzIdx, fileBytes.Length - gzIdx);
        using var gz = new GZipStream(ms, CompressionMode.Decompress);
        using var outMs = new MemoryStream();
        gz.CopyTo(outMs);
        return DeserializeInner(outMs.ToArray());
    }

    public static H4Map DeserializeInner(byte[] raw)
    {
        using var ms = new MemoryStream(raw);
        using var br = new BinaryReader(ms, Encoding.Latin1);

        var map = new H4Map
        {
            Version = br.ReadUInt16(),
            SubVersion = br.ReadUInt16(),
            MapSize = br.ReadUInt16(),
            Levels = br.ReadByte(),
            MapSeedOrId = br.ReadUInt32()
        };

        byte playerCount = br.ReadByte();
        for (int i = 0; i < playerCount; i++)
        {
            map.Players.Add(new H4PlayerSlot
            {
                Color = (H4PlayerColor)br.ReadByte(),
                CanBeHuman = br.ReadByte() != 0,
                CustomAlignments = br.ReadByte() != 0,
                Unknown = br.ReadByte(),
                Alignments = (H4AlignmentMask)br.ReadByte()
            });
        }

        map.Title = ReadH4String(br);
        map.Difficulty = (H4Difficulty)br.ReadByte();
        map.Description = ReadH4String(br);

        br.ReadUInt16(); // 00 00
        byte teamCount = br.ReadByte();
        for (int i = 0; i < teamCount; i++)
            map.Teams.Add(br.ReadByte());

        if (br.ReadByte() != 0) ReadH4String(br); // loss desc
        if (br.ReadByte() != 0) ReadH4String(br); // victory desc
        map.EnableStandardVictory = br.ReadByte() != 0;
        if (br.ReadByte() != 0) { br.ReadUInt16(); ReadH4String(br); ReadH4String(br); ReadH4String(br); } // prologue
        if (br.ReadByte() != 0) { br.ReadUInt16(); ReadH4String(br); ReadH4String(br); ReadH4String(br); } // epilogue
        ReadH4String(br); // carryover desc
        map.IntendedForMultiplayer = br.ReadByte() != 0;

        ushort timedCnt = br.ReadUInt16();
        ushort trigCnt = br.ReadUInt16();
        ushort contCnt = br.ReadUInt16();
        ushort placedCnt = br.ReadUInt16();
        if (timedCnt + trigCnt + contCnt + placedCnt > 0)
            throw new NotSupportedException("Map-level scripted events parsing not yet implemented.");

        // Oracles (default 12)
        for (int i = 0; i < 12; i++)
        {
            br.ReadUInt16();
            byte hasCustom = br.ReadByte();
            if (hasCustom != 0)
                throw new NotSupportedException("Custom oracle parsing not yet implemented.");
            br.ReadUInt16();
        }

        // Additional player info
        for (int i = 0; i < map.Players.Count; i++)
        {
            br.ReadByte(); // color
            bool hasMax = br.ReadByte() != 0;
            map.Players[i].HasMaxLevel = hasMax;
            if (hasMax) map.Players[i].MaxLevel = br.ReadUInt16();
            map.Players[i].AiImportance = br.ReadByte();
        }

        // Custom artifacts / heroes / skills / spells
        if (br.ReadByte() != 0) br.ReadBytes(4 + 31);
        if (br.ReadByte() != 0) br.ReadBytes(1 + 313);
        if (br.ReadByte() != 0) br.ReadBytes(1 + 5);
        if (br.ReadByte() != 0)
        {
            ushort spellBits = br.ReadUInt16();
            map.CustomSpellMask = br.ReadBytes((spellBits + 7) / 8);
        }

        // Carryover IN (4 + 31) & OUT (4 + 31)
        br.ReadBytes(4 + 31);
        br.ReadBytes(4 + 31);

        // AI properties
        for (int k = 0; k < 3; k++)
        {
            br.ReadUInt16();
            ushort cnt = br.ReadUInt16();
            br.ReadBytes(cnt * 3);
        }

        // Objects
        uint objCount = br.ReadUInt32();
        if (objCount > 0)
            throw new NotSupportedException($"Object deserialization not yet implemented (found {objCount} objects).");

        // Terrain tiles for each level
        int tileCount = H4TerrainLayer.GetTileCount(map.MapSize);
        int elevCount = H4TerrainLayer.GetElevationByteCount(map.MapSize);
        var tileArrays = new H4Tile[map.Levels][];
        for (int z = 0; z < map.Levels; z++)
        {
            var tiles = new H4Tile[tileCount];
            for (int i = 0; i < tileCount; i++)
            {
                var tile = new H4Tile
                {
                    Terrain = (H4Terrain)br.ReadUInt16(),
                    Road = (H4Road)br.ReadByte(),
                    CaveStone = (H4CaveStone)br.ReadUInt16(),
                    UnknownFlags = br.ReadUInt32()
                };
                byte tOvCnt = br.ReadByte();
                for (int j = 0; j < tOvCnt; j++)
                    tile.TerrainOverlays.Add(new H4TerrainOverlay(br.ReadUInt16(), br.ReadUInt16(), br.ReadByte()));

                byte rOvCnt = br.ReadByte();
                for (int j = 0; j < rOvCnt; j++)
                    tile.RoadOverlays.Add(new H4RoadOverlay(br.ReadByte(), br.ReadUInt16(), br.ReadByte()));

                tiles[i] = tile;
            }
            tileArrays[z] = tiles;
        }

        for (int z = 0; z < map.Levels; z++)
        {
            byte[] elev = br.ReadBytes(elevCount);
            map.Layers.Add(new H4TerrainLayer(map.MapSize, tileArrays[z], elev));
        }

        if (ms.Position != ms.Length)
            throw new InvalidDataException($"Trailing bytes after elevation: pos=0x{ms.Position:X}, len=0x{ms.Length:X}");

        return map;
    }

    private static ushort GetAlignmentId(string alignment) => alignment.ToLowerInvariant() switch
    {
        "life" => 0,
        "order" => 1,
        "death" => 2,
        "chaos" => 3,
        "nature" => 4,
        "might" => 5,
        _ => 0
    };

    private static string ReadH4String(BinaryReader br)
    {
        ushort len = br.ReadUInt16();
        return len == 0 ? "" : Encoding.Latin1.GetString(br.ReadBytes(len));
    }

    private static void WriteH4String(BinaryWriter bw, string s)
    {
        // Windows-1251 is a strict superset of ASCII (preserving all English DefNames/TypeNames)
        // while also encoding Russian Cyrillic cleanly for HoMM 4 map titles, descriptions, and Quest Hut scripts!
        byte[] bytes = H4Localization.GetMapStringEncoding(H4Language.Russian).GetBytes(s);
        bw.Write((ushort)bytes.Length);
        bw.Write(bytes);
    }
}
