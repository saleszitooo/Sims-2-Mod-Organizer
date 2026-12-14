using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace S2MOLibrary;

/// <summary>Ícones vetoriais (traços de 24x24) usados em todas as telas.</summary>
public static class S2Icons
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["about"] = "M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 11v5M12 8h.01",
        ["install"] = "M12 3v12M7 10l5 5 5-5M4 20h16",
        ["settings"] = "M4 7h9M17 7h3M4 17h3M11 17h9M15 4v6M9 14v6",
        ["profiles"] = "M16 9a4 4 0 1 0-8 0 4 4 0 0 0 8 0zM4 21c.8-3.8 3.8-6 8-6s7.2 2.2 8 6",
        ["folder"] = "M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z",
        ["clear"] = "M19 3l-7 7M9.5 10.5l4 4M3 21c3 0 6-1 8-4l-5.5-5.5C3 13.5 3 17 3 21z",
        ["refresh"] = "M20 11a8 8 0 0 0-14.5-3.5M4 4v4h4M4 13a8 8 0 0 0 14.5 3.5M20 20v-4h-4",
        ["build"] = "M12 3l8 4.5v9L12 21l-8-4.5v-9zM4.5 7.8L12 12l7.5-4.2M12 12v9",
        ["update"] = "M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 16V8M8.5 11.5L12 8l3.5 3.5",
        ["warning"] = "M12 4l9 16H3zM12 10v4M12 17h.01",
        ["play"] = "M8 5l12 7-12 7z",
        ["search"] = "M11 18a7 7 0 1 0 0-14 7 7 0 0 0 0 14zM21 21l-5-5",
        ["mods"] = "M12 3l9 5-9 5-9-5zM3 12.5l9 5 9-5",
        ["file"] = "M7 3h7l5 5v13H7zM14 3v5h5",
        ["shield"] = "M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z",
        ["chevron"] = "M6 9l6 6 6-6",
        ["check"] = "M5 12.5l4.5 4.5L19 7.5",
    };

    private static readonly Dictionary<string, Geometry?> Cache = new();

    public static bool Has(string name) => Paths.ContainsKey(name);

    public static Geometry? Get(string name)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(name, out var g)) return g;
            try { g = Paths.TryGetValue(name, out var d) ? Geometry.Parse(d) : null; }
            catch { g = null; }
            Cache[name] = g;
            return g;
        }
    }
}

/// <summary>Desenha um ícone vetorial com a cor do texto (ou de <see cref="Stroke"/>).</summary>
public sealed class S2Icon : Control
{
    public static readonly StyledProperty<string> IconNameProperty =
        AvaloniaProperty.Register<S2Icon, string>(nameof(IconName), "");
    public static readonly StyledProperty<IBrush?> StrokeProperty =
        AvaloniaProperty.Register<S2Icon, IBrush?>(nameof(Stroke));
    public static readonly StyledProperty<double> ThicknessProperty =
        AvaloniaProperty.Register<S2Icon, double>(nameof(Thickness), 1.9);
    public static readonly StyledProperty<bool> FilledProperty =
        AvaloniaProperty.Register<S2Icon, bool>(nameof(Filled), false);

    static S2Icon()
    {
        AffectsRender<S2Icon>(IconNameProperty, StrokeProperty, ThicknessProperty, FilledProperty,
            TextElement.ForegroundProperty);
        AffectsMeasure<S2Icon>(WidthProperty, HeightProperty);
    }

    public string IconName { get => GetValue(IconNameProperty); set => SetValue(IconNameProperty, value); }
    public IBrush? Stroke { get => GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public double Thickness { get => GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
    public bool Filled { get => GetValue(FilledProperty); set => SetValue(FilledProperty, value); }

    public S2Icon() { Width = 20; Height = 20; IsHitTestVisible = false; }

    public S2Icon(string name, double size = 20, IBrush? stroke = null, bool filled = false) : this()
    {
        IconName = name;
        Width = size;
        Height = size;
        Stroke = stroke;
        Filled = filled || name == "play";
    }

    protected override Size MeasureOverride(Size availableSize) => new(
        double.IsNaN(Width) ? 20 : Width, double.IsNaN(Height) ? 20 : Height);

    public override void Render(DrawingContext context)
    {
        var geo = S2Icons.Get(IconName);
        if (geo == null) return;
        var brush = Stroke ?? TextElement.GetForeground(this) ?? Brushes.Gray;
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 0 || h <= 0) return;
        double scale = Math.Min(w, h) / 24.0;
        double ox = (w - 24 * scale) / 2, oy = (h - 24 * scale) / 2;
        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(ox, oy)))
        {
            if (Filled || IconName == "play")
                context.DrawGeometry(brush, null, geo);
            else
                context.DrawGeometry(null, new Pen(brush, Thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geo);
        }
    }
}
