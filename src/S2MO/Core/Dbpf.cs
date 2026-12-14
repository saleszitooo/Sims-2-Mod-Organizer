using System.IO.Compression;

namespace S2MO.Core;

public readonly struct ResKey : IEquatable<ResKey>, IComparable<ResKey>
{
    public readonly uint Type;
    public readonly uint Group;
    public readonly ulong Instance;

    public ResKey(uint type, uint group, ulong instance)
    {
        Type = type;
        Group = group;
        Instance = instance;
    }

    public bool Equals(ResKey o) => Type == o.Type && Group == o.Group && Instance == o.Instance;
    public override bool Equals(object? obj) => obj is ResKey k && Equals(k);
    public override int GetHashCode() => HashCode.Combine(Type, Group, Instance);

    public int CompareTo(ResKey o)
    {
        int c = Type.CompareTo(o.Type);
        if (c != 0) return c;
        c = Group.CompareTo(o.Group);
        if (c != 0) return c;
        return Instance.CompareTo(o.Instance);
    }

    public override string ToString() => $"{Type:X8}-{Group:X8}-{Instance:X16}";
}

public sealed class DbpfEntry
{
    public ResKey Key;
    public uint Position;
    public uint FileSize;
    public uint MemSize;
    public ushort Compressed;
}

public sealed class DbpfIndex
{
    public List<DbpfEntry> Entries { get; } = new();
    public List<string> Warnings { get; } = new();
}

/// <summary>Leitor mínimo de pacotes DBPF 2.0 do Sims 2 (só índice e dados brutos).</summary>
public static class Dbpf
{
    private const int HeaderSize = 96;
    public const uint DirType = 0xE86B1EEF;

    public static DbpfIndex ReadIndex(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.RandomAccess);
        return ReadIndex(fs, Path.GetExtension(path).Equals(".sims2pack", StringComparison.OrdinalIgnoreCase));
    }

    public static DbpfIndex ReadIndex(Stream fs, bool lenient = false)
    {
        var result = new DbpfIndex();
        long length = fs.Length;
        if (length < HeaderSize)
            throw new InvalidDataException("File header size is smaller than '96' bytes");

        var h = new byte[HeaderSize];
        fs.Position = 0;
        fs.ReadExactly(h, 0, HeaderSize);

        if (h[0] != 'D' || h[1] != 'B' || h[2] != 'P' || h[3] != 'F')
            throw new InvalidDataException("File magic does not match DBPF");

        uint major = BitConverter.ToUInt32(h, 4);
        uint minor = BitConverter.ToUInt32(h, 8);
        if (major == 1) return ReadIndexV1(fs, h, length, result);
        if (major != 2 || minor != 0)
            throw new InvalidDataException($"Unexpected package version '{major}.{minor}'");

        uint indexMajor = BitConverter.ToUInt32(h, 32);
        uint count = BitConverter.ToUInt32(h, 36);
        uint oldPos = BitConverter.ToUInt32(h, 40);
        uint indexSize = BitConverter.ToUInt32(h, 44);
        uint newPos = BitConverter.ToUInt32(h, 64);

        if (indexMajor != 7 && !lenient)
            throw new InvalidDataException($"A versão de índice '{indexMajor}' do arquivo não corresponde a '7'");

        for (int i = 68; i < HeaderSize; i++)
        {
            if (h[i] != 0)
            {
                result.Warnings.Add("O arquivo contém byte(s) não utilizado(s) diferente(s) de zero");
                break;
            }
        }

        if (count == 0) return result;

        long indexPos = newPos != 0 ? newPos : oldPos;
        if (indexPos == 0)
            throw new InvalidDataException("O arquivo não possui posição de índice");
        if (indexPos >= length)
            throw new InvalidDataException("Index position is past the end of the file");

        long indexLen = indexSize != 0 ? indexSize : length - indexPos;
        if (indexLen > 100 * 1024 * 1024)
            throw new InvalidDataException("Index size exceeds safety limit (100MB)");
        if (indexPos + indexLen > length)
            throw new InvalidDataException("Index extends past the end of the file");

        var buf = new byte[indexLen];
        fs.Position = indexPos;
        fs.ReadExactly(buf, 0, buf.Length);

        int p = 0;
        uint U32()
        {
            if (p + 4 > buf.Length) throw new InvalidDataException("Hit unexpected end of file in the index");
            uint v = BitConverter.ToUInt32(buf, p);
            p += 4;
            return v;
        }
        ushort U16()
        {
            if (p + 2 > buf.Length) throw new InvalidDataException("Hit unexpected end of file in the index");
            ushort v = BitConverter.ToUInt16(buf, p);
            p += 2;
            return v;
        }

        uint flags = U32();
        uint cType = 0, cGroup = 0, cInstHi = 0;
        if ((flags & 1) != 0) cType = U32();
        if ((flags & 2) != 0) cGroup = U32();
        if ((flags & 4) != 0) cInstHi = U32();

        long perEntry = 20 + 4 * (3 - (((flags & 1) != 0 ? 1 : 0) + ((flags & 2) != 0 ? 1 : 0) + ((flags & 4) != 0 ? 1 : 0)));
        if ((long)p + perEntry * count > buf.Length)
            throw new InvalidDataException($"File index length '{buf.Length}' does not match expected value");

        result.Entries.Capacity = (int)count;
        for (uint i = 0; i < count; i++)
        {
            uint type = (flags & 1) != 0 ? cType : U32();
            uint group = (flags & 2) != 0 ? cGroup : U32();
            uint instHi = (flags & 4) != 0 ? cInstHi : U32();
            uint instLo = U32();
            uint pos = U32();
            uint size = U32() & 0x7FFFFFFF;
            uint mem = U32();
            ushort comp = U16();
            U16();
            if ((long)pos + size > length)
                throw new InvalidDataException("A resource extends past the end of the file");
            result.Entries.Add(new DbpfEntry
            {
                Key = new ResKey(type, group, ((ulong)instHi << 32) | instLo),
                Position = pos,
                FileSize = size,
                MemSize = mem,
                Compressed = comp
            });
        }
        return result;
    }

    /// <summary>The Sims 2: DBPF 1.x (índice 7.x) com lista DIR para os recursos comprimidos.</summary>
    private static DbpfIndex ReadIndexV1(Stream fs, byte[] h, long length, DbpfIndex result)
    {
        uint count = BitConverter.ToUInt32(h, 36);
        uint indexPos = BitConverter.ToUInt32(h, 40);
        uint indexSize = BitConverter.ToUInt32(h, 44);
        uint indexMinor = BitConverter.ToUInt32(h, 60);
        if (count == 0) return result;
        if (indexPos == 0) throw new InvalidDataException("O arquivo não possui posição de índice");
        if (indexPos >= length) throw new InvalidDataException("Index position is past the end of the file");
        if (count > 5_000_000) throw new InvalidDataException("Invalid resource count");

        long entrySize;
        if (indexSize > 0 && indexSize % count == 0) entrySize = indexSize / count;
        else entrySize = indexMinor >= 2 ? 24 : 20; // valor 2 em 0x3C = índice 7.1 (longo)
        if (entrySize != 20 && entrySize != 24)
            throw new InvalidDataException($"File index length '{indexSize}' does not match expected value");
        bool longIdx = entrySize == 24;
        long total = entrySize * count;
        if (indexPos + total > length) throw new InvalidDataException("Index extends past the end of the file");

        var buf = new byte[total];
        fs.Position = indexPos;
        fs.ReadExactly(buf, 0, buf.Length);

        result.Entries.Capacity = (int)count;
        int p = 0;
        bool outOfRange = false;
        for (uint i = 0; i < count; i++)
        {
            uint type = BitConverter.ToUInt32(buf, p);
            uint group = BitConverter.ToUInt32(buf, p + 4);
            uint instLo = BitConverter.ToUInt32(buf, p + 8);
            uint instHi = 0;
            int q = p + 12;
            if (longIdx) { instHi = BitConverter.ToUInt32(buf, q); q += 4; }
            uint pos = BitConverter.ToUInt32(buf, q);
            uint size = BitConverter.ToUInt32(buf, q + 4);
            p += (int)entrySize;
            if ((long)pos + size > length) outOfRange = true;
            result.Entries.Add(new DbpfEntry
            {
                Key = new ResKey(type, group, ((ulong)instHi << 32) | instLo),
                Position = pos,
                FileSize = size,
                MemSize = size,
                Compressed = 0
            });
        }
        if (outOfRange) throw new InvalidDataException("A resource extends past the end of the file");

        // DIR: lista dos recursos comprimidos e seus tamanhos descomprimidos
        var dir = result.Entries.FirstOrDefault(e => e.Key.Type == DirType);
        if (dir != null && dir.FileSize >= 16)
        {
            try
            {
                var data = new byte[dir.FileSize];
                fs.Position = dir.Position;
                fs.ReadExactly(data, 0, data.Length);
                int rec = longIdx ? 20 : 16;
                var map = new Dictionary<ResKey, uint>();
                for (int o = 0; o + rec <= data.Length; o += rec)
                {
                    uint t = BitConverter.ToUInt32(data, o);
                    uint g = BitConverter.ToUInt32(data, o + 4);
                    uint lo = BitConverter.ToUInt32(data, o + 8);
                    uint hi = longIdx ? BitConverter.ToUInt32(data, o + 12) : 0;
                    uint sz = BitConverter.ToUInt32(data, o + rec - 4);
                    map[new ResKey(t, g, ((ulong)hi << 32) | lo)] = sz;
                }
                foreach (var e in result.Entries)
                    if (map.TryGetValue(e.Key, out var sz))
                    {
                        e.Compressed = 0xFFFF;
                        e.MemSize = sz;
                    }
            }
            catch { result.Warnings.Add("Could not read the DIR resource"); }
        }
        return result;
    }

    /// <summary>Lê os bytes do recurso exatamente como estão gravados (possivelmente comprimidos).</summary>
    public static byte[] ReadRaw(Stream fs, DbpfEntry e)
    {
        if (e.FileSize > 256 * 1024 * 1024 || e.Position + (long)e.FileSize > fs.Length)
            throw new InvalidDataException("Resource size or offset exceeds file bounds");
        var data = new byte[e.FileSize];
        fs.Position = e.Position;
        fs.ReadExactly(data, 0, data.Length);
        return data;
    }

    /// <summary>Lê e descomprime o recurso (zlib 0x5A42, RefPack 0xFFFF ou sem compressão).</summary>
    public static byte[] ReadData(Stream fs, DbpfEntry e)
    {
        var raw = ReadRaw(fs, e);
        return Decompress(raw, e);
    }

    public static byte[] Decompress(byte[] raw, DbpfEntry e)
    {
        if (e.Compressed == 0) return raw;
        if (e.Compressed == 0x5A42)
        {
            if (e.MemSize > 256 * 1024 * 1024)
                throw new InvalidDataException("Decompressed memory size exceeds safety limit (256MB)");
            using var ms = new MemoryStream(raw);
            using var z = new ZLibStream(ms, CompressionMode.Decompress);
            var outBuf = new byte[e.MemSize];
            int total = 0;
            while (total < outBuf.Length)
            {
                int r = z.Read(outBuf, total, outBuf.Length - total);
                if (r <= 0) break;
                total += r;
            }
            if (total != outBuf.Length) Array.Resize(ref outBuf, total);
            return outBuf;
        }
        if (e.Compressed == 0xFFFF)
        {
            // Sims 2: 4 bytes com o tamanho comprimido antes do cabeçalho 0x10FB
            int start = raw.Length > 6 && raw[5] == 0xFB && (raw[4] & 0x7F) == 0x10 ? 4 : 0;
            return RefPack(raw, (int)e.MemSize, start);
        }
        return raw;
    }

    /// <summary>Descompressão RefPack (QFS).</summary>
    public static byte[] RefPack(byte[] src, int expected, int start = 0)
    {
        int p = start;
        if (p >= src.Length) throw new InvalidDataException("RefPack out of bounds");
        int flags = src[p++];
        if (p >= src.Length) throw new InvalidDataException("RefPack out of bounds");
        p++; // 0xFB
        bool big = (flags & 0x80) != 0;
        if ((flags & 0x01) != 0) p += big ? 4 : 3; // tamanho comprimido
        int size = 0;
        int n = big ? 4 : 3;
        for (int i = 0; i < n; i++)
        {
            if (p >= src.Length) throw new InvalidDataException("RefPack out of bounds");
            size = (size << 8) | src[p++];
        }
        if (size <= 0 || size > 0x10000000) size = expected;
        if (size > 256 * 1024 * 1024) throw new InvalidDataException("RefPack expected size exceeds safety limit");
        var dst = new byte[size];
        int d = 0;
        int ReadByte()
        {
            if (p >= src.Length) throw new InvalidDataException("RefPack unexpected end of stream");
            return src[p++];
        }
        while (p < src.Length && d < size)
        {
            int b0 = ReadByte();
            int plain, copy = 0, off = 0;
            if (b0 < 0x80)
            {
                int b1 = ReadByte();
                plain = b0 & 3;
                copy = ((b0 & 0x1C) >> 2) + 3;
                off = ((b0 & 0x60) << 3) + b1 + 1;
            }
            else if (b0 < 0xC0)
            {
                int b1 = ReadByte(), b2 = ReadByte();
                plain = (b1 >> 6) & 3;
                copy = (b0 & 0x3F) + 4;
                off = ((b1 & 0x3F) << 8) + b2 + 1;
            }
            else if (b0 < 0xE0)
            {
                int b1 = ReadByte(), b2 = ReadByte(), b3 = ReadByte();
                plain = b0 & 3;
                copy = ((b0 & 0x0C) << 6) + b3 + 5;
                off = ((b0 & 0x10) << 12) + (b1 << 8) + b2 + 1;
            }
            else if (b0 < 0xFC)
            {
                plain = ((b0 & 0x1F) << 2) + 4;
            }
            else
            {
                plain = b0 & 3;
            }

            for (int i = 0; i < plain && d < size && p < src.Length; i++) dst[d++] = (byte)ReadByte();
            if (copy > 0)
            {
                int from = d - off;
                if (from < 0) throw new InvalidDataException($"Invalid copy offset 0x{off:X8} at {d}");
                for (int i = 0; i < copy && d < size; i++) dst[d++] = dst[from++];
            }
            if (b0 >= 0xFC) break;
        }
        return dst;
    }
}
