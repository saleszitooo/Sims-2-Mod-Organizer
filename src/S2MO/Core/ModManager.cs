using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace S2MO.Core;

using Provider = ValueTuple<ModEntry, PackageInfo>;

/// <summary>Lista de mods, perfil atual e cálculo de conflitos.</summary>
public sealed class ModManager
{
    public List<ModEntry> Mods { get; private set; } = new();
    public string Profile { get; private set; } = "Default";

    /// <summary>Recursos que aparecem em mais de um pacote ativo (último da lista vence).</summary>
    public Dictionary<ResKey, List<Provider>> Conflicts { get; private set; } = new();
    /// <summary>Recursos em conflito cujo conteúdo é idêntico em todos os pacotes.</summary>
    public HashSet<ResKey> RedundantKeys { get; private set; } = new();
    public Dictionary<PackageInfo, ConflictFlag> PackageFlags { get; private set; } = new();
    public HashSet<PackageInfo> RedundantPackages { get; private set; } = new();
    public bool DetailedDone { get; private set; }
    public bool Md5Done { get; private set; }

    public static bool IsHiddenModFolder(string name)
        => name.Equals("ModBuilds", StringComparison.OrdinalIgnoreCase) || name.StartsWith(".");

    // ---------------------------------------------------------------- leitura

    /// <summary>Arquivos que o macOS/Windows criam sozinhos (.DS_Store, ._arquivo, __MACOSX, Thumbs.db) e não são mods.</summary>
    public static bool IsSystemJunk(string path)
    {
        var name = Path.GetFileName(path);
        if (name == ".DS_Store" || name == "Thumbs.db" || name == "desktop.ini" || name.StartsWith("._", StringComparison.Ordinal)) return true;
        return path.Replace('\\', '/').Contains("/__MACOSX/", StringComparison.Ordinal);
    }

    /// <summary>Leitura de índices é limitada por I/O: usa mais threads que núcleos (entre 4 e 16).</summary>
    public static int IoThreads => Math.Clamp(Environment.ProcessorCount * 2, 4, 16);

    public record LoadStats(int Mods, int Packages, int FromCache, long Ms);

    /// <summary>Último inventário de arquivos (status de cada arquivo) e o que foi lido do disco.</summary>
    public List<InventoryRow> LastRows { get; private set; } = new();
    public List<InventoryEntry> CurrentFiles { get; private set; } = new();
    private Dictionary<string, string> _corrupt = new();

    private static string ModsRel(string modsDir, string full) => Path.GetRelativePath(modsDir, full).Replace('\\', '/');

    /// <summary>
    /// Abertura rápida: monta a lista de mods só com o cache em disco, sem varrer as pastas.
    /// Retorna null se ainda não há cache. Depois chame Load() para confirmar com o disco.
    /// </summary>
    public LoadStats? LoadFromCache(string profile)
    {
        var sw = Stopwatch.StartNew();
        var snap = Services.Cache.Snapshot();
        if (snap.Count == 0) return null;
        Profile = profile;
        var modsDir = Services.Paths.ModsDir;
        var byName = new Dictionary<string, ModEntry>(StringComparer.Ordinal);

        ModEntry GetMod(string name)
        {
            if (!byName.TryGetValue(name, out var m))
            {
                m = new ModEntry { Name = name, FullPath = Path.Combine(modsDir, name) };
                byName[name] = m;
            }
            return m;
        }

        foreach (var pi in snap)
        {
            var name = FileInventory.ModOf(pi.RelPath);
            if (name.Length == 0 || IsHiddenModFolder(name)) continue;
            pi.FullPath = Path.Combine(modsDir, pi.RelPath.Replace('/', Path.DirectorySeparatorChar));
            pi.FromCache = true;
            GetMod(name).Packages.Add(pi);
        }
        // mods do perfil que não têm pacotes (pasta vazia, só CC de outro tipo)
        foreach (var (name, _) in Profiles.ReadModList(profile))
            if (!byName.ContainsKey(name) && Directory.Exists(Path.Combine(modsDir, name))) GetMod(name);

        foreach (var m in byName.Values)
        {
            m.Packages.Sort((a, b) => string.Compare(a.RelPath, b.RelPath, StringComparison.OrdinalIgnoreCase));
            m.HasProblem = m.Packages.Any(p => p.HasProblem);
        }
        FinishLoad(byName);
        sw.Stop();
        return new LoadStats(Mods.Count, snap.Count, snap.Count, sw.ElapsedMilliseconds);
    }

    public LoadStats Load(string profile, IProgress<string>? progress = null)
    {
        var sw = Stopwatch.StartNew();
        Profile = profile;
        var modsDir = Services.Paths.ModsDir;
        Directory.CreateDirectory(modsDir);

        var dirs = Directory.EnumerateDirectories(modsDir)
            .Where(d => !IsHiddenModFolder(Path.GetFileName(d)!))
            .OrderBy(d => Path.GetFileName(d), StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var opts = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            MatchCasing = MatchCasing.CaseInsensitive,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.System
        };

        // 1) lista todos os arquivos dos mods (inventário) e separa os .package
        var work = new List<(ModEntry Mod, FileInfo Fi, string Rel)>();
        var files = new List<InventoryEntry>();
        var byName = new Dictionary<string, ModEntry>(StringComparer.Ordinal);
        var perDir = new (ModEntry Mod, List<InventoryEntry> Files, List<(FileInfo Fi, string Rel)> Pkgs)[dirs.Count];
        Parallel.For(0, dirs.Count, new ParallelOptions { MaxDegreeOfParallelism = IoThreads }, di =>
        {
            var d = dirs[di];
            var mod = new ModEntry { Name = Path.GetFileName(d)!, FullPath = d };
            var fl = new List<InventoryEntry>();
            var pk = new List<(FileInfo, string)>();
            foreach (var fi in new DirectoryInfo(d).EnumerateFiles("*", opts))
            {
                if (fi.Name == "s2mo-mod.ini" || IsSystemJunk(fi.FullName)) continue;
                try
                {
                    var rel = ModsRel(modsDir, fi.FullName);
                    fl.Add(new InventoryEntry { Rel = rel, Size = fi.Length, MTimeTicks = fi.LastWriteTimeUtc.Ticks });
                    if (fi.Extension.Equals(".package", StringComparison.OrdinalIgnoreCase)) pk.Add((fi, rel));
                }
                catch { /* arquivo sumiu durante a leitura */ }
            }
            perDir[di] = (mod, fl, pk);
        });
        foreach (var (mod, fl, pk) in perDir)
        {
            byName[mod.Name] = mod;
            files.AddRange(fl);
            foreach (var (fi, rel) in pk) work.Add((mod, fi, rel));
        }

        // 2) lê índices (usando cache) em paralelo
        int done = 0, fromCache = 0;
        var results = new PackageInfo[work.Count];
        var po = new ParallelOptions { MaxDegreeOfParallelism = IoThreads };
        Parallel.For(0, work.Count, po, i =>
        {
            var w = work[i];
            var pi = Services.Cache.Get(w.Fi.FullName, w.Rel, w.Fi);
            if (pi.FromCache) Interlocked.Increment(ref fromCache);
            results[i] = pi;
            int n = Interlocked.Increment(ref done);
            if (progress != null && (n % 200 == 0 || n == work.Count))
                progress.Report($"{Loc.T("rt.scan")} {n}/{work.Count}");
        });

        for (int i = 0; i < work.Count; i++)
            if (results[i] != null) work[i].Mod.Packages.Add(results[i]);

        foreach (var m in byName.Values)
        {
            m.Packages.Sort((a, b) => string.Compare(a.RelPath, b.RelPath, StringComparison.OrdinalIgnoreCase));
            m.HasProblem = m.Packages.Any(p => p.HasProblem);
        }

        Services.Cache.Prune(new HashSet<string>(work.Select(w => w.Rel), StringComparer.Ordinal));
        Services.Cache.Save();

        // 3) inventário de segurança
        _corrupt = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var m in byName.Values)
            foreach (var p in m.Packages)
                if (p.Error != null) _corrupt[p.RelPath] = p.Error;
        CurrentFiles = files;
        LastRows = Services.Inventory.Evaluate(files, _corrupt);

        FinishLoad(byName);

        sw.Stop();
        return new LoadStats(Mods.Count, work.Count, fromCache, sw.ElapsedMilliseconds);
    }

    /// <summary>Aceita o estado atual do disco como referência e recalcula o resultado.</summary>
    public void AcceptInventory()
    {
        Services.Inventory.Accept(CurrentFiles);
        LastRows = Services.Inventory.Evaluate(CurrentFiles, _corrupt);
    }

    /// <summary>Ordem e estado dos mods a partir do modlist.txt; mods novos entram desativados.</summary>
    private void FinishLoad(Dictionary<string, ModEntry> byName)
    {
        var ordered = new List<ModEntry>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, enabled) in Profiles.ReadModList(Profile))
        {
            if (byName.TryGetValue(name, out var m) && seen.Add(name))
            {
                m.Enabled = enabled;
                ordered.Add(m);
            }
        }
        foreach (var name in byName.Keys.OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase))
        {
            if (seen.Add(name))
            {
                byName[name].Enabled = false;
                ordered.Add(byName[name]);
            }
        }
        for (int i = 0; i < ordered.Count; i++) ordered[i].Priority = i;
        Mods = ordered;
        Conflicts = new();
        RedundantKeys = new();
        PackageFlags = new();
        RedundantPackages = new();
        DetailedDone = false;
        Md5Done = false;
    }

    public void SaveModList() => Profiles.WriteModList(Profile, Mods);

    public void Renumber()
    {
        for (int i = 0; i < Mods.Count; i++) Mods[i].Priority = i;
    }

    // ---------------------------------------------------------------- conflitos

    private static IEnumerable<Provider> ActiveProviders(IEnumerable<ModEntry> mods)
    {
        foreach (var m in mods)
            foreach (var p in m.Packages)
                if (p.Error == null)
                    yield return (m, p);
    }

    /// <summary>Verificação rápida: compara só os índices de recursos (vem do cache).</summary>
    public (int WithinMod, int BetweenMods) ComputeFastConflicts()
    {
        int totalKeys = 0;
        foreach (var m in Mods) if (m.Enabled) foreach (var pk in m.Packages) totalKeys += pk.Keys.Length;
        var first = new Dictionary<ResKey, Provider>(totalKeys);
        var multi = new Dictionary<ResKey, List<Provider>>();

        foreach (var m in Mods) { m.Flags = ConflictFlag.None; m.Redundant = false; }

        foreach (var prov in ActiveProviders(Mods.Where(x => x.Enabled).OrderBy(x => x.Priority)))
        {
            foreach (var key in prov.Item2.Keys)
            {
                if (!first.TryAdd(key, prov))
                {
                    if (!multi.TryGetValue(key, out var list))
                    {
                        list = new List<Provider> { first[key] };
                        multi[key] = list;
                    }
                    list.Add(prov);
                }
            }
        }

        var pflags = new Dictionary<PackageInfo, ConflictFlag>();
        int within = 0, between = 0;
        foreach (var (key, list) in multi)
        {
            var winner = list[^1];
            for (int i = 0; i < list.Count - 1; i++)
            {
                var loser = list[i];
                if (ReferenceEquals(loser.Item2, winner.Item2)) continue; // chave repetida no mesmo pacote
                pflags[winner.Item2] = (pflags.TryGetValue(winner.Item2, out var a) ? a : 0) | ConflictFlag.Overwrites;
                pflags[loser.Item2] = (pflags.TryGetValue(loser.Item2, out var b) ? b : 0) | ConflictFlag.Overwritten;
                if (ReferenceEquals(loser.Item1, winner.Item1))
                {
                    within++;
                }
                else
                {
                    between++;
                    winner.Item1.Flags |= ConflictFlag.Overwrites;
                    loser.Item1.Flags |= ConflictFlag.Overwritten;
                }
            }
        }

        Conflicts = multi;
        PackageFlags = pflags;
        RedundantKeys = new();
        RedundantPackages = new();
        DetailedDone = false;
        return (within, between);
    }

    /// <summary>
    /// Verificação detalhada: lê o conteúdo dos recursos em conflito e marca como "redundantes"
    /// (ícone cinza) os que são idênticos em todos os pacotes.
    /// </summary>
    public void ComputeDetailedConflicts(CancellationToken ct)
    {
        // 1) lê só os índices dos pacotes em conflito e guarda tamanho de cada recurso
        var pkgs = new HashSet<PackageInfo>();
        foreach (var (_, list) in Conflicts) foreach (var prov in list) pkgs.Add(prov.Item2);
        var entries = new ConcurrentDictionary<(PackageInfo, ResKey), DbpfEntry>();
        var po = new ParallelOptions { MaxDegreeOfParallelism = IoThreads, CancellationToken = ct };
        Parallel.ForEach(pkgs, po, pkg =>
        {
            try
            {
                var idx = Dbpf.ReadIndex(pkg.FullPath);
                foreach (var e in idx.Entries) entries[(pkg, e.Key)] = e;
            }
            catch { /* pacote ilegível: tratado como diferente */ }
        });

        // 2) recursos com tamanho diferente já são diferentes; só os de tamanho igual precisam de hash
        var need = new Dictionary<PackageInfo, List<DbpfEntry>>();
        foreach (var (key, list) in Conflicts)
        {
            bool ok = true;
            uint size0 = 0, mem0 = 0; bool first = true;
            foreach (var prov in list)
            {
                if (!entries.TryGetValue((prov.Item2, key), out var e)) { ok = false; break; }
                if (first) { size0 = e.FileSize; mem0 = e.MemSize; first = false; }
                else if (e.FileSize != size0 || e.MemSize != mem0) { ok = false; break; }
            }
            if (!ok) continue;
            foreach (var prov in list)
            {
                if (!need.TryGetValue(prov.Item2, out var l)) need[prov.Item2] = l = new List<DbpfEntry>();
                l.Add(entries[(prov.Item2, key)]);
            }
        }

        // 3) hash do conteúdo bruto, lendo em ordem de posição para o disco não "pular"
        var hashes = new ConcurrentDictionary<(PackageInfo, ResKey), string>();
        Parallel.ForEach(need, po, kv =>
        {
            try
            {
                using var fs = new FileStream(kv.Key.FullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
                foreach (var e in kv.Value.OrderBy(x => x.Position))
                {
                    var raw = Dbpf.ReadRaw(fs, e);
                    hashes[(kv.Key, e.Key)] = Convert.ToHexString(SHA1.HashData(raw)) + ":" + e.MemSize;
                }
            }
            catch { /* sem hash = diferente */ }
        });

        var redundant = new HashSet<ResKey>();
        foreach (var (key, list) in Conflicts)
        {
            string? h0 = null;
            bool same = true;
            foreach (var prov in list)
            {
                if (!hashes.TryGetValue((prov.Item2, key), out var h)) { same = false; break; }
                if (h0 == null) h0 = h;
                else if (h0 != h) { same = false; break; }
            }
            if (same) redundant.Add(key);
        }
        RedundantKeys = redundant;

        // ícone cinza: todos os conflitos do item são redundantes
        var modNonRedundant = new HashSet<ModEntry>();
        var pkgNonRedundant = new HashSet<PackageInfo>();
        foreach (var (key, list) in Conflicts)
        {
            if (redundant.Contains(key)) continue;
            foreach (var prov in list) { modNonRedundant.Add(prov.Item1); pkgNonRedundant.Add(prov.Item2); }
        }
        foreach (var m in Mods) m.Redundant = m.Flags != ConflictFlag.None && !modNonRedundant.Contains(m);
        var rp = new HashSet<PackageInfo>();
        foreach (var pf in PackageFlags.Keys)
            if (!pkgNonRedundant.Contains(pf)) rp.Add(pf);
        RedundantPackages = rp;
        DetailedDone = true;
    }

    /// <summary>Calcula o MD5 de todos os pacotes de mods ativados. Retorna quantos falharam.</summary>
    public int ComputeMd5(CancellationToken ct, IProgress<string>? progress = null)
    {
        var all = Mods.Where(m => m.Enabled).SelectMany(m => m.Packages).Where(p => p.Error == null).ToList();
        int failed = 0, done = 0;
        var po = new ParallelOptions { MaxDegreeOfParallelism = IoThreads, CancellationToken = ct };
        Parallel.ForEach(all, po, p =>
        {
            if (!Services.Cache.EnsureMd5(p)) Interlocked.Increment(ref failed);
            int n = Interlocked.Increment(ref done);
            if (progress != null && (n % 100 == 0 || n == all.Count)) progress.Report($"MD5 {n}/{all.Count}");
        });
        Services.Cache.Save();
        Md5Done = failed == 0;
        return failed;
    }

    // ---------------------------------------------------------------- estado da compilação

    /// <summary>Hash do que seria mesclado; null se ainda faltar MD5.</summary>
    public string? ComputeBuildState()
    {
        var sb = new StringBuilder();
        var s = Services.Settings;
        sb.Append("v1|").Append(s.BuildSizeLimit).Append('|').Append(s.BuildFolderName).Append('\n');
        foreach (var (m, p) in ActiveProviders(Mods.Where(x => x.Enabled).OrderBy(x => x.Priority)))
        {
            if (p.Md5 == null) return null;
            sb.Append(p.RelPath).Append('|').Append(p.Size).Append('|').Append(Convert.ToHexString(p.Md5)).Append('\n');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }

    public bool NeedsRebuild()
    {
        var cur = ComputeBuildState();
        if (cur == null) return false; // ainda calculando
        try
        {
            var path = Services.Paths.BuildStatePath;
            if (!File.Exists(path)) return Mods.Any(m => m.Enabled && m.Packages.Count > 0);
            return !string.Equals(File.ReadAllText(path).Trim(), cur, StringComparison.Ordinal);
        }
        catch { return true; }
    }

    public void SaveBuildState(string state)
    {
        Directory.CreateDirectory(Services.Paths.CacheDir);
        File.WriteAllText(Services.Paths.BuildStatePath, state);
    }

    // ---------------------------------------------------------------- listas para a tela do mod

    public static string ResourceText(ResKey k)
    {
        var tag = ResourceTypes.Tag(k.Type);
        return (tag.Length > 0 ? tag + " " : "") + k;
    }

    /// <summary>Recursos de outros mods que ESTE mod substitui (losing) e que o substituem (winning).</summary>
    public (List<ConflictRow> Losing, List<ConflictRow> Winning) RowsForMod(ModEntry mod)
    {
        var losing = new List<ConflictRow>();
        var winning = new List<ConflictRow>();
        foreach (var (key, list) in Conflicts)
        {
            var winner = list[^1];
            if (ReferenceEquals(winner.Item1, mod))
            {
                // este mod vence; as perdas são dos outros
                foreach (var l in list)
                    if (!ReferenceEquals(l.Item1, mod))
                        losing.Add(Row(key, winner.Item2, l.Item1, l.Item2));
            }
            else
            {
                foreach (var l in list)
                    if (ReferenceEquals(l.Item1, mod))
                        winning.Add(Row(key, l.Item2, winner.Item1, winner.Item2));
            }
        }
        Sort(losing); Sort(winning);
        return (losing, winning);
    }

    /// <summary>Conflitos entre pacotes do MESMO mod, do ponto de vista de um pacote.</summary>
    public (List<ConflictRow> Losing, List<ConflictRow> Winning) RowsForPackage(ModEntry mod, PackageInfo pkg)
    {
        var losing = new List<ConflictRow>();
        var winning = new List<ConflictRow>();
        foreach (var (key, list) in Conflicts)
        {
            var winner = list[^1];
            bool inList = list.Any(x => ReferenceEquals(x.Item2, pkg));
            if (!inList) continue;
            if (ReferenceEquals(winner.Item2, pkg))
            {
                foreach (var l in list)
                    if (ReferenceEquals(l.Item1, mod) && !ReferenceEquals(l.Item2, pkg))
                        losing.Add(Row(key, pkg, l.Item1, l.Item2));
            }
            else if (ReferenceEquals(winner.Item1, mod))
            {
                winning.Add(Row(key, pkg, winner.Item1, winner.Item2));
            }
        }
        Sort(losing); Sort(winning);
        return (losing, winning);
    }

    private static ConflictRow Row(ResKey key, PackageInfo ownPkg, ModEntry otherMod, PackageInfo otherPkg) => new()
    {
        Tag = ResourceTypes.Tag(key.Type),
        Resource = key.ToString(),
        Package1 = ownPkg.FileName,
        Mod = otherMod.Name,
        Package2 = otherPkg.FileName
    };

    private static void Sort(List<ConflictRow> rows)
        => rows.Sort((a, b) =>
        {
            int c = string.Compare(a.Mod, b.Mod, StringComparison.CurrentCultureIgnoreCase);
            if (c != 0) return c;
            c = string.Compare(a.Package2, b.Package2, StringComparison.CurrentCultureIgnoreCase);
            return c != 0 ? c : string.CompareOrdinal(a.Resource, b.Resource);
        });
}
