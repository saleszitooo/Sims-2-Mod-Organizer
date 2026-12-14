using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using S2MO.Core;

namespace S2MO.UI;

/// <summary>
/// Splash screen animada com fundo 100% transparente no estilo SKlauncher 4.0,
/// sincronizada com o carregamento inicial do cache e dos mods.
/// </summary>
public sealed class SplashWindow : Window
{
    private const double WindowW = 680;
    private const double WindowH = 260;
    private const double IconW = 90;
    private const double IconH = 132;
    private const double Gap = 22;
    private const double ShadowPad = 20;

    // Linha do tempo exata (segundos)
    private const double TEntryEnd = 0.45;
    private const double TSlideStart = 0.65;
    private const double TSlideEnd = 1.30;
    private const double THoldMinEnd = 2.50;
    private const double TExitDuration = 0.55;

    private static readonly FontFamily DisplayFont = new("Outfit,Inter,Plus Jakarta Sans,Adwaita Sans,Segoe UI Variable,Segoe UI,Noto Sans,sans-serif");

    private readonly Task _initTask;
    private readonly Action _onCompleted;
    private readonly Stopwatch _sw = new();
    private readonly DispatcherTimer _timer;

    private readonly Panel _rootGroup;
    private readonly ScaleTransform _rootScale = new(1, 1);
    private readonly Border _iconHost;
    private readonly ScaleTransform _iconScale = new(0.85, 0.85);
    private readonly TranslateTransform _iconTranslate = new(0, 0);
    private readonly Canvas _textMask;
    private readonly StackPanel _textStack;
    private readonly TranslateTransform _textTranslate = new(0, 0);

    private double _iconStartLeft;
    private double _slideDx;
    private double _maskLeft;
    private double _textW;
    private double _textH;
    private double? _exitStartSec;
    private bool _finished;
    private Win32LayeredHost? _layeredHost;

    public SplashWindow(Task initTask, Action onCompleted)
    {
        _initTask = initTask;
        _onCompleted = onCompleted;

        Title = AppInfo.Name;
        Icon = AppTheme.AppIcon();
        Width = WindowW;
        Height = WindowH;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        SystemDecorations = SystemDecorations.None;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        TransparencyBackgroundFallback = Brushes.Transparent;
        Background = Brushes.Transparent;
        if (SystemOps.IsWine)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = new PixelPoint(-32000, -32000);
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        // Garante que o estilo global de Window (S2WindowBg) não pinte fundo opaco na splash.
        Styles.Add(new Style(x => x.OfType<SplashWindow>())
        {
            Setters =
            {
                new Setter(BackgroundProperty, Brushes.Transparent),
                new Setter(TransparencyBackgroundFallbackProperty, Brushes.Transparent)
            }
        });

        var iconImg = new Image
        {
            Source = AppTheme.SplashBitmap(),
            Width = IconW,
            Height = IconH,
            Stretch = Stretch.Uniform,
            Effect = new DropShadowEffect
            {
                BlurRadius = 14,
                OffsetX = 0,
                OffsetY = 3,
                Color = Color.FromArgb(120, 0, 0, 0)
            }
        };
        RenderOptions.SetBitmapInterpolationMode(iconImg, BitmapInterpolationMode.HighQuality);

        _iconHost = new Border
        {
            Width = IconW,
            Height = IconH,
            Background = Brushes.Transparent,
            Opacity = 0,
            RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RenderTransform = new TransformGroup
            {
                Children = { _iconScale, _iconTranslate }
            },
            Child = iconImg
        };

        var titleText = new TextBlock
        {
            Text = "Sims 2 Mod Organizer",
            FontFamily = DisplayFont,
            FontSize = 31,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            LetterSpacing = -0.3,
            Effect = new DropShadowEffect
            {
                BlurRadius = 7,
                OffsetX = 0,
                OffsetY = 2,
                Color = Color.FromArgb(230, 8, 12, 24)
            }
        };

        var titleShadow = new TextBlock
        {
            Text = "Sims 2 Mod Organizer",
            FontFamily = DisplayFont,
            FontSize = 31,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(Color.FromArgb(135, 6, 10, 20)),
            LetterSpacing = -0.3,
            IsHitTestVisible = false,
            Margin = new Thickness(0, 1.5, 0, 0),
            Effect = new BlurEffect { Radius = 3 }
        };

        var titleLayer = new Grid
        {
            Children = { titleShadow, titleText }
        };

        var versionTag = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(1, 8, 0, 0),
            Padding = new Thickness(10, 3),
            CornerRadius = new CornerRadius(999),
            Background = new SolidColorBrush(Color.FromArgb(115, 10, 14, 26)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect
            {
                BlurRadius = 8,
                OffsetX = 0,
                OffsetY = 1,
                Color = Color.FromArgb(130, 0, 0, 0)
            },
            Child = new TextBlock
            {
                Text = $"v{AppInfo.FullVersion}",
                FontFamily = DisplayFont,
                FontSize = 12,
                FontWeight = FontWeight.SemiBold,
                LetterSpacing = 0.4,
                Foreground = new SolidColorBrush(Color.FromRgb(238, 244, 255))
            }
        };

        _textStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Background = Brushes.Transparent,
            Opacity = 0,
            RenderTransform = _textTranslate,
            Children = { titleLayer, versionTag }
        };
        _textStack.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        _textW = Math.Ceiling(_textStack.DesiredSize.Width);
        _textH = Math.Ceiling(_textStack.DesiredSize.Height);

        double totalW = IconW + Gap + _textW;
        _iconStartLeft = (WindowW - IconW) / 2.0;
        double iconEndLeft = (WindowW - totalW) / 2.0;
        _slideDx = iconEndLeft - _iconStartLeft;
        _maskLeft = iconEndLeft + IconW + Gap;

        _textMask = new Canvas
        {
            Width = _textW + ShadowPad,
            Height = _textH + ShadowPad * 2,
            Background = Brushes.Transparent,
            IsVisible = false
        };
        Canvas.SetLeft(_textStack, 0);
        Canvas.SetTop(_textStack, ShadowPad);
        _textMask.Children.Add(_textStack);

        var stage = new Canvas
        {
            Width = WindowW,
            Height = WindowH,
            Background = Brushes.Transparent
        };
        Canvas.SetLeft(_textMask, _maskLeft);
        Canvas.SetTop(_textMask, (WindowH - _textH) / 2.0 - ShadowPad);
        Canvas.SetLeft(_iconHost, _iconStartLeft);
        Canvas.SetTop(_iconHost, (WindowH - IconH) / 2.0);
        stage.Children.Add(_textMask);
        stage.Children.Add(_iconHost);

        _rootGroup = new Panel
        {
            Width = WindowW,
            Height = WindowH,
            Background = Brushes.Transparent,
            RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RenderTransform = _rootScale,
            Children = { stage }
        };
        Content = _rootGroup;

        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnTick);
        Opened += (_, _) =>
        {
            var (x, y, sc) = ComputeCenter();
            if (!_previewMode && OperatingSystem.IsWindows()
                && (SystemOps.IsWine || ActualTransparencyLevel != WindowTransparencyLevel.Transparent))
            {
                if (TryGetPlatformHandle()?.Handle is { } hwnd && hwnd != 0)
                    Win32LayeredHost.MakeRegionEmpty(hwnd);
                Position = new PixelPoint(-32000, -32000);
                _layeredHost = new Win32LayeredHost(x, y, WindowW, WindowH, sc, _rootGroup);
            }
            else
            {
                Position = new PixelPoint(x, y);
            }
            if (!_previewMode)
            {
                ApplyFrame(0);
                _layeredHost?.PushFrame();
                _sw.Restart();
                _timer.Start();
            }
        };
        Closed += (_, _) =>
        {
            _timer.Stop();
            _layeredHost?.Dispose();
            _layeredHost = null;
        };
    }

    private bool _previewMode;

    internal void SetPreviewTime(double t, double exitStart = 2.50)
    {
        _previewMode = true;
        _timer.Stop();
        ApplyFrame(t, exitStart);
    }

    private (int X, int Y, double Scale) ComputeCenter()
    {
        var scr = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (scr == null) return (0, 0, 1.0);
        double sc = scr.Scaling <= 0 ? 1 : scr.Scaling;
        var wa = scr.WorkingArea;
        return (
            wa.X + (int)Math.Round((wa.Width - WindowW * sc) / 2.0),
            wa.Y + (int)Math.Round((wa.Height - WindowH * sc) / 2.0),
            sc);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_finished) return;
        double t = _sw.Elapsed.TotalSeconds;

        if (_exitStartSec == null && t >= THoldMinEnd && _initTask.IsCompleted)
            _exitStartSec = t;

        if (_exitStartSec.HasValue && t >= _exitStartSec.Value + TExitDuration)
        {
            ApplyFrame(_exitStartSec.Value + TExitDuration);
            _layeredHost?.PushFrame();
            _finished = true;
            _timer.Stop();
            _layeredHost?.Dispose();
            _layeredHost = null;
            _onCompleted();
            Close();
            return;
        }

        ApplyFrame(t);
        _layeredHost?.PushFrame();
    }

    /// <summary>Atualiza transformações, opacidade e máscara para o instante <paramref name="t"/> (segundos).</summary>
    internal void ApplyFrame(double t, double? exitStartOverride = null)
    {
        double? exitStart = exitStartOverride ?? _exitStartSec;

        // 1) Entrada do ícone (0.0s - 0.45s)
        if (t <= TEntryEnd)
        {
            double u = Math.Clamp(t / TEntryEnd, 0, 1);
            double ease = CubicBezier(u, 0.22, 1.0, 0.36, 1.0);
            double s = 0.85 + 0.15 * ease;
            _iconScale.ScaleX = s;
            _iconScale.ScaleY = s;
            _iconHost.Opacity = ease;
            _iconTranslate.X = 0;
            _textMask.IsVisible = false;
            _rootGroup.Opacity = 1;
            _rootScale.ScaleX = 1;
            _rootScale.ScaleY = 1;
            return;
        }

        _iconScale.ScaleX = 1;
        _iconScale.ScaleY = 1;
        _iconHost.Opacity = 1;

        // 1b) Pausa curta centrada (0.45s - 0.65s)
        if (t < TSlideStart)
        {
            _iconTranslate.X = 0;
            _textMask.IsVisible = false;
            _rootGroup.Opacity = 1;
            _rootScale.ScaleX = 1;
            _rootScale.ScaleY = 1;
            return;
        }

        // 2) Deslizamento e revelação (0.65s - 1.30s) com curva cubic-bezier(0.22, 1, 0.36, 1)
        if (t <= TSlideEnd)
        {
            double u = Math.Clamp((t - TSlideStart) / (TSlideEnd - TSlideStart), 0, 1);
            double p = CubicBezier(u, 0.22, 1.0, 0.36, 1.0);

            _iconTranslate.X = _slideDx * p;
            double iconRight = _iconStartLeft + _slideDx * p + IconW;
            double clipX = Math.Max(0, (iconRight + Gap * p) - _maskLeft);

            _textMask.IsVisible = true;
            _textMask.Clip = new RectangleGeometry(new Rect(clipX, 0, Math.Max(0, _textW + ShadowPad - clipX), _textH + ShadowPad * 2));
            _textTranslate.X = -_textW * (1.0 - p);
            _textStack.Opacity = Math.Clamp(p / 0.45, 0, 1);

            _rootGroup.Opacity = 1;
            _rootScale.ScaleX = 1;
            _rootScale.ScaleY = 1;
            return;
        }

        // 3) Sustentação estável (1.30s - fim do carregamento / mínimo 2.50s)
        _iconTranslate.X = _slideDx;
        _textMask.IsVisible = true;
        _textMask.Clip = null;
        _textTranslate.X = 0;
        _textStack.Opacity = 1;

        if (!exitStart.HasValue || t <= exitStart.Value)
        {
            _rootGroup.Opacity = 1;
            _rootScale.ScaleX = 1;
            _rootScale.ScaleY = 1;
            return;
        }

        // 4) Saída (2.50s - 3.05s ou após término da inicialização)
        double eu = Math.Clamp((t - exitStart.Value) / TExitDuration, 0, 1);
        double ep = CubicBezier(eu, 0.22, 1.0, 0.36, 1.0);
        _rootGroup.Opacity = 1.0 - ep;
        double rs = 1.0 - 0.03 * ep;
        _rootScale.ScaleX = rs;
        _rootScale.ScaleY = rs;
    }

    private static double CubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;

        // Resolve x(t) = x por Newton-Raphson com fallback em busca binária.
        double lo = 0, hi = 1, t = x;
        for (int i = 0; i < 8; i++)
        {
            double xt = BezierCoord(t, x1, x2) - x;
            if (Math.Abs(xt) < 1e-6) break;
            double dxdt = BezierSlope(t, x1, x2);
            if (Math.Abs(dxdt) < 1e-6) break;
            double next = t - xt / dxdt;
            t = next is >= 0 and <= 1 ? next : (lo + hi) * 0.5;
        }

        if (Math.Abs(BezierCoord(t, x1, x2) - x) > 1e-4)
        {
            lo = 0; hi = 1;
            for (int i = 0; i < 16; i++)
            {
                t = (lo + hi) * 0.5;
                if (BezierCoord(t, x1, x2) < x) lo = t; else hi = t;
            }
        }
        return BezierCoord(t, y1, y2);
    }

    private static double BezierCoord(double t, double p1, double p2)
    {
        double u = 1 - t;
        return 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t;
    }

    private static double BezierSlope(double t, double p1, double p2)
    {
        double u = 1 - t;
        return 3 * u * u * p1 + 6 * u * t * (p2 - p1) + 3 * t * t * (1 - p2);
    }

    /// <summary>
    /// Host Win32 em janela WS_EX_LAYERED puro (UpdateLayeredWindow) usado no Wine ou quando
    /// o compositor do Windows não fornece transparência por pixel, evitando barra/fundo preto.
    /// </summary>
    private sealed class Win32LayeredHost : IDisposable
    {
        private sealed class DibFramebuffer : ILockedFramebuffer
        {
            public nint Address { get; }
            public PixelSize Size { get; }
            public int RowBytes { get; }
            public Vector Dpi { get; }
            public PixelFormat Format => PixelFormat.Bgra8888;
            public DibFramebuffer(nint addr, int w, int h, double dpi)
            {
                Address = addr;
                Size = new PixelSize(w, h);
                RowBytes = w * 4;
                Dpi = new Vector(dpi, dpi);
            }
            public void Dispose() { }
        }

        private readonly double _dipW, _dipH;
        private readonly int _pxW, _pxH, _x, _y;
        private readonly Control _visual;
        private readonly RenderTargetBitmap _rtb;
        private readonly DibFramebuffer _fb;
        private readonly nint _hwnd, _screenDc, _memDc, _hBmp, _oldBmp;
        private bool _disposed;

        public Win32LayeredHost(int x, int y, double dipW, double dipH, double scale, Control visual)
        {
            _x = x;
            _y = y;
            _dipW = dipW;
            _dipH = dipH;
            _pxW = Math.Max(1, (int)Math.Round(dipW * scale));
            _pxH = Math.Max(1, (int)Math.Round(dipH * scale));
            _visual = visual;

            double dpi = 96.0 * scale;
            _rtb = new RenderTargetBitmap(new PixelSize(_pxW, _pxH), new Vector(dpi, dpi));

            _screenDc = GetDC(0);
            _memDc = CreateCompatibleDC(_screenDc);
            var bmi = new BITMAPINFO
            {
                biSize = Marshal.SizeOf<BITMAPINFO>(),
                biWidth = _pxW,
                biHeight = -_pxH,
                biPlanes = 1,
                biBitCount = 32
            };
            _hBmp = CreateDIBSection(_memDc, ref bmi, 0, out var bits, 0, 0);
            _oldBmp = SelectObject(_memDc, _hBmp);
            _fb = new DibFramebuffer(bits, _pxW, _pxH, dpi);

            const uint exStyle = 0x00080000 | 0x00000008 | 0x00000080 | 0x08000000; // WS_EX_LAYERED | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
            const int wsPopupVisible = unchecked((int)0x90000000); // WS_POPUP | WS_VISIBLE
            _hwnd = CreateWindowExW(exStyle, "STATIC", "", wsPopupVisible, _x, _y, _pxW, _pxH, 0, 0, 0, 0);
        }

        public static void MakeRegionEmpty(nint hwnd)
        {
            var rgn = CreateRectRgn(0, 0, 0, 0);
            if (rgn != 0) SetWindowRgn(hwnd, rgn, false);
        }

        public void PushFrame()
        {
            if (_disposed || _hwnd == 0) return;
            _visual.Measure(new Size(_dipW, _dipH));
            _visual.Arrange(new Rect(0, 0, _dipW, _dipH));
            using (_rtb.CreateDrawingContext(true)) { }
            _rtb.Render(_visual);
            _rtb.CopyPixels(_fb, AlphaFormat.Premul);

            var ptDst = new POINT { x = _x, y = _y };
            var sz = new SIZE { cx = _pxW, cy = _pxH };
            var ptSrc = new POINT { x = 0, y = 0 };
            var bf = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
            UpdateLayeredWindow(_hwnd, _screenDc, ref ptDst, ref sz, _memDc, ref ptSrc, 0, ref bf, 2);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_hwnd != 0) DestroyWindow(_hwnd);
            if (_memDc != 0)
            {
                SelectObject(_memDc, _oldBmp);
                if (_hBmp != 0) DeleteObject(_hBmp);
                DeleteDC(_memDc);
            }
            if (_screenDc != 0) ReleaseDC(0, _screenDc);
            _rtb.Dispose();
        }

        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential)] private struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFO { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern nint CreateWindowExW(uint exStyle, string cls, string name, int style, int x, int y, int w, int h, nint parent, nint menu, nint inst, nint param);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(nint hwnd, nint hRgn, bool bRedraw);
        [DllImport("user32.dll")] private static extern bool DestroyWindow(nint hwnd);
        [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(nint hwnd, nint hdcDst, ref POINT pptDst, ref SIZE psize, nint hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);
        [DllImport("user32.dll")] private static extern nint GetDC(nint hwnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(nint hwnd, nint hdc);
        [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint hdc);
        [DllImport("gdi32.dll")] private static extern nint CreateRectRgn(int x1, int y1, int x2, int y2);
        [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint hdc, ref BITMAPINFO pbmi, uint usage, out nint ppvBits, nint hSection, uint offset);
        [DllImport("gdi32.dll")] private static extern nint SelectObject(nint hdc, nint h);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint ho);
    }
}
