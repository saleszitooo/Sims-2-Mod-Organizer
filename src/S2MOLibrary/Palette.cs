using Avalonia;
using Avalonia.Media;

namespace S2MOLibrary;

/// <summary>Cores de uma "etiqueta" (chip): fundo, borda e texto.</summary>
public sealed class ChipColors
{
    public Color Bg { get; init; }
    public Color Border { get; init; }
    public Color Fg { get; init; }
}

/// <summary>Uma mancha de cor do fundo "aurora" (coordenadas de uma tela de referência 1440x900).</summary>
public readonly record struct Blob(double X, double Y, double Rx, double Ry, Color Color, double Opacity);

/// <summary>
/// Todos os valores visuais de um tema. As janelas e os controles só leem daqui,
/// então trocar de tema é trocar de Palette.
/// </summary>
public sealed class Palette
{
    public string Name { get; init; } = "horizon";
    /// <summary>sidebar (Horizon) | topbar (Aurelis) | glass (Glassmorphism e Liquid Glass)</summary>
    public string Layout { get; init; } = "sidebar";
    public bool Dark { get; init; }
    public bool Glass { get; init; }

    public IBrush WindowBrush { get; init; } = Brushes.White;
    public Color WindowSolid { get; init; } = Colors.White;
    public Blob[] Blobs { get; init; } = Array.Empty<Blob>();
    /// <summary>Quanto os raios das manchas são ampliados para imitar o desfoque (1 = sem aumento).</summary>
    public double BlobGrow { get; init; } = 1.35;

    public Color Surface { get; init; }
    public Color SurfaceBorder { get; init; } = Colors.Transparent;
    public string PanelShadow { get; init; } = "";
    public double PanelRadius { get; init; } = 20;
    public double CtrlRadius { get; init; } = 12;
    public double RowRadius { get; init; } = 12;
    public double RowHeight { get; init; } = 48;
    public double ToolbarRadius { get; init; } = 16;

    public Color Text { get; init; }
    public Color Muted { get; init; }
    public Color Faint { get; init; }
    public Color Input { get; init; }
    public Color Border { get; init; }
    public Color Hover { get; init; }
    public Color Selected { get; init; }
    public Color SelectedEdge { get; init; } = Colors.Transparent;
    public double SelectedEdgeThickness { get; init; }

    public Color Accent { get; set; }
    public Color AccentFrom { get; set; }
    public Color AccentTo { get; set; }
    public Color AccentText { get; set; } = Colors.White;
    public Color AccentSoft { get; init; }

    public Color ToolBg { get; init; }
    public Color ToolBgHover { get; init; }
    public Color ToolBorder { get; init; } = Colors.Transparent;
    public Color ToolFg { get; init; }

    public Color WarnBg { get; init; }
    public Color WarnFg { get; init; }
    public Color WarnBorder { get; init; } = Colors.Transparent;

    public Color Popup { get; init; }
    public Color CheckBorder { get; init; }
    public Color CheckBg { get; init; }

    public Dictionary<string, ChipColors> Chips { get; init; } = new();

    public ChipColors Chip(string kind) =>
        Chips.TryGetValue(kind, out var c) ? c : Chips.Values.FirstOrDefault() ?? new ChipColors { Bg = Colors.Gray, Fg = Colors.White };

    public LinearGradientBrush AccentBrush(double angleDeg = 135) => GradientOf(AccentFrom, AccentTo, angleDeg);

    public static LinearGradientBrush GradientOf(Color a, Color b, double angleDeg = 135)
    {
        double r = angleDeg * Math.PI / 180.0;
        // CSS: 0deg aponta para cima, 90deg para a direita.
        double dx = Math.Sin(r), dy = -Math.Cos(r);
        var start = new RelativePoint(0.5 - dx / 2, 0.5 - dy / 2, RelativeUnit.Relative);
        var end = new RelativePoint(0.5 + dx / 2, 0.5 + dy / 2, RelativeUnit.Relative);
        return new LinearGradientBrush
        {
            StartPoint = start,
            EndPoint = end,
            GradientStops = { new GradientStop(a, 0), new GradientStop(b, 1) }
        };
    }

    // ------------------------------------------------------------------ utilidades de cor

    public static Color C(string hex) => Color.Parse(hex);

    public static Color Shade(Color c, double amount)
    {
        byte F(byte v) => amount >= 0
            ? (byte)Math.Round(v + (255 - v) * amount)
            : (byte)Math.Round(v * (1 + amount));
        return Color.FromArgb(c.A, F(c.R), F(c.G), F(c.B));
    }

    public static Color WithAlpha(Color c, double alpha) => Color.FromArgb((byte)Math.Round(255 * Math.Clamp(alpha, 0, 1)), c.R, c.G, c.B);

    public static double Luminance(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;

    /// <summary>Troca a cor de destaque (hex) mantendo o resto do tema.</summary>
    public void ApplyAccent(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex) || !Color.TryParse(hex, out var c)) return;
        Accent = c;
        AccentTo = c;
        AccentFrom = Shade(c, 0.3);
        AccentText = Luminance(c) > 0.62 ? C("#1A1405") : Colors.White;
    }

    // ------------------------------------------------------------------ os quatro temas

    public static readonly string[] Names = { "horizon", "aurelis", "glass", "liquid" };

    public static Palette Create(string? name) => (name ?? "").ToLowerInvariant() switch
    {
        "aurelis" => Aurelis(),
        "glass" => GlassMorphism(),
        "liquid" => LiquidGlass(),
        _ => Horizon()
    };

    private static ChipColors Chip(string bg, string border, string fg) =>
        new() { Bg = C(bg), Border = C(border), Fg = C(fg) };

    public static Palette Horizon() => new()
    {
        Name = "horizon",
        Layout = "sidebar",
        Dark = false,
        WindowBrush = new SolidColorBrush(C("#F4F7FE")),
        WindowSolid = C("#F4F7FE"),
        Surface = C("#FFFFFF"),
        PanelShadow = "14 17 40 4 #147090B0",
        PanelRadius = 20,
        CtrlRadius = 12,
        RowRadius = 12,
        RowHeight = 48,
        ToolbarRadius = 12,
        Text = C("#2B3674"),
        Muted = C("#66719A"),
        Faint = C("#A3AED0"),
        Input = C("#F4F7FE"),
        Border = C("#E9EDF7"),
        Hover = C("#F6F8FE"),
        Selected = C("#EEF1FF"),
        Accent = C("#4318FF"),
        AccentFrom = C("#868CFF"),
        AccentTo = C("#4318FF"),
        AccentText = Colors.White,
        AccentSoft = C("#F4F7FE"),
        ToolBg = Colors.Transparent,
        ToolBgHover = C("#EEF1FB"),
        ToolFg = C("#6B779C"),
        WarnBg = C("#FFF0D6"),
        WarnFg = C("#A86400"),
        Popup = C("#FFFFFF"),
        CheckBorder = C("#C6CEE6"),
        CheckBg = C("#FFFFFF"),
        Chips =
        {
            ["plus"] = Chip("#E1F8EE", "#00000000", "#0B7A4B"),
            ["minus"] = Chip("#FFE6EA", "#00000000", "#B4233F"),
            ["both"] = Chip("#FFF0D6", "#00000000", "#8A5200"),
            ["gray"] = Chip("#E9EDF7", "#00000000", "#566184"),
            ["new"] = Chip("#E3E9FF", "#00000000", "#2B3FB8"),
        }
    };

    public static Palette Aurelis() => new()
    {
        Name = "aurelis",
        Layout = "topbar",
        Dark = true,
        WindowBrush = new SolidColorBrush(C("#0C0D10")),
        WindowSolid = C("#0C0D10"),
        BlobGrow = 1.0,
        Blobs = new[]
        {
            new Blob(1280, 40, 320, 260, C("#E9B44C"), 0.20),
            new Blob(100, 890, 300, 250, C("#4FD1A0"), 0.10),
        },
        Surface = C("#14161B"),
        SurfaceBorder = C("#232730"),
        PanelRadius = 16,
        CtrlRadius = 12,
        RowRadius = 10,
        RowHeight = 46,
        ToolbarRadius = 12,
        Text = C("#ECEEF3"),
        Muted = C("#9AA1B2"),
        Faint = C("#8D95A8"),
        Input = C("#0E1014"),
        Border = C("#232730"),
        Hover = C("#191C23"),
        Selected = C("#1B1F27"),
        SelectedEdge = C("#E9B44C"),
        SelectedEdgeThickness = 3,
        Accent = C("#E9B44C"),
        AccentFrom = C("#F3CB74"),
        AccentTo = C("#D99A30"),
        AccentText = C("#1A1405"),
        AccentSoft = C("#1F1B10"),
        ToolBg = C("#1A1D24"),
        ToolBgHover = C("#232730"),
        ToolBorder = C("#2A2F3A"),
        ToolFg = C("#CDD2DE"),
        WarnBg = C("#2A2110"),
        WarnFg = C("#F1C569"),
        WarnBorder = C("#5A4620"),
        Popup = C("#1A1D24"),
        CheckBorder = C("#4A5162"),
        CheckBg = C("#0E1014"),
        Chips =
        {
            ["plus"] = Chip("#1F4FD1A0", "#474FD1A0", "#6FE0B4"),
            ["minus"] = Chip("#1FFF7A8A", "#47FF7A8A", "#FF9AA7"),
            ["both"] = Chip("#1FE9B44C", "#47E9B44C", "#F1C569"),
            ["gray"] = Chip("#1FAAB1C2", "#47AAB1C2", "#AAB1C2"),
            ["new"] = Chip("#1F7AA8FF", "#477AA8FF", "#A3C3FF"),
        }
    };

    public static Palette GlassMorphism()
    {
        var bg = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(C("#150D3D"), 0),
                new GradientStop(C("#2B1A73"), 0.38),
                new GradientStop(C("#6A2A9E"), 0.70),
                new GradientStop(C("#B53A7D"), 1)
            }
        };
        return new Palette
        {
            Name = "glass",
            Layout = "glass",
            Dark = true,
            Glass = true,
            WindowBrush = bg,
            WindowSolid = C("#2B1A73"),
            Blobs = new[]
            {
                new Blob(140, 120, 260, 260, C("#2FD4FF"), 0.45),
                new Blob(1310, 370, 230, 230, C("#FF3D9A"), 0.42),
                new Blob(828, 840, 310, 260, C("#6B4BFF"), 0.50),
                new Blob(235, 700, 120, 120, C("#52F5B0"), 0.28),
            },
            Surface = C("#17FFFFFF"),
            SurfaceBorder = C("#33FFFFFF"),
            PanelShadow = "0 10 40 0 #590A0528",
            PanelRadius = 22,
            CtrlRadius = 14,
            RowRadius = 14,
            RowHeight = 50,
            ToolbarRadius = 16,
            Text = C("#F2FFFFFF"),
            Muted = C("#B8FFFFFF"),
            Faint = C("#8CFFFFFF"),
            Input = C("#1FFFFFFF"),
            Border = C("#26FFFFFF"),
            Hover = C("#12FFFFFF"),
            Selected = C("#24FFFFFF"),
            Accent = C("#37D8C8"),
            AccentFrom = C("#8BFBC0"),
            AccentTo = C("#37D8C8"),
            AccentText = C("#04302A"),
            AccentSoft = C("#1F37D8C8"),
            ToolBg = C("#1FFFFFFF"),
            ToolBgHover = C("#33FFFFFF"),
            ToolBorder = C("#33FFFFFF"),
            ToolFg = C("#F2FFFFFF"),
            WarnBg = C("#33FFC24B"),
            WarnFg = C("#FFD98A"),
            WarnBorder = C("#66FFC24B"),
            Popup = C("#2A1E66"),
            CheckBorder = C("#80FFFFFF"),
            CheckBg = C("#14FFFFFF"),
            Chips =
            {
                ["plus"] = Chip("#2E34D399", "#5934D399", "#A7F3D0"),
                ["minus"] = Chip("#2EFB7185", "#59FB7185", "#FECDD3"),
                ["both"] = Chip("#2EFBBF24", "#59FBBF24", "#FDE68A"),
                ["gray"] = Chip("#2ECBD5E1", "#59CBD5E1", "#E2E8F0"),
                ["new"] = Chip("#2E60A5FA", "#5960A5FA", "#BFDBFE"),
            }
        };
    }

    public static Palette LiquidGlass()
    {
        return new Palette
        {
            Name = "liquid",
            Layout = "glass",
            Dark = false,
            Glass = true,
            WindowBrush = new SolidColorBrush(C("#DFE8FF")),
            WindowSolid = C("#DFE8FF"),
            Blobs = new[]
            {
                new Blob(220, 100, 380, 280, C("#5EEAD4"), 0.75),
                new Blob(840, 40, 350, 260, C("#A78BFA"), 0.70),
                new Blob(1310, 300, 310, 280, C("#F9A8D4"), 0.70),
                new Blob(240, 860, 360, 260, C("#60A5FA"), 0.60),
                new Blob(976, 900, 320, 240, C("#86EFAC"), 0.55),
                new Blob(786, 502, 210, 160, C("#C4B5FD"), 0.40),
            },
            Surface = C("#57FFFFFF"),
            SurfaceBorder = C("#BFFFFFFF"),
            PanelShadow = "0 22 50 0 #2E3C50AA",
            PanelRadius = 34,
            CtrlRadius = 20,
            RowRadius = 22,
            RowHeight = 52,
            ToolbarRadius = 36,
            Text = C("#1B2340"),
            Muted = C("#4B567C"),
            Faint = C("#6C7699"),
            Input = C("#80FFFFFF"),
            Border = C("#66FFFFFF"),
            Hover = C("#66FFFFFF"),
            Selected = C("#C7FFFFFF"),
            Accent = C("#6366F1"),
            AccentFrom = C("#34D3C0"),
            AccentTo = C("#6366F1"),
            AccentText = Colors.White,
            AccentSoft = C("#336366F1"),
            ToolBg = C("#66FFFFFF"),
            ToolBgHover = C("#A6FFFFFF"),
            ToolBorder = C("#99FFFFFF"),
            ToolFg = C("#1B2340"),
            WarnBg = C("#3DF59E0B"),
            WarnFg = C("#7A4700"),
            WarnBorder = C("#66F59E0B"),
            Popup = C("#F2F4FF"),
            CheckBorder = C("#8A94B8"),
            CheckBg = C("#99FFFFFF"),
            Chips =
            {
                ["plus"] = Chip("#3310B981", "#6610B981", "#075E41"),
                ["minus"] = Chip("#2EF43F5E", "#66F43F5E", "#9D1235"),
                ["both"] = Chip("#3DF59E0B", "#66F59E0B", "#7A4700"),
                ["gray"] = Chip("#29475569", "#59475569", "#37425A"),
                ["new"] = Chip("#333B82F6", "#663B82F6", "#1A3FB0"),
            }
        };
    }
}
