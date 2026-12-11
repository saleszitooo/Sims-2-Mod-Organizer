using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using S2MO.Core;

namespace S2MO.UI;

public sealed class SettingsWindow : Window
{
    private readonly PathRow _exe, _docs, _simpe, _wineprefix;
    private readonly TextBox _launch = new(), _folder = new();
    private readonly NumericUpDown _limit = new() { Minimum = 1, Maximum = 3900, FormatString = "0", Width = 140 };
    private readonly ComboBox _lang = new() { ItemsSource = new[] { "English", "Português (Brasil)" }, MinWidth = 220 };
    private readonly ComboBox _theme = new() { ItemsSource = new[] { Loc.T("set.theme.light"), Loc.T("set.theme.dark") }, MinWidth = 220 };
    private readonly ComboBox _iconSet = new() { ItemsSource = new[] { Loc.T("set.iconset.default"), Loc.T("set.iconset.turquoise") }, MinWidth = 220 };
    private readonly TextBox _accent = new() { Width = 120, Watermark = "#RRGGBB" };
    private readonly Dictionary<string, CheckBox> _cacheBoxes = new();
    private readonly CheckBox _s2moCache = new() { Content = Loc.T("set.s2mocache") };

    public bool UiChanged { get; private set; }
    public bool BuildSettingsChanged { get; private set; }

    public SettingsWindow()
    {
        var s = Services.Settings;
        Title = Loc.T("set.title");
        Icon = AppTheme.AppIcon();
        Width = 760;
        Height = 720;
        MinHeight = 400;
        AppTheme.FitToScreen(this);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _exe = new PathRow(this, Loc.T("set.exe"), Loc.T("set.exe.tip"), s.GameExecutablePath, false);
        _docs = new PathRow(this, Loc.T("set.docs"), Loc.T("set.docs.tip"), s.DocumentsFolderPath, true);
        _simpe = new PathRow(this, Loc.T("set.simpe"), Loc.T(OperatingSystem.IsWindows() ? "set.simpe.tip.win" : "set.simpe.tip"), s.SimPeExecutablePath, false);
        _wineprefix = new PathRow(this, Loc.T("set.wineprefix"), Loc.T("set.wineprefix.tip"), s.WinePrefix, true);
        _launch.Text = s.LaunchCommand;
        ToolTip.SetTip(_launch, Loc.T(OperatingSystem.IsWindows() ? "set.launch.tip.win" : "set.launch.tip"));
        _limit.Value = s.BuildSizeLimit;
        _folder.Text = s.BuildFolderName;
        _lang.SelectedIndex = s.Language == "en" ? 0 : 1;
        _theme.SelectedIndex = s.ThemeMode == "dark" ? 1 : 0;
        _theme.SelectionChanged += (_, _) => AppTheme.ApplyMode(_theme.SelectedIndex == 1 ? "dark" : "light");
        _iconSet.SelectedIndex = s.IconSet == "turquoise" ? 1 : 0;
        _accent.Text = s.AccentColor;

        var path = Section(Loc.T("set.path"));
        path.Children.Add(_exe);
        path.Children.Add(_docs);
        path.Children.Add(_simpe);
        path.Children.Add(Labeled(Loc.T("set.launch"), _launch));
        path.Children.Add(new TextBlock { Text = Loc.T(OperatingSystem.IsWindows() ? "set.launch.tip.win" : "set.launch.tip"), TextWrapping = TextWrapping.Wrap, Opacity = 0.65, FontSize = 12 });
        if (!OperatingSystem.IsWindows()) path.Children.Add(_wineprefix); // WINEPREFIX só existe no Linux

        var build = Section(Loc.T("set.build"));
        var lm = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        lm.Children.Add(_limit);
        lm.Children.Add(new TextBlock { Text = Loc.T("set.default200"), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.7 });
        ToolTip.SetTip(lm, Loc.T("set.build.limit.tip"));
        build.Children.Add(Labeled(Loc.T("set.build.limit"), lm));
        build.Children.Add(Labeled(Loc.T("set.build.folder"), _folder));

        var ui = Section(Loc.T("set.appearance"));
        ui.Children.Add(Labeled(Loc.T("set.lang"), _lang));
        ui.Children.Add(Labeled(Loc.T("set.theme"), _theme));
        ui.Children.Add(Labeled(Loc.T("set.iconset"), _iconSet));
        var swatches = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (var hex in AppTheme.AccentPresets)
        {
            var color = hex;
            var b = new Button { Width = 26, Height = 26, Background = new SolidColorBrush(Color.Parse(color)), Padding = new Thickness(0) };
            b.Click += (_, _) => { _accent.Text = color; AppTheme.ApplyAccent(color); };
            swatches.Children.Add(b);
        }
        var reset = new Button { Content = Loc.T("set.accent.reset") };
        reset.Click += (_, _) => { _accent.Text = ""; AppTheme.ApplyAccent(""); };
        var accentRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        accentRow.Children.Add(_accent);
        accentRow.Children.Add(swatches);
        accentRow.Children.Add(reset);
        ToolTip.SetTip(accentRow, Loc.T("set.accent.tip"));
        ui.Children.Add(Labeled(Loc.T("set.accent"), accentRow));
        _accent.TextChanged += (_, _) =>
        {
            var t = (_accent.Text ?? "").Trim();
            if (t.Length == 7 && t[0] == '#') AppTheme.ApplyAccent(t);
        };

        var cache = Section(Loc.T("set.cache"));
        cache.Children.Add(new TextBlock { Text = Loc.T("set.cache.hint"), Opacity = 0.7, FontSize = 12 });
        var wrap = new WrapPanel();
        foreach (var it in CacheCleaner.Items)
        {
            var cb = new CheckBox { Content = it.Label, IsChecked = s.GetBool(it.Key, false), Width = 330 };
            _cacheBoxes[it.Key] = cb;
            wrap.Children.Add(cb);
        }
        _s2moCache.IsChecked = s.GetBool("ClearS2moCache", false);
        wrap.Children.Add(_s2moCache);
        cache.Children.Add(wrap);

        var ok = new Button { Content = Loc.T("ok"), MinWidth = 90, IsDefault = true };
        ok.Click += (_, _) => { Apply(); Close(); };
        var cancel = new Button { Content = Loc.T("cancel"), MinWidth = 90, IsCancel = true };
        cancel.Click += (_, _) => { AppTheme.ApplyAccent(Services.Settings.AccentColor); AppTheme.ApplyMode(Services.Settings.ThemeMode); Close(); };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var stack = new StackPanel { Spacing = 10, Margin = new Thickness(12) };
        stack.Children.Add(path);
        stack.Children.Add(build);
        stack.Children.Add(ui);
        stack.Children.Add(cache);

        var dock = new DockPanel();
        DockPanel.SetDock(buttons, Dock.Bottom);
        dock.Children.Add(buttons);
        dock.Children.Add(new ScrollViewer { Content = stack });
        Content = dock;
    }

    private static StackPanel Section(string title)
    {
        var p = new StackPanel { Spacing = 6 };
        p.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold });
        return p;
    }

    private static Control Labeled(string label, Control c)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("130,*") };
        g.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        c.Margin = new Thickness(6, 0, 0, 0);
        Grid.SetColumn(c, 1);
        g.Children.Add(c);
        return g;
    }

    private void Apply()
    {
        var s = Services.Settings;
        s.GameExecutablePath = (_exe.Box.Text ?? "").Trim();
        s.DocumentsFolderPath = (_docs.Box.Text ?? "").Trim();
        s.SimPeExecutablePath = (_simpe.Box.Text ?? "").Trim();
        if (!OperatingSystem.IsWindows()) s.WinePrefix = (_wineprefix.Box.Text ?? "").Trim();
        s.LaunchCommand = (_launch.Text ?? "").Trim();

        int lim = (int)(_limit.Value ?? 200);
        var folder = (_folder.Text ?? "").Trim();
        foreach (var c in Path.GetInvalidFileNameChars()) folder = folder.Replace(c.ToString(), "");
        if (folder.Length == 0) folder = "ModBuilds";
        BuildSettingsChanged = lim != s.BuildSizeLimit || folder != s.BuildFolderName;
        s.BuildSizeLimit = lim;
        s.BuildFolderName = folder;

        s.ThemeMode = _theme.SelectedIndex == 1 ? "dark" : "light";
        var newLang = _lang.SelectedIndex == 0 ? "en" : "pt-BR";
        var newIcons = _iconSet.SelectedIndex == 1 ? "turquoise" : "default";
        UiChanged = newLang != s.Language || newIcons != s.IconSet;
        s.Language = newLang;
        s.IconSet = newIcons;
        Loc.Language = newLang;

        var accent = (_accent.Text ?? "").Trim();
        s.AccentColor = Color.TryParse(accent, out _) ? accent : "";
        AppTheme.ApplyAccent(s.AccentColor);

        foreach (var kv in _cacheBoxes) s.SetBool(kv.Key, kv.Value.IsChecked == true);
        s.SetBool("ClearS2moCache", _s2moCache.IsChecked == true);
        s.Save();
    }
}
