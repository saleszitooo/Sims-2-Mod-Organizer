using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace S2MOLibrary;

/// <summary>Construtores compartilhados pelos três layouts.</summary>
internal static class ShellKit
{
    public static SolidColorBrush B(Color c) => new(c);

    public static string Tx(string key) => S2Theme.T(key);

    // ------------------------------------------------------------------ botões

    public static Button ToolButton(ToolAction a, double size, bool circle = false, bool labeled = false)
    {
        var p = S2Theme.P;
        var icon = new S2Icon(a.Id switch { "folder" => "folder", _ => a.Id }, labeled ? 18 : 20);
        object content = icon;
        if (labeled)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(icon);
            sp.Children.Add(new TextBlock
            {
                Text = string.IsNullOrEmpty(a.Label) ? a.Tip : a.Label,
                FontSize = 13,
                FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            });
            content = sp;
        }
        var b = new Button
        {
            Content = content,
            Height = size,
            Padding = labeled ? new Thickness(12, 0, 14, 0) : new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        if (!labeled) b.Width = size;
        b.Classes.Add("s2tool");
        if (circle) b.CornerRadius = new CornerRadius(size / 2);
        else b.CornerRadius = new CornerRadius(labeled ? 10 : p.ToolbarRadius - 2);
        ToolTip.SetTip(b, a.Tip);
        if (a.Click != null) { var click = a.Click; b.Click += (_, _) => click(); }
        if (a.Flyout != null) b.Flyout = a.Flyout;
        return b;
    }

    public static Button PlayButton(ShellParts parts, double height, double radius)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new S2Icon("play", 16, null, true));
        sp.Children.Add(new TextBlock { Text = parts.PlayText, FontSize = 15, FontWeight = FontWeight.ExtraBold, VerticalAlignment = VerticalAlignment.Center });
        var b = new Button
        {
            Content = sp,
            Height = height,
            MinWidth = 104,
            Padding = new Thickness(20, 0),
            CornerRadius = new CornerRadius(radius),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        b.Classes.Add("s2primary");
        if (parts.PlayClick != null) { var click = parts.PlayClick; b.Click += (_, _) => click(); }
        parts.PlayButton = b;
        return b;
    }

    /// <summary>Envolve um controle com um brilho colorido (sombra) atrás dele.</summary>
    public static Border Glow(Control child, double radius, Color color, string offset = "0 8 24 0")
    {
        var b = new Border { CornerRadius = new CornerRadius(radius), Child = child, VerticalAlignment = VerticalAlignment.Center };
        try { b.BoxShadow = BoxShadows.Parse(offset + " " + ColorHex(color)); } catch { }
        return b;
    }

    public static Button WarningButton(ShellParts parts, double size, bool withText)
    {
        object content = new S2Icon("warning", 18);
        if (withText)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new S2Icon("warning", 16));
            sp.Children.Add(new TextBlock { Text = parts.WarningTip, FontSize = 13, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            content = sp;
        }
        var b = new Button
        {
            Content = content,
            Height = size,
            Padding = withText ? new Thickness(12, 0, 14, 0) : new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            IsVisible = false
        };
        if (!withText) { b.Width = size; b.CornerRadius = new CornerRadius(size / 2); }
        b.Classes.Add("s2warn");
        ToolTip.SetTip(b, parts.WarningTip);
        if (parts.WarningClick != null) { var click = parts.WarningClick; b.Click += (_, _) => click(); }
        parts.WarningButton = b;
        return b;
    }

    public static string ColorHex(Color c) => $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

    public static Border LogoBadge(double size, double radius, IImage? icon = null)
    {
        if (icon != null)
        {
            var img = new Image
            {
                Source = icon,
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.HighQuality);
            return new Border
            {
                Width = size,
                Height = size,
                Child = img
            };
        }
        var p = S2Theme.P;
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(radius),
            Background = p.AccentBrush(135),
            Child = new TextBlock
            {
                Text = "S2",
                FontSize = size * 0.34,
                FontWeight = FontWeight.ExtraBold,
                Foreground = B(p.AccentText),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    // ------------------------------------------------------------------ listas

    public static void StyleList(ListBox list)
    {
        list.Background = Brushes.Transparent;
        list.BorderThickness = new Thickness(0);
        list.Padding = new Thickness(0);
        list.SelectionMode = SelectionMode.Multiple;
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);
    }

    public static void StyleCombo(ComboBox box, double height)
    {
        box.Height = height;
        box.VerticalAlignment = VerticalAlignment.Center;
        box.VerticalContentAlignment = VerticalAlignment.Center;
    }

    // ------------------------------------------------------------------ painéis

    /// <summary>Painel "Mods": título, contador, busca, cabeçalho e lista.</summary>
    public static Control ModsPanel(ShellParts parts, out Action<ShellStats> update, double searchHeight = 40)
    {
        var p = S2Theme.P;
        StyleList(parts.ModList);
        StyleCombo(parts.ModFilter, searchHeight);
        parts.ModFilter.MinWidth = 130;

        var badge = new Border
        {
            Padding = new Thickness(11, 4),
            CornerRadius = new CornerRadius(999),
            Background = B(p.Glass ? Palette.WithAlpha(Colors.White, p.Dark ? 0.12 : 0.5) : p.Input),
            VerticalAlignment = VerticalAlignment.Center
        };
        if (p.Glass || p.Dark) { badge.BorderBrush = B(p.Border); badge.BorderThickness = new Thickness(1); }
        var badgeText = new TextBlock { FontSize = 12, FontWeight = FontWeight.Bold, Foreground = B(p.Muted) };
        badge.Child = badgeText;

        var title = new TextBlock
        {
            Text = parts.ModsTitle,
            FontSize = p.Name == "horizon" ? 20 : 17,
            FontWeight = p.Name == "horizon" ? FontWeight.Bold : FontWeight.ExtraBold,
            Foreground = B(p.Text),
            VerticalAlignment = VerticalAlignment.Center
        };
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Height = 34 };
        head.Children.Add(title);
        Grid.SetColumn(badge, 1);
        head.Children.Add(badge);

        var searchRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 10, 0, 8) };
        searchRow.Children.Add(S2Ui.SearchBox(parts.ModSearch, searchHeight));
        parts.ModFilter.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(parts.ModFilter, 1);
        searchRow.Children.Add(parts.ModFilter);

        var header = S2Ui.ListHeader(ShellParts.ModColumns, "", parts.ModHeaders[0], parts.ModHeaders[1], parts.ModHeaders[2]);

        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*") };
        void Put(Control c, int row) { Grid.SetRow(c, row); grid.Children.Add(c); }
        Put(head, 0);
        Put(searchRow, 1);
        Put(header, 2);
        Put(parts.ModList, 3);

        update = s => badgeText.Text = string.Format(Tx("ui.enabledofn"), s.EnabledMods, s.TotalMods);
        return S2Ui.Panel(grid, new Thickness(18, 16, 18, 12));
    }

    /// <summary>Painel da direita: abas Arquivos / Segurança.</summary>
    public static Control TabsPanel(ShellParts parts, string tabStyle, out S2TabControl tabs, double searchHeight = 40)
    {
        StyleList(parts.FileList);
        var filesPage = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*") };
        var search = S2Ui.SearchBox(parts.FileSearch, searchHeight);
        search.Margin = new Thickness(0, 0, 0, 8);
        Grid.SetRow(search, 0);
        filesPage.Children.Add(search);
        var header = S2Ui.ListHeader(ShellParts.FileColumns, parts.FileHeaders[0], parts.FileHeaders[1]);
        Grid.SetRow(header, 1);
        filesPage.Children.Add(header);
        Grid.SetRow(parts.FileList, 2);
        filesPage.Children.Add(parts.FileList);

        tabs = new S2TabControl(tabStyle);
        tabs.Add(parts.FilesTitle, filesPage);
        tabs.Add(parts.SecurityTitle, parts.SecurityContent);
        return S2Ui.Panel(tabs, new Thickness(18, 16, 18, 12));
    }

    /// <summary>Painel do registro (log) com rolagem automática feita pelo aplicativo.</summary>
    public static Control LogPanel(ShellParts parts, double height = 140)
    {
        var p = S2Theme.P;
        var items = new ItemsControl
        {
            ItemsSource = parts.LogLines,
            ItemTemplate = new FuncDataTemplate<string>((line, _) => new TextBlock
            {
                Text = line,
                FontSize = 12,
                Foreground = B(p.Muted),
                FontFamily = new FontFamily("Cascadia Mono,Consolas,Menlo,DejaVu Sans Mono,monospace"),
                Margin = new Thickness(0, 1)
            })
        };
        var scroll = new ScrollViewer
        {
            Content = items,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Height = height
        };
        parts.LogScroll = scroll;
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        var title = new TextBlock
        {
            Text = parts.LogTitle,
            FontSize = 14,
            FontWeight = FontWeight.Bold,
            Foreground = B(p.Text),
            Margin = new Thickness(0, 0, 0, 6)
        };
        grid.Children.Add(title);
        Grid.SetRow(scroll, 1);
        grid.Children.Add(scroll);
        return S2Ui.Panel(grid, new Thickness(18, 12, 12, 10), p.PanelRadius);
    }

    /// <summary>Barra de progresso e texto de andamento (abaixo do registro).</summary>
    public static Control StatusRow(ShellParts parts)
    {
        var p = S2Theme.P;
        var bar = new ProgressBar { IsIndeterminate = true, IsVisible = false, Height = 6, MinHeight = 6, Margin = new Thickness(4, 8, 4, 0) };
        var label = new TextBlock { FontSize = 12, Foreground = B(p.Muted), Margin = new Thickness(6, 4, 4, 0) };
        parts.Progress = bar;
        parts.ProgressLabel = label;
        var sp = new StackPanel();
        sp.Children.Add(bar);
        sp.Children.Add(label);
        return sp;
    }

    public static Control ProfilePicker(ShellParts parts, double height, bool captionAbove)
    {
        var p = S2Theme.P;
        StyleCombo(parts.ProfileBox, height);
        parts.ProfileBox.MinWidth = 200;
        var cap = captionAbove
            ? (Control)S2Ui.Caption(parts.ProfileLabel)
            : new TextBlock { Text = parts.ProfileLabel, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = B(p.Muted), VerticalAlignment = VerticalAlignment.Center };
        var sp = new StackPanel { Orientation = captionAbove ? Orientation.Vertical : Orientation.Horizontal, Spacing = captionAbove ? 2 : 10, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(cap);
        sp.Children.Add(parts.ProfileBox);
        return sp;
    }

    public static string Fmt(string key, params object[] args)
    {
        try { return string.Format(Tx(key), args); } catch { return Tx(key); }
    }
}
