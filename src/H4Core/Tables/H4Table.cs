using System.Text;

namespace H4Core.Tables;

/// <summary>
/// Parser for Heroes of Might and Magic IV binary spreadsheet tables (table.*.h4d).
/// Format:
///   uint16 rowCount
///   For each row:
///     uint16 colCount
///     For each col:
///       uint16 strLen + Latin1/Windows-1252 bytes
/// </summary>
public sealed class H4Table
{
    public IReadOnlyList<string[]> Rows { get; }

    private H4Table(List<string[]> rows) => Rows = rows;

    public static H4Table Parse(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var br = new BinaryReader(ms, Encoding.Latin1);

        uint rowCount = br.ReadUInt32();
        var rows = new List<string[]>((int)rowCount);

        for (int r = 0; r < rowCount && ms.Position + 2 <= ms.Length; r++)
        {
            ushort colCount = br.ReadUInt16();
            var cols = new string[colCount];
            for (int c = 0; c < colCount; c++)
            {
                ushort len = br.ReadUInt16();
                byte[] strBytes = br.ReadBytes(len);
                cols[c] = Encoding.Latin1.GetString(strBytes);
            }
            rows.Add(cols);
        }

        return new H4Table(rows);
    }
}
