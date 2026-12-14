using System.Collections.ObjectModel;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using S2MO.Core;

namespace S2MO.UI;

public sealed class ResourceRow
{
    public string Name { get; set; } = "";
    public string Tag { get; set; } = "";
    public string Type { get; set; } = "";
    public string Group { get; set; } = "";
    public string Instance { get; set; } = "";
    public DbpfEntry Entry { get; set; } = null!;
}

public sealed class PackageListRow
{
    public PackageInfo Package { get; set; } = null!;
    public string Name { get; set; } = "";
    public string? FlagIcon { get; set; }
    public bool Problem { get; set; }
}

/// <summary>Janela de um mod: informações, conteúdo (pacotes/recursos) e conflitos.</summary>
public sealed class ModWindow : Window
{
    private readonly ModManager _mgr;
    private readonly ModEntry _mod;
    private readonly ObservableCollection<PackageListRow> _pkgRows = new();
    private readonly ObservableCollection<ResourceRow> _resRows = new();
    private readonly ObservableCollection<ConflictRow> _losing = new();
    private readonly ObservableCollection<ConflictRow> _winning = new();
    private readonly string _infoPath;

    private TextBox _note = null!, _url = null!, _pkgSearch = null!, _preview = null!;
    private Image _previewImage = null!;
    private DataGrid _pkgGrid = null!, _resGrid = null!;
    private TextBlock _resProgress = null!, _losingTitle = null!, _winningTitle = null!;
    private ComboBox _conflictScope = null!;
    private PackageInfo? _currentPkg;
    private int _loadToken;

    public ModWindow(ModManager mgr, ModEntry mod, PackageInfo? focusPackage)
    {
        _mgr = mgr;
        _mod = mod;
        _infoPath = Path.Combine(mod.FullPath, "s2mo-mod.ini");

        Title = mod.Name;
        Icon = AppTheme.AppIcon();
        Width = Services.Settings.GetInt("ModFormWidth", 1000);
        Height = Services.Settings.GetInt("ModFormHeight", 680);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = Loc.T("mod.info"), Content = BuildInfoTab() });
        var content = new TabItem { Header = Loc.T("mod.content"), Content = BuildContentTab() };
        tabs.Items.Add(content);
        tabs.Items.Add(new TabItem { Header = Loc.T("mod.conflicts"), Content = BuildConflictsTab() });
        Content = tabs;

        LoadInfo();
        FillPackages();
        FillConflicts();
        if (focusPackage != null)
        {
            tabs.SelectedItem = content;
            var row = _pkgRows.FirstOrDefault(r => ReferenceEquals(r.Package, focusPackage));
            if (row != null) Opened += (_, _) => _pkgGrid.SelectedItem = row;
        }

        Closing += (_, _) =>
        {
            if (_previewImage?.Source is IDisposable oldBmp) { _previewImage.Source = null; oldBmp.Dispose(); }
            SaveInfo();
            Services.Settings.SetInt("ModFormWidth", (int)Width);
            Services.Settings.SetInt("ModFormHeight", (int)Height);
        };
    }

    // ---------------------------------------------------------------- informações

    private Control BuildInfoTab()
    {
        _note = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 200, VerticalAlignment = VerticalAlignment.Stretch };
        _url = new TextBox();
        var open = new Button { Content = "↗" };
        open.Click += (_, _) =>
        {
            var u = (_url.Text ?? "").Trim();
            if (u.StartsWith("http://") || u.StartsWith("https://")) SystemOps.OpenUrl(u);
        };
        var urlRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        urlRow.Children.Add(_url);
        open.Margin = new Thickness(6, 0, 0, 0);
        Grid.SetColumn(open, 1);
        urlRow.Children.Add(open);

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto"), Margin = new Thickness(12) };
        root.Children.Add(new TextBlock { Text = Loc.T("mod.note") });
        Grid.SetRow(_note, 1);
        root.Children.Add(_note);
        var urlLabel = new TextBlock { Text = Loc.T("mod.url") };
        Grid.SetRow(urlLabel, 2);
        root.Children.Add(urlLabel);
        Grid.SetRow(urlRow, 3);
        root.Children.Add(urlRow);
        return root;
    }

    private void LoadInfo()
    {
        try
        {
            if (!File.Exists(_infoPath)) return;
            var ini = new Settings(_infoPath);
            _note.Text = ini.GetString("Note").Replace("\\n", "\n");
            _url.Text = ini.GetString("URL");
        }
        catch { }
    }

    private void SaveInfo()
    {
        try
        {
            var note = (_note.Text ?? "").Replace("\r", "").Replace("\n", "\\n");
            var url = (_url.Text ?? "").Trim();
            if (note.Length == 0 && url.Length == 0)
            {
                if (File.Exists(_infoPath)) File.Delete(_infoPath);
                return;
            }
            var ini = new Settings(_infoPath);
            ini.SetString("Note", note);
            ini.SetString("URL", url);
            ini.Save();
        }
        catch { }
    }

    // ---------------------------------------------------------------- conteúdo

    private Control BuildContentTab()
    {
        _pkgSearch = new TextBox { Watermark = Loc.T("mod.searchpkg"), Margin = new Thickness(0, 0, 0, 4) };
        _pkgSearch.TextChanged += (_, _) => FillPackages();

        _pkgGrid = new DataGrid
        {
            ItemsSource = _pkgRows,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            SelectionMode = DataGridSelectionMode.Single,
            GridLinesVisibility = DataGridGridLinesVisibility.None
        };
        _pkgGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.package"), Binding = new Binding("Name"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        _pkgGrid.Columns.Add(new DataGridTemplateColumn
        {
            Header = Loc.T("col.flag"),
            Width = new DataGridLength(190),
            CellTemplate = new FuncDataTemplate<PackageListRow>((r, _) =>
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
                if (r != null)
                {
                    var kind = r.FlagIcon == null ? null : r.FlagIcon.Replace("error-", "").Replace("-gray", "") switch { "plusminus" => "both", var k => k };
                    if (r.FlagIcon != null && r.FlagIcon.EndsWith("-gray")) kind = "gray";
                    if (kind != null)
                    {
                        var text = kind switch { "plus" => Loc.T("flag.plus"), "minus" => Loc.T("flag.minus"), "both" => Loc.T("flag.both"), _ => Loc.T("flag.gray") };
                        sp.Children.Add(new S2MOLibrary.S2FlagChip(kind, text));
                    }
                    if (r.Problem) sp.Children.Add(new S2MOLibrary.S2FlagChip("minus", Loc.T("flag.problem")));
                }
                return sp;
            })
        });
        _pkgGrid.SelectionChanged += async (_, _) =>
        {
            if (_pkgGrid.SelectedItem is PackageListRow r) { _currentPkg = r.Package; await LoadResourcesAsync(r.Package); }
        };
        var menu = new ContextMenu();
        var simpe = new MenuItem { Header = Loc.T("m.simpe") };
        simpe.Click += async (_, _) => await OpenSimPeAsync();
        menu.Items.Add(simpe);
        _pkgGrid.ContextMenu = menu;

        var left = new DockPanel();
        DockPanel.SetDock(_pkgSearch, Dock.Top);
        left.Children.Add(_pkgSearch);
        left.Children.Add(_pkgGrid);

        _resProgress = new TextBlock { Margin = new Thickness(2, 0, 0, 4), Opacity = 0.8 };
        _resGrid = new DataGrid
        {
            ItemsSource = _resRows,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            SelectionMode = DataGridSelectionMode.Single,
            GridLinesVisibility = DataGridGridLinesVisibility.None
        };
        _resGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.name"), Binding = new Binding("Name"), Width = new DataGridLength(150) });
        _resGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.tag"), Binding = new Binding("Tag"), Width = new DataGridLength(60) });
        _resGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.type"), Binding = new Binding("Type"), Width = new DataGridLength(100) });
        _resGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.group"), Binding = new Binding("Group"), Width = new DataGridLength(100) });
        _resGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.instance"), Binding = new Binding("Instance"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        _resGrid.SelectionChanged += async (_, _) =>
        {
            if (_resGrid.SelectedItem is ResourceRow r) await ShowResourceAsync(r);
        };

        _preview = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, FontFamily = new FontFamily("monospace") };
        _previewImage = new Image { Stretch = Stretch.Uniform, IsVisible = false };
        var previewHost = new Grid();
        previewHost.Children.Add(_preview);
        previewHost.Children.Add(_previewImage);

        var rightTop = new DockPanel();
        DockPanel.SetDock(_resProgress, Dock.Top);
        rightTop.Children.Add(_resProgress);
        rightTop.Children.Add(_resGrid);

        var right = new Grid { RowDefinitions = new RowDefinitions("3*,5,2*") };
        right.Children.Add(rightTop);
        var vs = new GridSplitter { Background = Brushes.Transparent, ResizeDirection = GridResizeDirection.Rows };
        Grid.SetRow(vs, 1);
        right.Children.Add(vs);
        Grid.SetRow(previewHost, 2);
        right.Children.Add(previewHost);

        var root = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,5,3*"), Margin = new Thickness(8) };
        root.Children.Add(left);
        var hs = new GridSplitter { Background = Brushes.Transparent, ResizeDirection = GridResizeDirection.Columns };
        Grid.SetColumn(hs, 1);
        root.Children.Add(hs);
        Grid.SetColumn(right, 2);
        root.Children.Add(right);
        return root;
    }

    private void FillPackages()
    {
        var q = (_pkgSearch?.Text ?? "").Trim();
        _pkgRows.Clear();
        foreach (var p in _mod.Packages)
        {
            var name = Path.GetRelativePath(_mod.FullPath, p.FullPath);
            if (q.Length > 0 && name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
            _mgr.PackageFlags.TryGetValue(p, out var f);
            _pkgRows.Add(new PackageListRow
            {
                Package = p,
                Name = name,
                FlagIcon = ModEntry.IconNameFor(f, _mgr.RedundantPackages.Contains(p)),
                Problem = p.HasProblem
            });
        }
    }

    private async Task LoadResourcesAsync(PackageInfo pkg)
    {
        int token = ++_loadToken;
        _resRows.Clear();
        _preview.Text = "";
        _previewImage.IsVisible = false;
        _preview.IsVisible = true;
        _resProgress.Text = Loc.T("mod.reading", pkg.FileName);
        List<ResourceRow> rows;
        try
        {
            rows = await Task.Run(() =>
            {
                var idx = Dbpf.ReadIndex(pkg.FullPath);
                return idx.Entries.Select(e => new ResourceRow
                {
                    Entry = e,
                    Tag = ResourceTypes.Tag(e.Key.Type),
                    Type = "0x" + e.Key.Type.ToString("X8"),
                    Group = "0x" + e.Key.Group.ToString("X8"),
                    Instance = "0x" + e.Key.Instance.ToString("X16")
                }).OrderBy(r => r.Type, StringComparer.Ordinal).ThenBy(r => r.Instance, StringComparer.Ordinal).ToList();
            });
        }
        catch (Exception ex)
        {
            if (token == _loadToken) _resProgress.Text = ex.Message;
            return;
        }
        if (token != _loadToken) return;
        foreach (var r in rows) _resRows.Add(r);
        _resProgress.Text = $"{pkg.FileName} - {rows.Count}";
    }

    private async Task ShowResourceAsync(ResourceRow r)
    {
        var pkg = _currentPkg;
        if (pkg == null) return;
        byte[]? data;
        string? error = null;
        try
        {
            data = await Task.Run(() =>
            {
                using var fs = new FileStream(pkg.FullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                return Dbpf.ReadData(fs, r.Entry);
            });
        }
        catch (Exception ex)
        {
            data = null;
            error = ex.Message;
        }
        if (!ReferenceEquals(_currentPkg, pkg) || _resGrid.SelectedItem != r) return;

        if (data == null) { ShowText(error ?? ""); return; }
        var bmp = ImageUtil.TryLoad(data);
        if (bmp != null)
        {
            if (_previewImage.Source is IDisposable oldBmp) oldBmp.Dispose();
            _previewImage.Source = bmp;
            _previewImage.IsVisible = true;
            _preview.IsVisible = false;
            return;
        }
        if (data.Length > 4 && data[0] == 'D' && data[1] == 'D' && data[2] == 'S')
        {
            ShowText(Loc.T("mod.ddsfail"));
            return;
        }
        ShowText(LooksLikeText(data) ? Encoding.UTF8.GetString(data, 0, Math.Min(data.Length, 200_000)) : HexDump(data));
    }

    private void ShowText(string text)
    {
        _previewImage.IsVisible = false;
        _preview.IsVisible = true;
        _preview.Text = text;
    }

    private static bool LooksLikeText(byte[] d)
    {
        int n = Math.Min(d.Length, 512);
        if (n == 0) return false;
        int bad = 0;
        for (int i = 0; i < n; i++)
            if (d[i] < 9 || (d[i] > 13 && d[i] < 32)) bad++;
        return bad * 20 < n;
    }

    private static string HexDump(byte[] d)
    {
        var sb = new StringBuilder();
        int len = Math.Min(d.Length, 4096);
        for (int i = 0; i < len; i += 16)
        {
            sb.Append(i.ToString("X8")).Append("  ");
            for (int j = 0; j < 16; j++) sb.Append(i + j < len ? d[i + j].ToString("X2") + " " : "   ");
            sb.Append(' ');
            for (int j = 0; j < 16 && i + j < len; j++) sb.Append(d[i + j] >= 32 && d[i + j] < 127 ? (char)d[i + j] : '.');
            sb.Append('\n');
        }
        if (d.Length > len) sb.Append("...");
        return sb.ToString();
    }

    private async Task OpenSimPeAsync()
    {
        if (_pkgGrid.SelectedItem is not PackageListRow r)
        {
            await Dialogs.Message(this, Loc.T("m.simpe"), Loc.T("mod.nopkgfile"));
            return;
        }
        var exe = Services.Settings.SimPeExecutablePath;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe))
        {
            await Dialogs.Message(this, Loc.T("m.simpe"), Loc.T("mod.simpenotset"));
            return;
        }
        try { SystemOps.OpenInSimPe(r.Package.FullPath); }
        catch (Exception ex) { await Dialogs.Message(this, Loc.T("m.simpe"), Loc.T("mod.simpefail", ex.Message)); }
    }

    // ---------------------------------------------------------------- conflitos

    private DataGrid ConflictGrid(ObservableCollection<ConflictRow> rows, bool isLosing)
    {
        var g = new DataGrid
        {
            ItemsSource = rows,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            GridLinesVisibility = DataGridGridLinesVisibility.None
        };
        g.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.tag"), Binding = new Binding("Tag"), Width = new DataGridLength(60) });
        g.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.resource"), Binding = new Binding("Resource"), Width = new DataGridLength(300) });
        g.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.package"), Binding = new Binding("Package1"), Width = new DataGridLength(180) });
        g.Columns.Add(new DataGridTextColumn { Header = Loc.T("col.mod"), Binding = new Binding("Mod"), Width = new DataGridLength(160) });
        g.Columns.Add(new DataGridTextColumn { Header = Loc.T("mod.package"), Binding = new Binding("Package2"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        return g;
    }

    private Control BuildConflictsTab()
    {
        _conflictScope = new ComboBox { MinWidth = 280 };
        var items = new List<string> { _mod.Name };
        items.AddRange(_mod.Packages.Select(p => Path.GetRelativePath(_mod.FullPath, p.FullPath)));
        _conflictScope.ItemsSource = items;
        _conflictScope.SelectedIndex = 0;
        _conflictScope.SelectionChanged += (_, _) => FillConflicts();

        _losingTitle = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        _winningTitle = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };

        Control Section(TextBlock title, DataGrid grid)
        {
            var d = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            DockPanel.SetDock(title, Dock.Top);
            d.Children.Add(title);
            d.Children.Add(grid);
            return d;
        }

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,*"), Margin = new Thickness(10) };
        root.Children.Add(_conflictScope);
        var a = Section(_losingTitle, ConflictGrid(_losing, true));
        Grid.SetRow(a, 1);
        root.Children.Add(a);
        var b = Section(_winningTitle, ConflictGrid(_winning, false));
        Grid.SetRow(b, 2);
        root.Children.Add(b);
        return root;
    }

    private void FillConflicts()
    {
        if (_conflictScope == null) return;
        _losing.Clear();
        _winning.Clear();
        int sel = _conflictScope.SelectedIndex;
        List<ConflictRow> losing, winning;
        if (sel <= 0)
        {
            (losing, winning) = _mgr.RowsForMod(_mod);
            _losingTitle.Text = Loc.T("mod.losing");
            _winningTitle.Text = Loc.T("mod.winning");
        }
        else if (sel - 1 < _mod.Packages.Count)
        {
            (losing, winning) = _mgr.RowsForPackage(_mod, _mod.Packages[sel - 1]);
            _losingTitle.Text = Loc.T("mod.losingpkg");
            _winningTitle.Text = Loc.T("mod.winningpkg");
        }
        else
        {
            return;
        }
        foreach (var r in losing.Take(20000)) _losing.Add(r);
        foreach (var r in winning.Take(20000)) _winning.Add(r);
    }
}
