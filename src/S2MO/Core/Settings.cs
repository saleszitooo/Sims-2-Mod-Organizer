using System.Globalization;
using System.Text;

namespace S2MO.Core;

/// <summary>Arquivo s2mo.ini simples (Chave=Valor, uma por linha).</summary>
public sealed class Settings
{
    private readonly string _path;
    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public Settings(string path)
    {
        _path = path;
        Load();
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path)) return;
            foreach (var raw in File.ReadAllLines(_path, Encoding.UTF8))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == ';' || line[0] == '#' || line[0] == '[') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                _values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
        }
        catch { /* arquivo ilegível: usa padrões */ }
    }

    public void Save()
    {
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var sb = new StringBuilder();
                sb.AppendLine("[S2MO]");
                foreach (var kv in _values.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
                    sb.Append(kv.Key).Append('=').AppendLine(kv.Value);
                var tempPath = _path + ".tmp";
                File.WriteAllText(tempPath, sb.ToString(), new UTF8Encoding(false));
                File.Move(tempPath, _path, true);
            }
            catch { }
        }
    }

    public string GetString(string key, string def = "")
    {
        lock (_lock) return _values.TryGetValue(key, out var v) ? v : def;
    }

    public void SetString(string key, string value)
    {
        lock (_lock) _values[key] = (value ?? "").Replace("\r", "").Replace("\n", "");
    }

    public int GetInt(string key, int def)
    {
        return int.TryParse(GetString(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : def;
    }

    public void SetInt(string key, int value) => SetString(key, value.ToString(CultureInfo.InvariantCulture));

    public bool GetBool(string key, bool def)
    {
        var s = GetString(key, "");
        if (s.Length == 0) return def;
        return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    public void SetBool(string key, bool value) => SetString(key, value ? "1" : "0");

    public double GetDouble(string key, double def)
    {
        return double.TryParse(GetString(key, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;
    }

    public void SetDouble(string key, double value) => SetString(key, value.ToString("R", CultureInfo.InvariantCulture));

    // --- propriedades usadas pelo programa ---
    public string DocumentsFolderPath { get => GetString("DocumentsFolderPath"); set => SetString("DocumentsFolderPath", value); }
    public string GameExecutablePath { get => GetString("GameExecutablePath"); set => SetString("GameExecutablePath", value); }
    public string SimPeExecutablePath { get => GetString("SimPeExecutablePath"); set => SetString("SimPeExecutablePath", value); }
    public string LaunchCommand { get => GetString("LaunchCommand"); set => SetString("LaunchCommand", value); }
    public string WinePrefix { get => GetString("WinePrefix"); set => SetString("WinePrefix", value); }
    public int BuildSizeLimit { get => GetInt("BuildSizeLimit", 200); set => SetInt("BuildSizeLimit", value); }
    public string BuildFolderName
    {
        get { var v = GetString("BuildFolderName"); return string.IsNullOrWhiteSpace(v) ? "ModBuilds" : v; }
        set => SetString("BuildFolderName", value);
    }
    public string AccentColor { get => GetString("AccentColor"); set => SetString("AccentColor", value); }
    /// <summary>"light" (branco, padrão) ou "dark".</summary>
    public string ThemeMode { get => GetString("ThemeMode", "light"); set => SetString("ThemeMode", value); }
    /// <summary>Tema visual da interface: horizon (padrão, claro), aurelis, glass ou liquid.</summary>
    public string UiTheme
    {
        get
        {
            var v = GetString("UiTheme", "");
            if (v.Length > 0) return v;
            return string.Equals(GetString("ThemeMode", "light"), "dark", StringComparison.OrdinalIgnoreCase) ? "aurelis" : "horizon";
        }
        set => SetString("UiTheme", value);
    }
    public string IconSet { get => GetString("IconSet", DefaultIconSet); set => SetString("IconSet", value); }
    public string Profile { get => GetString("Profile", "Default"); set => SetString("Profile", value); }

    public string Language
    {
        get
        {
            var l = GetString("Language", "");
            if (l.Length > 0) return l;
            var env = Environment.GetEnvironmentVariable("LC_ALL") ?? Environment.GetEnvironmentVariable("LANG") ?? "";
            bool pt = env.StartsWith("pt", StringComparison.OrdinalIgnoreCase)
                      || CultureInfo.CurrentUICulture.Name.StartsWith("pt", StringComparison.OrdinalIgnoreCase);
            return pt ? "pt-BR" : "en";
        }
        set => SetString("Language", value);
    }

    /// <summary>Definido na compilação da variante turquesa (arquivo defaults.ini ao lado do executável).</summary>
    public static string DefaultIconSet
    {
        get
        {
            try
            {
                var p = Path.Combine(AppContext.BaseDirectory, "defaults.ini");
                if (File.Exists(p))
                    foreach (var line in File.ReadAllLines(p))
                        if (line.StartsWith("IconSet=", StringComparison.OrdinalIgnoreCase))
                            return line.Substring(8).Trim();
            }
            catch { }
            return "default";
        }
    }
}
