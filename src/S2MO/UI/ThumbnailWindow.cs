using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using S2MO.Core;

namespace S2MO.UI;

/// <summary>Mostra as miniaturas (recursos THUM) dos pacotes de um mod, uma por vez.</summary>
public sealed class ThumbnailWindow : Window
{
    private readonly List<(PackageInfo Pkg, ResKey Key)> _items = new();
    private readonly Image _image = new() { Stretch = Stretch.Uniform };
    private readonly TextBlock _title = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _counter = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private int _index;

    public ThumbnailWindow(List<PackageInfo> packages)
    {
        Title = Loc.T("m.thumb");
        Icon = AppTheme.AppIcon();
        Width = 560;
        Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        foreach (var p in packages)
            foreach (var k in p.Keys)
                if (ResourceTypes.IsThumbnail(k.Type)) _items.Add((p, k));

        var prev = new Button { Content = "<", MinWidth = 48 };
        var next = new Button { Content = ">", MinWidth = 48 };
        var close = new Button { Content = Loc.T("close"), MinWidth = 90, IsCancel = true };
        prev.Click += async (_, _) => await ShowAsync(_index - 1);
        next.Click += async (_, _) => await ShowAsync(_index + 1);
        close.Click += (_, _) => Close();
        Closing += (_, _) => { if (_image.Source is IDisposable oldBmp) { _image.Source = null; oldBmp.Dispose(); } };

        var nav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center };
        nav.Children.Add(prev);
        nav.Children.Add(_counter);
        nav.Children.Add(next);
        nav.Children.Add(close);

        var checker = AppTheme.Icon("checkerboard_500");
        var back = new Border
        {
            Margin = new Thickness(10),
            Background = checker != null ? new ImageBrush(checker) { TileMode = TileMode.Tile, Stretch = Stretch.None, DestinationRect = new Avalonia.RelativeRect(0, 0, 500, 500, Avalonia.RelativeUnit.Absolute) } : Brushes.Gray,
            Child = _image
        };

        var root = new DockPanel { Margin = new Thickness(6) };
        var bottom = new StackPanel { Spacing = 6, Margin = new Thickness(0, 6, 0, 0) };
        bottom.Children.Add(_title);
        bottom.Children.Add(nav);
        DockPanel.SetDock(bottom, Dock.Bottom);
        root.Children.Add(bottom);
        root.Children.Add(back);
        Content = root;
    }

    public async Task<bool> LoadAsync()
    {
        if (_items.Count == 0) return false;
        await ShowAsync(0);
        return true;
    }

    private async Task ShowAsync(int index)
    {
        if (_items.Count == 0) return;
        _index = (index % _items.Count + _items.Count) % _items.Count;
        var (pkg, key) = _items[_index];
        _title.Text = pkg.FileName + "  " + key;
        _counter.Text = $"({_index + 1}/{_items.Count})";
        var data = await Task.Run(() =>
        {
            try
            {
                using var fs = new FileStream(pkg.FullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var idx = Dbpf.ReadIndex(fs);
                var e = idx.Entries.FirstOrDefault(x => x.Key.Equals(key));
                return e == null ? null : Dbpf.ReadData(fs, e);
            }
            catch { return null; }
        });
        if (_image.Source is IDisposable oldBmp) oldBmp.Dispose();
        _image.Source = data == null ? null : ImageUtil.TryLoad(data);
    }
}
