namespace H4Core.Archives;

public sealed record H4REntry(
    string Name,
    string SourceDir,
    uint Offset,
    uint CompressedSize,
    uint UncompressedSize,
    uint Timestamp,
    uint Flags
)
{
    public bool IsCompressed => CompressedSize != UncompressedSize && CompressedSize > 0;
}

/// <summary>
/// Reader for Heroes of Might and Magic IV .h4r resource archives.
/// Format:
///   [0..3]  Magic "H4R\x05"
///   [4..7]  uint32 TOC offset
///   At TOC offset:
///     uint32 file count
///     For each file:
///       uint32 dataOffset
///       uint32 size (stored / compressed size)
///       uint32 uncompressedSize (0 or == size if uncompressed? We'll verify!)
///       uint32 timestamp/flags
///       uint16 nameLen + ASCII name bytes
///       uint16 dirLen + ASCII dir bytes (or single name? We'll verify!)
/// </summary>
public sealed class H4RArchive : IDisposable
{
    private readonly FileStream _stream;
    private readonly List<H4REntry> _entries;
    private readonly Dictionary<string, H4REntry> _byName;

    public string FilePath { get; }
    public IReadOnlyList<H4REntry> Entries => _entries;

    private H4RArchive(string filePath, FileStream stream, List<H4REntry> entries)
    {
        FilePath = filePath;
        _stream = stream;
        _entries = entries;
        _byName = new Dictionary<string, H4REntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in entries)
        {
            _byName[e.Name] = e;
        }
    }

    public static H4RArchive Open(string path)
    {
        var fs = File.OpenRead(path);
        try
        {
            using var br = new BinaryReader(fs, System.Text.Encoding.ASCII, leaveOpen: true);
            var magic = br.ReadBytes(4);
            if (magic.Length != 4 || magic[0] != 'H' || magic[1] != '4' || magic[2] != 'R' || magic[3] != 5)
            {
                throw new InvalidDataException($"Invalid H4R magic in {path}");
            }

            uint tocOffset = br.ReadUInt32();
            fs.Position = tocOffset;

            uint count = br.ReadUInt32();
            var entries = new List<H4REntry>((int)Math.Min(count, 100_000));

            for (uint i = 0; i < count; i++)
            {
                uint offset = br.ReadUInt32();
                uint compressedSize = br.ReadUInt32();
                uint uncompressedSize = br.ReadUInt32();
                uint timestamp = br.ReadUInt32();
                ushort nameLen = br.ReadUInt16();
                string name = System.Text.Encoding.ASCII.GetString(br.ReadBytes(nameLen));
                ushort dirLen = br.ReadUInt16();
                string sourceDir = System.Text.Encoding.ASCII.GetString(br.ReadBytes(dirLen));
                ushort extraLen = br.ReadUInt16();
                if (extraLen > 0)
                {
                    br.ReadBytes(extraLen);
                }
                uint flags = br.ReadUInt32();
                entries.Add(new H4REntry(name, sourceDir, offset, compressedSize, uncompressedSize, timestamp, flags));
            }

            return new H4RArchive(path, fs, entries);
        }
        catch
        {
            fs.Dispose();
            throw;
        }
    }

    public bool TryGetEntry(string name, out H4REntry? entry) => _byName.TryGetValue(name, out entry);

    public byte[] ReadFile(H4REntry entry)
    {
        _stream.Position = entry.Offset;
        byte[] raw = new byte[entry.CompressedSize];
        _stream.ReadExactly(raw);

        // Check if gzip (1F 8B) or zlib (78 xx) or raw
        if (raw.Length >= 2 && raw[0] == 0x1F && raw[1] == 0x8B)
        {
            using var ms = new MemoryStream(raw);
            using var gz = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionMode.Decompress);
            using var output = new MemoryStream((int)entry.UncompressedSize);
            gz.CopyTo(output);
            return output.ToArray();
        }

        if (raw.Length >= 2 && raw[0] == 0x78 && (raw[1] == 0x9C || raw[1] == 0x01 || raw[1] == 0xDA))
        {
            using var ms = new MemoryStream(raw);
            using var zlib = new System.IO.Compression.ZLibStream(ms, System.IO.Compression.CompressionMode.Decompress);
            using var output = new MemoryStream((int)entry.UncompressedSize);
            zlib.CopyTo(output);
            return output.ToArray();
        }

        return raw;
    }

    public void Dispose() => _stream.Dispose();
}
