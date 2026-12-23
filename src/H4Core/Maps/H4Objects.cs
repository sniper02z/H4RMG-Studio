namespace H4Core.Maps;

public sealed class H4PlayerSlot
{
    public H4PlayerColor Color { get; set; }
    public bool CanBeHuman { get; set; } = true;
    public bool CustomAlignments { get; set; }
    public byte Unknown { get; set; }
    public H4AlignmentMask Alignments { get; set; } = H4AlignmentMask.All;

    // Additional player info (stored after oracles)
    public bool HasMaxLevel { get; set; }
    public ushort MaxLevel { get; set; }
    public byte AiImportance { get; set; }
}

/// <summary>
/// Base class for adventure map objects (towns, mines, resources, armies, decorations, etc.).
/// </summary>
public abstract class H4MapObject
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Z { get; set; } // 0 = surface, 1 = underground
    public abstract bool IsArmy { get; }
}

/// <summary>
/// Preserves raw payload bytes of an object read from an existing .h4c file (for lossless round-trip).
/// </summary>
public sealed class H4RawObject : H4MapObject
{
    public override bool IsArmy => _isArmy;
    private readonly bool _isArmy;
    public byte[] RawPayload { get; }

    public H4RawObject(int x, int y, int z, bool isArmy, byte[] rawPayload)
    {
        X = x;
        Y = y;
        Z = z;
        _isArmy = isArmy;
        RawPayload = rawPayload;
    }
}

/// <summary>
/// Standard aligned town (Life, Order, Death, Chaos, Nature, Might).
/// </summary>
public sealed class H4TownObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "castle.Haven.Fort R";
    public string Alignment { get; set; } = "life"; // life, order, death, chaos, nature, might
    public string Orientation { get; set; } = "right"; // left, right
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
    public string CustomName { get; set; } = "";
    public H4ActSeq? EnteredEvent { get; set; }
}

/// <summary>
/// Random town (automatically matches player's chosen faction when LinkedPlayer is set!).
/// </summary>
public sealed class H4RandomTownObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "castle.Random Town R";
    public string Orientation { get; set; } = "right";
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
    public H4PlayerColor? LinkedPlayer { get; set; } // null => "none", otherwise "player" + color
    public string CustomName { get; set; } = "";
    public H4ActSeq? EnteredEvent { get; set; }
}

/// <summary>
/// Random creature dwelling (level 1..4), optionally linked to a player's faction.
/// </summary>
public sealed class H4RandomDwellingObject : H4MapObject
{
    public override bool IsArmy => false;
    public int Level { get; set; } = 1; // 1..4
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
    public H4PlayerColor? LinkedPlayer { get; set; }
}

/// <summary>
/// Specific creature dwelling (e.g. Mage Tower, Lava Tube, Centaur Stables, Den of Thieves).
/// Verified v29 format: TypeId = 21 ("creature_dwelling"), SubTypeId + SubTypeName, 0, "", 2, Owner, 0.
/// </summary>
public sealed class H4DwellingObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "creature generators.Hovel";
    public ushort SubTypeId { get; set; } = 47;
    public string SubTypeName { get; set; } = "peasant_dwelling";
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
}

/// <summary>
/// Random magic shrine (level 1..5), optionally linked to a player's faction.
/// </summary>
public sealed class H4RandomShrineObject : H4MapObject
{
    public override bool IsArmy => false;
    public int Level { get; set; } = 1; // 1..5
    public H4PlayerColor? LinkedPlayer { get; set; }
}

/// <summary>
/// Specific alignment magic shrine (level 1..5, school = life/order/death/chaos/nature).
/// Verified byte-for-byte from v29 Bandits of the Rifen Maze.h4c: TypeId = 82 ("shrine").
/// </summary>
public sealed class H4ShrineObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "shrines.Life 1";
    public int Level { get; set; } = 1; // 1..5
    public ushort SchoolId { get; set; } = 0; // 0=life, 1=order, 2=death, 3=chaos, 4=nature
    public string SchoolName { get; set; } = "life";
}

/// <summary>
/// Abandoned mine (guarded mine that converts to a working resource mine when cleared).
/// Verified byte-for-byte from v29 Fire and Ice.h4c: TypeId = 0 ("abandoned_mine").
/// </summary>
public sealed class H4AbandonedMineObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "mine.Abandoned.Gold";
    public ushort SubTypeId { get; set; } = 0;
    public string SubTypeName { get; set; } = "abandoned_gold_mine";
    public ushort OrientationId { get; set; } = 0; // 0=left, 1=right
    public string Orientation { get; set; } = "left";
}

/// <summary>
/// Weekly resource generator (Water Wheel, Woodcutter's Cottage, Crystal Pool, Imp Pit, Leprechaun Garden).
/// Verified v29 format: TypeId = 102 ("weekly_material_generator"), SubTypeId + SubTypeName, 0, "", 2, Owner, 0.
/// </summary>
public sealed class H4WeeklyGeneratorObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "mine.Weekly.Water Wheel R";
    public ushort SubTypeId { get; set; } = 0;
    public string SubTypeName { get; set; } = "water_wheel";
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
}

/// <summary>
/// Skill-teaching school (Magic University, War College, School of Magic, School of War, Library, Veteran's Guild, Witch's Hut).
/// Verified v29 format: TypeId = 76 ("school"), SubTypeId + SubTypeName, 0, "", 1, 6-byte skill bitmask, 6 zero bytes.
/// </summary>
public sealed class H4SchoolObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "Skill Enhancer.Magic University";
    public ushort SubTypeId { get; set; } = 0;
    public string SubTypeName { get; set; } = "magic_university";
    public byte[] SkillMask { get; set; } = [0x00, 0x00, 0x00, 0xE0, 0xFF, 0x0F];
}

/// <summary>
/// Outdoor Mage Guild / Conservatory (Life, Order, Death, Chaos, Nature — from Gathering Storm / Winds of War).
/// Verified v29 format: TypeId = 18 ("conservatory"), SubTypeId + SubTypeName, 0, "", 1, spell mask, 24 zero bytes.
/// </summary>
public sealed class H4ConservatoryObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "mage_guilds.order";
    public ushort SubTypeId { get; set; } = 1;
    public string SubTypeName { get; set; } = "order";
}

/// <summary>
/// Prison containing a rescueable hero with exact distance-scaled Level (1..20) and random class/portrait.
/// Verified v29 format from Mage Realm.h4c: TypeId = 56 ("prison").
/// </summary>
public sealed class H4PrisonObject : H4MapObject
{
    public override bool IsArmy => false;
    public ushort HeroLevel { get; set; } = 3;
    public byte HeroClass { get; set; } = 0xFF; // 0..10 specific class, 0xFF = Random (verified!)
}

/// <summary>
/// Coastal Lighthouse (+movement at sea). Verified v29 format: TypeId = 38 ("lighthouse"), owner byte.
/// </summary>
public sealed class H4LighthouseObject : H4MapObject
{
    public override bool IsArmy => false;
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
}

/// <summary>
/// Coastal Shipyard for building boats on water/island maps.
/// </summary>
public sealed class H4ShipyardObject : H4MapObject
{
    public override bool IsArmy => false;
    public bool FaceRight { get; set; } = true;
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
}

/// <summary>
/// Pandora's Box pointing to a map-level H4PlacedEvent by name.
/// Verified byte-for-byte from v29 Three Queens.h4c: TypeId = 52 ("pandoras_box").
/// </summary>
public sealed class H4PandorasBoxObject : H4MapObject
{
    public override bool IsArmy => false;
    public string EventName { get; set; } = "";
}

/// <summary>
/// Invisible Placed Event trigger on the adventure map pointing to a map-level H4PlacedEvent by name.
/// Verified byte-for-byte from v29 Dungeon Crawl.h4c: TypeId = 25 ("event_trigger").
/// </summary>
public sealed class H4EventTriggerObject : H4MapObject
{
    public override bool IsArmy => false;
    public string EventName { get; set; } = "";
}

/// <summary>
/// Invisible Demolition Bomb ("Editor.Bomb") placed on top of a decorative object (skeleton, column, rock, mountain)
/// so a script's "detonate" action physically explodes & deletes it in-game!
/// Verified byte-for-byte from v29 Dungeon Crawl.h4c & Beebee and the Three Pigs.h4c: TypeId = 23 ("deletion_marker").
/// </summary>
public sealed class H4BombObject : H4MapObject
{
    public override bool IsArmy => false;
    public string BombName { get; set; } = "";
}

/// <summary>
/// Buried Grail Marker ("miscellaneous.obelisks.markers.Gold") linked to Gold Obelisks.
/// Verified byte-for-byte from winCondition.h4c & Bandits of the Rifen Maze.h4c: TypeId = 48 ("obelisk_marker").
/// </summary>
public sealed class H4ObeliskMarkerObject : H4MapObject
{
    public override bool IsArmy => false;
    public ushort ColorId { get; set; } = 0; // 0 = gold
    public string ColorName { get; set; } = "gold";
}

/// <summary>
/// Border Garrison (Standard or Evil, Left or Right facing) with optional defending creature stacks.
/// Verified byte-for-byte from v29 Barbarians from Below.h4c, Dungeon Crawl.h4c & Gory Days.h4c: TypeId = 32 ("garrison").
/// </summary>
public sealed class H4GarrisonObject : H4MapObject
{
    public override bool IsArmy => false;
    public bool IsEvil { get; set; } = false;
    public bool FaceRight { get; set; } = true;
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
    public List<(ushort CreatureId, ushort Count)> Stacks { get; } = new();
}

public enum H4PortalKind
{
    TwoWayGateway, // Gateway 1..6 (0x21)
    OneWayIn,      // Teleporters.In.{Blue/Red/Purple} (0x5A)
    OneWayOut      // Teleporters.Out.{Blue/Red/Purple} (0x5B)
}

/// <summary>
/// Two-Way Gateway (channels 1..6) or One-Way Teleporter Entrance/Exit.
/// </summary>
public sealed class H4PortalObject : H4MapObject
{
    public override bool IsArmy => false;
    public H4PortalKind Kind { get; set; } = H4PortalKind.TwoWayGateway;
    public int Channel { get; set; } = 1; // 1..6 for Gateway; 2=Blue, 3=Red, 5=Purple for OneWay
}

/// <summary>
/// Navigable ocean Whirlpool (teleports ships between whirlpools on the map).
/// </summary>
public sealed class H4WhirlpoolObject : H4MapObject
{
    public override bool IsArmy => false;
}

/// <summary>
/// Subterranean Gate / Tunnel linking Surface (Z=0, IsUp=false) and Underground (Z=1, IsUp=true) at matching (X, Y).
/// </summary>
public sealed class H4SubterraneanGateObject : H4MapObject
{
    public override bool IsArmy => false;
    public bool IsUp { get; set; } = false; // false = Down (Z=0), true = Up (Z=1)
}

/// <summary>
/// Non-abandoned resource mine (sawmill, ore_pit, gold_mine, crystal_mine, etc.).
/// </summary>
public sealed class H4MineObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "mine.Sawmill R";
    public ushort TypeId { get; set; } = 44; // 0x2C
    public ushort SubTypeId { get; set; } = 1;
    public string SubTypeName { get; set; } = "sawmill";
    public ushort OrientationId { get; set; } = 1;
    public string Orientation { get; set; } = "right";
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
}

/// <summary>
/// Resource pile (gold, wood, ore, crystal, sulfur, mercury, gems, or random).
/// </summary>
public sealed class H4MaterialPileObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "Resources.Gold";
    public ushort TypeId { get; set; } = 41; // 0x29 = material_pile, 62 = random_material_pile
    public string TypeName { get; set; } = "material_pile";
    public ushort SubTypeId { get; set; } = 0;
    public string SubTypeName { get; set; } = "gold_pile";
    public ushort Amount { get; set; } = 0; // 0 = random
}

/// <summary>
/// Neutral or player-owned army stack on the adventure map.
/// </summary>
public sealed class H4ArmyObject : H4MapObject
{
    public override bool IsArmy => true;
    public H4PlayerColor Owner { get; set; } = H4PlayerColor.Neutral;
    public bool HasHero { get; set; } = false;
    public byte HeroClass { get; set; } = 0xFF; // 0..10 specific class, 0xFF = Random (verified!)
    public ushort HeroLevel { get; set; } = 1;
    public string HeroCustomName { get; set; } = "";
    public byte HeroBonusAtk { get; set; } = 0;
    public byte HeroBonusDef { get; set; } = 0;
    public byte HeroBonusSpd { get; set; } = 0;
    public byte HeroBonusSp { get; set; } = 0;
    public byte[]? HeroCustomSkills { get; set; } // 36 bytes: 0xFF = unlearned, 0..4 = Basic..Grandmaster
    public byte[]? HeroSpellMask { get; set; }    // 24 bytes (188 bits)
    public ushort?[]? HeroEquippedArtifacts { get; set; } // 14 equipped slots (verified from Cross Island & Death from Above!)
    public List<(ushort CreatureId, ushort Count)> Stacks { get; } = new();
    public bool CustomPatrol { get; set; } = false;
    public byte PatrolType { get; set; } = 0; // 0 = guard, 1 = wander
    public byte PatrolRadius { get; set; } = 5;
    public byte ShipAlignment { get; set; } = 0xFF;
    public byte AiImportance { get; set; } = 0;
    public bool GiveStartingTroops { get; set; } = false;
}

/// <summary>
/// Simple aligned adventure object (decorations, treasures, artifacts, fountains, learning stones, etc.).
/// </summary>
public sealed class H4AlignedObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "";
    public ushort TypeId { get; set; }
    public string TypeName { get; set; } = "";
    public ushort SubTypeId { get; set; }
    public string SubTypeName { get; set; } = "";
    public ushort SubType2Id { get; set; }
    public string SubType2Name { get; set; } = "";
}

/// <summary>
/// Seer's Hut / Quest Hut (TypeId = 77 / 0x4D, "seers_hut") with custom Encountered & Completion scripts.
/// Verified byte-for-byte against trader.h4c (v29).
/// </summary>
public sealed class H4SeersHutObject : H4MapObject
{
    public override bool IsArmy => false;
    public string DefName { get; set; } = "Seer's hut.Shop";
    public ushort SubTypeId { get; set; } = 19; // 0x13 = shop
    public string SubTypeName { get; set; } = "shop";
    public string CustomName { get; set; } = "Artifact Buyer";
    public string QuestMessage { get; set; } = "";
    public H4ScriptAction EncounteredAction { get; set; } = H4ScriptAction.EmptySeq;
    public H4ScriptCondition QuestCondition { get; set; } = new H4CondFalse();
    public H4ScriptAction CompletionAction { get; set; } = H4ScriptAction.EmptySeq;
}
