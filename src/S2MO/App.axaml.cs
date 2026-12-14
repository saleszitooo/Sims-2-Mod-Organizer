using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using S2MO.Core;
using S2MO.UI;

namespace S2MO;

public class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Services.InitCore(Program.DataDirOverride);
            S2MOLibrary.S2Theme.T = k => Loc.T(k);
            try
            {
                AppTheme.Apply(Services.Settings.UiTheme, Services.Settings.AccentColor);
            }
            catch (Exception ex)
            {
                // se um tema falhar, volta ao Horizon e registra o motivo
                Services.Log.Write("Tema: " + ex.Message);
                AppTheme.Apply("horizon", "");
            }
            if (Program.ScreenshotDir != null)
            {
                Services.InitStores();
                Dispatcher.UIThread.Post(async () => await ScreenshotRunner.RunAsync(desktop, Program.ScreenshotDir));
                base.OnFrameworkInitializationCompleted();
                return;
            }

            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            StartupPreload? preload = null;
            var initTask = Task.Run(() =>
            {
                Services.InitStores();
                if (Services.Settings.GetString("Configured") != "1") return;
                var mgr = new ModManager();
                var names = Profiles.List().ToList();
                var profile = Services.Settings.Profile;
                if (!names.Contains(profile)) profile = names[0];
                try
                {
                    var fast = mgr.LoadFromCache(profile);
                    if (fast != null) mgr.ComputeFastConflicts();
                    var disk = mgr.Load(profile);
                    mgr.SaveModList();
                    preload = new StartupPreload { Manager = mgr, FastStats = fast, DiskStats = disk };
                }
                catch (Exception ex)
                {
                    preload = new StartupPreload { Manager = mgr, LoadError = ex.Message };
                }
            });

            var launched = false;
            var splash = new SplashWindow(initTask, () =>
            {
                if (launched) return;
                launched = true;
                var main = new MainWindow(preload);
                desktop.MainWindow = main;
                desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show();
            });
            splash.Closed += (_, _) =>
            {
                if (!launched) desktop.Shutdown();
            };

            desktop.MainWindow = splash;
            splash.Show();
        }
        base.OnFrameworkInitializationCompleted();
    }
}
