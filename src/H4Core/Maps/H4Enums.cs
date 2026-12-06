namespace H4Core.Maps;

public enum H4MapSize : ushort
{
    Small = 76,
    Medium = 152,
    Large = 228,
    ExtraLarge = 304
}

public enum H4PlayerColor : byte
{
    Red = 0,
    Blue = 1,
    Green = 2,
    Orange = 3,
    Purple = 4,
    Teal = 5,
    Neutral = 6
}

[Flags]
public enum H4AlignmentMask : byte
{
    None = 0,
    Life = 0x01,
    Order = 0x02,
    Death = 0x04,
    Chaos = 0x08,
    Nature = 0x10,
    Might = 0x20,
    All = 0x3F
}

public enum H4Difficulty : byte
{
    Novice = 0,
    Intermediate = 1,
    Advanced = 2,
    Expert = 3,
    Champion = 4
}

/// <summary>
/// 2-byte little-endian terrain code as stored in .h4c tiles.
/// Low byte = base terrain family, high byte = subtype.
/// </summary>
public enum H4Terrain : ushort
{
    WaterShallow = 0x0000,
    WaterDeep = 0x0100,
    GrassDry = 0x0001,
    GrassLush = 0x0101,
    RoughRocky = 0x0002,
    RoughSunBaked = 0x0102,
    SwampDeep = 0x0003,
    SwampShallow = 0x0103,
    VolcanicHot = 0x0004,
    VolcanicCool = 0x0104,
    Snow = 0x0005,
    Ice = 0x0105,
    SandBeach = 0x0006,
    SandDesert = 0x0106,
    Dirt = 0x0007,
    DirtMossy = 0x0107,
    SubterraneanDirt = 0x0008,
    SubterraneanRock = 0x0108,
    WaterRiver = 0x0009,
    LavaRiver = 0x000A,
    IceRiver = 0x000B,
    MagicPlains = 0x000C,
    FieldOfLife = 0x000D,
    EnchantedStone = 0x000E,
    CursedGround = 0x000F,
    ScorchedEarth = 0x0010,
    MagicGarden = 0x0011,
    FieldOfGlory = 0x0012
}

public enum H4Road : byte
{
    None = 0,
    Stone = 1,
    Dirt = 2,
    Cobble = 3
}

public enum H4CaveStone : ushort
{
    None = 0x0000,
    CaveNoEdge = 0x0001,
    CaveEdge = 0x0101,
    StoneNoEdge = 0x0002,
    StoneEdge = 0x0102,
    Void = 0x0010
}
