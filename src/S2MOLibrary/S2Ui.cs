using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace S2MOLibrary;

/// <summary>Etiqueta colorida (chip) de sinalizador ou de situação do arquivo.</summary>
public sealed class S2FlagChip : Border
{
    /// <summary>plus | minus | both | gray | new (vazio = escondido)</summary>
    public static readonly StyledProperty<string?> KindProperty =
        AvaloniaProperty.Register<S2FlagChip, string?>(nameof(Kind));
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<S2FlagChip, string?>(nameof(Label));

    private readonly TextBlock _text;

    public string? Kind { get => GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    public S2FlagChip()
    {
        _text = new TextBlock { FontSize = 11, FontWeight = FontWeight.Bold, TextTrimming = TextTrimming.CharacterEllipsis };
        Child = _text;
        CornerRadius = new CornerRadius(999);
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        BorderThickness = new Thickness(1);
        Refresh();
    }

    public S2FlagChip(string? kind, string? label) : this()
    {
        Kind = kind;
        Label = label;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KindProperty || change.Property == LabelProperty) Refresh();
    }

    private void Refresh()
    {
        var kind = Kind;
        var label = Label;
        IsVisible = !string.IsNullOrEmpty(kind) && !string.IsNullOrEmpty(label);
        if (!IsVisible) return;
        var c = S2Theme.P.Chip(kind!);
        Background = new SolidColorBrush(c.Bg);
        BorderBrush = new SolidColorBrush(c.Border);
        _text.Foreground = new SolidColorBrush(c.Fg);
        _text.Text = label;
        Padding = S2Theme.P.Glass || S2Theme.P.Dark ? new Thickness(9, 3) : new Thickness(10, 4);
        // Aurelis usa etiquetas de cantos pequenos; os demais, cápsulas.
        CornerRadius = new CornerRadius(S2Theme.P.Name == "aurelis" ? 6 : 999);
    }
}

/// <summary>Abas próprias (sublinhado, pílula ou segmento) usadas nos três layouts.</summary>
public sealed class S2TabControl : Border
{
    private readonly string _style;
    private readonly StackPanel _strip = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    private readonly Grid _body = new();
    private readonly List<(Border Tab, TextBlock Label, Control Content)> _items = new();
    private int _selected = -1;

    public int SelectedIndex
    {
        get => _selected;
        set => Select(value);
    }

    public S2TabControl(string style)
    {
        _style = style;
        var dock = new DockPanel { LastChildFill = true };
        Control stripHost = _strip;
        var p = S2Theme.P;
        switch (style)
        {
            case "segment":
                stripHost = new Border
                {
                    Padding = new Thickness(4),
                    CornerRadius = new CornerRadius(p.CtrlRadius + 2),
                    Background = new SolidColorBrush(p.Input),
                    BorderBrush = new SolidColorBrush(p.Border),
                    BorderThickness = new Thickness(1),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = _strip,
                    Margin = new Thickness(0, 0, 0, 12)
                };
                break;
            case "pill":
                _strip.Margin = new Thickness(0, 0, 0, 10);
                break;
            default:
                stripHost = new Border
                {
                    BorderBrush = new SolidColorBrush(p.Border),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Child = _strip,
                    Margin = new Thickness(0, 0, 0, 12)
                };
                break;
        }
        DockPanel.SetDock(stripHost, Dock.Top);
        dock.Children.Add(stripHost);
        dock.Children.Add(_body);
        Child = dock;
    }

    public void Add(string title, Control content)
    {
        var p = S2Theme.P;
        var label = new TextBlock
        {
            Text = title,
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var tab = new Border
        {
            Child = label,
            Cursor = new Cursor(StandardCursorType.Hand),
            Focusable = true,
            Padding = _style switch { "segment" => new Thickness(16, 0), "pill" => new Thickness(16, 0), _ => new Thickness(14, 0) },
            Height = _style == "underline" ? 36 : 32,
            CornerRadius = new CornerRadius(_style == "segment" ? p.CtrlRadius - 2 : _style == "pill" ? 999 : 0),
            Background = Brushes.Transparent
        };
        int idx = _items.Count;
        tab.PointerPressed += (_, e) => { if (e.GetCurrentPoint(tab).Properties.IsLeftButtonPressed) Select(idx); };
        tab.KeyDown += (_, e) => { if (e.Key is Key.Space or Key.Enter) { Select(idx); e.Handled = true; } };
        _items.Add((tab, label, content));
        _strip.Children.Add(tab);
        content.IsVisible = false;
        _body.Children.Add(content);
        if (_selected < 0) Select(0); else Paint();
    }

    public void SetTitle(int index, string title)
    {
        if (index >= 0 && index < _items.Count) _items[index].Label.Text = title;
    }

    public void Select(int index)
    {
        if (index < 0 || index >= _items.Count) return;
        _selected = index;
        Paint();
    }

    private void Paint()
    {
        var p = S2Theme.P;
        for (int i = 0; i < _items.Count; i++)
        {
            var (tab, label, content) = _items[i];
            bool on = i == _selected;
            content.IsVisible = on;
            label.FontWeight = on ? FontWeight.Bold : FontWeight.SemiBold;
            label.Foreground = new SolidColorBrush(on ? p.Text : p.Faint);
            switch (_style)
            {
                case "segment":
                    tab.Background = on ? new SolidColorBrush(p.Glass ? Palette.WithAlpha(Colors.White, p.Dark ? 0.22 : 0.85) : p.Surface) : Brushes.Transparent;
                    break;
                case "pill":
                    tab.Background = on ? new SolidColorBrush(p.Selected) : Brushes.Transparent;
                    break;
                default:
                    tab.BorderBrush = on ? p.AccentBrush(90) : Brushes.Transparent;
                    tab.BorderThickness = new Thickness(0, 0, 0, 3);
                    break;
            }
        }
    }
}

/// <summary>Fundo "aurora": manchas de cor com borda suave (imita o desfoque do desenho original).</summary>
public sealed class AuroraBackdrop : Control
{
    private readonly Blob[] _blobs;
    private readonly double _grow;

    public AuroraBackdrop(Blob[] blobs, double grow = 1.35)
    {
        _blobs = blobs;
        _grow = grow;
        IsHitTestVisible = false;
        ClipToBounds = true;
    }

    public override void Render(DrawingContext context)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 0 || h <= 0) return;
        double sx = w / 1440.0, sy = h / 900.0;
        foreach (var b in _blobs)
        {
            double a = Math.Clamp(b.Opacity, 0, 1);
            var c = b.Color;
            var brush = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop(Color.FromArgb((byte)(255 * a), c.R, c.G, c.B), 0.0),
                    new GradientStop(Color.FromArgb((byte)(255 * a * 0.55), c.R, c.G, c.B), 0.45),
                    new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1.0)
                }
            };
            // o raio é aumentado para imitar a área que o desfoque cobriria
            context.DrawEllipse(brush, null, new Point(b.X * sx, b.Y * sy), b.Rx * sx * _grow, b.Ry * sy * _grow);
        }
    }
}

/// <summary>Peças visuais reaproveitadas pelas telas.</summary>
public static class S2Ui
{
    private static SolidColorBrush B(Color c) => new(c);

    public static TextBlock Text(string text, double size = 14, FontWeight? weight = null, Color? color = null, bool mono = false)
    {
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = weight ?? FontWeight.Normal,
            Foreground = B(color ?? S2Theme.P.Text),
            VerticalAlignment = VerticalAlignment.Center
        };
        if (mono) t.FontFamily = new FontFamily("Cascadia Mono,Consolas,Menlo,DejaVu Sans Mono,monospace");
        return t;
    }

    public static S2Icon Icon(string name, double size = 20, Color? color = null, double thickness = 1.9) =>
        new(name, size, color.HasValue ? B(color.Value) : null) { Thickness = thickness };

    /// <summary>Painel (cartão) do tema: sombra, borda e, nos temas de vidro, o brilho da borda superior.</summary>
    public static Border Panel(Control? child, Thickness padding, double? radius = null, bool strong = false)
    {
        var p = S2Theme.P;
        var inner = new Border { Padding = padding, Child = child };
        var host = new Grid();
        host.Children.Add(inner);
        if (p.Glass)
        {
            var hi = new Border
            {
                Height = 1.5,
                Margin = new Thickness(18, 0),
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false,
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
                    GradientStops =
                    {
                        new GradientStop(Colors.Transparent, 0),
                        new GradientStop(Palette.WithAlpha(Colors.White, p.Dark ? 0.45 : 0.95), 0.5),
                        new GradientStop(Colors.Transparent, 1)
                    }
                }
            };
            host.Children.Add(hi);
        }
        var b = new Border
        {
            Background = B(p.Surface),
            CornerRadius = new CornerRadius(radius ?? p.PanelRadius),
            Child = host,
            ClipToBounds = false
        };
        if (p.SurfaceBorder.A > 0)
        {
            b.BorderBrush = B(p.SurfaceBorder);
            b.BorderThickness = new Thickness(1);
        }
        if (!string.IsNullOrEmpty(p.PanelShadow))
        {
            try { b.BoxShadow = BoxShadows.Parse(p.PanelShadow); } catch { }
        }
        return b;
    }

    /// <summary>Caixa de busca em cápsula com lupa; o TextBox é do aplicativo.</summary>
    public static Border SearchBox(TextBox box, double height = 40)
    {
        var p = S2Theme.P;
        box.Classes.Add("s2bare");
        box.VerticalAlignment = VerticalAlignment.Center;
        box.FontSize = 14;
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var icon = new S2Icon("search", 16, B(p.Faint), false) { Thickness = 2, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(icon);
        Grid.SetColumn(box, 1);
        row.Children.Add(box);
        var b = new Border
        {
            Height = height,
            Padding = new Thickness(14, 0),
            CornerRadius = new CornerRadius(p.Name == "horizon" || p.Name == "liquid" ? height / 2 : p.CtrlRadius),
            Background = B(p.Input),
            Child = row
        };
        if (p.Name != "horizon")
        {
            b.BorderBrush = B(p.Border);
            b.BorderThickness = new Thickness(1);
        }
        return b;
    }

    /// <summary>Cabeçalho de colunas de uma lista (mesmas larguras das linhas).</summary>
    public static Control ListHeader(string columns, params string[] titles)
    {
        var p = S2Theme.P;
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions(columns), Height = 28, Margin = new Thickness(8, 0) };
        for (int i = 0; i < titles.Length; i++)
        {
            var t = new TextBlock
            {
                Text = titles[i].ToUpperInvariant(),
                FontSize = 11,
                FontWeight = FontWeight.Bold,
                Foreground = B(p.Dark ? p.Muted : p.Faint),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(t, i);
            g.Children.Add(t);
        }
        return new Border
        {
            Child = g,
            BorderBrush = B(p.Border),
            BorderThickness = new Thickness(0, 0, 0, p.Glass && p.Dark ? 0 : 1)
        };
    }

    /// <summary>Caixa de seleção do tema (quadrada, arredondada, com marca).</summary>
    public static CheckBox Check()
    {
        var cb = new CheckBox { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 0, Padding = new Thickness(0) };
        try
        {
            if (Application.Current?.TryFindResource("S2CheckBox", Application.Current.ActualThemeVariant, out var theme) == true
                && theme is Avalonia.Styling.ControlTheme ct)
                cb.Theme = ct;
        }
        catch { }
        return cb;
    }

    /// <summary>Deixa uma ListBox sem borda, com seleção múltipla (Ctrl/Shift) e sem rolagem horizontal.</summary>
    public static void StyleList(ListBox list) => ShellKit.StyleList(list);

    public static Button Btn(string text, string cls)
    {
        var b = new Button { Content = text, Height = 36, Padding = new Thickness(16, 0), VerticalContentAlignment = VerticalAlignment.Center };
        b.Classes.Add(cls);
        return b;
    }

    /// <summary>Linha com rótulo pequeno em maiúsculas (usada em cabeçalhos).</summary>
    public static TextBlock Caption(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        FontSize = 11,
        FontWeight = FontWeight.Bold,
        Foreground = B(S2Theme.P.Faint)
    };

    public static Border Dot(double size, Color color) => new()
    {
        Width = size,
        Height = size,
        CornerRadius = new CornerRadius(size / 2),
        Background = B(color)
    };
}
