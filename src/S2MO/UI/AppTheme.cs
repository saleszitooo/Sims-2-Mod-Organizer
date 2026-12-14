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
        const string set = "default";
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

    public static Bitmap? SplashBitmap()
    {
        try
        {
            using var s = AssetLoader.Open(new Uri("avares://s2mo/Assets/splash-logo.png"));
            return new Bitmap(s);
        }
        catch
        {
            return AppBitmap();
        }
    }

    public static IImage? AppHeaderBitmap()
    {
        var bmp = AppBitmap();
        if (bmp == null) return null;
        try
        {
            var sz = bmp.PixelSize;
            if (sz.Width >= 1318 && sz.Height >= 1260)
                return new CroppedBitmap(bmp, new PixelRect(238, 180, 1080, 1080));
        }
        catch { }
        return bmp;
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

    /// <summary>Temas disponíveis (ids): horizon, aurelis, glass, liquid.</summary>
    public static string[] ThemeIds => S2MOLibrary.S2Theme.Names;

    public static string CurrentTheme { get; private set; } = "horizon";
    public static string CurrentAccent { get; private set; } = "";

    /// <summary>Carrega um tema (e a cor de destaque) em todo o aplicativo.</summary>
    public static void Apply(string? theme, string? accentHex)
    {
        CurrentTheme = string.IsNullOrWhiteSpace(theme) ? "horizon" : theme!;
        CurrentAccent = accentHex ?? "";
        S2MOLibrary.S2Theme.Apply(CurrentTheme, CurrentAccent);
    }

    /// <summary>Troca só o tema (o id vem de <see cref="ThemeIds"/>).</summary>
    public static void ApplyMode(string? theme) => Apply(theme, CurrentAccent);

    public static readonly string[] AccentPresets =
    {
        "#4318FF", "#0078D4", "#1ABC9C", "#8E44AD", "#27AE60", "#E67E22", "#E74C3C", "#E84393"
    };

    /// <summary>Aplica a cor de destaque (hex #RRGGBB). Vazio = cor do tema.</summary>
    public static void ApplyAccent(string? hex) => Apply(CurrentTheme, hex);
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
