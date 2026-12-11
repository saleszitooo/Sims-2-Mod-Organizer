using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Templates;
using Avalonia.Threading;
using Avalonia.VisualTree;
using S2MO.Core;

namespace S2MO.UI;

public sealed class FileRow
{
    public string Text { get; set; } = "";
    public string FullPath { get; set; } = "";
    public bool IsDir { get; set; }
    public bool IsUp { get; set; }
    public PackageInfo? Package { get; set; }
    public ModEntry? Mod { get; set; }
    public string? FlagIcon { get; set; }
    public bool Problem { get; set; }
    public bool IsPackage => Package != null;
}

public sealed class MainWindow : Window
{
    private readonly ModManager _mgr = new();
    private readonly ObservableCollection<ModEntry> _modView = new();
    private readonly ObservableCollection<FileRow> _fileView = new();
    private readonly ObservableCollection<string> _logLines = new();
    private readonly SemaphoreSlim _checkLock = new(1, 1);
    private CancellationTokenSource? _checksCts;

    private DataGrid _modGrid = null!, _fileGrid = null!;
    private TextBox _modSearch = null!, _fileSearch = null!;
    private ComboBox _filterBox = null!, _profileBox = null!;
    private Button _warningBtn = null!, _playBtn = null!;
    private ScrollViewer _logScroll = null!;
    private ProgressBar _progress = null!;
    private TextBlock _progressLabel = null!;
    private readonly ObservableCollection<SecurityRow> _secView = new();
    private DataGrid _secGrid = null!;
    private TextBlock _secSummary = null!;
    private ComboBox _secFilter = null!;
    private TabItem _secTab = null!;
    private string _subDir = "";
    private bool _loading;
    private FolderWatcher? _watcher;
    private bool _suppressProfileEvent;

    public MainWindow()
    {
        var s = Services.Settings;
        Title = Loc.T("main.title", AppInfo.FullVersion);
        Icon = AppTheme.AppIcon();
        // Sempre abre em modo janela (nunca maximizado/tela cheia); tamanho salvo é limitado à tela.
        Width = Math.Max(800, s.GetInt("WindowWidth", 1100));
        Height = Math.Max(500, s.GetInt("WindowHeight", 680));
        MinWidth = 800;
        MinHeight = 500;
        WindowState = WindowState.Normal;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Opened += (_, _) => FitToScreen();

        Content = BuildLayout();

        Services.Log.LineAdded += line => Dispatcher.UIThread.Post(() => AddLogLine(line));
        Opened += async (_, _) => await StartupAsync();
        Closed += (_, _) => _watcher?.Dispose();
        Closing += (_, _) => SaveWindowState();
    }

    // ------------------------------------------------------------------ layout

    private static Image Img(string icon, double size = 28) => new() { Source = AppTheme.Icon(icon), Width = size, Height = size };

    private Button ToolButton(string icon, string tip, Action click)
    {
        var b = new Button
        {
            Content = Img(icon),
            Width = 44,
            Height = 44,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    private static Border Group(string header, Control content)
    {
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(6) };
        var title = new TextBlock { Text = header, FontWeight = FontWeight.SemiBold, Margin = new Thickness(2, 0, 0, 6) };
        grid.Children.Add(title);
        Grid.SetRow(content, 1);
        grid.Children.Add(content);
        return new Border
        {
            BorderBrush = new SolidColorBrush(Color.Parse("#55808080")),
            BorderThickness = new Thickness(1),
            Child = grid
        };
    }

    private Control BuildLayout()
    {
        // barra de ferramentas
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        tools.Children.Add(ToolButton("icons8-info-32", Loc.T("tip.about"), async () => await new AboutWindow().ShowDialog(this)));
        tools.Children.Add(ToolButton("icons8-software-installer-32", Loc.T("tip.install"), async () => await InstallAsync()));
        tools.Children.Add(ToolButton("icons8-settings-32", Loc.T("tip.settings"), async () => await OpenSettingsAsync()));
        tools.Children.Add(ToolButton("icons8-profiles-32", Loc.T("tip.profiles"), async () => await OpenProfilesAsync()));
        var folderBtn = ToolButton("icons8-browse-folder-32", Loc.T("tip.folder"), () => { });
        folderBtn.Flyout = BuildFolderMenu();
        tools.Children.Add(folderBtn);
        tools.Children.Add(ToolButton("icons8-broom-32", Loc.T("tip.clear"), async () => await ClearCachesAsync()));
        tools.Children.Add(ToolButton("icons8-refresh-32", Loc.T("tip.refresh"), async () => await ReloadAsync(true)));
        tools.Children.Add(ToolButton("icons8-hammer-32", Loc.T("tip.build"), async () => await BuildAsync()));

        _warningBtn = ToolButton("icons8-general-warning-sign-32", Loc.T("tip.warning"), async () => await BuildAsync());
        _warningBtn.IsVisible = false;
        _playBtn = new Button
        {
            Height = 44,
            MinWidth = 96,
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children = { new TextBlock { Text = Loc.T("play"), VerticalAlignment = VerticalAlignment.Center }, Img("icons8-play-32", 24) }
            }
        };
        _playBtn.Click += async (_, _) => await PlayAsync();
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(_warningBtn);
        right.Children.Add(_playBtn);

        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(8, 8, 8, 4) };
        top.Children.Add(tools);
        Grid.SetColumn(right, 1);
        top.Children.Add(right);

        // perfil
        _profileBox = new ComboBox { MinWidth = 280 };
        _profileBox.SelectionChanged += async (_, _) =>
        {
            if (_suppressProfileEvent || _profileBox.SelectedItem is not string p) return;
            if (p == Services.Settings.Profile) return;
            Services.Settings.Profile = p;
            Services.Settings.Save();
            await ReloadAsync(false);
        };
        var profileRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(8, 0, 8, 6) };
        profileRow.Children.Add(new TextBlock { Text = Loc.T("profile"), VerticalAlignment = VerticalAlignment.Center });
        profileRow.Children.Add(_profileBox);

        // lista de mods
        _modSearch = new TextBox { Watermark = Loc.T("search.mods") };
        _modSearch.TextChanged += (_, _) => RebuildModView();
        _filterBox = new ComboBox
        {
            ItemsSource = new[] { Loc.T("filter.all"), Loc.T("filter.checked"), Loc.T("filter.unchecked") },
            SelectedIndex = 0,
            MinWidth = 150
        };
        _filterBox.SelectionChanged += (_, _) => RebuildModView();
        var modSearchRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 4) };
        modSearchRow.Children.Add(_modSearch);
        Grid.SetColumn(_filterBox, 1);
        modSearchRow.Children.Add(_filterBox);

        _modGrid = BuildModGrid();
        var modPanel = new DockPanel();
        DockPanel.SetDock(modSearchRow, Dock.Top);
        modPanel.Children.Add(modSearchRow);
        modPanel.Children.Add(_modGrid);
        var modGroup = Group(Loc.T("mods"), modPanel);

        // lista de arquivos
        _fileSearch = new TextBox { Watermark = Loc.T("search.files"), Margin = new Thickness(0, 0, 0, 4) };
        _fileSearch.TextChanged += (_, _) => RefreshFileList();
        _fileGrid = BuildFileGrid();
        var filePanel = new DockPanel();
        DockPanel.SetDock(_fileSearch, Dock.Top);
        filePanel.Children.Add(_fileSearch);
        filePanel.Children.Add(_fileGrid);
        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = Loc.T("files"), Content = filePanel });
        _secTab = new TabItem { Header = Loc.T("sec.tab"), Content = BuildSecurityTab() };
        tabs.Items.Add(_secTab);

        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,5,3*"), Margin = new Thickness(8, 0, 8, 4) };
        split.Children.Add(modGroup);
        var splitter = new GridSplitter { Background = Brushes.Transparent, ResizeDirection = GridResizeDirection.Columns };
        Grid.SetColumn(splitter, 1);
        split.Children.Add(splitter);
        Grid.SetColumn(tabs, 2);
        split.Children.Add(tabs);

        // registro
        var logItems = new ItemsControl
        {
            ItemsSource = _logLines,
            ItemTemplate = new FuncDataTemplate<string>((line, _) => new TextBlock { Text = line, FontSize = 12 })
        };
        _logScroll = new ScrollViewer { Content = logItems, Height = 150, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        var logGroup = Group(Loc.T("log"), _logScroll);
        logGroup.Margin = new Thickness(8, 0, 8, 4);

        _progress = new ProgressBar { IsIndeterminate = true, IsVisible = false, Height = 6, Margin = new Thickness(8, 0, 8, 2) };
        _progressLabel = new TextBlock { Margin = new Thickness(10, 0, 8, 6), FontSize = 12, Opacity = 0.8 };

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto,Auto") };
        void Place(Control c, int row) { Grid.SetRow(c, row); root.Children.Add(c); }
        Place(top, 0);
        Place(profileRow, 1);
        Place(split, 2);
        Place(logGroup, 3);
        Place(_progress, 4);
        Place(_progressLabel, 5);
        return root;
    }

    private MenuFlyout BuildFolderMenu()
    {
        MenuItem Item(string key, Func<string> path)
        {
            var mi = new MenuItem { Header = Loc.T(key) };
            mi.Click += (_, _) =>
            {
                var p = path();
                if (string.IsNullOrWhiteSpace(p)) return;
                SystemOps.OpenFolder(p);
            };
            return mi;
        }
        var s = Services.Settings;
        var flyout = new MenuFlyout();
        flyout.Items.Add(Item("m.opengame", () => string.IsNullOrWhiteSpace(s.GameExecutablePath) ? "" : Path.GetDirectoryName(s.GameExecutablePath) ?? ""));
        flyout.Items.Add(Item("m.opendocs", () => s.DocumentsFolderPath));
        flyout.Items.Add(Item("m.opensaved", () => Path.Combine(s.DocumentsFolderPath, "Downloads")));
        flyout.Items.Add(Item("m.openworlds", () => Path.Combine(s.DocumentsFolderPath, "Neighborhoods")));
        flyout.Items.Add(Item("m.opens2mo", () => Services.Paths.DataDir));
        return flyout;
    }

    private DataGrid BuildModGrid()
    {
        var grid = new DataGrid
        {
            ItemsSource = _modView,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            SelectionMode = DataGridSelectionMode.Extended,
            CanUserSortColumns = false,
            CanUserReorderColumns = false,
            CanUserResizeColumns = true,
            GridLinesVisibility = DataGridGridLinesVisibility.None,
            HeadersVisibility = DataGridHeadersVisibility.Column
        };

        grid.Columns.Add(new DataGridTemplateColumn
        {
            Header = Loc.T("col.mod"),
            Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            CellTemplate = new FuncDataTemplate<ModEntry>((m, _) =>
            {
                var cb = new CheckBox { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0), MinWidth = 0 };
                cb.Bind(CheckBox.IsCheckedProperty, new Binding("Enabled") { Mode = BindingMode.TwoWay });
                cb.Click += (_, _) => OnModsChanged();
                var tb = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
                tb.Bind(TextBlock.TextProperty, new Binding("Name"));
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                sp.Children.Add(cb);
                sp.Children.Add(tb);
                return sp;
            })
        });
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = Loc.T("col.priority"),
            Binding = new Binding("Priority"),
            Width = new DataGridLength(100)
        });
        grid.Columns.Add(new DataGridTemplateColumn
        {
            Header = Loc.T("col.flags"),
            Width = new DataGridLength(110),
            CellTemplate = new FuncDataTemplate<ModEntry>((m, _) =>
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
                var flag = new Image { Width = 16, Height = 16 };
                flag.Bind(Image.SourceProperty, new Binding("FlagIcon") { Converter = IconConverter.Instance });
                var prob = new Image { Width = 16, Height = 16, Source = AppTheme.Icon("package-minus") };
                prob.Bind(Visual.IsVisibleProperty, new Binding("HasProblem"));
                sp.Children.Add(flag);
                sp.Children.Add(prob);
                return sp;
            })
        });

        grid.SelectionChanged += (_, _) => { _subDir = ""; RefreshFileList(); };
        grid.DoubleTapped += async (_, e) =>
        {
            if (e.Source is Control c && c.FindAncestorOfType<CheckBox>() != null) return;
            if (grid.SelectedItem is ModEntry m) await ShowModInfoAsync(m, null);
        };
        grid.KeyDown += async (_, e) =>
        {
            bool cmdKey = e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Control) || e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Meta); // Ctrl ou Cmd (Mac)
            if (cmdKey && e.Key == Avalonia.Input.Key.Up) { await MovePriorityAsync(+1); e.Handled = true; }
            else if (cmdKey && e.Key == Avalonia.Input.Key.Down) { await MovePriorityAsync(-1); e.Handled = true; }
            else if (e.Key == Avalonia.Input.Key.Space)
            {
                var sel = SelectedMods();
                if (sel.Count > 0) { bool to = !sel[0].Enabled; foreach (var m in sel) m.Enabled = to; OnModsChanged(); e.Handled = true; }
            }
        };
        grid.ContextMenu = BuildModMenu();
        return grid;
    }

    private ContextMenu BuildModMenu()
    {
        MenuItem Mi(string key, Action a) { var m = new MenuItem { Header = Loc.T(key) }; m.Click += (_, _) => a(); return m; }
        var menu = new ContextMenu();
        menu.Items.Add(Mi("m.enable", () => SetEnabled(true)));
        menu.Items.Add(Mi("m.disable", () => SetEnabled(false)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Mi("m.priup", async () => await MovePriorityAsync(+1)));
        menu.Items.Add(Mi("m.pridown", async () => await MovePriorityAsync(-1)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Mi("m.info", async () => { var s = SelectedMods(); if (s.Count > 0) await ShowModInfoAsync(s[0], null); }));
        menu.Items.Add(Mi("m.thumb", async () => await ShowThumbnailsAsync(SelectedMods().SelectMany(m => m.Packages).ToList())));
        menu.Items.Add(Mi("m.explorer", () => { var s = SelectedMods(); if (s.Count > 0) SystemOps.OpenFolder(s[0].FullPath); }));
        menu.Items.Add(Mi("m.rename", async () => await RenameModAsync()));
        menu.Items.Add(Mi("m.simpe", async () => await OpenModInSimPeAsync()));
        menu.Items.Add(new Separator());
        menu.Items.Add(Mi("m.createmod", async () => await CreateEmptyModAsync()));
        menu.Items.Add(Mi("m.delmod", async () => await DeleteModsAsync()));
        return menu;
    }

    private DataGrid BuildFileGrid()
    {
        var grid = new DataGrid
        {
            ItemsSource = _fileView,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            SelectionMode = DataGridSelectionMode.Extended,
            CanUserSortColumns = false,
            GridLinesVisibility = DataGridGridLinesVisibility.None,
            HeadersVisibility = DataGridHeadersVisibility.Column
        };
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = Loc.T("col.file"),
            Binding = new Binding("Text"),
            Width = new DataGridLength(1, DataGridLengthUnitType.Star)
        });
        grid.Columns.Add(new DataGridTemplateColumn
        {
            Header = Loc.T("col.flag"),
            Width = new DataGridLength(80),
            CellTemplate = new FuncDataTemplate<FileRow>((r, _) =>
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
                if (r != null)
                {
                    if (r.FlagIcon != null) sp.Children.Add(new Image { Width = 16, Height = 16, Source = AppTheme.Icon(r.FlagIcon) });
                    if (r.Problem) sp.Children.Add(new Image { Width = 16, Height = 16, Source = AppTheme.Icon("package-minus") });
                }
                return sp;
            })
        });

        grid.DoubleTapped += async (_, _) =>
        {
            if (grid.SelectedItem is not FileRow r) return;
            if (r.IsUp) { _subDir = Path.GetDirectoryName(_subDir) ?? ""; RefreshFileList(); }
            else if (r.IsDir) { _subDir = Path.Combine(_subDir, Path.GetFileName(r.FullPath)); RefreshFileList(); }
            else if (r.Mod != null) await ShowModInfoAsync(r.Mod, r.Package);
        };

        var menu = new ContextMenu();
        MenuItem Mi(string key, Action a) { var m = new MenuItem { Header = Loc.T(key) }; m.Click += (_, _) => a(); return m; }
        menu.Items.Add(Mi("m.info", async () => { if (SelectedFiles().FirstOrDefault(f => f.Mod != null) is { } r) await ShowModInfoAsync(r.Mod!, r.Package); }));
        menu.Items.Add(Mi("m.thumb", async () => await ShowThumbnailsAsync(SelectedFiles().Where(f => f.Package != null).Select(f => f.Package!).ToList())));
        menu.Items.Add(Mi("m.explorer", () => { if (SelectedFiles().FirstOrDefault() is { } r) SystemOps.OpenFolder(r.FullPath); }));
        menu.Items.Add(Mi("m.simpe", async () => await OpenFileInSimPeAsync()));
        menu.Items.Add(new Separator());
        menu.Items.Add(Mi("m.newsub", async () => await NewSubfolderAsync()));
        menu.Items.Add(Mi("m.moveto", async () => await MoveFilesAsync()));
        menu.Items.Add(Mi("m.delfiles", async () => await DeleteFilesAsync()));
        grid.ContextMenu = menu;
        return grid;
    }

    // ------------------------------------------------------------------ início

    private async Task StartupAsync()
    {
        var s = Services.Settings;
        if (s.GetString("Configured") != "1")
        {
            var dlg = new StartupWindow();
            await dlg.ShowDialog(this);
            if (dlg.Accepted)
            {
                s.SetString("Configured", "1");
                s.Save();
                if (dlg.LanguageChanged) { ReopenMain(); return; }
            }
        }
        FillProfiles();
        await ReloadAsync(false);
        StartWatcher();
    }

    /// <summary>Varredura automática: recarrega a lista quando algo muda dentro da pasta Mods.</summary>
    private void StartWatcher()
    {
        _watcher?.Dispose();
        _watcher = new FolderWatcher(Services.Paths.ModsDir, () => Dispatcher.UIThread.Post(OnFolderChanged));
        if (!_watcher.Active) Log(Loc.T("rt.watchfail"));
    }

    private async void OnFolderChanged()
    {
        for (int i = 0; _loading && i < 30; i++) await Task.Delay(1000);
        if (_loading) return;
        Log(Loc.T("rt.watchchange"));
        await ReloadAsync(true);
    }

    private void FillProfiles()
    {
        _suppressProfileEvent = true;
        var names = Profiles.List().ToList();
        var cur = Services.Settings.Profile;
        if (!names.Contains(cur)) { cur = names[0]; Services.Settings.Profile = cur; }
        _profileBox.ItemsSource = names;
        _profileBox.SelectedItem = cur;
        _suppressProfileEvent = false;
    }

    private void FitToScreen()
    {
        WindowState = WindowState.Normal;
        var scr = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (scr == null) return;
        double scale = scr.Scaling <= 0 ? 1 : scr.Scaling;
        double maxW = scr.WorkingArea.Width / scale * 0.9, maxH = scr.WorkingArea.Height / scale * 0.9;
        if (Width > maxW) Width = Math.Max(MinWidth, maxW);
        if (Height > maxH) Height = Math.Max(MinHeight, maxH);
        var wa = scr.WorkingArea;
        Position = new PixelPoint(wa.X + (int)((wa.Width - Width * scale) / 2), wa.Y + (int)((wa.Height - Height * scale) / 2));
    }

    private void SaveWindowState()
    {
        var s = Services.Settings;
        s.SetBool("WindowMaximized", false);
        if (WindowState == WindowState.Normal)
        {
            s.SetInt("WindowWidth", (int)Width);
            s.SetInt("WindowHeight", (int)Height);
        }
        s.Save();
        _checksCts?.Cancel();
        Services.Cache.Save();
    }

    private void ReopenMain()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
        {
            var w = new MainWindow();
            d.MainWindow = w;
            w.Show();
            Close();
        }
    }

    // ------------------------------------------------------------------ log e progresso

    private static void Log(string text) => Services.Log.Write(text);

    private void AddLogLine(string line)
    {
        _logLines.Add(line);
        if (_logLines.Count > 5000) _logLines.RemoveAt(0);
        Dispatcher.UIThread.Post(() => _logScroll.ScrollToEnd(), DispatcherPriority.Background);
    }

    private void SetBusy(bool busy, string? text = null)
    {
        _progress.IsVisible = busy;
        _progressLabel.Text = busy ? (text ?? "") : "";
    }

    // ------------------------------------------------------------------ carregar

    private List<ModEntry> SelectedMods() => _modGrid.SelectedItems.Cast<ModEntry>().ToList();
    private List<FileRow> SelectedFiles() => _fileGrid.SelectedItems.Cast<FileRow>().ToList();

    private async Task ReloadAsync(bool keepSelection)
    {
        if (_loading) return;
        _loading = true;
        _checksCts?.Cancel();
        await _checkLock.WaitAsync();
        try
        {
            var keep = keepSelection ? SelectedMods().Select(m => m.Name).ToHashSet() : new HashSet<string>();
            try
            {
                SetBusy(true, Loc.T("rt.scan"));
                var progress = new Progress<string>(t => _progressLabel.Text = t);
                var profile = Services.Settings.Profile;
                // 1) abertura rápida pelo cache (sem varrer as pastas)
                var fast = keepSelection ? null : await Task.Run(() => _mgr.LoadFromCache(profile));
                if (fast != null)
                {
                    RebuildModView();
                    RestoreSelection(keep);
                    Log(Loc.T("rt.fastload", fast.Mods, fast.Packages, fast.Ms));
                    await Task.Run(() => _mgr.ComputeFastConflicts());
                    RefreshFileList();
                }
                // 2) confirma com o disco (só lê pacotes novos ou alterados)
                var stats = await Task.Run(() => _mgr.Load(profile, progress));
                _mgr.SaveModList();
                RebuildModView();
                RestoreSelection(keep);
                RefreshSecurity(true);
                Log(Loc.T("rt.scandone", stats.Mods, stats.Packages, stats.Ms, stats.FromCache));

                foreach (var m in _mgr.Mods)
                    foreach (var p in m.Packages)
                    {
                        if (p.Error != null) Log(p.Error + " - " + p.FullPath);
                        foreach (var w in p.Warnings) Log(w + " - " + p.FullPath);
                    }
            }
            catch (Exception ex)
            {
                Log(Loc.T("rt.loadfail") + ": " + ex.Message);
            }
            finally
            {
                _loading = false;
                SetBusy(false);
            }
            RefreshFileList();
            _ = RunChecksAsync(true);
        }
        finally
        {
            _checkLock.Release();
        }
    }

    private void RestoreSelection(HashSet<string> names)
    {
        if (names.Count == 0) return;
        foreach (var m in _modView)
            if (names.Contains(m.Name)) _modGrid.SelectedItems.Add(m);
    }

    // ------------------------------------------------------------------ aba Segurança

    private sealed class SecurityRow
    {
        public string Status { get; set; } = "";
        public string File { get; set; } = "";
        public string Mod { get; set; } = "";
        public string Size { get; set; } = "";
        public string Date { get; set; } = "";
        public string Detail { get; set; } = "";
    }

    private Control BuildSecurityTab()
    {
        _secSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        var hint = new TextBlock { Text = Loc.T("sec.hint"), TextWrapping = TextWrapping.Wrap, Opacity = 0.65, FontSize = 12, Margin = new Thickness(0, 0, 0, 6) };

        _secFilter = new ComboBox
        {
            ItemsSource = new[] { Loc.T("sec.filter.problems"), Loc.T("sec.filter.all") },
            SelectedIndex = 0,
            MinWidth = 180
        };
        _secFilter.SelectionChanged += (_, _) => RefreshSecurity(false);

        var verify = new Button { Content = Loc.T("sec.verify") };
        verify.Click += async (_, _) => await ReloadAsync(true);
        var export = new Button { Content = Loc.T("sec.export") };
        export.Click += (_, _) => ExportSecurityReport();
        var accept = new Button { Content = Loc.T("sec.accept") };
        accept.Click += async (_, _) => await AcceptSecurityAsync();

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 0, 6) };
        bar.Children.Add(_secFilter);
        bar.Children.Add(verify);
        bar.Children.Add(export);
        bar.Children.Add(accept);

        _secGrid = new DataGrid
        {
            ItemsSource = _secView,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            SelectionMode = DataGridSelectionMode.Extended,
            GridLinesVisibility = DataGridGridLinesVisibility.None
        };
        _secGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("sec.col.status"), Binding = new Binding("Status"), Width = new DataGridLength(110) });
        _secGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("sec.col.file"), Binding = new Binding("File"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        _secGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("sec.col.mod"), Binding = new Binding("Mod"), Width = new DataGridLength(130) });
        _secGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("sec.col.size"), Binding = new Binding("Size"), Width = new DataGridLength(90) });
        _secGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("sec.col.date"), Binding = new Binding("Date"), Width = new DataGridLength(130) });
        _secGrid.Columns.Add(new DataGridTextColumn { Header = Loc.T("sec.col.detail"), Binding = new Binding("Detail"), Width = new DataGridLength(160) });

        var top = new StackPanel();
        top.Children.Add(_secSummary);
        top.Children.Add(hint);
        top.Children.Add(bar);
        var dock = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        DockPanel.SetDock(top, Dock.Top);
        dock.Children.Add(top);
        dock.Children.Add(_secGrid);
        return dock;
    }

    private static string FormatSize(long b)
    {
        if (b < 1024) return b + " B";
        if (b < 1024 * 1024) return (b / 1024.0).ToString("0.#") + " KB";
        if (b < 1024L * 1024 * 1024) return (b / 1048576.0).ToString("0.#") + " MB";
        return (b / 1073741824.0).ToString("0.##") + " GB";
    }

    private void RefreshSecurity(bool logAlert)
    {
        var rows = _mgr.LastRows;
        int ok = 0, nw = 0, ch = 0, ms = 0, co = 0;
        foreach (var r in rows)
            switch (r.Status)
            {
                case FileStatus.Ok: ok++; break;
                case FileStatus.New: nw++; break;
                case FileStatus.Changed: ch++; break;
                case FileStatus.Missing: ms++; break;
                case FileStatus.Corrupt: co++; break;
            }
        _secSummary.Text = Loc.T("sec.summary", rows.Count, ok, nw, ch, ms, co)
                           + (Services.Inventory.HasBaseline ? "  -  " + Loc.T("sec.baseline", Services.Inventory.BaselineDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm")) : "");
        int problems = ch + ms + co;
        _secTab.Header = problems > 0 ? $"{Loc.T("sec.tab")} ({problems})" : Loc.T("sec.tab");
        if (logAlert && problems > 0) Log(Loc.T("sec.alert", ms, ch, co));

        bool onlyProblems = _secFilter.SelectedIndex == 0;
        _secView.Clear();
        foreach (var r in rows
                     .Where(r => !onlyProblems || r.Status is FileStatus.Changed or FileStatus.Missing or FileStatus.Corrupt or FileStatus.New)
                     .OrderBy(r => r.Status == FileStatus.Ok ? 9 : (int)r.Status == 0 ? 9 : (int)r.Status)
                     .ThenBy(r => r.Rel, StringComparer.OrdinalIgnoreCase)
                     .Take(20000))
        {
            _secView.Add(new SecurityRow
            {
                Status = FileInventory.StatusText(r.Status),
                File = r.FileName,
                Mod = r.Mod,
                Size = FormatSize(r.Size),
                Date = new DateTime(r.MTimeTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                Detail = r.Detail
            });
        }
    }

    private void ExportSecurityReport()
    {
        try
        {
            Directory.CreateDirectory(Services.Paths.ReportsDir);
            var path = Path.Combine(Services.Paths.ReportsDir, "seguranca-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
            File.WriteAllText(path, FileInventory.Report(_mgr.LastRows, Services.Inventory.BaselineDate), new System.Text.UTF8Encoding(false));
            Log(Loc.T("sec.exported", path));
            SystemOps.OpenFolder(Services.Paths.ReportsDir);
        }
        catch (Exception ex) { Log(ex.Message); }
    }

    private async Task AcceptSecurityAsync()
    {
        if (!await Dialogs.Confirm(this, Loc.T("sec.tab"), Loc.T("sec.confirm"))) return;
        _mgr.AcceptInventory();
        RefreshSecurity(false);
        Log(Loc.T("sec.accepted"));
    }

    private void RebuildModView()
    {
        var q = (_modSearch.Text ?? "").Trim();
        int f = _filterBox.SelectedIndex;
        var selected = _modGrid.SelectedItems.Cast<ModEntry>().ToList();
        _modView.Clear();
        foreach (var m in _mgr.Mods)
        {
            if (f == 1 && !m.Enabled) continue;
            if (f == 2 && m.Enabled) continue;
            if (q.Length > 0 && m.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
            _modView.Add(m);
        }
        foreach (var m in selected)
            if (_modView.Contains(m)) _modGrid.SelectedItems.Add(m);
    }

    private async Task RunChecksAsync(bool log)
    {
        _checksCts?.Cancel();
        var cts = new CancellationTokenSource();
        _checksCts = cts;
        var ct = cts.Token;
        await _checkLock.WaitAsync();
        try
        {
            if (ct.IsCancellationRequested) return;
            await Task.Run(() => _mgr.ComputeFastConflicts());
            if (ct.IsCancellationRequested) return;
            if (log) { Log(Loc.T("rt.insidedone")); Log(Loc.T("rt.fastdone")); }
            RefreshFileList();

            await Task.Run(() => _mgr.ComputeDetailedConflicts(ct), ct);
            if (ct.IsCancellationRequested) return;
            if (log) Log(Loc.T("rt.detaildone"));
            RefreshFileList();

            int failed = await Task.Run(() => _mgr.ComputeMd5(ct), ct);
            if (ct.IsCancellationRequested) return;
            if (log) Log(failed == 0 ? Loc.T("rt.md5done") : Loc.T("rt.hashfail"));
            UpdateWarning();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Log(ex.Message); }
        finally { _checkLock.Release(); }
    }

    private void UpdateWarning()
    {
        _warningBtn.IsVisible = _mgr.NeedsRebuild();
    }

    // ------------------------------------------------------------------ lista de arquivos

    private void RefreshFileList()
    {
        _fileView.Clear();
        var q = (_fileSearch.Text ?? "").Trim();
        var sel = SelectedMods();

        FileRow PackageRow(ModEntry mod, PackageInfo pkg, string text)
        {
            _mgr.PackageFlags.TryGetValue(pkg, out var flags);
            return new FileRow
            {
                Text = text,
                FullPath = pkg.FullPath,
                Package = pkg,
                Mod = mod,
                FlagIcon = ModEntry.IconNameFor(flags, _mgr.RedundantPackages.Contains(pkg)),
                Problem = pkg.HasProblem
            };
        }

        if (sel.Count == 1)
        {
            var mod = sel[0];
            var dir = string.IsNullOrEmpty(_subDir) ? mod.FullPath : Path.Combine(mod.FullPath, _subDir);
            if (!Directory.Exists(dir)) { _subDir = ""; dir = mod.FullPath; }
            if (!Directory.Exists(dir)) return;
            if (_subDir.Length > 0)
                _fileView.Add(new FileRow { Text = Loc.T("m.back"), IsUp = true, FullPath = dir });
            var byPath = mod.Packages.ToDictionary(p => p.FullPath, p => p, StringComparer.Ordinal);
            try
            {
                foreach (var d in Directory.EnumerateDirectories(dir).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
                {
                    var n = Path.GetFileName(d);
                    if (q.Length > 0 && n.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                    _fileView.Add(new FileRow { Text = "📁 " + n, IsDir = true, FullPath = d, Mod = mod });
                }
                foreach (var f in Directory.EnumerateFiles(dir).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
                {
                    var n = Path.GetFileName(f);
                    if (q.Length > 0 && n.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                    if (byPath.TryGetValue(f, out var pkg)) _fileView.Add(PackageRow(mod, pkg, n));
                    else _fileView.Add(new FileRow { Text = n, FullPath = f, Mod = mod });
                }
            }
            catch { /* pasta sumiu durante a leitura */ }
            return;
        }

        var scope = sel.Count > 1 ? sel : _mgr.Mods;
        if (sel.Count <= 1 && q.Length == 0) return;
        foreach (var mod in scope)
            foreach (var pkg in mod.Packages)
            {
                var rel = Path.GetRelativePath(mod.FullPath, pkg.FullPath);
                if (q.Length > 0 && (rel.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0
                                     && mod.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0)) continue;
                _fileView.Add(PackageRow(mod, pkg, mod.Name + "/" + rel));
                if (_fileView.Count > 3000) return;
            }
    }

    // ------------------------------------------------------------------ ações de mods

    private void OnModsChanged()
    {
        if (_loading) return;
        _mgr.SaveModList();
        UpdateWarningLater();
        _ = RunChecksAsync(false);
    }

    private void UpdateWarningLater() => _warningBtn.IsVisible = false;

    private void SetEnabled(bool value)
    {
        foreach (var m in SelectedMods()) m.Enabled = value;
        OnModsChanged();
    }

    private async Task MovePriorityAsync(int direction)
    {
        var sel = SelectedMods();
        if (sel.Count == 0 || _loading) return;
        var all = _mgr.Mods;
        var ordered = direction > 0 ? sel.OrderByDescending(m => m.Priority).ToList() : sel.OrderBy(m => m.Priority).ToList();
        foreach (var m in ordered)
        {
            int i = all.IndexOf(m);
            int j = i + direction;
            if (j < 0 || j >= all.Count || sel.Contains(all[j])) continue;
            all.RemoveAt(i);
            all.Insert(j, m);
        }
        _mgr.Renumber();
        _mgr.SaveModList();
        RebuildModView();
        foreach (var m in sel) if (_modView.Contains(m)) _modGrid.SelectedItems.Add(m);
        UpdateWarningLater();
        await RunChecksAsync(false);
    }

    private async Task ShowModInfoAsync(ModEntry mod, PackageInfo? package)
    {
        await new ModWindow(_mgr, mod, package).ShowDialog(this);
    }

    private async Task ShowThumbnailsAsync(List<PackageInfo> packages)
    {
        if (packages.Count == 0)
        {
            await Dialogs.Message(this, Loc.T("m.thumb"), Loc.T("mod.nopackages"));
            return;
        }
        var win = new ThumbnailWindow(packages);
        if (!await win.LoadAsync())
        {
            await Dialogs.Message(this, Loc.T("m.thumb"), Loc.T("mod.nothumb"));
            return;
        }
        await win.ShowDialog(this);
    }

    private async Task RenameModAsync()
    {
        var sel = SelectedMods();
        if (sel.Count != 1) return;
        var mod = sel[0];
        var name = await Dialogs.Prompt(this, Loc.T("m.rename"), Loc.T("inst.name"), mod.Name);
        if (name == null || name == mod.Name) return;
        if (!Profiles.IsValidName(name)) { await Dialogs.Message(this, Loc.T("rt.invalidfolder"), Loc.T("inst.invalid", name)); return; }
        var dest = Path.Combine(Services.Paths.ModsDir, name);
        if (Directory.Exists(dest) || File.Exists(dest)) { await Dialogs.Message(this, Loc.T("inst.existscap"), Loc.T("rt.subexists")); return; }
        try
        {
            Log(Loc.T("rt.renaming", mod.Name, name));
            Directory.Move(mod.FullPath, dest);
            mod.Name = name; // mantém prioridade e estado no modlist.txt
            _mgr.SaveModList();
        }
        catch (Exception ex)
        {
            Log(Loc.T("rt.movefail", mod.Name, ex.Message));
            return;
        }
        await ReloadAsync(false);
    }

    private async Task OpenModInSimPeAsync()
    {
        var sel = SelectedMods();
        if (sel.Count != 1) return;
        var pkgs = sel[0].Packages;
        if (pkgs.Count == 0) { await Dialogs.Message(this, Loc.T("m.simpe"), Loc.T("mod.nopackages")); return; }
        PackageInfo target = pkgs[0];
        if (pkgs.Count > 1)
        {
            var pick = await Dialogs.PickFromList(this, Loc.T("m.simpe"), Loc.T("mod.package"), pkgs.Select(p => p.RelPath.Substring(p.RelPath.IndexOf('/') + 1)));
            if (pick == null) return;
            target = pkgs.First(p => p.RelPath.Substring(p.RelPath.IndexOf('/') + 1) == pick);
        }
        await RunSimPeAsync(target.FullPath);
    }

    private async Task OpenFileInSimPeAsync()
    {
        var r = SelectedFiles().FirstOrDefault(f => f.Package != null);
        if (r == null) { await Dialogs.Message(this, Loc.T("m.simpe"), Loc.T("mod.nopkgfile")); return; }
        await RunSimPeAsync(r.FullPath);
    }

    private async Task RunSimPeAsync(string packagePath)
    {
        var exe = Services.Settings.SimPeExecutablePath;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe))
        {
            await Dialogs.Message(this, Loc.T("m.simpe"), Loc.T("mod.simpenotset"));
            return;
        }
        try { SystemOps.OpenInSimPe(packagePath); }
        catch (Exception ex) { await Dialogs.Message(this, Loc.T("m.simpe"), Loc.T("mod.simpefail", ex.Message)); }
    }

    private async Task CreateEmptyModAsync()
    {
        var baseName = "New Mod";
        var name = baseName;
        for (int i = 2; Directory.Exists(Path.Combine(Services.Paths.ModsDir, name)); i++) name = $"{baseName} ({i})";
        try { Directory.CreateDirectory(Path.Combine(Services.Paths.ModsDir, name)); }
        catch (Exception ex) { await Dialogs.Message(this, Loc.T("m.createmod"), Loc.T("inst.nofolder") + ": " + ex.Message); return; }
        await ReloadAsync(false);
    }

    private async Task DeleteModsAsync()
    {
        var sel = SelectedMods();
        if (sel.Count == 0) return;
        var list = "\n\n" + string.Join("\n", sel.Select(m => "  " + m.Name));
        if (!await Dialogs.Confirm(this, Loc.T("rt.delmodscap"), Loc.T("rt.delmodsconfirm", list))) return;
        foreach (var m in sel)
        {
            try
            {
                Log(Loc.T("rt.delfolder") + m.FullPath);
                Directory.Delete(m.FullPath, true);
            }
            catch (Exception ex) { Log(Loc.T("rt.delfilefail", m.FullPath, ex.Message)); }
        }
        await ReloadAsync(false);
    }

    // ------------------------------------------------------------------ ações de arquivos

    private async Task NewSubfolderAsync()
    {
        var sel = SelectedMods();
        if (sel.Count != 1) return;
        var name = await Dialogs.Prompt(this, Loc.T("m.newsub"), Loc.T("rt.entersub"));
        if (name == null) return;
        if (!Profiles.IsValidName(name)) { await Dialogs.Message(this, Loc.T("m.newsub"), Loc.T("rt.invalidname")); return; }
        var path = Path.Combine(sel[0].FullPath, _subDir, name);
        if (Directory.Exists(path) || File.Exists(path)) { await Dialogs.Message(this, Loc.T("m.newsub"), Loc.T("rt.subexists")); return; }
        try { Directory.CreateDirectory(path); }
        catch (Exception ex) { await Dialogs.Message(this, Loc.T("m.newsub"), Loc.T("rt.subfail", ex.Message)); return; }
        RefreshFileList();
    }

    private async Task MoveFilesAsync()
    {
        var files = SelectedFiles().Where(f => !f.IsUp).ToList();
        var sel = SelectedMods();
        if (files.Count == 0) return;
        var others = _mgr.Mods.Where(m => !sel.Contains(m) || sel.Count != 1).Select(m => m.Name).ToList();
        if (sel.Count == 1) others = _mgr.Mods.Where(m => m != sel[0]).Select(m => m.Name).ToList();
        if (others.Count == 0) { await Dialogs.Message(this, Loc.T("m.moveto"), Loc.T("rt.noothermods")); return; }
        var dest = await Dialogs.PickFromList(this, Loc.T("rt.moveto"), Loc.T("rt.pickmod"), others);
        if (dest == null) return;
        var destDir = Path.Combine(Services.Paths.ModsDir, dest);
        foreach (var f in files)
        {
            try
            {
                var target = Path.Combine(destDir, Path.GetFileName(f.FullPath));
                if (f.IsDir) Directory.Move(f.FullPath, target);
                else File.Move(f.FullPath, target);
            }
            catch (Exception ex) { Log(Loc.T("rt.movefail", f.FullPath, ex.Message)); }
        }
        await ReloadAsync(true);
    }

    private async Task DeleteFilesAsync()
    {
        var files = SelectedFiles().Where(f => !f.IsUp).ToList();
        if (files.Count == 0) return;
        var list = "\n\n" + string.Join("\n", files.Take(25).Select(f => "  " + Path.GetFileName(f.FullPath)))
                   + (files.Count > 25 ? "\n  ..." : "");
        if (!await Dialogs.Confirm(this, Loc.T("rt.delfilescap"), Loc.T("rt.delfilesconfirm", list))) return;
        foreach (var f in files)
        {
            try
            {
                if (f.IsDir) { Log(Loc.T("rt.delfolder") + f.FullPath); Directory.Delete(f.FullPath, true); }
                else { Log(Loc.T("rt.delfile") + f.FullPath); File.Delete(f.FullPath); }
            }
            catch (Exception ex) { Log(Loc.T("rt.delfilefail", f.FullPath, ex.Message)); }
        }
        await ReloadAsync(true);
    }

    // ------------------------------------------------------------------ botões

    private async Task InstallAsync()
    {
        var picked = await Dialogs.PickFiles(this, Loc.T("tip.install"), Loc.T("inst.pick"),
            new[] { "*.package", "*.PACKAGE", "*.sims2pack", "*.zip", "*.rar", "*.7z", "*.ZIP", "*.RAR", "*.7Z" }, true);
        if (picked.Count == 0) return;

        var temp = Installer.NewTempDir();
        SetBusy(true, "");
        List<(string Full, string Rel)> files;
        try
        {
            var progress = new Progress<string>(t => _progressLabel.Text = t);
            files = await Task.Run(() => Installer.Prepare(picked, temp, progress));
        }
        finally { SetBusy(false); }

        if (files.Count == 0)
        {
            Installer.DeleteTemp(temp);
            await Dialogs.Message(this, Loc.T("inst.title"), Loc.T("inst.nofile"));
            return;
        }

        var win = new InstallWindow(files, picked[0]);
        await win.ShowDialog(this);
        Installer.DeleteTemp(temp);
        if (win.Installed) await ReloadAsync(false);
    }

    private async Task OpenSettingsAsync()
    {
        var win = new SettingsWindow();
        await win.ShowDialog(this);
        if (win.UiChanged) { ReopenMain(); return; }
        if (win.BuildSettingsChanged) UpdateWarning();
    }

    private async Task OpenProfilesAsync()
    {
        await new ProfileWindow().ShowDialog(this);
        FillProfiles();
        await ReloadAsync(false);
    }

    private async Task ClearCachesAsync()
    {
        var s = Services.Settings;
        var docs = s.DocumentsFolderPath;
        if (string.IsNullOrWhiteSpace(docs))
        {
            await Dialogs.Message(this, Loc.T("rt.invalidfolder"), Loc.T("rt.nodocs"));
            return;
        }
        if (!Directory.Exists(docs))
        {
            await Dialogs.Message(this, Loc.T("rt.invalidfolder"), Loc.T("rt.nofolder", docs));
            return;
        }
        var removed = await Task.Run(() => CacheCleaner.Run(docs, s));
        foreach (var r in removed) Log(Loc.T("rt.delfile") + r);
        if (s.GetBool("ClearS2moCache", false))
        {
            Services.Cache.Clear();
            Log(Loc.T("rt.s2mocachecleared"));
        }
        Log(Loc.T("rt.cachecleared", removed.Count));
    }

    private async Task<bool> BuildAsync()
    {
        if (_loading) return false;
        var s = Services.Settings;
        var docs = s.DocumentsFolderPath;
        if (string.IsNullOrWhiteSpace(docs))
        {
            await Dialogs.Message(this, Loc.T("rt.invalidfolder"), Loc.T("rt.nodocsmerge"));
            return false;
        }
        if (!Directory.Exists(docs))
        {
            await Dialogs.Message(this, Loc.T("rt.invalidfolder"), Loc.T("rt.nofolder", docs));
            return false;
        }

        _loading = true;
        await _checkLock.WaitAsync();
        try
        {
            _checksCts?.Cancel();

            SetBusy(true, Loc.T("rt.buildstart"));
            Log(Loc.T("rt.buildstart"));
            var enabled = _mgr.Mods.Where(m => m.Enabled).OrderBy(m => m.Priority).ToList();
            if (!enabled.Any(m => m.Packages.Count > 0))
                Log(Loc.T("rt.nofiles"));

            if (_mgr.ComputeBuildState() == null)
                await Task.Run(() => _mgr.ComputeMd5(CancellationToken.None));
            var state = _mgr.ComputeBuildState();
            if (state == null)
            {
                Log(Loc.T("rt.hashfail"));
                return false;
            }

            var outDir = Path.Combine(docs, "Downloads", s.BuildFolderName);
            long limit = Math.Max(1, s.BuildSizeLimit) * 1024L * 1024L;
            var progress = new Progress<string>(t => _progressLabel.Text = t);
            var res = await Task.Run(() => Merger.Build(enabled, outDir, limit, progress, CancellationToken.None));
            _mgr.SaveBuildState(state);
            Log(Loc.T("rt.builtin", res.ResourcesOut, res.PackagesOut));
            Log(Loc.T("rt.outdir", outDir));
            Log(Loc.T("rt.buildfinish", res.Ms, res.PackagesIn));
            return true;
        }
        catch (Exception ex)
        {
            Log(ex.Message);
            return false;
        }
        finally
        {
            _checkLock.Release();
            _loading = false;
            SetBusy(false);
            UpdateWarning();
        }
    }

    private async Task PlayAsync()
    {
        var s = Services.Settings;
        if (string.IsNullOrWhiteSpace(s.LaunchCommand))
        {
            if (string.IsNullOrWhiteSpace(s.GameExecutablePath))
            {
                await Dialogs.Message(this, Loc.T("tip.settings"), Loc.T("rt.noplayexe"));
                return;
            }
            if (!File.Exists(s.GameExecutablePath) && !Directory.Exists(s.GameExecutablePath)) // .app do macOS é uma pasta
            {
                await Dialogs.Message(this, Loc.T("tip.settings"), Loc.T("rt.nofolder", s.GameExecutablePath));
                return;
            }
        }

        if (_mgr.NeedsRebuild())
        {
            var c = await Dialogs.Ask(this, Loc.T("rt.outdated"), Loc.T("rt.startnorebuild"), true);
            if (c == Choice.Cancel) return;
            if (c == Choice.No && !await BuildAsync()) return;
        }

        try
        {
            SystemOps.StartGame();
            Log(Loc.T("rt.gamestarted"));
        }
        catch (Exception ex)
        {
            await Dialogs.Message(this, Loc.T("play"), Loc.T("rt.startfail") + ": " + ex.Message);
        }
    }
}
