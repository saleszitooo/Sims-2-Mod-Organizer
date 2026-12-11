using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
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
            Services.Init(Program.DataDirOverride);
            AppTheme.ApplyMode(Services.Settings.ThemeMode);
            AppTheme.ApplyAccent(Services.Settings.AccentColor);
            desktop.MainWindow = new MainWindow();
        }
        base.OnFrameworkInitializationCompleted();
    }
}
