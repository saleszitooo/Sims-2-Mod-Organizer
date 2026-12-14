using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using S2MO.Core;

namespace S2MO.UI;

/// <summary>Linha "rótulo + caixa de texto + botão ..." para escolher arquivo ou pasta.</summary>
public sealed class PathRow : Grid
{
    public TextBox Box { get; } = new();

    public PathRow(Window owner, string label, string tip, string initial, bool folder, string[]? patterns = null)
    {
        ColumnDefinitions = new ColumnDefinitions("130,*,Auto");
        Box.Text = initial;
        Box.Margin = new Thickness(6, 0, 6, 0);
        var lbl = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(lbl, tip);
        ToolTip.SetTip(Box, tip);
        var btn = new Button { Content = Loc.T("browse"), MinWidth = 40 };
        btn.Click += async (_, _) =>
        {
            var start = Box.Text;
            if (!folder && !string.IsNullOrWhiteSpace(start)) start = Path.GetDirectoryName(start);
            if (folder)
            {
                var p = await Dialogs.PickFolder(owner, label, start);
                if (p != null) Box.Text = p;
            }
            else
            {
                var f = await Dialogs.PickFiles(owner, label, label, patterns ?? new[] { "*.exe", "*.EXE" }, false, start);
                if (f.Count > 0) Box.Text = f[0];
            }
        };
        Children.Add(lbl);
        Grid.SetColumn(Box, 1);
        Children.Add(Box);
        Grid.SetColumn(btn, 2);
        Children.Add(btn);
    }
}
