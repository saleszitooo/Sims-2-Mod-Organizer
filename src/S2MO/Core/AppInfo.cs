using System.Reflection;

namespace S2MO.Core;

public static class AppInfo
{
    private static readonly (string Ver, string Channel, string Full) Info = Load();

    public static string Version => Info.Ver;
    public static string Channel => Info.Channel;
    public static string FullVersion => Info.Full;
    public const string Name = "Sims 2 Mod Organizer";
    public const string Author = "Vinícius Sales";

    private static (string Ver, string Channel, string Full) Load()
    {
        var asm = typeof(AppInfo).Assembly;
        var asmVer = asm.GetName().Version;
        string ver = asmVer != null ? $"{asmVer.Major}.{asmVer.Minor}.{Math.Max(0, asmVer.Build)}" : "0.5.0";

        var infoAttr = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        int plus = infoAttr.IndexOf('+');
        if (plus >= 0) infoAttr = infoAttr[..plus];
        infoAttr = infoAttr.Trim();

        if (infoAttr.Length > 0)
        {
            string full = infoAttr.TrimStart('v', 'V');
            string channel = full.StartsWith(ver, StringComparison.OrdinalIgnoreCase)
                ? full[ver.Length..].Trim()
                : "";
            return (ver, channel.Length > 0 ? channel : "Beta - themes Update", full);
        }

        const string defChannel = "Beta - themes Update";
        return (ver, defChannel, ver + " " + defChannel);
    }
}
