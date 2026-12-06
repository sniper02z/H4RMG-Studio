namespace H4Core.Maps;

/// <summary>
/// Coordinate mapping for HoMM4's diamond-shaped adventure map grid.
/// For map size S (76, 152, 228, 304):
///   - y ranges 0..S-1
///   - Row y has width w(y) = (y &lt; S/2) ? 2*(y+1) : 2*(S-y)
///   - Valid x on row y ranges [xMin .. xMin + w(y) - 1], where xMin = (S - w(y)) / 2
///   - Total tiles = (S + 2) * (S / 2)
/// Object coordinates (X, Y) use this exact same (x, y) space.
/// </summary>
public sealed class H4GridGeometry
{
    public int Size { get; }
    public int Half { get; }
    private readonly int[] _rowStartOffset;
    private readonly int[] _rowXMin;
    private readonly int[] _rowWidth;

    public int TotalTiles { get; }

    public H4GridGeometry(int mapSize)
    {
        Size = mapSize;
        Half = mapSize / 2;
        _rowStartOffset = new int[mapSize];
        _rowXMin = new int[mapSize];
        _rowWidth = new int[mapSize];

        int offset = 0;
        for (int y = 0; y < mapSize; y++)
        {
            int w = y < Half ? 2 * (y + 1) : 2 * (mapSize - y);
            _rowStartOffset[y] = offset;
            _rowWidth[y] = w;
            _rowXMin[y] = (mapSize - w) / 2;
            offset += w;
        }
        TotalTiles = offset;
    }

    public bool IsInside(int x, int y)
    {
        if (y < 0 || y >= Size) return false;
        int xMin = _rowXMin[y];
        return x >= xMin && x < xMin + _rowWidth[y];
    }

    public bool IsInsideWithMargin(int x, int y, int margin)
    {
        if (y < margin || y >= Size - margin) return false;
        int xMin = _rowXMin[y] + margin;
        int xMax = _rowXMin[y] + _rowWidth[y] - 1 - margin;
        return x >= xMin && x <= xMax;
    }

    public (int XMin, int XMax) GetRowBounds(int y)
    {
        int xMin = _rowXMin[y];
        return (xMin, xMin + _rowWidth[y] - 1);
    }

    public int ToTileIndex(int x, int y)
    {
        if (!IsInside(x, y))
            throw new ArgumentOutOfRangeException($"({x}, {y}) is outside the {Size}x{Size} diamond.");
        return _rowStartOffset[y] + (x - _rowXMin[y]);
    }

    public H4Tile GetTile(H4TerrainLayer layer, int x, int y) => layer.Tiles[ToTileIndex(x, y)];

    public IEnumerable<(int X, int Y)> EnumerateAllCells()
    {
        for (int y = 0; y < Size; y++)
        {
            int xMin = _rowXMin[y];
            int xMax = xMin + _rowWidth[y];
            for (int x = xMin; x < xMax; x++)
                yield return (x, y);
        }
    }

    public static readonly (int Dx, int Dy)[] Dirs4 = [(1, 0), (-1, 0), (0, 1), (0, -1)];
    public static readonly (int Dx, int Dy)[] Dirs8 = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)];
}
