using System.Net;
using System.Text;
using System.Xml.Linq;

namespace S2MO.Core;

/// <summary>
/// Extrator de arquivos .sims2pack (formato "Sims2 Packager 1.0", o mesmo do Sims2Pack Clean Installer).
///
/// Layout: 18 bytes "Sims2 Packager 1.0" + UInt32 (início dos dados) + XML (UTF-8) com um item
/// PackagedFile (Name, Length, Type, Crc, Offset, Description) por arquivo + os arquivos um depois do outro.
/// Offset é relativo ao início dos dados.
/// </summary>
public static class Sims2Pack
{
    private const string Magic = "Sims2 Packager 1.0";
    private const string EndTag = "</Sims2Package>";

    public sealed record Entry(string Name, long Length, long Offset, string Type, string Crc);

    public static bool IsSims2Pack(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            var b = new byte[Magic.Length];
            return fs.Read(b, 0, b.Length) == b.Length && Encoding.ASCII.GetString(b) == Magic;
        }
        catch { return false; }
    }

    /// <summary>Lê o cabeçalho e devolve a lista de arquivos e a posição onde os dados começam.</summary>
    public static (List<Entry> Entries, long DataStart) ReadHeader(string packFile)
    {
        using var fs = new FileStream(packFile, FileMode.Open, FileAccess.Read, FileShare.Read);
        var head = new byte[22];
        if (fs.Read(head, 0, 22) < 22 || Encoding.ASCII.GetString(head, 0, Magic.Length) != Magic)
            throw new InvalidDataException("Não é um arquivo Sims2Pack (cabeçalho 'Sims2 Packager 1.0' ausente)");
        uint declaredStart = BitConverter.ToUInt32(head, 18);

        // Lê o XML até o fim da marca final (o tamanho declarado conta caracteres, então não confiamos só nele)
        var xmlBytes = new List<byte>(8192);
        var buf = new byte[8192];
        int endAt = -1;
        var endBytes = Encoding.ASCII.GetBytes(EndTag);
        while (endAt < 0)
        {
            int n = fs.Read(buf, 0, buf.Length);
            if (n <= 0) break;
            int from = Math.Max(0, xmlBytes.Count - endBytes.Length);
            for (int i = 0; i < n; i++) xmlBytes.Add(buf[i]);
            endAt = IndexOf(xmlBytes, endBytes, from);
            if (xmlBytes.Count > 64 * 1024 * 1024) break;
        }
        if (endAt < 0) throw new InvalidDataException("Cabeçalho XML do Sims2Pack incompleto");

        int xmlLen = endAt + endBytes.Length;
        long dataStart = 22 + xmlLen;
        if (declaredStart != dataStart && declaredStart > 22 && declaredStart < dataStart + 4 && declaredStart > dataStart - 4)
            dataStart = declaredStart;

        var xml = Encoding.UTF8.GetString(xmlBytes.GetRange(0, xmlLen).ToArray());
        var doc = XDocument.Parse(xml.TrimStart('﻿'));
        var list = new List<Entry>();
        long running = 0;
        foreach (var pf in doc.Root!.Elements("PackagedFile"))
        {
            var name = WebUtility.HtmlDecode((string?)pf.Element("Name") ?? "");
            if (!long.TryParse((string?)pf.Element("Length"), out var len) || len < 0) continue;
            long off = long.TryParse((string?)pf.Element("Offset"), out var o) ? o : running;
            list.Add(new Entry(name, len, off, (string?)pf.Element("Type") ?? "", (string?)pf.Element("Crc") ?? ""));
            running = off + len;
        }
        return (list, dataStart);
    }

    /// <summary>Extrai todos os arquivos do pacote para destDir e devolve os caminhos criados.</summary>
    public static List<string> Extract(string packFile, string destDir)
    {
        var (entries, dataStart) = ReadHeader(packFile);
        if (entries.Count == 0) throw new InvalidDataException("O Sims2Pack não contém arquivos");
        Directory.CreateDirectory(destDir);
        var result = new List<string>();

        using var src = new FileStream(packFile, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        var buf = new byte[1 << 16];
        int n = 0;
        foreach (var e in entries)
        {
            n++;
            if (dataStart + e.Offset + e.Length > src.Length)
                throw new InvalidDataException($"'{e.Name}' ultrapassa o fim do arquivo (Sims2Pack truncado ou corrompido)");

            var name = Path.GetFileName(e.Name.Replace('\\', '/'));
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            if (string.IsNullOrWhiteSpace(name)) name = $"{Path.GetFileNameWithoutExtension(packFile)}_{n}";
            // Lotes e Sims vêm como "lotSegmentForUpload.sims" etc.; todo conteúdo DBPF vira .package
            src.Position = dataStart + e.Offset;
            var magic = new byte[4];
            bool isDbpf = e.Length >= 4 && src.Read(magic, 0, 4) == 4 && magic[0] == 'D' && magic[1] == 'B' && magic[2] == 'P' && magic[3] == 'F';
            if (Path.GetExtension(name).Length == 0 || (isDbpf && !Path.GetExtension(name).Equals(".package", StringComparison.OrdinalIgnoreCase)))
                name = (Path.GetExtension(name).Length == 0 ? name : Path.GetFileNameWithoutExtension(name)) + ".package";
            var full = Unique(Path.Combine(destDir, name));

            src.Position = dataStart + e.Offset;
            long left = e.Length;
            using var outFs = new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16);
            while (left > 0)
            {
                int r = src.Read(buf, 0, (int)Math.Min(buf.Length, left));
                if (r <= 0) throw new EndOfStreamException();
                outFs.Write(buf, 0, r);
                left -= r;
            }
            result.Add(full);
        }
        return result;
    }

    private static int IndexOf(List<byte> hay, byte[] needle, int from)
    {
        for (int i = from; i <= hay.Count - needle.Length; i++)
        {
            int j = 0;
            while (j < needle.Length && hay[i + j] == needle[j]) j++;
            if (j == needle.Length) return i;
        }
        return -1;
    }

    private static string Unique(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!; var nm = Path.GetFileNameWithoutExtension(path); var ex = Path.GetExtension(path);
        for (int i = 2; ; i++) { var p = Path.Combine(dir, $"{nm} ({i}){ex}"); if (!File.Exists(p)) return p; }
    }
}
