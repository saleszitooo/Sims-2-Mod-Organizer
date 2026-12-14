using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Threading;

namespace S2MO.Core;

[Flags]
public enum ConflictFlag
{
    None = 0,
    /// <summary>Este item vence outros (seus recursos substituem os de itens de menor prioridade).</summary>
    Overwrites = 1,
    /// <summary>Este item perde (alguns recursos são substituídos por itens de maior prioridade).</summary>
    Overwritten = 2
}

public abstract class ObservableBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }

    protected void Raise([CallerMemberName] string? name = null)
    {
        var handler = PropertyChanged;
        if (handler == null) return;
        var args = new PropertyChangedEventArgs(name);
        // As telas só podem ser atualizadas na thread da interface.
        if (Dispatcher.UIThread.CheckAccess()) handler(this, args);
        else Dispatcher.UIThread.Post(() => handler(this, args));
    }
}

public sealed class ModEntry : ObservableBase
{
    private string _name = "";
    private bool _enabled;
    private int _priority;
    private ConflictFlag _flags;
    private bool _redundant;
    private bool _problem;

    public string Name { get => _name; set => Set(ref _name, value); }
    public string FullPath { get; set; } = "";
    public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }
    public int Priority { get => _priority; set => Set(ref _priority, value); }
    public List<PackageInfo> Packages { get; set; } = new();

    public ConflictFlag Flags { get => _flags; set { if (Set(ref _flags, value)) RaiseFlagProps(); } }
    /// <summary>Todos os conflitos deste mod têm conteúdo idêntico (ícone cinza).</summary>
    public bool Redundant { get => _redundant; set { if (Set(ref _redundant, value)) RaiseFlagProps(); } }
    public bool HasProblem { get => _problem; set { if (Set(ref _problem, value)) Raise(nameof(HasProblemIcon)); } }

    /// <summary>Nome do arquivo de ícone do sinalizador de conflito, ou null.</summary>
    public string? FlagIcon => IconNameFor(Flags, Redundant);

    /// <summary>Tipo da etiqueta de conflito: plus | minus | both | gray (ou null).</summary>
    public string? FlagKind => KindFor(Flags, Redundant);
    public string FlagText => TextFor(Flags, Redundant);
    public string PackageCountText => Loc.T("ui.pkcount", Packages.Count);

    private void RaiseFlagProps()
    {
        Raise(nameof(FlagIcon));
        Raise(nameof(FlagKind));
        Raise(nameof(FlagText));
    }

    public static string? KindFor(ConflictFlag f, bool gray)
    {
        if (f == ConflictFlag.None) return null;
        if (gray) return "gray";
        return f switch
        {
            ConflictFlag.Overwrites => "plus",
            ConflictFlag.Overwritten => "minus",
            _ => "both"
        };
    }

    public static string TextFor(ConflictFlag f, bool gray)
    {
        if (f == ConflictFlag.None) return "";
        if (gray) return Loc.T("flag.gray");
        return f switch
        {
            ConflictFlag.Overwrites => Loc.T("flag.plus"),
            ConflictFlag.Overwritten => Loc.T("flag.minus"),
            _ => Loc.T("flag.both")
        };
    }
    public bool HasProblemIcon => HasProblem;

    public static string? IconNameFor(ConflictFlag f, bool gray)
    {
        string? n = f switch
        {
            ConflictFlag.Overwrites => "error-plus",
            ConflictFlag.Overwritten => "error-minus",
            ConflictFlag.Overwrites | ConflictFlag.Overwritten => "error-plusminus",
            _ => null
        };
        return n == null ? null : (gray ? n + "-gray" : n);
    }

    public override string ToString() => Name;
}

/// <summary>Resultado da checagem de conflitos para a tela do mod.</summary>
public sealed class ConflictRow
{
    public string Tag { get; set; } = "";
    public string Resource { get; set; } = "";
    public string Package1 { get; set; } = "";
    public string Mod { get; set; } = "";
    public string Package2 { get; set; } = "";
}
