using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using S2MOLibrary;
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
    public string? FlagKind { get; set; }
    public string FlagText { get; set; } = "";
    public bool Problem { get; set; }
    public bool IsPackage => Package != null;
}

public sealed class StartupPreload
{
    public required ModManager Manager { get; init; }
    public ModManager.LoadStats? FastStats { get; init; }
    public ModManager.LoadStats? DiskStats { get; init; }
    public string? LoadError { get; init; }
}

public sealed class MainWindow : Window
{
    private readonly ModManager _mgr;
    private readonly StartupPreload? _preload;
    private readonly ObservableCollection<ModEntry> _modView = new();
    private readonly ObservableCollection<FileRow> _fileView = new();
    private readonly ObservableCollection<string> _logLines = new();
    private readonly SemaphoreSlim _checkLock = new(1, 1);
    private CancellationTokenSource? _checksCts;

    private ListBox _modGrid = null!, _fileGrid = null!;
    private TextBox _modSearch = null!, _fileSearch = null!;
    private ComboBox _filterBox = null!, _profileBox = null!;
    private Button _warningBtn = null!, _playBtn = null!;
    private ScrollViewer _logScroll = null!;
    private ProgressBar _progress = null!;
    private TextBlock _progressLabel = null!;
    private readonly ObservableCollection<SecurityRow> _secView = new();
    private ListBox _secGrid = null!;
    private TextBlock _secSummary = null!;
    private ComboBox _secFilter = null!;
    private ShellParts _parts = null!;
    /// <summary>Modo --screenshots: mostra dados de exemplo em vez de ler as pastas do jogo.</summary>
    public bool DemoMode { get; set; }
    private string _subDir = "";
    private bool _loading;
    private FolderWatcher? _watcher;
    private bool _suppressProfileEvent;

    public MainWindow() : this(null) { }

    public MainWindow(StartupPreload? preload)
    {
        _preload = preload;
        _mgr = preload?.Manager ?? new ModManager();
        var s = Services.Settings;
        Title = Loc.T("main.title", AppInfo.FullVersion);
        Icon = AppTheme.AppIcon();
        // Sempre abre em modo janela (nunca maximizado/tela cheia); tamanho salvo é limitado à tela.
        Width = Math.Max(980, s.GetInt("WindowWidth", 1280));
        Height = Math.Max(640, s.GetInt("WindowHeight", 800));
        MinWidth = 980;
        MinHeight = 640;
        WindowState = WindowState.Normal;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Opened += (_, _) => FitToScreen();

        Content = BuildLayoutSafe();

        void OnLogLine(string line) => Dispatcher.UIThread.Post(() => AddLogLine(line));
        Services.Log.LineAdded += OnLogLine;
        Opened += async (_, _) => await StartupAsync();
        Closed += (_, _) =>
        {
            Services.Log.LineAdded -= OnLogLine;
            _checksCts?.Cancel();
            _watcher?.Dispose();
        };
        Closing += (_, _) => { if (!DemoMode) SaveWindowState(); };
    }

    // ------------------------------------------------------------------ layout

    private static SolidColorBrush Br(Color c) => new(c);

    /// <summary>Monta a janela no tema escolhido; se algo falhar, usa o layout simples e registra o erro.</summary>
    private Control BuildLayoutSafe()
    {
        try
        {
            return BuildLayout();
        }
        catch (Exception ex)
        {
            S2MOLibrary.S2Theme.UseFallback = true;
            try { Services.Log.Write("Tema " + AppTheme.CurrentTheme + ": " + ex.Message); } catch { }
            return BuildLayout();
        }
    }

    private Control BuildLayout()
    {
        var parts = new ShellParts
        {
            PlayText = Loc.T("play"),
            PlayClick = async () => await PlayAsync(),
            WarningClick = async () => await BuildAsync(),
            WarningTip = Loc.T("tip.warning"),
            AppName = "S2MO",
            AppSub = "Mod Organizer",
            AppIcon = AppTheme.AppHeaderBitmap(),
            VersionText = "Sims 2 Mod Organizer (S2MO) v" + AppInfo.FullVersion,
            PageTitle = Loc.T("ui.mymods"),
            ProfileLabel = Loc.T("profile"),
            ModsTitle = Loc.T("mods"),
            FilesTitle = Loc.T("files"),
            SecurityTitle = Loc.T("sec.tab"),
            LogTitle = Loc.T("log"),
            ModHeaders = new[] { Loc.T("col.mod"), Loc.T("col.priority"), Loc.T("col.flags") },
            FileHeaders = new[] { Loc.T("col.file"), Loc.T("col.flag") },
            LogLines = _logLines
        };
        _parts = parts;

        // barra de ferramentas
        parts.Tools.Add(new ToolAction { Id = "about", Tip = Loc.T("tip.about"), Label = Loc.T("tip.about"), Click = async () => await new AboutWindow().ShowDialog(this) });
        parts.Tools.Add(new ToolAction { Id = "install", Tip = Loc.T("tip.install"), Label = Loc.T("tip.install"), Click = async () => await InstallAsync() });
        parts.Tools.Add(new ToolAction { Id = "settings", Tip = Loc.T("tip.settings"), Label = Loc.T("tip.settings"), Click = async () => await OpenSettingsAsync() });
        parts.Tools.Add(new ToolAction { Id = "profiles", Tip = Loc.T("tip.profiles"), Label = Loc.T("tip.profiles"), Click = async () => await OpenProfilesAsync() });
        parts.Tools.Add(new ToolAction { Id = "folder", Tip = Loc.T("tip.folder"), Label = Loc.T("tip.folder"), Flyout = BuildFolderMenu() });
        parts.Tools.Add(new ToolAction { Id = "clear", Tip = Loc.T("tip.clear"), Label = Loc.T("tip.clear"), Click = async () => await ClearCachesAsync() });
        parts.Tools.Add(new ToolAction { Id = "refresh", Tip = Loc.T("tip.refresh"), Label = Loc.T("tip.refresh"), Click = async () => await ReloadAsync(true) });
        parts.Tools.Add(new ToolAction { Id = "build", Tip = Loc.T("tip.build"), Label = Loc.T("tip.build"), Click = async () => await BuildAsync() });
        parts.Tools.Add(new ToolAction { Id = "update", Tip = Loc.T("tip.update"), Label = Loc.T("tip.update"), Click = async () => await CheckUpdatesAsync() });

        // perfil
        _profileBox = new ComboBox();
        _profileBox.SelectionChanged += async (_, _) =>
        {
            if (_suppressProfileEvent || _profileBox.SelectedItem is not string p) return;
            if (p == Services.Settings.Profile) return;
            Services.Settings.Profile = p;
            Services.Settings.Save();
            await ReloadAsync(false);
        };

        // lista de mods
        _modSearch = new TextBox { Watermark = Loc.T("search.mods") };
        _modSearch.TextChanged += (_, _) => RebuildModView();
        _filterBox = new ComboBox
        {
            ItemsSource = new[] { Loc.T("filter.all"), Loc.T("filter.checked"), Loc.T("filter.unchecked") },
            SelectedIndex = 0,
            MinWidth = 130
        };
        _filterBox.SelectionChanged += (_, _) => RebuildModView();
        _modGrid = BuildModGrid();

        // lista de arquivos
        _fileSearch = new TextBox { Watermark = Loc.T("search.files") };
        _fileSearch.TextChanged += (_, _) => RefreshFileList();
        _fileGrid = BuildFileGrid();

        parts.ProfileBox = _profileBox;
        parts.ModSearch = _modSearch;
        parts.ModFilter = _filterBox;
        parts.ModList = _modGrid;
        parts.FileSearch = _fileSearch;
        parts.FileList = _fileGrid;
        parts.SecurityContent = BuildSecurityTab();

        var content = S2MOLibrary.S2Theme.BuildShell(parts);
        _warningBtn = parts.WarningButton!;
        _playBtn = parts.PlayButton!;
        _logScroll = parts.LogScroll!;
        _progress = parts.Progress!;
        _progressLabel = parts.ProgressLabel!;
        return content;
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

    private static TextBlock Cell(string text, double size = 13, bool bold = false, bool muted = false, bool mono = false)
    {
        var p = S2MOLibrary.S2Theme.P;
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
            Foreground = Br(muted ? p.Muted : p.Text),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        if (mono) t.FontFamily = new FontFamily("Cascadia Mono,Consolas,Menlo,DejaVu Sans Mono,monospace");
        return t;
    }

    private ListBox BuildModGrid()
    {
        var list = new ListBox
        {
            ItemsSource = _modView,
            SelectionMode = SelectionMode.Multiple,
            ItemTemplate = new FuncDataTemplate<ModEntry>((m, _) =>
            {
                var p = S2MOLibrary.S2Theme.P;
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions(ShellParts.ModColumns), Height = p.RowHeight, Margin = new Thickness(8, 0), Background = Brushes.Transparent };

                var cb = S2MOLibrary.S2Ui.Check();
                cb.Bind(CheckBox.IsCheckedProperty, new Binding("Enabled") { Mode = BindingMode.TwoWay });
                cb.Click += (_, _) => OnModsChanged();
                g.Children.Add(cb);

                var name = Cell("", 14, true);
                name.Bind(TextBlock.TextProperty, new Binding("Name"));
                var sub = Cell("", 11.5, false, true);
                sub.Bind(TextBlock.TextProperty, new Binding("PackageCountText"));
                var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1, Margin = new Thickness(2, 0, 6, 0) };
                col.Children.Add(name);
                col.Children.Add(sub);
                Grid.SetColumn(col, 1);
                g.Children.Add(col);

                var prio = Cell("", 13, true, true);
                prio.Bind(TextBlock.TextProperty, new Binding("Priority"));
                Grid.SetColumn(prio, 2);
                g.Children.Add(prio);

                var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
                var flag = new S2MOLibrary.S2FlagChip();
                flag.Bind(S2MOLibrary.S2FlagChip.KindProperty, new Binding("FlagKind"));
                flag.Bind(S2MOLibrary.S2FlagChip.LabelProperty, new Binding("FlagText"));
                var prob = new S2MOLibrary.S2FlagChip("minus", Loc.T("flag.problem"));
                prob.Bind(Visual.IsVisibleProperty, new Binding("HasProblem"));
                chips.Children.Add(flag);
                chips.Children.Add(prob);
                Grid.SetColumn(chips, 3);
                g.Children.Add(chips);
                return g;
            })
        };
        S2MOLibrary.S2Ui.StyleList(list);

        list.SelectionChanged += (_, _) => { _subDir = ""; RefreshFileList(); };
        list.DoubleTapped += async (_, e) =>
        {
            if (e.Source is Control c && c.FindAncestorOfType<CheckBox>() != null) return;
            if (list.SelectedItem is ModEntry m) await ShowModInfoAsync(m, null);
        };
        // tunnel: o ListBox também usa as setas e o espaço para selecionar
        list.AddHandler(InputElement.KeyDownEvent, async (object? _, KeyEventArgs e) =>
        {
            bool cmdKey = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta); // Ctrl ou Cmd (Mac)
            if (cmdKey && e.Key == Key.Up) { await MovePriorityAsync(+1); e.Handled = true; }
            else if (cmdKey && e.Key == Key.Down) { await MovePriorityAsync(-1); e.Handled = true; }
            else if (e.Key == Key.Space)
            {
                var sel = SelectedMods();
                if (sel.Count > 0) { bool to = !sel[0].Enabled; foreach (var m in sel) m.Enabled = to; OnModsChanged(); e.Handled = true; }
            }
        }, RoutingStrategies.Tunnel);
        list.ContextMenu = BuildModMenu();
        return list;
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

    private ListBox BuildFileGrid()
    {
        var list = new ListBox
        {
            ItemsSource = _fileView,
            SelectionMode = SelectionMode.Multiple,
            ItemTemplate = new FuncDataTemplate<FileRow>((r, _) =>
            {
                var p = S2MOLibrary.S2Theme.P;
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions(ShellParts.FileColumns), Height = Math.Max(36, p.RowHeight - 8), Margin = new Thickness(8, 0), Background = Brushes.Transparent };
                var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
                if (r != null && (r.IsDir || r.IsUp)) left.Children.Add(new S2MOLibrary.S2Icon("folder", 16, Br(p.Accent)));
                left.Children.Add(Cell(r?.Text ?? "", 13, false, false, r != null && r.IsPackage));
                g.Children.Add(left);
                var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
                if (r != null)
                {
                    if (r.FlagKind != null) chips.Children.Add(new S2MOLibrary.S2FlagChip(r.FlagKind, r.FlagText));
                    if (r.Problem) chips.Children.Add(new S2MOLibrary.S2FlagChip("minus", Loc.T("flag.problem")));
                }
                Grid.SetColumn(chips, 1);
                g.Children.Add(chips);
                return g;
            })
        };
        S2MOLibrary.S2Ui.StyleList(list);

        list.DoubleTapped += async (_, _) =>
        {
            if (list.SelectedItem is not FileRow r) return;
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
        list.ContextMenu = menu;
        return list;
    }

    // ------------------------------------------------------------------ início

    private async Task StartupAsync()
    {
        if (DemoMode) { LoadDemo(); return; }
        var s = Services.Settings;
        if (s.GetString("Configured") != "1")
        {
            var dlg = new StartupWindow();
            await dlg.ShowDialog(this);
            if (dlg.Accepted)
            {
                s.SetString("Configured", "1");
                s.Save();
                if (dlg.LanguageChanged || dlg.ThemeChanged) { ReopenMain(); return; }
            }
        }
        FillProfiles();
        if (_preload != null)
            ApplyPreloaded(_preload);
        else
            await ReloadAsync(false);
        StartWatcher();
    }

    private void ApplyPreloaded(StartupPreload pre)
    {
        if (pre.LoadError != null)
        {
            Log(Loc.T("rt.loadfail") + ": " + pre.LoadError);
            RefreshFileList();
            return;
        }
        if (pre.FastStats != null)
            Log(Loc.T("rt.fastload", pre.FastStats.Mods, pre.FastStats.Packages, pre.FastStats.Ms));

        RebuildModView();
        RefreshSecurity(true);
        if (pre.DiskStats != null)
            Log(Loc.T("rt.scandone", pre.DiskStats.Mods, pre.DiskStats.Packages, pre.DiskStats.Ms, pre.DiskStats.FromCache));

        foreach (var m in _mgr.Mods)
            foreach (var p in m.Packages)
            {
                if (p.Error != null) Log(p.Error + " - " + p.FullPath);
                foreach (var w in p.Warnings) Log(w + " - " + p.FullPath);
            }

        RefreshFileList();
        _ = RunChecksAsync(true);
    }

    /// <summary>Dados de exemplo para conferir o visual dos temas (usado por --screenshots).</summary>
    private void LoadDemo()
    {
        var mods = new[]
        {
            "Cabelos|42|ok", "Roupas|96|minus", "Skins e Pele|18|ok", "Maquiagem|27|ok", "Objetos de Compra|310|plus",
            "Mobília e Construção|184|ok", "Gameplay|23|both", "Correções|9|plus", "Overrides|31|gray", "Lotes|57|ok",
            "Vizinhanças|6|ok", "Interface|12|minus", "Meus Sims|88|ok", "Pacotes de Teste|4|gray"
        };
        _modView.Clear();
        int i = 0;
        foreach (var line in mods)
        {
            var f = line.Split('|');
            var m = new ModEntry { Name = f[0], Enabled = i != 3 && i != 12, Priority = i };
            m.Packages = Enumerable.Range(0, int.Parse(f[1])).Select(_ => new PackageInfo()).ToList();
            switch (f[2])
            {
                case "plus": m.Flags = ConflictFlag.Overwrites; break;
                case "minus": m.Flags = ConflictFlag.Overwritten; break;
                case "both": m.Flags = ConflictFlag.Overwrites | ConflictFlag.Overwritten; break;
                case "gray": m.Flags = ConflictFlag.Overwrites; m.Redundant = true; break;
            }
            if (i == 11) m.HasProblem = true;
            _modView.Add(m);
            i++;
        }
        _suppressProfileEvent = true;
        _profileBox.ItemsSource = new[] { "Default" };
        _profileBox.SelectedIndex = 0;
        _suppressProfileEvent = false;
        _modGrid.SelectedItems?.Add(_modView[1]);

        FileRow F(string name, string? kind)
        {
            var fl = kind == "plus" ? ConflictFlag.Overwrites : kind == "minus" ? ConflictFlag.Overwritten : kind == "both" ? (ConflictFlag.Overwrites | ConflictFlag.Overwritten) : kind == "gray" ? ConflictFlag.Overwrites : ConflictFlag.None;
            return new FileRow
            {
                Text = name,
                Package = new PackageInfo(),
                FlagKind = ModEntry.KindFor(fl, kind == "gray"),
                FlagText = ModEntry.TextFor(fl, kind == "gray")
            };
        }
        _fileView.Clear();
        foreach (var (n, k) in new (string, string?)[]
                 {
                     ("cep-extra-v3.package", null), ("AL_FreeTimeFix_v2.package", "plus"), ("Hair_WavyBob_Black.package", null),
                     ("Hair_WavyBob_Brown.package", "gray"), ("Tiled_Floor_Set01.package", null), ("UI_Neighborhood_Skin.package", "minus"),
                     ("Sweater_Set04_Teal.package", null), ("Gameplay_NoAutoWoohoo.package", "both"), ("Skintone_Fair_Default.package", "plus"),
                     ("Counter_Marble_Recolor.package", null), ("Lot_CornerCafe.package", null), ("Eyes_Default_Replace.package", "minus")
                 })
            _fileView.Add(F(n, k));

        _secView.Clear();
        foreach (var (st, kind, file, mod, size, date, detail) in new[]
                 {
                     (Loc.T("sec.ok"), "plus", "Hair_WavyBob_Black.package", "Cabelos", "2,4 MB", "2026-10-03 18:20", ""),
                     (Loc.T("sec.new"), "new", "cep-extra-v3.package", "Correções", "118 KB", "2026-12-11 09:41", ""),
                     (Loc.T("sec.changed"), "both", "UI_Neighborhood_Skin.package", "Interface", "5,1 MB", "2026-12-09 22:05", "size"),
                     (Loc.T("sec.missing"), "gray", "OldFix_Bathroom.package", "Correções", "", "", "-"),
                     (Loc.T("sec.corrupt"), "minus", "Sweater_Set04_Teal.package", "Roupas", "1,2 MB", "2026-11-28 14:12", "DBPF"),
                     (Loc.T("sec.ok"), "plus", "Counter_Marble_Recolor.package", "Objetos de Compra", "860 KB", "2026-09-14 11:00", ""),
                     (Loc.T("sec.ok"), "plus", "Lot_CornerCafe.package", "Lotes", "3,3 MB", "2026-08-30 16:45", "")
                 })
            _secView.Add(new SecurityRow { Kind = kind, Status = st, File = file, Mod = mod, Size = size, Date = date, Detail = detail });
        _secSummary.Text = Loc.T("sec.summary", 214, 209, 1, 1, 1, 1);
        _parts.SetSecurityTabTitle?.Invoke(Loc.T("sec.tab") + " (3)");

        _warningBtn.IsVisible = true;
        _logLines.Clear();
        foreach (var l in new[]
                 {
                     "00:12:41  " + Loc.T("rt.fastdone"), "00:12:44  " + Loc.T("rt.insidedone"),
                     "00:12:49  " + Loc.T("rt.detaildone"), "00:12:50  " + Loc.T("rt.md5done")
                 })
            _logLines.Add(l);
        _parts.SetStats?.Invoke(new ShellStats
        {
            EnabledMods = 12, TotalMods = 14, Packages = 1284, ConflictMods = 5, RedundantMods = 2,
            FilesTotal = 214, FilesOk = 209, BuildPending = true, Profile = "Default"
        });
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

    private List<ModEntry> SelectedMods() => _modGrid.SelectedItems?.OfType<ModEntry>().ToList() ?? new();
    private List<FileRow> SelectedFiles() => _fileGrid.SelectedItems?.OfType<FileRow>().ToList() ?? new();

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
        if (names.Count == 0 || _modGrid.SelectedItems == null) return;
        foreach (var m in _modView)
            if (names.Contains(m.Name)) _modGrid.SelectedItems.Add(m);
    }

    // ------------------------------------------------------------------ aba Segurança

    private sealed class SecurityRow
    {
        public string Kind { get; set; } = "plus";
        public string Status { get; set; } = "";
        public string File { get; set; } = "";
        public string Mod { get; set; } = "";
        public string Size { get; set; } = "";
        public string Date { get; set; } = "";
        public string Detail { get; set; } = "";
    }

    private const string SecColumns = "96,3*,2*,64,116,2*";

    private static string KindOf(FileStatus st) => st switch
    {
        FileStatus.Ok => "plus",
        FileStatus.New => "new",
        FileStatus.Changed => "both",
        FileStatus.Missing => "gray",
        _ => "minus"
    };

    private Control BuildSecurityTab()
    {
        var p = S2MOLibrary.S2Theme.P;
        _secSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13, Foreground = Br(p.Muted), Margin = new Thickness(0, 10, 0, 2) };
        var hint = new TextBlock { Text = Loc.T("sec.hint"), TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = Br(p.Faint), Margin = new Thickness(0, 0, 0, 8) };

        _secFilter = new ComboBox
        {
            ItemsSource = new[] { Loc.T("sec.filter.problems"), Loc.T("sec.filter.all") },
            SelectedIndex = 0,
            MinWidth = 170,
            Height = 36
        };
        _secFilter.SelectionChanged += (_, _) => RefreshSecurity(false);

        var verify = S2MOLibrary.S2Ui.Btn(Loc.T("sec.verify"), "s2primary");
        verify.Click += async (_, _) => await ReloadAsync(true);
        var export = S2MOLibrary.S2Ui.Btn(Loc.T("sec.export"), "s2flat");
        export.Click += (_, _) => ExportSecurityReport();
        var accept = S2MOLibrary.S2Ui.Btn(Loc.T("sec.accept"), "s2flat");
        accept.Click += async (_, _) => await AcceptSecurityAsync();

        var bar = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        foreach (var c in new Control[] { verify, export, accept, _secFilter })
        {
            c.Margin = new Thickness(0, 0, 8, 6);
            bar.Children.Add(c);
        }

        var header = S2MOLibrary.S2Ui.ListHeader(SecColumns,
            Loc.T("sec.col.status"), Loc.T("sec.col.file"), Loc.T("sec.col.mod"), Loc.T("sec.col.size"), Loc.T("sec.col.date"), Loc.T("sec.col.detail"));

        _secGrid = new ListBox
        {
            ItemsSource = _secView,
            SelectionMode = SelectionMode.Multiple,
            ItemTemplate = new FuncDataTemplate<SecurityRow>((r, _) =>
            {
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions(SecColumns), Height = Math.Max(36, p.RowHeight - 8), Margin = new Thickness(8, 0), Background = Brushes.Transparent };
                if (r == null) return g;
                var chip = new S2MOLibrary.S2FlagChip(r.Kind, r.Status);
                g.Children.Add(chip);
                void Put(Control c, int col) { c.Margin = new Thickness(col == 1 ? 0 : 4, 0, 6, 0); Grid.SetColumn(c, col); g.Children.Add(c); }
                Put(Cell(r.File, 12, false, false, true), 1);
                Put(Cell(r.Mod, 13, true), 2);
                Put(Cell(r.Size, 12, false, true), 3);
                Put(Cell(r.Date, 12, false, true), 4);
                Put(Cell(r.Detail, 12, false, true), 5);
                return g;
            })
        };
        S2MOLibrary.S2Ui.StyleList(_secGrid);

        var top = new StackPanel();
        top.Children.Add(_secSummary);
        top.Children.Add(hint);
        top.Children.Add(bar);
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*") };
        grid.Children.Add(top);
        Grid.SetRow(header, 1);
        grid.Children.Add(header);
        Grid.SetRow(_secGrid, 2);
        grid.Children.Add(_secGrid);
        return grid;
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
        _parts.SetSecurityTabTitle?.Invoke(problems > 0 ? $"{Loc.T("sec.tab")} ({problems})" : Loc.T("sec.tab"));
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
                Kind = KindOf(r.Status),
                Status = FileInventory.StatusText(r.Status),
                File = r.FileName,
                Mod = r.Mod,
                Size = FormatSize(r.Size),
                Date = new DateTime(r.MTimeTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                Detail = r.Detail
            });
        }
        UpdateStats();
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
        var selected = SelectedMods();
        _modView.Clear();
        foreach (var m in _mgr.Mods)
        {
            if (f == 1 && !m.Enabled) continue;
            if (f == 2 && m.Enabled) continue;
            if (q.Length > 0 && m.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
            _modView.Add(m);
        }
        if (_modGrid.SelectedItems != null)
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
        UpdateStats();
    }

    /// <summary>Atualiza os cartões de resumo (mods ativos, pacotes, conflitos, integridade).</summary>
    private void UpdateStats()
    {
        if (_parts?.SetStats == null) return;
        try
        {
            var mods = _mgr.Mods;
            var rows = _mgr.LastRows;
            _parts.SetStats(new ShellStats
            {
                EnabledMods = mods.Count(m => m.Enabled),
                TotalMods = mods.Count,
                Packages = mods.Sum(m => m.Packages.Count),
                ConflictMods = mods.Count(m => m.Flags != ConflictFlag.None && !m.Redundant),
                RedundantMods = mods.Count(m => m.Flags != ConflictFlag.None && m.Redundant),
                FilesTotal = rows.Count,
                FilesOk = rows.Count(r => r.Status == FileStatus.Ok),
                BuildPending = _warningBtn != null && _warningBtn.IsVisible,
                Profile = Services.Settings.Profile
            });
        }
        catch { }
    }

    // ------------------------------------------------------------------ lista de arquivos

    private void RefreshFileList()
    {
        if (DemoMode) return;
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
                FlagKind = ModEntry.KindFor(flags, _mgr.RedundantPackages.Contains(pkg)),
                FlagText = ModEntry.TextFor(flags, _mgr.RedundantPackages.Contains(pkg)),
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
                    _fileView.Add(new FileRow { Text = n, IsDir = true, FullPath = d, Mod = mod });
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

    private void UpdateWarningLater() { _warningBtn.IsVisible = false; UpdateStats(); }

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
        if (_modGrid.SelectedItems != null)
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

    private async Task CheckUpdatesAsync()
    {
        if (_loading) return;
        SetBusy(true, Loc.T("upd.checking"));
        Log(Loc.T("upd.checking"));
        UpdateCheckResult check;
        try
        {
            check = await Updater.CheckAsync();
        }
        finally
        {
            SetBusy(false);
        }

        if (check.ErrorMessage != null)
        {
            Log(Loc.T("upd.error", check.ErrorMessage));
            await Dialogs.Message(this, Loc.T("upd.title"), Loc.T("upd.error", check.ErrorMessage));
            return;
        }
        if (!check.HasRelease || check.Release == null)
        {
            await Dialogs.Message(this, Loc.T("upd.title"), Loc.T("upd.noreleases"));
            return;
        }
        if (!check.IsUpdateAvailable)
        {
            await Dialogs.Message(this, Loc.T("upd.title"), Loc.T("upd.uptodate", "v" + AppInfo.FullVersion));
            return;
        }

        var rel = check.Release;
        var notes = string.IsNullOrWhiteSpace(rel.Body) ? "" : rel.Body.Trim();
        if (notes.Length > 400) notes = notes[..400].TrimEnd() + "...";

        if (Updater.IsDevelopmentBuild())
        {
            if (await Dialogs.Confirm(this, Loc.T("upd.title"), Loc.T("upd.devbuild", rel.Title, "v" + AppInfo.FullVersion)))
                SystemOps.OpenUrl(rel.HtmlUrl);
            return;
        }

        var asset = Updater.SelectPlatformAsset(rel);
        if (asset == null)
        {
            if (await Dialogs.Confirm(this, Loc.T("upd.title"), Loc.T("upd.noasset", rel.Title)))
                SystemOps.OpenUrl(rel.HtmlUrl);
            return;
        }

        if (!await Dialogs.Confirm(this, Loc.T("upd.title"), Loc.T("upd.available", rel.Title, "v" + AppInfo.FullVersion, notes)))
            return;

        SetBusy(true, Loc.T("upd.downloading", 0));
        try
        {
            var progress = new Progress<string>(t => _progressLabel.Text = t);
            await Updater.DownloadAndApplyAsync(asset, progress, () =>
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
                    Dispatcher.UIThread.Post(() => d.Shutdown());
            });
        }
        catch (Exception ex)
        {
            SetBusy(false);
            Log(Loc.T("upd.error", ex.Message));
            await Dialogs.Message(this, Loc.T("upd.title"), Loc.T("upd.error", ex.Message));
        }
    }
}
