using System.Diagnostics;
using System.Text;

namespace S2MO.Core;

public sealed class BuildResult
{
    public int PackagesIn;
    public int PackagesOut;
    public int ResourcesOut;
    public long Ms;
    public List<string> OutputFiles = new();
}

/// <summary>
/// Mescla todos os pacotes dos mods ativados em poucos pacotes grandes (MergeN.package).
/// Para cada recurso repetido vale o pacote do mod de maior prioridade. Os bytes dos recursos são
/// copiados sem descomprimir.
/// </summary>
public static class Merger
{
    private sealed class OutEntry
    {
        public ResKey Key;
        public uint Position;
        public uint Size;
        public uint MemSize;
        public ushort Compressed;
    }

    private sealed class PackageWriter : IDisposable
    {
        private readonly FileStream _fs;
        private readonly List<OutEntry> _entries = new();
        private readonly List<(ResKey Key, uint Size)> _dir = new();
        public string Path { get; }
        public long Length => _fs.Length;
        public int Count => _entries.Count;

        public PackageWriter(string path)
        {
            Path = path;
            _fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
            _fs.Write(new byte[96], 0, 96); // cabeçalho reservado
        }

        public void Add(ResKey key, byte[] raw, DbpfEntry src)
        {
            _entries.Add(new OutEntry
            {
                Key = key,
                Position = (uint)_fs.Position,
                Size = (uint)raw.Length,
                MemSize = src.MemSize,
                Compressed = src.Compressed
            });
            if (src.Compressed != 0) _dir.Add((key, src.MemSize)); // vai para a lista DIR
            _fs.Write(raw, 0, raw.Length);
        }

        private static void WriteKey(BinaryWriter bw, ResKey k)
        {
            bw.Write(k.Type);
            bw.Write(k.Group);
            bw.Write((uint)(k.Instance & 0xFFFFFFFF));
            bw.Write((uint)(k.Instance >> 32));
        }

        public void Finish()
        {
            // DIR: registro de cada recurso comprimido (tipo, grupo, instância, instância alta, tamanho final)
            if (_dir.Count > 0)
            {
                using var dms = new MemoryStream();
                using (var dw = new BinaryWriter(dms, Encoding.ASCII, true))
                {
                    foreach (var (key, size) in _dir)
                    {
                        WriteKey(dw, key);
                        dw.Write(size);
                    }
                }
                var dirBytes = dms.ToArray();
                _entries.Add(new OutEntry
                {
                    Key = new ResKey(Dbpf.DirType, 0xE86B1EEF, 0x286B1F03),
                    Position = (uint)_fs.Position,
                    Size = (uint)dirBytes.Length,
                    MemSize = (uint)dirBytes.Length,
                    Compressed = 0
                });
                _fs.Write(dirBytes, 0, dirBytes.Length);
            }

            long indexPos = _fs.Position;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                foreach (var e in _entries)
                {
                    WriteKey(bw, e.Key);
                    bw.Write(e.Position);
                    bw.Write(e.Size);
                }
                var idx = ms.ToArray();
                _fs.Write(idx, 0, idx.Length);

                var h = new byte[96];
                Encoding.ASCII.GetBytes("DBPF").CopyTo(h, 0);
                BitConverter.GetBytes(1u).CopyTo(h, 4);   // versão maior (DBPF 1.1 = The Sims 2)
                BitConverter.GetBytes(1u).CopyTo(h, 8);   // versão menor
                BitConverter.GetBytes(7u).CopyTo(h, 32);  // versão do índice
                BitConverter.GetBytes((uint)_entries.Count).CopyTo(h, 36);
                BitConverter.GetBytes((uint)indexPos).CopyTo(h, 40);
                BitConverter.GetBytes((uint)idx.Length).CopyTo(h, 44);
                BitConverter.GetBytes(2u).CopyTo(h, 60);  // valor 2 = índice 7.1 (24 bytes por entrada, com instância alta), como o SimPE grava
                _fs.Position = 0;
                _fs.Write(h, 0, 96);
            }
            _fs.Flush();
        }

        public void Dispose() => _fs.Dispose();
    }

    public static BuildResult Build(IReadOnlyList<ModEntry> enabledAscending, string outDir, long limitBytes,
                                    IProgress<string>? progress, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var result = new BuildResult();

        var pkgs = enabledAscending.SelectMany(m => m.Packages).Where(p => p.Error == null).ToList();
        result.PackagesIn = pkgs.Count;

        Directory.CreateDirectory(outDir);
        foreach (var old in Directory.EnumerateFiles(outDir, "Merge*.package"))
        {
            try { File.Delete(old); } catch { }
        }
        if (pkgs.Count == 0) return result;

        // 1) índices completos (posição/tamanho), em paralelo
        var indexes = new DbpfIndex?[pkgs.Count];
        var po = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount), CancellationToken = ct };
        int done = 0;
        Parallel.For(0, pkgs.Count, po, i =>
        {
            try { indexes[i] = Dbpf.ReadIndex(pkgs[i].FullPath); }
            catch { indexes[i] = null; }
            int n = Interlocked.Increment(ref done);
            if (progress != null && n % 200 == 0) progress.Report(Loc.T("rt.merging", $"{n}/{pkgs.Count}"));
        });

        // 2) quem vence cada recurso: o último pacote da lista (maior prioridade)
        var winner = new Dictionary<ResKey, (int Pkg, int Entry)>();
        for (int i = 0; i < pkgs.Count; i++)
        {
            var idx = indexes[i];
            if (idx == null) continue;
            for (int e = 0; e < idx.Entries.Count; e++)
                if (idx.Entries[e].Key.Type != Dbpf.DirType) winner[idx.Entries[e].Key] = (i, e);
        }

        // 3) copia os vencedores pacote a pacote (leitura sequencial)
        var perPkg = new List<int>[pkgs.Count];
        foreach (var kv in winner)
        {
            var list = perPkg[kv.Value.Pkg] ??= new List<int>();
            list.Add(kv.Value.Entry);
        }

        PackageWriter? writer = null;
        int outIndex = 0;
        try
        {
            for (int i = 0; i < pkgs.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var list = perPkg[i];
                var idx = indexes[i];
                if (list == null || idx == null) continue;
                progress?.Report(Loc.T("rt.merging", pkgs[i].FileName));

                list.Sort((a, b) => idx.Entries[a].Position.CompareTo(idx.Entries[b].Position));
                using var src = new FileStream(pkgs[i].FullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.RandomAccess);
                foreach (var ei in list)
                {
                    var entry = idx.Entries[ei];
                    if ((long)entry.Position + entry.FileSize > src.Length) continue; // entrada corrompida
                    var raw = Dbpf.ReadRaw(src, entry);

                    if (writer == null || (writer.Length + raw.Length > limitBytes && writer.Count > 0))
                    {
                        if (writer != null) { writer.Finish(); writer.Dispose(); }
                        outIndex++;
                        var path = System.IO.Path.Combine(outDir, $"Merge{outIndex}.package");
                        writer = new PackageWriter(path);
                        result.OutputFiles.Add(path);
                    }
                    writer.Add(entry.Key, raw, entry);
                    result.ResourcesOut++;
                }
            }
            if (writer != null) { writer.Finish(); writer.Dispose(); writer = null; }
        }
        finally
        {
            writer?.Dispose();
        }

        result.PackagesOut = outIndex;
        result.Ms = sw.ElapsedMilliseconds;
        return result;
    }
}
