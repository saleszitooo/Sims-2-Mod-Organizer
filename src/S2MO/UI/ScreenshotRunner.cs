using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using S2MO.Core;

namespace S2MO.UI;

/// <summary>
/// Modo <c>s2mo --screenshots PASTA</c>: abre a janela principal em cada tema com dados de exemplo
/// e grava um PNG de cada um (horizon.png, aurelis.png, glass.png, liquid.png) para conferir a interface.
/// </summary>
internal static class ScreenshotRunner
{
    public static async Task RunAsync(IClassicDesktopStyleApplicationLifetime desktop, string dir)
    {
        desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var errors = new List<string>();
        try
        {
            Directory.CreateDirectory(dir);
            if (Environment.GetEnvironmentVariable("S2MO_SPLASH_PREVIEW") == "1")
            {
                await RunSplashPreviewAsync(dir);
                return;
            }
            Services.Settings.SetString("Configured", "1");
            foreach (var theme in AppTheme.ThemeIds)
            {
                try
                {
                    AppTheme.Apply(theme, "");
                    var w = new MainWindow { DemoMode = true, Width = 1280, Height = 800 };
                    w.Show();
                    await Task.Delay(1500);
                    var size = new PixelSize(Math.Max(1, (int)w.Bounds.Width), Math.Max(1, (int)w.Bounds.Height));
                    using (var bmp = new RenderTargetBitmap(size, new Vector(96, 96)))
                    {
                        bmp.Render(w);
                        bmp.Save(Path.Combine(dir, theme + ".png"));
                    }
                    w.Close();
                }
                catch (Exception ex)
                {
                    errors.Add(theme + ": " + ex);
                }
            }
        }
        catch (Exception ex)
        {
            errors.Add(ex.ToString());
        }
        finally
        {
            if (errors.Count > 0)
            {
                try { File.WriteAllText(Path.Combine(dir, "screenshots-error.txt"), string.Join(Environment.NewLine + Environment.NewLine, errors)); } catch { }
            }
            desktop.Shutdown();
        }
    }

    private static async Task RunSplashPreviewAsync(string dir)
    {
        var sw = new SplashWindow(Task.CompletedTask, () => { });
        sw.SetPreviewTime(0.0);
        sw.Show();
        await Task.Delay(150);
        foreach (var (name, t) in new[] { ("01-entry", 0.25), ("02-slide-early", 0.80), ("03-slide-mid", 1.00), ("04-hold", 1.80), ("05-exit", 2.80) })
        {
            sw.SetPreviewTime(t, 2.50);
            await Task.Delay(50);
            var size = new PixelSize(Math.Max(1, (int)sw.Bounds.Width), Math.Max(1, (int)sw.Bounds.Height));
            using var bmp = new RenderTargetBitmap(size, new Vector(96, 96));
            bmp.Render(sw);
            bmp.Save(Path.Combine(dir, $"splash-{name}.png"));
        }
        File.WriteAllText(Path.Combine(dir, "transparency.txt"), $"ActualTransparencyLevel={sw.ActualTransparencyLevel}");
        sw.Close();
    }
}
