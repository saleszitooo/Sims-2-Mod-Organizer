using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using S2MO.Core;

namespace S2MO.UI;

public sealed class ProfileWindow : Window
{
    private readonly ListBox _list = new() { MinHeight = 220 };

    public ProfileWindow()
    {
        Title = Loc.T("prof.title");
        Icon = AppTheme.AppIcon();
        Width = 420;
        Height = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        Button B(string key, Func<Task> a)
        {
            var b = new Button { Content = Loc.T(key), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
            b.Click += async (_, _) => await a();
            return b;
        }
        var buttons = new StackPanel { Spacing = 6, Width = 120, Margin = new Thickness(10, 0, 0, 0) };
        buttons.Children.Add(B("add", AddAsync));
        buttons.Children.Add(B("copy", CopyAsync));
        buttons.Children.Add(B("remove", RemoveAsync));
        buttons.Children.Add(B("rename", RenameAsync));

        var root = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(12) };
        root.Children.Add(_list);
        Grid.SetColumn(buttons, 1);
        root.Children.Add(buttons);
        Content = root;
        Fill(Services.Settings.Profile);
    }

    private void Fill(string? select)
    {
        var names = Profiles.List().ToList();
        _list.ItemsSource = names;
        _list.SelectedItem = select != null && names.Contains(select) ? select : names.FirstOrDefault();
    }

    private string? Selected => _list.SelectedItem as string;

    private async Task<string?> AskNameAsync(string label, string initial = "")
    {
        var name = await Dialogs.Prompt(this, Loc.T("prof.title"), label, initial);
        if (name == null) return null;
        if (!Profiles.IsValidName(name)) { await Dialogs.Message(this, Loc.T("prof.title"), Loc.T("prof.invalid")); return null; }
        if (Directory.Exists(Path.Combine(Services.Paths.ProfilesDir, name))) { await Dialogs.Message(this, Loc.T("prof.title"), Loc.T("prof.exists")); return null; }
        return name;
    }

    private async Task AddAsync()
    {
        var name = await AskNameAsync(Loc.T("prof.enter"));
        if (name == null) return;
        Directory.CreateDirectory(Path.Combine(Services.Paths.ProfilesDir, name));
        Fill(name);
    }

    private async Task CopyAsync()
    {
        var src = Selected;
        if (src == null) return;
        var name = await AskNameAsync(Loc.T("prof.enter"), src + " (2)");
        if (name == null) return;
        Directory.CreateDirectory(Path.Combine(Services.Paths.ProfilesDir, name));
        try
        {
            var from = Profiles.ModListPath(src);
            if (File.Exists(from)) File.Copy(from, Profiles.ModListPath(name), true);
        }
        catch (Exception ex) { await Dialogs.Message(this, Loc.T("prof.title"), ex.Message); }
        Fill(name);
    }

    private async Task RemoveAsync()
    {
        var p = Selected;
        if (p == null) return;
        if (p == Services.Settings.Profile) { await Dialogs.Message(this, Loc.T("prof.title"), Loc.T("prof.switch")); return; }
        if (!await Dialogs.Confirm(this, Loc.T("prof.delcap"), Loc.T("prof.delconfirm", p))) return;
        try { Directory.Delete(Path.Combine(Services.Paths.ProfilesDir, p), true); }
        catch (Exception ex) { await Dialogs.Message(this, Loc.T("prof.title"), ex.Message); }
        Fill(Services.Settings.Profile);
    }

    private async Task RenameAsync()
    {
        var p = Selected;
        if (p == null) return;
        var name = await AskNameAsync(Loc.T("prof.newname"), p);
        if (name == null) return;
        try
        {
            Directory.Move(Path.Combine(Services.Paths.ProfilesDir, p), Path.Combine(Services.Paths.ProfilesDir, name));
            if (p == Services.Settings.Profile) { Services.Settings.Profile = name; Services.Settings.Save(); }
        }
        catch (Exception ex) { await Dialogs.Message(this, Loc.T("prof.title"), ex.Message); }
        Fill(name);
    }
}
