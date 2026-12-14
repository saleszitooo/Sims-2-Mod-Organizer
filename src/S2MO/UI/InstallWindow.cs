using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using S2MO.Core;

namespace S2MO.UI;

public sealed class InstallItem : ObservableBase
{
    private bool _checked = true;
    public string Full { get; set; } = "";
    public string Rel { get; set; } = "";
    public bool Checked { get => _checked; set => Set(ref _checked, value); }
}

public sealed class InstallWindow : Window
{
    private readonly ObservableCollection<InstallItem> _items = new();
    private readonly TextBox _name = new();
    private readonly ListBox _list = new();
    public bool Installed { get; private set; }

    public InstallWindow(List<(string Full, string Rel)> files, string firstSource)
    {
        Title = Loc.T("inst.title");
        Icon = AppTheme.AppIcon();
        Width = 760;
        Height = 560;
        AppTheme.FitToScreen(this);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        foreach (var f in files) _items.Add(new InstallItem { Full = f.Full, Rel = f.Rel });

        var def = Path.GetFileNameWithoutExtension(firstSource);
        foreach (var c in Path.GetInvalidFileNameChars()) def = def.Replace(c, '_');
        _name.Text = def.Trim();

        _list.ItemsSource = _items;
        _list.ItemTemplate = new FuncDataTemplate<InstallItem>((it, _) =>
        {
            var cb = new CheckBox();
            cb.Bind(CheckBox.IsCheckedProperty, new Binding("Checked") { Mode = BindingMode.TwoWay });
            var tb = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            tb.Bind(TextBlock.TextProperty, new Binding("Rel"));
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            sp.Children.Add(cb);
            sp.Children.Add(tb);
            return sp;
        });
        var menu = new ContextMenu();
        var all = new MenuItem { Header = Loc.T("inst.all") };
        all.Click += (_, _) => { foreach (var i in _items) i.Checked = true; };
        var none = new MenuItem { Header = Loc.T("inst.none") };
        none.Click += (_, _) => { foreach (var i in _items) i.Checked = false; };
        menu.Items.Add(all);
        menu.Items.Add(none);
        _list.ContextMenu = menu;

        var ok = new Button { Content = Loc.T("ok"), MinWidth = 90, IsDefault = true };
        ok.Click += async (_, _) => await InstallAsync();
        var cancel = new Button { Content = Loc.T("cancel"), MinWidth = 90, IsCancel = true };
        cancel.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto"), Margin = new Thickness(12) };
        void Place(Control c, int row) { c.Margin = new Thickness(0, 0, 0, 8); Grid.SetRow(c, row); root.Children.Add(c); }
        Place(new TextBlock { Text = Loc.T("inst.name") }, 0);
        Place(_name, 1);
        Place(_list, 2);
        Place(buttons, 4);
        Content = root;
    }

    private async Task InstallAsync()
    {
        var files = _items.Where(i => i.Checked).ToList();
        if (files.Count == 0) { await Dialogs.Message(this, Loc.T("inst.title"), Loc.T("inst.nofile")); return; }
        var name = (_name.Text ?? "").Trim();
        if (name.Length == 0) { await Dialogs.Message(this, Loc.T("inst.title"), Loc.T("inst.entername")); return; }
        if (!Profiles.IsValidName(name)) { await Dialogs.Message(this, Loc.T("inst.title"), Loc.T("inst.invalid", name)); return; }
        var dir = Path.Combine(Services.Paths.ModsDir, name);
        if (Directory.Exists(dir) &&
            !await Dialogs.Confirm(this, Loc.T("inst.existscap"), Loc.T("inst.exists", name))) return;
        try
        {
            Directory.CreateDirectory(dir);
            int n = await Task.Run(() => Installer.InstallFiles(files.Select(f => (f.Full, f.Rel)), dir));
            Services.Log.Write(Loc.T("inst.installed", name, n));
            Installed = true;
            Close();
        }
        catch (Exception ex)
        {
            await Dialogs.Message(this, Loc.T("inst.title"), Loc.T("inst.nofolder") + ": " + ex.Message);
        }
    }
}
