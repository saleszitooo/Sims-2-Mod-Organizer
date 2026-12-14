using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace S2MOLibrary;

/// <summary>Uma ação da barra de ferramentas. Ids: about, install, settings, profiles, folder, clear, refresh, build.</summary>
public sealed class ToolAction
{
    public string Id { get; set; } = "";
    public string Tip { get; set; } = "";
    /// <summary>Texto curto ao lado do ícone (usado no layout Aurelis); se vazio, usa a dica.</summary>
    public string Label { get; set; } = "";
    public Action? Click { get; set; }
    public FlyoutBase? Flyout { get; set; }
}

/// <summary>Números mostrados nos cartões de resumo e na aba Segurança.</summary>
public sealed class ShellStats
{
    public int EnabledMods { get; set; }
    public int TotalMods { get; set; }
    public int Packages { get; set; }
    public int ConflictMods { get; set; }
    public int RedundantMods { get; set; }
    public int SecurityProblems { get; set; }
    public int FilesTotal { get; set; }
    public int FilesOk { get; set; }
    public bool BuildPending { get; set; }
    public string Profile { get; set; } = "";
}

/// <summary>
/// Tudo o que a janela principal entrega à biblioteca. A biblioteca só posiciona e estiliza:
/// os controles que têm dados do aplicativo (listas, caixas de busca) já vêm prontos.
/// </summary>
public sealed class ShellParts
{
    // ---- entradas
    public List<ToolAction> Tools { get; } = new();
    public Action? PlayClick { get; set; }
    public Action? WarningClick { get; set; }
    public string PlayText { get; set; } = "Play";
    public string WarningTip { get; set; } = "";

    public string AppName { get; set; } = "S2MO";
    public string AppSub { get; set; } = "Mod Organizer";
    public IImage? AppIcon { get; set; }
    public string VersionText { get; set; } = "";
    public string PageTitle { get; set; } = "";

    public ComboBox ProfileBox { get; set; } = null!;
    public string ProfileLabel { get; set; } = "";
    public TextBox ModSearch { get; set; } = null!;
    public ComboBox ModFilter { get; set; } = null!;
    public ListBox ModList { get; set; } = null!;
    public TextBox FileSearch { get; set; } = null!;
    public ListBox FileList { get; set; } = null!;
    public Control SecurityContent { get; set; } = null!;

    public string ModsTitle { get; set; } = "Mods";
    public string FilesTitle { get; set; } = "Files";
    public string SecurityTitle { get; set; } = "Security";
    public string LogTitle { get; set; } = "Log";
    public string[] ModHeaders { get; set; } = { "Mod", "Priority", "Flags" };
    public string[] FileHeaders { get; set; } = { "File", "Flag" };

    public ObservableCollection<string> LogLines { get; set; } = new();

    /// <summary>Larguras das colunas (iguais às das linhas desenhadas pelo aplicativo).</summary>
    public const string ModColumns = "30,*,84,118";
    public const string FileColumns = "*,128";

    // ---- saídas (preenchidas pela biblioteca ao montar a janela)
    public Button? WarningButton { get; set; }
    public Button? PlayButton { get; set; }
    public ScrollViewer? LogScroll { get; set; }
    public ProgressBar? Progress { get; set; }
    public TextBlock? ProgressLabel { get; set; }
    public Action<ShellStats>? SetStats { get; set; }
    public Action<string>? SetSecurityTabTitle { get; set; }
}
