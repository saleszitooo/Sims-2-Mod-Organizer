using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using S2MO.Core;

namespace S2MO.UI;

public static class AppTheme
{
    private static readonly Dictionary<string, Bitmap?> IconCache = new();

    public static readonly string[] IconSets = { "default", "turquoise" };

    /// <summary>Carrega um ícone do conjunto escolhido (default ou turquoise).</summary>
    public static Bitmap? Icon(string name)
    {
        var set = Services.Settings.IconSet;
        if (!IconSets.Contains(set)) set = "default";
        var key = set + "/" + name;
        lock (IconCache)
        {
            if (IconCache.TryGetValue(key, out var bmp)) return bmp;
            try
            {
                using var s = AssetLoader.Open(new Uri($"avares://s2mo/Assets/icons/{set}/{name}.png"));
                bmp = new Bitmap(s);
            }
            catch
            {
                bmp = null;
            }
            IconCache[key] = bmp;
            return bmp;
        }
    }

    public static WindowIcon? AppIcon()
    {
        try
        {
            using var s = AssetLoader.Open(new Uri("avares://s2mo/Assets/app.png"));
            return new WindowIcon(new Bitmap(s));
        }
        catch
        {
            return null;
        }
    }

    public static Bitmap? AppBitmap()
    {
        try
        {
            using var s = AssetLoader.Open(new Uri("avares://s2mo/Assets/app.png"));
            return new Bitmap(s);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Limita a janela à área útil da tela e garante que a barra de título fique visível.</summary>
    public static void FitToScreen(Window w)
    {
        void Fit()
        {
            var scr = w.Screens.ScreenFromWindow(w) ?? w.Screens.Primary;
            if (scr == null) return;
            double sc = scr.Scaling <= 0 ? 1 : scr.Scaling;
            var wa = scr.WorkingArea;
            double maxW = wa.Width / sc - 40, maxH = wa.Height / sc - 80;
            if (w.Width > maxW) w.Width = maxW;
            if (!double.IsNaN(w.Height) && w.Height > maxH) w.Height = maxH;
            int x = w.Position.X, y = w.Position.Y;
            int wPx = (int)(w.Width * sc), hPx = (int)((double.IsNaN(w.Height) ? maxH : w.Height) * sc);
            x = Math.Max(wa.X, Math.Min(x, wa.Right - wPx));
            y = Math.Max(wa.Y, Math.Min(y, wa.Bottom - hPx - (int)(40 * sc)));
            w.Position = new PixelPoint(x, y);
        }
        w.Opened += (_, _) => { Fit(); Avalonia.Threading.Dispatcher.UIThread.Post(Fit); };
    }

    public static void ApplyMode(string? mode)
    {
        var app = Application.Current;
        if (app == null) return;
        app.RequestedThemeVariant = string.Equals(mode, "dark", StringComparison.OrdinalIgnoreCase)
            ? Avalonia.Styling.ThemeVariant.Dark
            : Avalonia.Styling.ThemeVariant.Light;
    }

    public static readonly string[] AccentPresets =
    {
        "#0078D4", "#1ABC9C", "#2DD4BF", "#8E44AD", "#27AE60", "#E67E22", "#E74C3C", "#E84393"
    };

    /// <summary>Aplica a cor de destaque (hex #RRGGBB). Vazio = padrão do tema.</summary>
    public static void ApplyAccent(string? hex)
    {
        var app = Application.Current;
        if (app == null) return;
        string[] keys =
        {
            "SystemAccentColor", "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3",
            "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3"
        };
        if (string.IsNullOrWhiteSpace(hex) || !Color.TryParse(hex, out var c))
        {
            foreach (var k in keys) app.Resources.Remove(k);
            return;
        }
        app.Resources["SystemAccentColor"] = c;
        app.Resources["SystemAccentColorLight1"] = Shade(c, 0.15);
        app.Resources["SystemAccentColorLight2"] = Shade(c, 0.30);
        app.Resources["SystemAccentColorLight3"] = Shade(c, 0.45);
        app.Resources["SystemAccentColorDark1"] = Shade(c, -0.15);
        app.Resources["SystemAccentColorDark2"] = Shade(c, -0.30);
        app.Resources["SystemAccentColorDark3"] = Shade(c, -0.45);
    }

    private static Color Shade(Color c, double amount)
    {
        byte F(byte v) => amount >= 0
            ? (byte)Math.Round(v + (255 - v) * amount)
            : (byte)Math.Round(v * (1 + amount));
        return Color.FromRgb(F(c.R), F(c.G), F(c.B));
    }
}

/// <summary>Converte o nome de um ícone (string) em imagem.</summary>
public sealed class IconConverter : IValueConverter
{
    public static readonly IconConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string s && s.Length > 0 ? AppTheme.Icon(s) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
