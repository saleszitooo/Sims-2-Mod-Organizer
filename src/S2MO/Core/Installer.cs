using SharpCompress.Archives;

namespace S2MO.Core;

/// <summary>Extrai arquivos compactados e pacotes para uma pasta temporária antes de instalar.</summary>
public static class Installer
{
    public static readonly string[] Extensions = { ".package", ".sims2pack", ".zip", ".rar", ".7z" };

    public static bool IsSupported(string path)
        => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public static string NewTempDir()
    {
        var dir = Path.Combine(Services.Paths.CacheDir, "temp", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>Devolve os arquivos prontos (já extraídos em tempDir) para a lista da tela de instalação.</summary>
    public static List<(string Full, string Rel)> Prepare(IEnumerable<string> sources, string tempDir, IProgress<string>? progress = null)
    {
        var result = new List<(string Full, string Rel)>();
        foreach (var src in sources)
        {
            var ext = Path.GetExtension(src).ToLowerInvariant();
            try
            {
                progress?.Report(Loc.T("inst.extracting", Path.GetFileName(src)));
                if (ext == ".zip" || ext == ".rar" || ext == ".7z")
                    ExtractArchive(src, tempDir, result);
                else if (ext == ".sims2pack")
                {
                    foreach (var f in Sims2Pack.Extract(src, Path.Combine(tempDir, Path.GetFileNameWithoutExtension(src))))
                        result.Add((f, Path.GetFileName(f)));
                }
                else
                {
                    var dest = UniquePath(Path.Combine(tempDir, Path.GetFileName(src)));
                    File.Copy(src, dest);
                    result.Add((dest, Path.GetFileName(dest)));
                }
            }
            catch (Exception ex)
            {
                Services.Log.Write(Loc.T("inst.s3pfail", Path.GetFileName(src), ex.Message));
            }
        }
        return result;
    }

    private static void ExtractArchive(string archivePath, string tempDir, List<(string Full, string Rel)> outFiles)
    {
        var root = Path.Combine(tempDir, Path.GetFileNameWithoutExtension(archivePath));
        var fullRoot = Path.GetFullPath(root);
        using var archive = ArchiveFactory.Open(archivePath);
        foreach (var entry in archive.Entries)
        {
            if (entry.IsDirectory || string.IsNullOrEmpty(entry.Key)) continue;
            var rel = entry.Key.Replace('\\', '/').TrimStart('/');
            if (ModManager.IsSystemJunk("/" + rel)) continue; // __MACOSX, ._*, .DS_Store
            if (rel.Split('/').Any(s => s == "..")) continue; // evita sair da pasta
            var target = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
            if (!target.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using (var inStream = entry.OpenEntryStream())
            using (var outStream = File.Create(target))
                inStream.CopyTo(outStream);
            outFiles.Add((target, rel));
        }
    }

    private static string UniquePath(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!;
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (int i = 2; ; i++)
        {
            var p = Path.Combine(dir, $"{name} ({i}){ext}");
            if (!File.Exists(p)) return p;
        }
    }

    /// <summary>Copia (mescla) a árvore escolhida para Mods/nome, mantendo subpastas relativas à raiz.</summary>
    public static int InstallFiles(IEnumerable<(string Full, string Rel)> files, string modDir)
    {
        int count = 0;
        foreach (var (full, rel) in files)
        {
            var target = Path.Combine(modDir, rel.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(full, target, true);
            count++;
        }
        return count;
    }

    public static void DeleteTemp(string tempDir)
    {
        try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
    }
}
