namespace S2MO.Core;

/// <summary>Caminhos da pasta de dados do programa.</summary>
public sealed class AppPaths
{
    public string DataDir { get; }
    public string ModsDir => Path.Combine(DataDir, "Mods");
    public string ProfilesDir => Path.Combine(DataDir, "Profiles");
    public string CacheDir => Path.Combine(DataDir, "cache");
    public string IniPath => Path.Combine(DataDir, "s2mo.ini");
    public string LogPath => Path.Combine(DataDir, "s2mo.log");
    public string PackageCachePath => Path.Combine(CacheDir, "packages.bin");
    public string InventoryPath => Path.Combine(CacheDir, "inventory.bin");
    public string ReportsDir => Path.Combine(DataDir, "reports");
    public string BuildStatePath => Path.Combine(CacheDir, "Merge.bin");

    public AppPaths(string dataDir)
    {
        DataDir = dataDir;
    }

    public static string Resolve(string? overridePath)
    {
        var p = overridePath;
        if (string.IsNullOrWhiteSpace(p)) p = Environment.GetEnvironmentVariable("S2MO_HOME");
        if (string.IsNullOrWhiteSpace(p))
        {
            string baseDir;
            if (OperatingSystem.IsWindows())
                baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            else if (OperatingSystem.IsMacOS())
                baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support");
            else
            {
                baseDir = Environment.GetEnvironmentVariable("XDG_DATA_HOME") ?? "";
                if (string.IsNullOrWhiteSpace(baseDir))
                    baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
            }
            p = Path.Combine(baseDir, "Sims2ModOrganizer");
        }
        return Path.GetFullPath(p);
    }
}

/// <summary>Objetos compartilhados do programa.</summary>
public static class Services
{
    public static AppPaths Paths { get; private set; } = null!;
    public static Settings Settings { get; private set; } = null!;
    public static AppLog Log { get; private set; } = null!;
    public static PackageCache Cache { get; private set; } = null!;
    public static FileInventory Inventory { get; private set; } = null!;

    public static void Init(string? dataDirOverride)
    {
        InitCore(dataDirOverride);
        InitStores();
    }

    /// <summary>Inicialização leve (caminhos, idioma e preferências) antes de exibir a splash screen.</summary>
    public static void InitCore(string? dataDirOverride)
    {
        Paths = new AppPaths(AppPaths.Resolve(dataDirOverride));
        Directory.CreateDirectory(Paths.DataDir);
        Directory.CreateDirectory(Paths.ModsDir);
        Directory.CreateDirectory(Paths.ProfilesDir);
        Directory.CreateDirectory(Paths.CacheDir);
        Settings = new Settings(Paths.IniPath);
        Log = new AppLog(Paths.LogPath);
        Loc.Language = Settings.Language;
    }

    /// <summary>Carrega o cache binário de pacotes e o inventário de segurança em segundo plano.</summary>
    public static void InitStores()
    {
        Cache = new PackageCache(Paths.PackageCachePath);
        Inventory = new FileInventory(Paths.InventoryPath);
    }
}
