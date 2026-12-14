using System.Threading;

namespace S2MO.Core;

/// <summary>
/// Vigia a pasta Mods e avisa (com atraso, para juntar várias mudanças) quando algo é criado, apagado,
/// renomeado ou alterado. Se o sistema não conseguir vigiar (limite do inotify), o botão Atualizar continua valendo.
/// </summary>
public sealed class FolderWatcher : IDisposable
{
    private FileSystemWatcher? _w;
    private Timer? _timer;
    private readonly int _delayMs;
    private readonly Action _onChange;
    private readonly object _lock = new();
    private volatile bool _disposed;

    public FolderWatcher(string path, Action onChange, int delayMs = 2500)
    {
        _onChange = onChange;
        _delayMs = delayMs;
        try
        {
            Directory.CreateDirectory(path);
            _w = new FileSystemWatcher(path)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size,
                InternalBufferSize = 64 * 1024
            };
            _w.Created += (_, e) => Poke(e.FullPath);
            _w.Deleted += (_, e) => Poke(e.FullPath);
            _w.Changed += (_, e) => Poke(e.FullPath);
            _w.Renamed += (_, e) => Poke(e.FullPath);
            _w.Error += (_, _) => Poke(null);
            _w.EnableRaisingEvents = true;
        }
        catch (Exception ex)
        {
            Services.Log.Write("Watcher: " + ex.Message);
            _w?.Dispose();
            _w = null;
        }
    }

    public bool Active => _w != null;

    private static bool Relevant(string? path)
    {
        if (path == null) return true;
        var n = Path.GetFileName(path);
        if (n.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".part", StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    private void Poke(string? path)
    {
        if (_disposed || !Relevant(path)) return;
        lock (_lock)
        {
            if (_timer == null) _timer = new Timer(_ => Fire(), null, _delayMs, Timeout.Infinite);
            else _timer.Change(_delayMs, Timeout.Infinite);
        }
    }

    private void Fire()
    {
        if (_disposed) return;
        try { _onChange(); } catch { }
    }

    public void Dispose()
    {
        _disposed = true;
        _w?.Dispose();
        lock (_lock) { _timer?.Dispose(); _timer = null; }
    }
}
