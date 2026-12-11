using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using S2MO.Core;

namespace S2MO.UI;

public sealed class AboutWindow : Window
{
    public AboutWindow()
    {
        Title = Loc.T("about.title");
        Icon = AppTheme.AppIcon();
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var stack = new StackPanel { Spacing = 6, Margin = new Thickness(20), MaxWidth = 520 };
        var logo = AppTheme.AppBitmap();
        if (logo != null)
            stack.Children.Add(new Image { Source = logo, Width = 96, Height = 96, HorizontalAlignment = HorizontalAlignment.Center });
        stack.Children.Add(new TextBlock { Text = AppInfo.Name + " " + AppInfo.FullVersion, FontSize = 18, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
        stack.Children.Add(new TextBlock { Text = Loc.T("about.author") + ": " + AppInfo.Author, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center });
        stack.Children.Add(new TextBlock { Text = "Copyright © 2022 g0kur under GNU GPL V3", HorizontalAlignment = HorizontalAlignment.Center });
        stack.Children.Add(new TextBlock { Text = Loc.T("about.linux"), TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center });

        stack.Children.Add(Header(Loc.T("about.inspired")));
        stack.Children.Add(Link("Mod Organizer", "https://www.nexusmods.com/skyrim/mods/1334/"));
        stack.Children.Add(Link("Mod Organizer 2", "https://www.nexusmods.com/skyrimspecialedition/mods/6194"));
        stack.Children.Add(Header(Loc.T("about.icons")));
        stack.Children.Add(Link("icons8", "https://icons8.com/"));
        stack.Children.Add(Link("RRZE", "https://rrze-pp.github.io/rrze-icon-set/introduction.html"));
        stack.Children.Add(Header(Loc.T("about.credits")));
        stack.Children.Add(new TextBlock { Text = "Sims 3 Mod Organizer - g0kur", HorizontalAlignment = HorizontalAlignment.Center });
        stack.Children.Add(new TextBlock { Text = Loc.T("about.vampira"), HorizontalAlignment = HorizontalAlignment.Center });
        stack.Children.Add(Link("SimPE (Ambertation / Quaxi)", "https://sourceforge.net/projects/simpe/"));
        stack.Children.Add(Link("DBPF format - SimsWiki", "https://modthesims.info/wiki.php?title=DBPF"));

        var close = new Button { Content = Loc.T("close"), MinWidth = 90, IsCancel = true, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) };
        close.Click += (_, _) => Close();
        stack.Children.Add(close);
        Content = stack;
    }

    private static TextBlock Header(string text) => new()
    {
        Text = text,
        FontWeight = FontWeight.SemiBold,
        HorizontalAlignment = HorizontalAlignment.Center,
        Margin = new Thickness(0, 8, 0, 0)
    };

    private static TextBlock Link(string text, string url)
    {
        var tb = new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush(Color.Parse("#1B6FD1")),
            TextDecorations = TextDecorations.Underline,
            HorizontalAlignment = HorizontalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(tb, url);
        tb.PointerPressed += (_, _) => SystemOps.OpenUrl(url);
        return tb;
    }
}
