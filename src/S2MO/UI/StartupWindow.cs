using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using S2MO.Core;

namespace S2MO.UI;

/// <summary>Primeira execução: pede o executável do Sims 2 e a pasta de documentos.</summary>
public sealed class StartupWindow : Window
{
    private readonly PathRow _exe, _docs, _simpe;
    private readonly ComboBox _lang = new() { ItemsSource = new[] { "English", "Português (Brasil)" }, MinWidth = 220 };
    private readonly ComboBox _theme = new() { ItemsSource = new[] { Loc.T("set.theme.horizon"), Loc.T("set.theme.aurelis"), Loc.T("set.theme.glass"), Loc.T("set.theme.liquid") }, MinWidth = 260 };
    public bool Accepted { get; private set; }
    public bool LanguageChanged { get; private set; }
    /// <summary>O tema escolhido na primeira execução difere do que a janela principal está usando.</summary>
    public bool ThemeChanged { get; private set; }

    public StartupWindow()
    {
        var s = Services.Settings;
        Title = Loc.T("start.title");
        Icon = AppTheme.AppIcon();
        Width = 720;
        SizeToContent = SizeToContent.Height;
        AppTheme.FitToScreen(this);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var guess = s.DocumentsFolderPath.Length > 0 ? s.DocumentsFolderPath : SystemOps.GuessDocumentsFolder();
        _exe = new PathRow(this, Loc.T("set.exe"), Loc.T("set.exe.tip"), s.GameExecutablePath, false);
        _docs = new PathRow(this, Loc.T("set.docs"), Loc.T("set.docs.tip"), guess, true);
        _simpe = new PathRow(this, Loc.T("set.simpe"), Loc.T(OperatingSystem.IsWindows() ? "set.simpe.tip.win" : "set.simpe.tip"), s.SimPeExecutablePath, false);
        _lang.SelectedIndex = s.Language == "en" ? 0 : 1;
        _theme.SelectedIndex = Math.Max(0, Array.IndexOf(AppTheme.ThemeIds, s.UiTheme));
        _theme.SelectionChanged += (_, _) => AppTheme.ApplyMode(AppTheme.ThemeIds[Math.Clamp(_theme.SelectedIndex, 0, AppTheme.ThemeIds.Length - 1)]);
        var themeRow = new Grid { ColumnDefinitions = new ColumnDefinitions("130,*") };
        themeRow.Children.Add(new TextBlock { Text = Loc.T("set.theme"), VerticalAlignment = VerticalAlignment.Center });
        _theme.Margin = new Thickness(6, 0, 0, 0);
        Grid.SetColumn(_theme, 1);
        themeRow.Children.Add(_theme);

        var langRow = new Grid { ColumnDefinitions = new ColumnDefinitions("130,*") };
        langRow.Children.Add(new TextBlock { Text = Loc.T("set.lang"), VerticalAlignment = VerticalAlignment.Center });
        _lang.Margin = new Thickness(6, 0, 0, 0);
        Grid.SetColumn(_lang, 1);
        langRow.Children.Add(_lang);

        var ok = new Button { Content = Loc.T("ok"), MinWidth = 90, IsDefault = true };
        ok.Classes.Add("accent");
        ok.Click += async (_, _) => await OkAsync();
        var cancel = new Button { Content = Loc.T("cancel"), MinWidth = 90, IsCancel = true };
        cancel.Click += (_, _) => { AppTheme.Apply(Services.Settings.UiTheme, Services.Settings.AccentColor); Close(); };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var stack = new StackPanel { Spacing = 10, Margin = new Thickness(16) };
        stack.Children.Add(new TextBlock { Text = Loc.T("start.label"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        stack.Children.Add(_exe);
        stack.Children.Add(_docs);
        stack.Children.Add(_simpe);
        stack.Children.Add(langRow);
        stack.Children.Add(themeRow);
        stack.Children.Add(buttons);
        Content = stack;
    }

    private async Task OkAsync()
    {
        var exe = (_exe.Box.Text ?? "").Trim();
        var docs = (_docs.Box.Text ?? "").Trim();
        if (exe.Length == 0) { await Dialogs.Message(this, Loc.T("start.title"), Loc.T("start.selexe")); return; }
        if (docs.Length == 0) { await Dialogs.Message(this, Loc.T("start.title"), Loc.T("start.seldocs")); return; }
        var s = Services.Settings;
        s.GameExecutablePath = exe;
        s.DocumentsFolderPath = docs;
        s.SimPeExecutablePath = (_simpe.Box.Text ?? "").Trim();
        var newTheme = AppTheme.ThemeIds[Math.Clamp(_theme.SelectedIndex, 0, AppTheme.ThemeIds.Length - 1)];
        ThemeChanged = newTheme != s.UiTheme;
        s.UiTheme = newTheme;
        var lang = _lang.SelectedIndex == 0 ? "en" : "pt-BR";
        LanguageChanged = lang != Loc.Language;
        s.Language = lang;
        Loc.Language = lang;
        s.Save();
        Accepted = true;
        Close();
    }
}
