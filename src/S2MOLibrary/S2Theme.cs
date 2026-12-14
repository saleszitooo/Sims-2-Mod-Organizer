using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;

namespace S2MOLibrary;

/// <summary>
/// Ponto de entrada da S2MOLibrary: carrega um dos quatro temas
/// (horizon, aurelis, glass, liquid) e monta a janela principal.
/// </summary>
public static class S2Theme
{
    public static Palette P { get; private set; } = Palette.Horizon();
    public static string Current => P.Name;
    public static string[] Names => Palette.Names;

    /// <summary>Traduz textos da biblioteca (preenchido pelo aplicativo).</summary>
    public static Func<string, string> T { get; set; } = k => k;

    /// <summary>Se verdadeiro, a janela principal usa o layout simples (usado quando um tema falha).</summary>
    public static bool UseFallback { get; set; }

    private static StyleInclude? _styles;

    /// <summary>Aplica o tema ao aplicativo inteiro (cores, controles, menus e listas).</summary>
    public static void Apply(string? name, string? accentHex = null)
    {
        var app = Application.Current;
        if (app == null) return;
        var p = Palette.Create(name);
        p.ApplyAccent(accentHex);
        P = p;

        app.RequestedThemeVariant = p.Dark ? ThemeVariant.Dark : ThemeVariant.Light;
        EnsureStyles(app);
        WriteResources(app.Resources, p);
    }

    private static void EnsureStyles(Application app)
    {
        if (_styles != null && app.Styles.Contains(_styles)) return;
        try
        {
            _styles = new StyleInclude(new Uri("avares://S2MOLibrary/"))
            {
                Source = new Uri("avares://S2MOLibrary/Styles/S2Controls.axaml")
            };
            app.Styles.Add(_styles);
        }
        catch
        {
            _styles = null;
        }
    }

    private static SolidColorBrush B(Color c) => new(c);

    private static void WriteResources(IResourceDictionary r, Palette p)
    {
        void Set(string key, object value) => r[key] = value;

        // --- chaves próprias da biblioteca
        Set("S2WindowBg", p.WindowBrush);
        Set("S2Text", B(p.Text));
        Set("S2Muted", B(p.Muted));
        Set("S2Faint", B(p.Faint));
        Set("S2Surface", B(p.Surface));
        Set("S2Input", B(p.Input));
        Set("S2Border", B(p.Border));
        Set("S2Hover", B(p.Hover));
        Set("S2Selected", B(p.Selected));
        Set("S2SelectedEdge", B(p.SelectedEdge));
        Set("S2SelectedEdgeThickness", new Thickness(p.SelectedEdgeThickness, 0, 0, 0));
        Set("S2RowRadius", new CornerRadius(p.RowRadius));
        Set("S2CtrlRadius", new CornerRadius(p.CtrlRadius));
        Set("S2Accent", B(p.Accent));
        Set("S2AccentFill", p.AccentBrush());
        Set("S2AccentText", B(p.AccentText));
        Set("S2AccentSoft", B(p.AccentSoft));
        Set("S2CheckBg", B(p.CheckBg));
        Set("S2CheckBorder", B(p.CheckBorder));
        Set("S2ToolBg", B(p.ToolBg));
        Set("S2ToolBgHover", B(p.ToolBgHover));
        Set("S2ToolBorder", B(p.ToolBorder));
        Set("S2ToolFg", B(p.ToolFg));
        Set("S2ToolRadius", new CornerRadius(p.ToolbarRadius));
        Set("S2WarnBg", B(p.WarnBg));
        Set("S2WarnFg", B(p.WarnFg));
        Set("S2WarnBorder", B(p.WarnBorder));
        Set("S2Popup", B(p.Popup));

        // --- cor de destaque do Fluent
        var ac = p.Accent;
        Set("SystemAccentColor", ac);
        Set("SystemAccentColorLight1", Palette.Shade(ac, 0.15));
        Set("SystemAccentColorLight2", Palette.Shade(ac, 0.30));
        Set("SystemAccentColorLight3", Palette.Shade(ac, 0.45));
        Set("SystemAccentColorDark1", Palette.Shade(ac, -0.15));
        Set("SystemAccentColorDark2", Palette.Shade(ac, -0.30));
        Set("SystemAccentColorDark3", Palette.Shade(ac, -0.45));

        // --- cantos
        Set("ControlCornerRadius", new CornerRadius(p.CtrlRadius));
        Set("OverlayCornerRadius", new CornerRadius(p.CtrlRadius + 2));

        // --- botões
        var btnBg = p.Dark ? Palette.WithAlpha(Colors.White, p.Glass ? 0.12 : 0.06) : (p.Glass ? Palette.WithAlpha(Colors.White, 0.5) : p.Input);
        var btnHover = p.Dark ? Palette.WithAlpha(Colors.White, p.Glass ? 0.2 : 0.1) : (p.Glass ? Palette.WithAlpha(Colors.White, 0.75) : Palette.Shade(p.Input, -0.04));
        Set("ButtonBackground", B(btnBg));
        Set("ButtonBackgroundPointerOver", B(btnHover));
        Set("ButtonBackgroundPressed", B(btnHover));
        Set("ButtonBackgroundDisabled", B(Palette.WithAlpha(p.Text, 0.06)));
        Set("ButtonForeground", B(p.Text));
        Set("ButtonForegroundPointerOver", B(p.Text));
        Set("ButtonForegroundPressed", B(p.Text));
        Set("ButtonForegroundDisabled", B(Palette.WithAlpha(p.Text, 0.4)));
        Set("ButtonBorderBrush", B(p.Glass || p.Dark ? p.Border : Colors.Transparent));
        Set("ButtonBorderBrushPointerOver", B(p.Glass || p.Dark ? p.Border : Colors.Transparent));
        Set("ButtonBorderBrushPressed", B(p.Glass || p.Dark ? p.Border : Colors.Transparent));

        Set("AccentButtonBackground", p.AccentBrush());
        Set("AccentButtonBackgroundPointerOver", p.AccentBrush());
        Set("AccentButtonBackgroundPressed", p.AccentBrush());
        Set("AccentButtonForeground", B(p.AccentText));
        Set("AccentButtonForegroundPointerOver", B(p.AccentText));
        Set("AccentButtonForegroundPressed", B(p.AccentText));
        Set("AccentButtonBorderBrush", B(Colors.Transparent));
        Set("AccentButtonBorderBrushPointerOver", B(Colors.Transparent));
        Set("AccentButtonBorderBrushPressed", B(Colors.Transparent));

        // --- caixas de texto
        Set("TextControlBackground", B(p.Input));
        Set("TextControlBackgroundPointerOver", B(p.Input));
        Set("TextControlBackgroundFocused", B(p.Input));
        Set("TextControlForeground", B(p.Text));
        Set("TextControlForegroundPointerOver", B(p.Text));
        Set("TextControlForegroundFocused", B(p.Text));
        Set("TextControlBorderBrush", B(p.Border));
        Set("TextControlBorderBrushPointerOver", B(p.Border));
        Set("TextControlBorderBrushFocused", B(p.Accent));
        Set("TextControlPlaceholderForeground", B(p.Faint));
        Set("TextControlPlaceholderForegroundPointerOver", B(p.Faint));
        Set("TextControlPlaceholderForegroundFocused", B(p.Faint));

        // --- listas suspensas e menus (camada separada: cor opaca)
        Set("ComboBoxBackground", B(p.Input));
        Set("ComboBoxBackgroundPointerOver", B(p.Input));
        Set("ComboBoxBackgroundPressed", B(p.Input));
        Set("ComboBoxBackgroundFocused", B(p.Input));
        Set("ComboBoxForeground", B(p.Text));
        Set("ComboBoxBorderBrush", B(p.Border));
        Set("ComboBoxBorderBrushPointerOver", B(p.Border));
        Set("ComboBoxBorderBrushPressed", B(p.Accent));
        Set("ComboBoxBorderBrushFocused", B(p.Accent));
        Set("ComboBoxDropDownBackground", B(p.Popup));
        Set("ComboBoxDropDownBorderBrush", B(p.Border));
        Set("ComboBoxDropDownForeground", B(p.Text));
        Set("ComboBoxItemBackgroundPointerOver", B(p.Selected));
        Set("ComboBoxItemBackgroundSelected", B(p.Selected));
        Set("ComboBoxItemBackgroundSelectedPointerOver", B(p.Selected));
        Set("ComboBoxItemForeground", B(p.Text));
        Set("ComboBoxItemForegroundPointerOver", B(p.Text));
        Set("ComboBoxItemForegroundSelected", B(p.Text));
        Set("ComboBoxItemForegroundSelectedPointerOver", B(p.Text));

        Set("MenuFlyoutPresenterBackground", B(p.Popup));
        Set("MenuFlyoutPresenterBorderBrush", B(p.Border));
        Set("MenuFlyoutItemBackgroundPointerOver", B(p.Selected));
        Set("MenuFlyoutItemBackgroundPressed", B(p.Selected));
        Set("MenuFlyoutItemForeground", B(p.Text));
        Set("MenuFlyoutItemForegroundPointerOver", B(p.Text));
        Set("MenuFlyoutItemForegroundPressed", B(p.Text));
        Set("MenuFlyoutSeparatorBackground", B(p.Border));
        Set("MenuItemForeground", B(p.Text));

        Set("ToolTipBackground", B(p.Popup));
        Set("ToolTipForeground", B(p.Text));
        Set("ToolTipBorderBrush", B(p.Border));

        // --- rolagem, caixas de seleção, barras
        Set("ScrollBarThumbFill", B(Palette.WithAlpha(p.Faint, 0.45)));
        Set("ScrollBarThumbFillPointerOver", B(Palette.WithAlpha(p.Faint, 0.7)));
        Set("ScrollBarThumbFillPressed", B(Palette.WithAlpha(p.Faint, 0.9)));
        Set("ProgressBarForeground", B(p.Accent));
        Set("ProgressBarBackground", B(Palette.WithAlpha(p.Faint, 0.25)));

        Set("CheckBoxForegroundUnchecked", B(p.Text));
        Set("CheckBoxForegroundChecked", B(p.Text));
        Set("CheckBoxCheckBackgroundFillUnchecked", B(p.CheckBg));
        Set("CheckBoxCheckBackgroundFillChecked", B(p.Accent));
        Set("CheckBoxCheckBackgroundStrokeUnchecked", B(p.CheckBorder));
        Set("CheckBoxCheckBackgroundStrokeChecked", B(p.Accent));
        Set("CheckBoxCheckGlyphForegroundChecked", B(p.AccentText));

        // --- lista de itens (seleção)
        Set("ListBoxItemBackgroundPointerOver", B(p.Hover));
        Set("ListBoxItemBackgroundSelected", B(p.Selected));
        Set("ListBoxItemBackgroundSelectedPointerOver", B(p.Selected));
        Set("ListBoxItemForeground", B(p.Text));
        Set("ListBoxItemForegroundSelected", B(p.Text));
        Set("ListBoxItemForegroundPointerOver", B(p.Text));

        // --- tabelas das janelas secundárias
        Set("DataGridColumnHeaderBackgroundBrush", B(Colors.Transparent));
        Set("DataGridRowSelectedBackgroundColor", p.Selected);
        Set("DataGridRowSelectedUnfocusedBackgroundColor", p.Selected);
        Set("DataGridRowSelectedHoveredBackgroundColor", p.Selected);
        Set("DataGridRowSelectedHoveredUnfocusedBackgroundColor", p.Selected);
        Set("DataGridRowHoveredBackgroundColor", p.Hover);
        Set("DataGridGridLinesBrush", B(p.Border));
    }

    // ------------------------------------------------------------------ janela principal

    /// <summary>Monta o conteúdo da janela principal no layout do tema atual.</summary>
    public static Control BuildShell(ShellParts parts)
    {
        if (UseFallback) return FallbackShell.Build(parts);
        return P.Layout switch
        {
            "topbar" => AurelisShell.Build(parts),
            "glass" => GlassShell.Build(parts),
            _ => HorizonShell.Build(parts)
        };
    }
}
