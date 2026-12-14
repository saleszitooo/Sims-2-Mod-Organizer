using System.Text;

namespace S2MO.Core;

/// <summary>Registro (log) mostrado na janela e gravado em s2mo.log.</summary>
public sealed class AppLog
{
    private readonly string _path;
    private readonly object _lock = new();

    public AppLog(string path)
    {
        _path = path;
    }

    /// <summary>Disparado em qualquer thread com a linha já formatada [HH:mm:ss] texto.</summary>
    public event Action<string>? LineAdded;

    public void Write(string text)
    {
        var line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text;
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllText(_path, line + Environment.NewLine, new UTF8Encoding(false));
            }
            catch { }
        }
        LineAdded?.Invoke(line);
    }
}
