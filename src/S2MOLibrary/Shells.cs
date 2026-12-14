using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using static S2MOLibrary.ShellKit;

namespace S2MOLibrary;

// ====================================================================== Horizon SaaS

internal static class HorizonShell
{
    public static Control Build(ShellParts parts)
    {
        var p = S2Theme.P;
        var root = new Grid { ColumnDefinitions = new ColumnDefinitions("248,*"), Background = p.WindowBrush };

        // ---------------------------------------------------------- barra lateral
        var side = new Border { Background = B(p.Surface), Padding = new Thickness(16, 22, 16, 16) };
        try { side.BoxShadow = BoxShadows.Parse(p.PanelShadow); } catch { }

        var brand = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(6, 0, 6, 16) };
        brand.Children.Add(LogoBadge(40, 12, parts.AppIcon));
        var brandText = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        brandText.Children.Add(new TextBlock { Text = parts.AppName, FontSize = 22, FontWeight = FontWeight.ExtraBold, Foreground = B(p.Text) });
        brandText.Children.Add(new TextBlock { Text = parts.AppSub, FontSize = 11, FontWeight = FontWeight.SemiBold, Foreground = B(p.Faint) });
        Grid.SetColumn(brandText, 1);
        brand.Children.Add(brandText);
        var brandBox = new Border { Child = brand, BorderBrush = B(p.Border), BorderThickness = new Thickness(0, 0, 0, 1) };

        ToolAction? Tool(string id) => parts.Tools.FirstOrDefault(t => t.Id == id);
        var nav = new StackPanel { Spacing = 2 };
        S2TabControl? tabsRef = null;

        Button NavItem(string icon, string text, Action? click, FlyoutBase? flyout, bool active)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(new S2Icon(icon, 20, active ? B(p.Accent) : null));
            row.Children.Add(new TextBlock { Text = text, FontSize = 14, FontWeight = active ? FontWeight.Bold : FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button
            {
                Content = row,
                Height = 42,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(12, 0)
            };
            b.Classes.Add("s2nav");
            if (active) b.Classes.Add("active");
            if (click != null) b.Click += (_, _) => click();
            if (flyout != null) b.Flyout = flyout;
            return b;
        }

        Control Caption(string text) => new TextBlock
        {
            Text = text.ToUpperInvariant(),
            FontSize = 11,
            FontWeight = FontWeight.Bold,
            Foreground = B(p.Faint),
            Margin = new Thickness(10, 16, 0, 6)
        };

        nav.Children.Add(Caption(Tx("ui.library")));
        nav.Children.Add(NavItem("mods", Tx("ui.mymods"), null, null, true));
        foreach (var id in new[] { "install", "profiles", "folder" })
        {
            var t = Tool(id);
            if (t != null) nav.Children.Add(NavItem(id, string.IsNullOrEmpty(t.Label) ? t.Tip : t.Label, t.Click, t.Flyout, false));
        }
        nav.Children.Add(NavItem("shield", parts.SecurityTitle, () => tabsRef?.Select(1), null, false));
        nav.Children.Add(Caption(Tx("ui.tools")));
        foreach (var id in new[] { "clear", "refresh", "build", "update", "settings", "about" })
        {
            var t = Tool(id);
            if (t != null) nav.Children.Add(NavItem(id, string.IsNullOrEmpty(t.Label) ? t.Tip : t.Label, t.Click, t.Flyout, false));
        }
        var navScroll = new ScrollViewer
        {
            Content = nav,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };

        // cartão "Pronto para jogar?"
        var playCard = new Border
        {
            CornerRadius = new CornerRadius(20),
            Background = p.AccentBrush(135),
            Padding = new Thickness(16, 16, 16, 14),
            Margin = new Thickness(0, 10, 0, 0),
            ClipToBounds = true
        };
        var cardCol = new StackPanel { Spacing = 6 };
        cardCol.Children.Add(new TextBlock { Text = Tx("ui.readyplay"), FontSize = 16, FontWeight = FontWeight.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center });
        cardCol.Children.Add(new TextBlock
        {
            Text = Tx("ui.readysub"),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromArgb(225, 255, 255, 255))
        });
        var playBtn = new Button
        {
            Height = 42,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 8, 0, 0),
            CornerRadius = new CornerRadius(12),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        var playRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center };
        playRow.Children.Add(new S2Icon("play", 15, B(p.Accent), true));
        playRow.Children.Add(new TextBlock { Text = parts.PlayText, FontSize = 15, FontWeight = FontWeight.ExtraBold, Foreground = B(p.Accent) });
        playBtn.Content = playRow;
        playBtn.Classes.Add("s2white");
        if (parts.PlayClick != null) { var pc = parts.PlayClick; playBtn.Click += (_, _) => pc(); }
        parts.PlayButton = playBtn;
        cardCol.Children.Add(playBtn);
        playCard.Child = cardCol;

        var sideDock = new DockPanel();
        DockPanel.SetDock(brandBox, Dock.Top);
        DockPanel.SetDock(playCard, Dock.Bottom);
        sideDock.Children.Add(brandBox);
        sideDock.Children.Add(playCard);
        sideDock.Children.Add(navScroll);
        side.Child = sideDock;
        root.Children.Add(side);

        // ---------------------------------------------------------- conteúdo
        var main = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto"), Margin = new Thickness(26, 20, 26, 14) };
        Grid.SetColumn(main, 1);
        root.Children.Add(main);

        // cabeçalho
        var titleBox = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titleBox.Children.Add(new TextBlock { Text = parts.VersionText, FontSize = 13, FontWeight = FontWeight.Medium, Foreground = B(p.Muted) });
        titleBox.Children.Add(new TextBlock { Text = parts.PageTitle, FontSize = 30, FontWeight = FontWeight.Bold, Foreground = B(p.Text), Margin = new Thickness(0, 2, 0, 0) });

        var warn = WarningButton(parts, 38, false);
        var profile = ProfilePicker(parts, 38, false);
        var pill = new Border
        {
            Background = B(p.Surface),
            CornerRadius = new CornerRadius(30),
            Padding = new Thickness(14, 8),
            VerticalAlignment = VerticalAlignment.Center
        };
        try { pill.BoxShadow = BoxShadows.Parse(p.PanelShadow); } catch { }
        var pillRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        pillRow.Children.Add(warn);
        pillRow.Children.Add(profile);
        pill.Child = pillRow;

        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 14) };
        header.Children.Add(titleBox);
        Grid.SetColumn(pill, 1);
        header.Children.Add(pill);
        Grid.SetRow(header, 0);
        main.Children.Add(header);

        // indicadores
        var kEnabled = new TextBlock { FontSize = 24, FontWeight = FontWeight.Bold, Foreground = B(p.Text) };
        var kEnabledOf = new TextBlock { FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = B(p.Faint), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 0, 3) };
        var kPackages = new TextBlock { FontSize = 24, FontWeight = FontWeight.Bold, Foreground = B(p.Text) };
        var kConf = new TextBlock { FontSize = 24, FontWeight = FontWeight.Bold, Foreground = B(p.Text) };
        var kConfUnit = new TextBlock { FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = B(p.Faint), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 0, 3) };
        var kMerge = new TextBlock { FontSize = 24, FontWeight = FontWeight.Bold, Foreground = B(p.Text) };
        var kMergeUnit = new TextBlock { FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = B(p.Faint), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 0, 3) };

        Control Card(string iconName, Color circleBg, Color iconFg, string caption, params Control[] value)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            var circle = new Border
            {
                Width = 52,
                Height = 52,
                CornerRadius = new CornerRadius(26),
                Background = B(circleBg),
                Child = new S2Icon(iconName, 24, B(iconFg)) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            g.Children.Add(circle);
            var col = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            col.Children.Add(new TextBlock { Text = caption, FontSize = 13, FontWeight = FontWeight.Medium, Foreground = B(p.Muted) });
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var v in value) line.Children.Add(v);
            col.Children.Add(line);
            Grid.SetColumn(col, 1);
            g.Children.Add(col);
            return S2Ui.Panel(g, new Thickness(18, 0), 20);
        }

        var plus = p.Chip("plus");
        var kpis = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), Height = 88, Margin = new Thickness(0, 0, 0, 14) };
        var cards = new[]
        {
            Card("mods", p.Input, p.Accent, Tx("ui.activemods"), kEnabled, kEnabledOf),
            Card("file", p.Input, p.Accent, Tx("ui.packages"), kPackages),
            Card("warning", p.WarnBg, p.WarnFg, Tx("ui.conflicts"), kConf, kConfUnit),
            Card("build", plus.Bg, plus.Fg, Tx("ui.merge"), kMerge, kMergeUnit),
        };
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].Margin = new Thickness(i == 0 ? 0 : 7, 0, i == cards.Length - 1 ? 0 : 7, 0);
            Grid.SetColumn(cards[i], i);
            kpis.Children.Add(cards[i]);
        }
        Grid.SetRow(kpis, 1);
        main.Children.Add(kpis);

        // tabelas
        var modsPanel = ModsPanel(parts, out var updMods);
        var filesPanel = TabsPanel(parts, "underline", out var tabs);
        tabsRef = tabs;
        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,3*") };
        modsPanel.Margin = new Thickness(0, 0, 7, 0);
        filesPanel.Margin = new Thickness(7, 0, 0, 0);
        Grid.SetColumn(filesPanel, 1);
        split.Children.Add(modsPanel);
        split.Children.Add(filesPanel);
        Grid.SetRow(split, 2);
        main.Children.Add(split);

        var log = LogPanel(parts, 110);
        log.Margin = new Thickness(0, 14, 0, 0);
        Grid.SetRow(log, 3);
        main.Children.Add(log);
        var status = StatusRow(parts);
        Grid.SetRow(status, 4);
        main.Children.Add(status);

        parts.SetSecurityTabTitle = t => tabs.SetTitle(1, t);
        parts.SetStats = s =>
        {
            updMods(s);
            kEnabled.Text = s.EnabledMods.ToString();
            kEnabledOf.Text = Fmt("ui.ofn", s.TotalMods);
            kPackages.Text = s.Packages.ToString("N0");
            kConf.Text = s.ConflictMods.ToString();
            kConfUnit.Text = Tx("ui.mods.unit");
            kMerge.Text = s.BuildPending ? "!" : "OK";
            kMergeUnit.Text = Tx(s.BuildPending ? "ui.build.pending" : "ui.build.ok");
        };
        return root;
    }
}

// ====================================================================== Aurelis Dashboard

internal static class AurelisShell
{
    public static Control Build(ShellParts parts)
    {
        var p = S2Theme.P;
        var root = new Grid { Background = p.WindowBrush };
        root.Children.Add(new AuroraBackdrop(p.Blobs, p.BlobGrow));

        var main = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*,Auto,Auto"), Margin = new Thickness(22, 16, 22, 12) };
        root.Children.Add(main);

        // cabeçalho
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,*,Auto,Auto"), Height = 60, Margin = new Thickness(0, 0, 0, 12) };
        var logo = LogoBadge(42, 12, parts.AppIcon);
        var brandCol = new StackPanel { Margin = new Thickness(12, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        brandCol.Children.Add(new TextBlock { Text = parts.AppName, FontSize = 20, FontWeight = FontWeight.Bold, Foreground = B(p.Text) });
        brandCol.Children.Add(new TextBlock { Text = parts.VersionText, FontSize = 12, Foreground = B(p.Muted) });
        var logoRow = new StackPanel { Orientation = Orientation.Horizontal };
        logoRow.Children.Add(logo);
        logoRow.Children.Add(brandCol);
        head.Children.Add(logoRow);

        var sep = new Border { Width = 1, Height = 34, Background = B(p.Border), Margin = new Thickness(0, 0, 16, 0) };
        Grid.SetColumn(sep, 1);
        head.Children.Add(sep);

        var profile = ProfilePicker(parts, 34, true);
        Grid.SetColumn(profile, 2);
        head.Children.Add(profile);

        var warn = WarningButton(parts, 40, true);
        warn.Margin = new Thickness(0, 0, 12, 0);
        Grid.SetColumn(warn, 4);
        head.Children.Add(warn);

        var play = PlayButton(parts, 44, 12);
        var glow = Glow(play, 12, Palette.WithAlpha(p.Accent, 0.30), "0 8 28 0");
        Grid.SetColumn(glow, 5);
        head.Children.Add(glow);
        Grid.SetRow(head, 0);
        main.Children.Add(head);

        // faixa de ações com texto
        var strip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var t in parts.Tools) strip.Children.Add(ToolButton(t, 38, false, true));
        var stripScroll = new ScrollViewer
        {
            Content = strip,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        var stripPanel = S2Ui.Panel(stripScroll, new Thickness(6), 14);
        stripPanel.Margin = new Thickness(0, 0, 0, 12);
        Grid.SetRow(stripPanel, 1);
        main.Children.Add(stripPanel);

        // indicadores
        var nEnabled = new TextBlock { FontSize = 32, FontWeight = FontWeight.Bold, Foreground = B(p.Text), VerticalAlignment = VerticalAlignment.Bottom };
        var nEnabledSub = new TextBlock { FontSize = 13, Foreground = B(p.Muted), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 0, 5) };
        var nConf = new TextBlock { FontSize = 32, FontWeight = FontWeight.Bold, Foreground = B(p.Text), VerticalAlignment = VerticalAlignment.Bottom };
        var nConfSub = new TextBlock { FontSize = 13, Foreground = B(p.Muted), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 0, 5) };
        var nInt = new TextBlock { FontSize = 32, FontWeight = FontWeight.Bold, Foreground = B(p.Text), VerticalAlignment = VerticalAlignment.Bottom };
        var nIntSub = new TextBlock { FontSize = 13, Foreground = B(p.Muted), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 0, 5) };
        var intBar = new ProgressBar { Minimum = 0, Maximum = 100, Value = 100, Height = 6, MinHeight = 6, Margin = new Thickness(0, 8, 0, 0) };

        Control Kpi(string caption, Control big, Control sub, Control? extra = null)
        {
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4 };
            col.Children.Add(S2Ui.Caption(caption));
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(big);
            line.Children.Add(sub);
            col.Children.Add(line);
            if (extra != null) col.Children.Add(extra);
            return S2Ui.Panel(col, new Thickness(20, 10), 16);
        }
        var kpis = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), Height = 98, Margin = new Thickness(0, 0, 0, 12) };
        var k1 = Kpi(Tx("ui.activemods"), nEnabled, nEnabledSub);
        var k2 = Kpi(Tx("ui.conflicts"), nConf, nConfSub);
        var k3 = Kpi(Tx("ui.integrity"), nInt, nIntSub, intBar);
        var ks = new[] { k1, k2, k3 };
        for (int i = 0; i < ks.Length; i++)
        {
            ks[i].Margin = new Thickness(i == 0 ? 0 : 6, 0, i == ks.Length - 1 ? 0 : 6, 0);
            Grid.SetColumn(ks[i], i);
            kpis.Children.Add(ks[i]);
        }
        Grid.SetRow(kpis, 2);
        main.Children.Add(kpis);

        // tabelas
        var modsPanel = ModsPanel(parts, out var updMods, 38);
        var filesPanel = TabsPanel(parts, "pill", out var tabs, 38);
        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,3*") };
        modsPanel.Margin = new Thickness(0, 0, 6, 0);
        filesPanel.Margin = new Thickness(6, 0, 0, 0);
        Grid.SetColumn(filesPanel, 1);
        split.Children.Add(modsPanel);
        split.Children.Add(filesPanel);
        Grid.SetRow(split, 3);
        main.Children.Add(split);

        var log = LogPanel(parts, 100);
        log.Margin = new Thickness(0, 12, 0, 0);
        Grid.SetRow(log, 4);
        main.Children.Add(log);
        var status = StatusRow(parts);
        Grid.SetRow(status, 5);
        main.Children.Add(status);

        parts.SetSecurityTabTitle = t => tabs.SetTitle(1, t);
        parts.SetStats = s =>
        {
            updMods(s);
            nEnabled.Text = s.EnabledMods.ToString();
            nEnabledSub.Text = Fmt("ui.folderspk", s.TotalMods, s.Packages.ToString("N0"));
            nConf.Text = s.ConflictMods.ToString();
            nConfSub.Text = Tx("ui.mods.unit") + (s.RedundantMods > 0 ? " · " + Fmt("ui.redundant", s.RedundantMods) : "");
            nInt.Text = s.FilesTotal == 0 ? "-" : s.FilesOk + "/" + s.FilesTotal;
            nIntSub.Text = Tx("ui.files");
            intBar.Value = s.FilesTotal == 0 ? 100 : 100.0 * s.FilesOk / s.FilesTotal;
        };
        return root;
    }
}

// ====================================================================== Glassmorphism e Liquid Glass

internal static class GlassShell
{
    public static Control Build(ShellParts parts)
    {
        var p = S2Theme.P;
        bool liquid = p.Name == "liquid";
        var root = new Grid { Background = p.WindowBrush };
        root.Children.Add(new AuroraBackdrop(p.Blobs, p.BlobGrow));

        var main = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto"), Margin = new Thickness(20, 14, 20, 12) };
        root.Children.Add(main);

        // barra de ferramentas (cápsula flutuante)
        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,*,Auto,Auto,Auto"), Height = 60 };
        var logo = LogoBadge(liquid ? 44 : 42, liquid ? 22 : 14, parts.AppIcon);
        var brandCol = new StackPanel { Margin = new Thickness(10, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        brandCol.Children.Add(new TextBlock { Text = parts.AppName, FontSize = 16, FontWeight = FontWeight.ExtraBold, Foreground = B(p.Text) });
        brandCol.Children.Add(new TextBlock { Text = parts.AppSub, FontSize = 11, FontWeight = FontWeight.SemiBold, Foreground = B(p.Muted) });
        var brand = new StackPanel { Orientation = Orientation.Horizontal };
        brand.Children.Add(logo);
        brand.Children.Add(brandCol);
        bar.Children.Add(brand);

        var sep = new Border { Width = 1, Height = 32, Background = B(p.Border), Margin = new Thickness(0, 0, 12, 0) };
        Grid.SetColumn(sep, 1);
        bar.Children.Add(sep);

        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = liquid ? 2 : 8, VerticalAlignment = VerticalAlignment.Center };
        foreach (var t in parts.Tools) tools.Children.Add(ToolButton(t, liquid ? 40 : 42, liquid, false));
        Control toolHost = tools;
        if (liquid)
        {
            toolHost = new Border
            {
                Padding = new Thickness(4),
                CornerRadius = new CornerRadius(999),
                Background = B(Palette.WithAlpha(Colors.White, 0.35)),
                BorderBrush = B(Palette.WithAlpha(Colors.White, 0.7)),
                BorderThickness = new Thickness(1),
                Child = tools,
                VerticalAlignment = VerticalAlignment.Center
            };
        }
        Grid.SetColumn(toolHost, 2);
        bar.Children.Add(toolHost);

        var profile = ProfilePicker(parts, 38, false);
        var profileBox = new Border
        {
            Padding = new Thickness(12, 3),
            CornerRadius = new CornerRadius(liquid ? 999 : p.CtrlRadius),
            Background = B(Palette.WithAlpha(Colors.White, p.Dark ? 0.08 : 0.45)),
            BorderBrush = B(p.Border),
            BorderThickness = new Thickness(1),
            Child = profile,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0)
        };
        Grid.SetColumn(profileBox, 4);
        bar.Children.Add(profileBox);

        var warn = WarningButton(parts, 44, false);
        warn.Margin = new Thickness(0, 0, 10, 0);
        Grid.SetColumn(warn, 5);
        bar.Children.Add(warn);

        var play = PlayButton(parts, 44, liquid ? 22 : 14);
        var glow = Glow(play, liquid ? 22 : 14, Palette.WithAlpha(p.Accent, 0.40));
        Grid.SetColumn(glow, 6);
        bar.Children.Add(glow);

        var barPanel = S2Ui.Panel(bar, new Thickness(14, 6, 12, 6), p.ToolbarRadius);
        barPanel.Margin = new Thickness(0, 0, 0, 14);
        Grid.SetRow(barPanel, 0);
        main.Children.Add(barPanel);

        // painéis
        var modsPanel = ModsPanel(parts, out var updMods, 40);
        var filesPanel = TabsPanel(parts, "segment", out var tabs, 40);
        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,3*") };
        modsPanel.Margin = new Thickness(0, 0, 8, 0);
        filesPanel.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(filesPanel, 1);
        split.Children.Add(modsPanel);
        split.Children.Add(filesPanel);
        Grid.SetRow(split, 1);
        main.Children.Add(split);

        var log = LogPanel(parts, 100);
        log.Margin = new Thickness(0, 14, 0, 0);
        Grid.SetRow(log, 2);
        main.Children.Add(log);
        var status = StatusRow(parts);
        Grid.SetRow(status, 3);
        main.Children.Add(status);

        parts.SetSecurityTabTitle = t => tabs.SetTitle(1, t);
        parts.SetStats = s => updMods(s);
        return root;
    }
}

// ====================================================================== reserva (sem estilo próprio)

internal static class FallbackShell
{
    public static Control Build(ShellParts parts)
    {
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(8) };
        foreach (var t in parts.Tools)
        {
            var b = new Button { Content = string.IsNullOrEmpty(t.Label) ? t.Tip : t.Label, Height = 36 };
            if (t.Click != null) { var c = t.Click; b.Click += (_, _) => c(); }
            if (t.Flyout != null) b.Flyout = t.Flyout;
            tools.Children.Add(b);
        }
        var warn = new Button { Content = parts.WarningTip, IsVisible = false, Height = 36 };
        if (parts.WarningClick != null) { var c = parts.WarningClick; warn.Click += (_, _) => c(); }
        parts.WarningButton = warn;
        var play = new Button { Content = parts.PlayText, Height = 36, MinWidth = 90 };
        if (parts.PlayClick != null) { var c = parts.PlayClick; play.Click += (_, _) => c(); }
        parts.PlayButton = play;
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(warn);
        right.Children.Add(play);
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        top.Children.Add(tools);
        Grid.SetColumn(right, 1);
        top.Children.Add(right);

        var profile = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(8, 0, 8, 6) };
        profile.Children.Add(new TextBlock { Text = parts.ProfileLabel, VerticalAlignment = VerticalAlignment.Center });
        profile.Children.Add(parts.ProfileBox);

        parts.ModList.SelectionMode = SelectionMode.Multiple;
        parts.FileList.SelectionMode = SelectionMode.Multiple;
        var modPanel = new DockPanel();
        var modSearch = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 4) };
        modSearch.Children.Add(parts.ModSearch);
        Grid.SetColumn(parts.ModFilter, 1);
        modSearch.Children.Add(parts.ModFilter);
        DockPanel.SetDock(modSearch, Dock.Top);
        modPanel.Children.Add(modSearch);
        modPanel.Children.Add(parts.ModList);

        var filePanel = new DockPanel();
        DockPanel.SetDock(parts.FileSearch, Dock.Top);
        filePanel.Children.Add(parts.FileSearch);
        filePanel.Children.Add(parts.FileList);

        var tabs = new TabControl();
        var secTab = new TabItem { Header = parts.SecurityTitle, Content = parts.SecurityContent };
        tabs.Items.Add(new TabItem { Header = parts.FilesTitle, Content = filePanel });
        tabs.Items.Add(secTab);

        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,6,3*"), Margin = new Thickness(8, 0, 8, 4) };
        split.Children.Add(modPanel);
        Grid.SetColumn(tabs, 2);
        split.Children.Add(tabs);

        var logItems = new ItemsControl { ItemsSource = parts.LogLines };
        var logScroll = new ScrollViewer { Content = logItems, Height = 130 };
        parts.LogScroll = logScroll;
        var bar = new ProgressBar { IsIndeterminate = true, IsVisible = false, Height = 6, Margin = new Thickness(8, 4) };
        var label = new TextBlock { Margin = new Thickness(10, 0, 8, 6), FontSize = 12 };
        parts.Progress = bar;
        parts.ProgressLabel = label;

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto,Auto") };
        void Put(Control c, int row) { Grid.SetRow(c, row); root.Children.Add(c); }
        Put(top, 0);
        Put(profile, 1);
        Put(split, 2);
        Put(logScroll, 3);
        Put(bar, 4);
        Put(label, 5);

        parts.SetSecurityTabTitle = t => secTab.Header = t;
        parts.SetStats = _ => { };
        return root;
    }
}
