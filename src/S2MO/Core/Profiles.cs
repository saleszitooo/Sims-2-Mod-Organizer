using System.Text;

namespace S2MO.Core;

/// <summary>Perfis: cada perfil é uma pasta em Profiles/ com um modlist.txt.</summary>
public static class Profiles
{
    public static IEnumerable<string> List()
    {
        var dir = Services.Paths.ProfilesDir;
        Directory.CreateDirectory(dir);
        var names = Directory.EnumerateDirectories(dir).Select(d => Path.GetFileName(d)!)
            .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (names.Count == 0)
        {
            Directory.CreateDirectory(Path.Combine(dir, "Default"));
            names.Add("Default");
        }
        return names;
    }

    public static string ModListPath(string profile) => Path.Combine(Services.Paths.ProfilesDir, profile, "modlist.txt");

    public static bool IsValidName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        if (name != name.Trim() || name == "." || name == "..") return false;
        return name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }

    /// <summary>
    /// Lê o modlist.txt: linhas "+Nome" (ativado) ou "-Nome" (desativado), da MAIOR para a MENOR prioridade
    /// (mesmo formato do Mod Organizer 2). Retorna em ordem crescente de prioridade.
    /// </summary>
    public static List<(string Name, bool Enabled)> ReadModList(string profile)
    {
        var res = new List<(string, bool)>();
        try
        {
            var path = ModListPath(profile);
            if (File.Exists(path))
            {
                foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var line = raw.TrimEnd('\r', '\n');
                    if (line.Length < 2 || line[0] == '#') continue;
                    if (line[0] == '+') res.Add((line.Substring(1), true));
                    else if (line[0] == '-') res.Add((line.Substring(1), false));
                }
            }
        }
        catch { }
        res.Reverse();
        return res;
    }

    public static void WriteModList(string profile, IEnumerable<ModEntry> modsAscending)
    {
        var dir = Path.Combine(Services.Paths.ProfilesDir, profile);
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        sb.Append("# Gerado automaticamente pelo Sims 2 Mod Organizer (maior prioridade primeiro)\n");
        foreach (var m in modsAscending.Reverse())
            sb.Append(m.Enabled ? '+' : '-').Append(m.Name).Append('\n');
        var path = ModListPath(profile);
        var tempPath = path + ".tmp";
        File.WriteAllText(tempPath, sb.ToString(), new UTF8Encoding(false));
        File.Move(tempPath, path, true);
    }
}
