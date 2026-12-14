using Avalonia;
using S2MO.Core;

namespace S2MO;

internal static class Program
{
    /// <summary>Pasta de dados passada por --data-dir (ou variável S2MO_HOME).</summary>
    public static string? DataDirOverride { get; private set; }

    /// <summary>Pasta de saída do modo --screenshots (imagens de cada tema para conferir a interface).</summary>
    public static string? ScreenshotDir { get; private set; }

    [STAThread]
    public static int Main(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--data-dir" && i + 1 < args.Length)
                DataDirOverride = args[++i];
            else if (args[i].StartsWith("--data-dir="))
                DataDirOverride = args[i].Substring("--data-dir=".Length);
            else if (args[i] == "--screenshots" && i + 1 < args.Length)
                ScreenshotDir = args[++i];
            else if (args[i] == "--version")
            {
                Console.WriteLine(Core.AppInfo.Name + " v" + Core.AppInfo.FullVersion);
                return 0;
            }
        }
        try
        {
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            // Sem janela de console (WinExe) um erro fatal sumiria em silêncio: grava em um arquivo.
            try
            {
                var dir = Core.AppPaths.Resolve(DataDirOverride);
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "s2mo-crash.log"), DateTime.Now.ToString("s") + Environment.NewLine + ex);
            }
            catch { }
            return 1;
        }
    }

    /// <summary>
    /// Em máquinas virtuais (macOS em VM, por exemplo) não há GPU: tenta Metal, depois OpenGL e por fim renderização
    /// por software. Defina S2MO_SOFTWARE_RENDER=1 (ou use --software-render) para forçar o modo por software.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp()
    {
        bool software = Environment.GetEnvironmentVariable("S2MO_SOFTWARE_RENDER") == "1"
                        || Environment.GetCommandLineArgs().Contains("--software-render");
        bool wine = SystemOps.IsWine;
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new AvaloniaNativePlatformOptions
            {
                RenderingMode = software
                    ? new[] { AvaloniaNativeRenderingMode.Software }
                    : new[] { AvaloniaNativeRenderingMode.Metal, AvaloniaNativeRenderingMode.OpenGl, AvaloniaNativeRenderingMode.Software }
            })
            .With(new Win32PlatformOptions
            {
                RenderingMode = software || wine
                    ? new[] { Win32RenderingMode.Software }
                    : new[] { Win32RenderingMode.AngleEgl, Win32RenderingMode.Software },
                CompositionMode = wine
                    ? new[] { Win32CompositionMode.RedirectionSurface }
                    : new[] { Win32CompositionMode.WinUIComposition, Win32CompositionMode.DirectComposition, Win32CompositionMode.RedirectionSurface }
            })
            .LogToTrace();
    }
}
