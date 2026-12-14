using System.Diagnostics;
using System.Runtime.InteropServices;

namespace S2MO.Core;

/// <summary>Abrir pastas, rodar o jogo e o SimPE. No Windows executa direto; no Linux usa xdg-open e Wine.</summary>
public static class SystemOps
{
    private static bool Win => OperatingSystem.IsWindows();
    private static bool Mac => OperatingSystem.IsMacOS();
    public static bool IsWine { get; } = Win
        && NativeLibrary.TryLoad("ntdll.dll", out var h)
        && NativeLibrary.TryGetExport(h, "wine_get_version", out _);

    private static void Shell(string target)
    {
        ProcessStartInfo psi;
        if (Win) psi = new ProcessStartInfo(target) { UseShellExecute = true };
        else { psi = new ProcessStartInfo(Mac ? "open" : "xdg-open") { UseShellExecute = false }; psi.ArgumentList.Add(target); }
        Process.Start(psi);
    }

    public static void OpenFolder(string path)
    {
        try
        {
            if (File.Exists(path)) path = Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(path);
            Shell(path);
        }
        catch (Exception ex)
        {
            Services.Log.Write(Loc.T("rt.openfail", path, ex.Message));
        }
    }

    public static void OpenUrl(string url)
    {
        try
        {
            Shell(url);
        }
        catch (Exception ex)
        {
            Services.Log.Write(Loc.T("rt.openfail", url, ex.Message));
        }
    }

    /// <summary>
    /// Procura a pasta de documentos do Sims 2: The Sims 2 Legacy Collection (2025), Ultimate Collection ou a edição antiga,
    /// em Documents/EA Games ou Documents/Electronic Arts, no Windows, Mac, Steam/Proton, Wine e Lutris.
    /// </summary>
    public static string GuessDocumentsFolder()
    {
        var bases = new List<string>();
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (Win)
        {
            bases.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            bases.Add(Path.Combine(home, "OneDrive", "Documents"));
        }
        else if (Mac)
        {
            // The Sims 2 para Mac e prefixos do CrossOver/Wine costumam usar a pasta Documentos normal
            bases.Add(Path.Combine(home, "Documents"));
            bases.Add(Path.Combine(home, "Library/Application Support/CrossOver/Bottles/Sims2/drive_c/users/crossover/Documents"));
            bases.Add(Path.Combine(home, "Library/Application Support/CrossOver/Bottles/The Sims 2/drive_c/users/crossover/Documents"));
        }
        else
        {
            const string pfx = "pfx/drive_c/users/steamuser/Documents";
            foreach (var id in new[] { "3314070" }) // Steam: The Sims 2 Legacy Collection
            {
                bases.Add(Path.Combine(home, ".steam/steam/steamapps/compatdata", id, pfx));
                bases.Add(Path.Combine(home, ".local/share/Steam/steamapps/compatdata", id, pfx));
                bases.Add(Path.Combine(home, ".var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/compatdata", id, pfx));
            }
            bases.Add(Path.Combine(home, ".wine/drive_c/users", Environment.UserName, "Documents"));
            bases.Add(Path.Combine(home, "Games/the-sims-2/drive_c/users", Environment.UserName, "Documents"));
        }
        string? firstExisting = null;
        foreach (var b in bases)
            foreach (var name in new[] { "The Sims 2 Legacy", "The Sims 2 Ultimate Collection", "The Sims 2" })
                foreach (var root in new[] { "EA Games", "Electronic Arts" })
                {
                    var p = Path.Combine(b, root, name);
                    if (!Directory.Exists(p)) continue;
                    firstExisting ??= p;
                    // prefere a pasta que já tem Downloads ou Neighborhoods (a que o jogo realmente usa)
                    if (Directory.Exists(Path.Combine(p, "Downloads")) || Directory.Exists(Path.Combine(p, "Neighborhoods"))) return p;
                }
        if (firstExisting != null) return firstExisting;
        return "";
    }

    private static void ApplyWinePrefix(ProcessStartInfo psi)
    {
        if (Win) return;
        var prefix = Services.Settings.WinePrefix;
        if (!string.IsNullOrWhiteSpace(prefix)) psi.Environment["WINEPREFIX"] = prefix;
    }

    /// <summary>Inicia o jogo: usa o comando personalizado, ou o Wine com o executável configurado.</summary>
    public static void StartGame()
    {
        var s = Services.Settings;
        ProcessStartInfo psi;
        if (!string.IsNullOrWhiteSpace(s.LaunchCommand))
        {
            psi = Win ? new ProcessStartInfo("cmd.exe") { UseShellExecute = false } : new ProcessStartInfo("/bin/sh") { UseShellExecute = false };
            psi.ArgumentList.Add(Win ? "/c" : "-c");
            psi.ArgumentList.Add(s.LaunchCommand);
        }
        else
        {
            var exe = s.GameExecutablePath;
            if (Mac && exe.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
            {
                psi = new ProcessStartInfo("open") { UseShellExecute = false };
                psi.ArgumentList.Add("-a");
                psi.ArgumentList.Add(exe);
            }
            else if (Win) psi = new ProcessStartInfo(exe) { UseShellExecute = false };
            else { psi = new ProcessStartInfo("wine") { UseShellExecute = false }; psi.ArgumentList.Add(exe); }
            var dir = Path.GetDirectoryName(exe);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) psi.WorkingDirectory = dir;
        }
        ApplyWinePrefix(psi);
        Process.Start(psi);
    }

    /// <summary>Abre o SimPE (programa do Windows) pelo Wine com o pacote indicado.</summary>
    public static void OpenInSimPe(string packagePath)
    {
        var exe = Services.Settings.SimPeExecutablePath;
        ProcessStartInfo psi;
        if (Win) { psi = new ProcessStartInfo(exe) { UseShellExecute = false }; psi.ArgumentList.Add(packagePath); }
        else
        {
            psi = new ProcessStartInfo("wine") { UseShellExecute = false };
            psi.ArgumentList.Add(exe);
            psi.ArgumentList.Add(ToWindowsPath(packagePath));
        }
        var dir = Path.GetDirectoryName(exe);
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) psi.WorkingDirectory = dir;
        ApplyWinePrefix(psi);
        Process.Start(psi);
    }

    /// <summary>Wine entende "Z:\caminho\no\linux" para qualquer caminho do sistema.</summary>
    private static string ToWindowsPath(string unixPath) => "Z:" + unixPath.Replace('/', '\\');
}
