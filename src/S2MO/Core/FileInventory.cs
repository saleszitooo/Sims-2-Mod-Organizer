using System.Text;

namespace S2MO.Core;

public enum FileStatus { Ok, New, Changed, Missing, Corrupt }

public sealed class InventoryEntry
{
    public string Rel = "";
    public long Size;
    public long MTimeTicks;
}

public sealed class InventoryRow
{
    public FileStatus Status;
    public string Rel = "";
    public string Mod = "";
    public long Size;
    public long MTimeTicks;
    public string Detail = "";

    public string FileName => Path.GetFileName(Rel);
}

/// <summary>
/// Inventário de segurança: guarda só os NOMES (caminho relativo), tamanho e data de cada arquivo dos mods
/// (.package, .sims2pack, etc.), nunca o conteúdo. Serve de referência para perceber quando algum arquivo
/// sumiu, foi alterado ou ficou corrompido. Arquivos novos entram sozinhos; sumiços e alterações continuam
/// aparecendo até você aceitar o estado atual.
/// </summary>
public sealed class FileInventory
{
    private const uint Magic = 0x494D3353; // "S3MI"
    private const int Version = 1;

    private readonly string _path;
    private readonly object _lock = new();
    private Dictionary<string, InventoryEntry> _baseline = new(StringComparer.Ordinal);

    public bool HasBaseline { get; private set; }
    public DateTime BaselineDate { get; private set; }

    public FileInventory(string path)
    {
        _path = path;
        Load();
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path)) return;
            using var fs = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
            using var br = new BinaryReader(fs, Encoding.UTF8);
            if (br.ReadUInt32() != Magic || br.ReadInt32() != Version) return;
            BaselineDate = new DateTime(br.ReadInt64(), DateTimeKind.Utc);
            int n = br.ReadInt32();
            var d = new Dictionary<string, InventoryEntry>(n, StringComparer.Ordinal);
            for (int i = 0; i < n; i++)
            {
                var e = new InventoryEntry { Rel = br.ReadString(), Size = br.ReadInt64(), MTimeTicks = br.ReadInt64() };
                d[e.Rel] = e;
            }
            _baseline = d;
            HasBaseline = true;
        }
        catch
        {
            _baseline = new(StringComparer.Ordinal);
            HasBaseline = false;
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = _path + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            using (var bw = new BinaryWriter(fs, Encoding.UTF8))
            {
                bw.Write(Magic);
                bw.Write(Version);
                bw.Write(BaselineDate.Ticks);
                bw.Write(_baseline.Count);
                foreach (var e in _baseline.Values)
                {
                    bw.Write(e.Rel);
                    bw.Write(e.Size);
                    bw.Write(e.MTimeTicks);
                }
            }
            File.Move(tmp, _path, true);
        }
        catch { }
    }

    public static string ModOf(string rel)
    {
        int i = rel.IndexOf('/');
        return i < 0 ? "" : rel.Substring(0, i);
    }

    /// <summary>Compara o disco (current) com o inventário. corrupt: caminho relativo -> motivo.</summary>
    public List<InventoryRow> Evaluate(List<InventoryEntry> current, Dictionary<string, string> corrupt)
    {
        lock (_lock)
        {
            var rows = new List<InventoryRow>(current.Count);
            if (!HasBaseline)
            {
                SetBaseline(current);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            bool addedNew = false;
            foreach (var c in current)
            {
                seen.Add(c.Rel);
                var row = new InventoryRow { Rel = c.Rel, Mod = ModOf(c.Rel), Size = c.Size, MTimeTicks = c.MTimeTicks };
                if (corrupt.TryGetValue(c.Rel, out var why))
                {
                    row.Status = FileStatus.Corrupt;
                    row.Detail = why;
                }
                else if (_baseline.TryGetValue(c.Rel, out var b))
                {
                    row.Status = b.Size != c.Size || b.MTimeTicks != c.MTimeTicks ? FileStatus.Changed : FileStatus.Ok;
                    if (row.Status == FileStatus.Changed)
                        row.Detail = $"{b.Size} -> {c.Size} bytes";
                }
                else
                {
                    row.Status = FileStatus.New;
                    _baseline[c.Rel] = c; // arquivos novos entram sozinhos
                    addedNew = true;
                }
                rows.Add(row);
            }

            foreach (var b in _baseline.Values)
                if (!seen.Contains(b.Rel))
                    rows.Add(new InventoryRow { Status = FileStatus.Missing, Rel = b.Rel, Mod = ModOf(b.Rel), Size = b.Size, MTimeTicks = b.MTimeTicks });

            if (addedNew) Save();
            return rows;
        }
    }

    private void SetBaseline(List<InventoryEntry> current)
    {
        _baseline = new Dictionary<string, InventoryEntry>(current.Count, StringComparer.Ordinal);
        foreach (var c in current) _baseline[c.Rel] = c;
        BaselineDate = DateTime.UtcNow;
        HasBaseline = true;
        Save();
    }

    /// <summary>Aceita o estado atual do disco como o novo inventário de referência.</summary>
    public void Accept(List<InventoryEntry> current)
    {
        lock (_lock) SetBaseline(current);
    }

    public static string Report(IEnumerable<InventoryRow> rows, DateTime baselineDate)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Sims 2 Mod Organizer - " + Loc.T("sec.tab"));
        sb.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  (" + Loc.T("sec.baseline", baselineDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm")) + ")");
        sb.AppendLine();
        foreach (var g in rows.GroupBy(r => r.Status).OrderBy(g => g.Key))
        {
            sb.AppendLine($"== {StatusText(g.Key)} ({g.Count()}) ==");
            foreach (var r in g.OrderBy(x => x.Rel, StringComparer.OrdinalIgnoreCase))
                sb.AppendLine($"{r.Rel}\t{r.Size} bytes\t{(r.Detail.Length > 0 ? r.Detail : "")}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static string StatusText(FileStatus s) => s switch
    {
        FileStatus.Ok => Loc.T("sec.ok"),
        FileStatus.New => Loc.T("sec.new"),
        FileStatus.Changed => Loc.T("sec.changed"),
        FileStatus.Missing => Loc.T("sec.missing"),
        FileStatus.Corrupt => Loc.T("sec.corrupt"),
        _ => ""
    };
}
