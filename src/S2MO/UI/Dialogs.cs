using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using S2MO.Core;

namespace S2MO.UI;

public enum Choice { Yes, No, Cancel }

public static class Dialogs
{
    public static Window NewDialog(string title, Control content, double minWidth = 320)
    {
        return new Window
        {
            Title = title,
            Icon = AppTheme.AppIcon(),
            SizeToContent = SizeToContent.WidthAndHeight,
            MinWidth = minWidth,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = content
        };
    }

    private static StackPanel Buttons(params Button[] buttons)
    {
        var p = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };
        foreach (var b in buttons) p.Children.Add(b);
        return p;
    }

    private static Button Btn(string text, bool isDefault = false, bool isCancel = false) => new()
    {
        Content = text,
        MinWidth = 84,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        IsDefault = isDefault,
        IsCancel = isCancel
    };

    public static async Task Message(Window owner, string title, string text)
    {
        var ok = Btn(Loc.T("ok"), true, true);
        var panel = new StackPanel { Margin = new Thickness(18), Spacing = 14, MaxWidth = 560 };
        panel.Children.Add(new TextBlock { Text = text, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        panel.Children.Add(Buttons(ok));
        var w = NewDialog(title, panel);
        ok.Click += (_, _) => w.Close();
        await w.ShowDialog(owner);
    }

    public static async Task<bool> Confirm(Window owner, string title, string text)
        => await Ask(owner, title, text, false) == Choice.Yes;

    public static async Task<Choice> Ask(Window owner, string title, string text, bool withNoAndCancel)
    {
        var yes = Btn(Loc.T("yes"), true);
        var no = Btn(Loc.T("no"), false, !withNoAndCancel);
        var cancel = Btn(Loc.T("cancel"), false, true);
        var panel = new StackPanel { Margin = new Thickness(18), Spacing = 14, MaxWidth = 560 };
        panel.Children.Add(new TextBlock { Text = text, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        panel.Children.Add(withNoAndCancel ? Buttons(yes, no, cancel) : Buttons(yes, no));
        var w = NewDialog(title, panel);
        var result = Choice.Cancel;
        yes.Click += (_, _) => { result = Choice.Yes; w.Close(); };
        no.Click += (_, _) => { result = Choice.No; w.Close(); };
        cancel.Click += (_, _) => { result = Choice.Cancel; w.Close(); };
        await w.ShowDialog(owner);
        return result;
    }

    public static async Task<string?> Prompt(Window owner, string title, string label, string initial = "")
    {
        var tb = new TextBox { Text = initial, MinWidth = 340 };
        var ok = Btn(Loc.T("ok"), true);
        var cancel = Btn(Loc.T("cancel"), false, true);
        var panel = new StackPanel { Margin = new Thickness(18), Spacing = 10 };
        panel.Children.Add(new TextBlock { Text = label });
        panel.Children.Add(tb);
        panel.Children.Add(Buttons(ok, cancel));
        var w = NewDialog(title, panel);
        string? result = null;
        ok.Click += (_, _) => { result = tb.Text ?? ""; w.Close(); };
        cancel.Click += (_, _) => w.Close();
        w.Opened += (_, _) => { tb.Focus(); tb.SelectAll(); };
        await w.ShowDialog(owner);
        return result;
    }

    /// <summary>Escolha de um item de uma lista (ex.: mod de destino).</summary>
    public static async Task<string?> PickFromList(Window owner, string title, string label, IEnumerable<string> items)
    {
        var list = new ListBox { ItemsSource = items.ToList(), Height = 260, MinWidth = 340 };
        var ok = Btn(Loc.T("ok"), true);
        var cancel = Btn(Loc.T("cancel"), false, true);
        var panel = new StackPanel { Margin = new Thickness(18), Spacing = 10 };
        panel.Children.Add(new TextBlock { Text = label });
        panel.Children.Add(list);
        panel.Children.Add(Buttons(ok, cancel));
        var w = NewDialog(title, panel);
        string? result = null;
        ok.Click += (_, _) => { result = list.SelectedItem as string; w.Close(); };
        list.DoubleTapped += (_, _) => { if (list.SelectedItem is string s) { result = s; w.Close(); } };
        cancel.Click += (_, _) => w.Close();
        await w.ShowDialog(owner);
        return result;
    }

    public static async Task<string?> PickFolder(Window owner, string title, string? startPath = null)
    {
        var opts = new FolderPickerOpenOptions { Title = title, AllowMultiple = false };
        if (!string.IsNullOrEmpty(startPath) && Directory.Exists(startPath))
            opts.SuggestedStartLocation = await owner.StorageProvider.TryGetFolderFromPathAsync(startPath);
        var res = await owner.StorageProvider.OpenFolderPickerAsync(opts);
        return res.Count > 0 ? res[0].TryGetLocalPath() : null;
    }

    public static async Task<List<string>> PickFiles(Window owner, string title, string filterName, string[] patterns, bool multiple, string? startPath = null)
    {
        var opts = new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = multiple,
            FileTypeFilter = new[] { new FilePickerFileType(filterName) { Patterns = patterns }, FilePickerFileTypes.All }
        };
        if (!string.IsNullOrEmpty(startPath) && Directory.Exists(startPath))
            opts.SuggestedStartLocation = await owner.StorageProvider.TryGetFolderFromPathAsync(startPath);
        var res = await owner.StorageProvider.OpenFilePickerAsync(opts);
        var list = new List<string>();
        foreach (var f in res)
        {
            var p = f.TryGetLocalPath();
            if (p != null) list.Add(p);
        }
        return list;
    }
}
