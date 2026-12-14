using System.Security.Cryptography;
using System.Text;

namespace S2MO.Core;

/// <summary>Dados de um arquivo .package lidos do disco (ou do cache).</summary>
public sealed class PackageInfo
{
    public string FullPath = "";
    /// <summary>Caminho relativo à pasta Mods, com '/' (ex.: "Cas-Hair/cabelo.package").</summary>
    public string RelPath = "";
    public long Size;
    public long MTimeTicks;
    public ResKey[] Keys = Array.Empty<ResKey>();
    public byte[]? Md5;
    public string[] Warnings = Array.Empty<string>();
    public string? Error;
    public bool FromCache;

    public string FileName => Path.GetFileName(FullPath);
    public bool HasProblem => Error != null || Warnings.Length > 0;
}

/// <summary>
/// Cache binário em disco: guarda o índice de recursos e o MD5 de cada pacote, identificado por
/// caminho + tamanho + data de modificação. Assim o S2MO só relê pacotes novos ou alterados.
/// </summary>
public sealed class PackageCache
{
    private const uint Magic = 0x434D3353; // "S3MC"
    private const int Version = 2;

    private readonly string _path;
    private readonly Dictionary<string, PackageInfo> _items = new(StringComparer.Ordinal);
    private readonly object _lock = new();
    private bool _dirty;

    public PackageCache(string path)
    {
        _path = path;
        Load();
    }

    public int Count { get { lock (_lock) return _items.Count; } }

    /// <summary>Cópia de todos os pacotes conhecidos (usada para abrir rápido sem ler o disco).</summary>
    public List<PackageInfo> Snapshot()
    {
        lock (_lock) return _items.Values.ToList();
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path)) return;
            // lê o arquivo inteiro de uma vez e interpreta na memória (bem mais rápido que ler campo a campo)
            var data = File.ReadAllBytes(_path);
            using var ms = new MemoryStream(data, false);
            using var br = new BinaryReader(ms, Encoding.UTF8);
            if (br.ReadUInt32() != Magic || br.ReadInt32() != Version) return;
            int n = br.ReadInt32();
            _items.EnsureCapacity(n);
            for (int i = 0; i < n; i++)
            {
                var pi = new PackageInfo
                {
                    RelPath = br.ReadString(),
                    Size = br.ReadInt64(),
                    MTimeTicks = br.ReadInt64()
                };
                if (br.ReadBoolean()) pi.Md5 = br.ReadBytes(16);
                int kc = br.ReadInt32();
                var keys = new ResKey[kc];
                if (kc > 0)
                {
                    int pos = (int)ms.Position;
                    if ((long)kc * 16 > data.Length - pos) throw new InvalidDataException();
                    for (int k = 0; k < kc; k++, pos += 16)
                        keys[k] = new ResKey(BitConverter.ToUInt32(data, pos), BitConverter.ToUInt32(data, pos + 4), BitConverter.ToUInt64(data, pos + 8));
                    ms.Position = pos;
                }
                pi.Keys = keys;
                int wc = br.ReadInt32();
                var w = wc == 0 ? Array.Empty<string>() : new string[wc];
                for (int k = 0; k < wc; k++) w[k] = br.ReadString();
                pi.Warnings = w;
                var err = br.ReadString();
                pi.Error = err.Length == 0 ? null : err;
                _items[pi.RelPath] = pi;
            }
        }
        catch
        {
            _items.Clear(); // cache corrompido: reconstrói
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            if (!_dirty) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var tmp = _path + ".tmp";
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
                using (var bw = new BinaryWriter(fs, Encoding.UTF8))
                {
                    bw.Write(Magic);
                    bw.Write(Version);
                    bw.Write(_items.Count);
                    foreach (var pi in _items.Values)
                    {
                        bw.Write(pi.RelPath);
                        bw.Write(pi.Size);
                        bw.Write(pi.MTimeTicks);
                        bw.Write(pi.Md5 != null);
                        if (pi.Md5 != null) bw.Write(pi.Md5);
                        bw.Write(pi.Keys.Length);
                        if (pi.Keys.Length > 0)
                        {
                            var kb = new byte[pi.Keys.Length * 16];
                            int o = 0;
                            foreach (var k in pi.Keys)
                            {
                                BitConverter.TryWriteBytes(kb.AsSpan(o), k.Type);
                                BitConverter.TryWriteBytes(kb.AsSpan(o + 4), k.Group);
                                BitConverter.TryWriteBytes(kb.AsSpan(o + 8), k.Instance);
                                o += 16;
                            }
                            bw.Write(kb);
                        }
                        bw.Write(pi.Warnings.Length);
                        foreach (var w in pi.Warnings) bw.Write(w);
                        bw.Write(pi.Error ?? "");
                    }
                }
                File.Move(tmp, _path, true);
                _dirty = false;
            }
            catch { }
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _items.Clear();
            _dirty = false;
            try { if (File.Exists(_path)) File.Delete(_path); } catch { }
        }
    }

    /// <summary>Remove do cache o que não existe mais (relPaths = todos os pacotes atuais).</summary>
    public void Prune(HashSet<string> currentRelPaths)
    {
        lock (_lock)
        {
            var dead = _items.Keys.Where(k => !currentRelPaths.Contains(k)).ToList();
            foreach (var k in dead) _items.Remove(k);
            if (dead.Count > 0) _dirty = true;
        }
    }

    /// <summary>Obtém o pacote do cache, ou lê o índice do disco se for novo/alterado.</summary>
    public PackageInfo Get(string fullPath, string relPath, FileInfo fi)
    {
        long mtime = fi.LastWriteTimeUtc.Ticks;
        lock (_lock)
        {
            if (_items.TryGetValue(relPath, out var cached) && cached.Size == fi.Length && cached.MTimeTicks == mtime)
            {
                cached.FullPath = fullPath;
                cached.FromCache = true;
                return cached;
            }
        }

        var pi = new PackageInfo { FullPath = fullPath, RelPath = relPath, Size = fi.Length, MTimeTicks = mtime };
        try
        {
            var idx = Dbpf.ReadIndex(fullPath);
            pi.Keys = idx.Entries.Where(e => e.Key.Type != Dbpf.DirType).Select(e => e.Key).ToArray();
            pi.Warnings = idx.Warnings.ToArray();
        }
        catch (Exception ex)
        {
            pi.Error = ex.Message;
        }

        lock (_lock)
        {
            _items[relPath] = pi;
            _dirty = true;
        }
        return pi;
    }

    /// <summary>
    /// Impressão digital rápida do pacote (16 bytes): tamanho + data + MD5 dos primeiros e últimos 64 KB
    /// (onde ficam o cabeçalho e o índice). Lê ~128 KB por arquivo em vez do arquivo inteiro.
    /// O campo continua chamado Md5 por compatibilidade com o cache. Retorna false em caso de erro.
    /// </summary>
    public bool EnsureMd5(PackageInfo pi)
    {
        if (pi.Md5 != null) return true;
        try
        {
            using var fs = new FileStream(pi.FullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.RandomAccess);
            long len = fs.Length;
            const int chunk = 64 * 1024;
            using var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
            md5.AppendData(BitConverter.GetBytes(len));
            md5.AppendData(BitConverter.GetBytes(pi.MTimeTicks));
            var buf = new byte[chunk];
            int n = fs.Read(buf, 0, (int)Math.Min(chunk, len));
            md5.AppendData(buf, 0, n);
            if (len > chunk)
            {
                fs.Position = Math.Max(chunk, len - chunk);
                n = fs.Read(buf, 0, (int)Math.Min(chunk, len - fs.Position));
                md5.AppendData(buf, 0, n);
            }
            pi.Md5 = md5.GetHashAndReset();
            lock (_lock) _dirty = true;
            return true;
        }
        catch
        {
            return false;
        }
    }
}
