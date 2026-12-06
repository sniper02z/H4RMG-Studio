namespace H4Core.Maps;

public readonly record struct H4TerrainOverlay(ushort OtherTerrain, ushort Mask, byte Variant);

public readonly record struct H4RoadOverlay(byte RoadCode, ushort Mask, byte Variant);

public sealed class H4Tile
{
    public H4Terrain Terrain { get; set; } = H4Terrain.GrassDry;
    public H4Road Road { get; set; } = H4Road.None;
    public H4CaveStone CaveStone { get; set; } = H4CaveStone.None;
    public uint UnknownFlags { get; set; } = 0x00080000; // bytes: 00 00 08 00
    public List<H4TerrainOverlay> TerrainOverlays { get; } = new();
    public List<H4RoadOverlay> RoadOverlays { get; } = new();
}

public sealed class H4TerrainLayer
{
    public ushort MapSize { get; }
    public H4Tile[] Tiles { get; }
    public byte[] Elevation { get; }

    public static int GetTileCount(ushort mapSize) => (mapSize + 2) * (mapSize / 2);

    public static int GetElevationByteCount(ushort mapSize) => mapSize switch
    {
        76 => 3117,
        152 => 12009,
        228 => 26677,
        304 => 47121,
        _ => throw new ArgumentOutOfRangeException(nameof(mapSize), $"Unsupported HoMM4 map size: {mapSize}")
    };

    public H4TerrainLayer(ushort mapSize)
    {
        MapSize = mapSize;
        int count = GetTileCount(mapSize);
        Tiles = new H4Tile[count];
        for (int i = 0; i < count; i++)
            Tiles[i] = new H4Tile();
        Elevation = new byte[GetElevationByteCount(mapSize)];
    }

    public H4TerrainLayer(ushort mapSize, H4Tile[] tiles, byte[] elevation)
    {
        MapSize = mapSize;
        Tiles = tiles;
        Elevation = elevation;
    }
}
