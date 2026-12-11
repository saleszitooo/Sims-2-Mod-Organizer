namespace S2MO.Core;

/// <summary>Limpeza dos caches do jogo (botão da vassoura). Itens do Sims 2.</summary>
public static class CacheCleaner
{
    public sealed record Item(string Key, string Label);

    public static readonly Item[] Items =
    {
        new("ClearGroupCache", "Cache/CaSimsCache (groups.cache)"),
        new("ClearAccessoryCache", "Cache/accessory.cache"),
        new("ClearCacheFolder", "Cache/*.cache"),
        new("ClearThumbnails", "Thumbnails/*.package"),
        new("ClearDownloadsBin", "Downloads/*.bin"),
        new("ClearLogs", "Logs"),
        new("ClearNeighborhoodThumbs", "Neighborhoods/*/*.cache"),
    };

    /// <summary>Procura um arquivo/pasta sem diferenciar maiúsculas (o jogo roda no Wine, nomes variam).</summary>
    private static string? Find(string parent, string name)
    {
        if (!Directory.Exists(parent)) return null;
        foreach (var e in Directory.EnumerateFileSystemEntries(parent))
            if (string.Equals(Path.GetFileName(e), name, StringComparison.OrdinalIgnoreCase)) return e;
        return null;
    }

    private static void DeleteFile(string? path, List<string> removed)
    {
        if (path != null && File.Exists(path)) { File.Delete(path); removed.Add(path); }
    }

    private static void EmptyDir(string? path, List<string> removed)
    {
        if (path == null || !Directory.Exists(path)) return;
        foreach (var f in Directory.EnumerateFiles(path)) { File.Delete(f); removed.Add(f); }
        foreach (var d in Directory.EnumerateDirectories(path)) { Directory.Delete(d, true); removed.Add(d); }
    }

    private static void DeleteGlob(string? dir, string pattern, List<string> removed)
    {
        if (dir == null || !Directory.Exists(dir)) return;
        var opts = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive };
        foreach (var f in Directory.EnumerateFiles(dir, pattern, opts)) { File.Delete(f); removed.Add(f); }
    }

    /// <summary>Executa a limpeza dos itens marcados nas configurações. Retorna os caminhos removidos.</summary>
    public static List<string> Run(string documents, Settings s)
    {
        var removed = new List<string>();
        void Do(string key, Action a)
        {
            if (!s.GetBool(key, false)) return;
            try { a(); } catch (Exception ex) { Services.Log.Write(key + ": " + ex.Message); }
        }

        Do("ClearGroupCache", () => { DeleteFile(Find(documents, "groups.cache"), removed); DeleteFile(Find(Find(documents, "Cache") ?? "", "groups.cache"), removed); });
        Do("ClearAccessoryCache", () => { DeleteFile(Find(documents, "accessory.cache"), removed); DeleteFile(Find(Find(documents, "Cache") ?? "", "accessory.cache"), removed); });
        Do("ClearCacheFolder", () => DeleteGlob(Find(documents, "Cache"), "*.cache", removed));
        Do("ClearThumbnails", () => DeleteGlob(Find(documents, "Thumbnails"), "*.package", removed));
        Do("ClearDownloadsBin", () => DeleteGlob(Find(documents, "Downloads"), "*.bin", removed));
        Do("ClearLogs", () => EmptyDir(Find(documents, "Logs"), removed));
        Do("ClearNeighborhoodThumbs", () =>
        {
            var nb = Find(documents, "Neighborhoods");
            if (nb == null) return;
            foreach (var d in Directory.EnumerateDirectories(nb)) DeleteGlob(d, "*.cache", removed);
        });
        return removed;
    }
}
