namespace Astonia3.Editor.Core.Services.Server;

/// <summary>
/// Service that watches map file directories for changes.
/// Used to detect external changes and optionally trigger server reloads.
/// </summary>
public class FileWatcherService : IDisposable
{
    private readonly Dictionary<string, FileSystemWatcher> _watchers = new();
    private bool _disposed;

    /// <summary>Event fired when a file is changed</summary>
    public event EventHandler<FileChangedEventArgs>? FileChanged;

    /// <summary>Event fired when a file is created</summary>
    public event EventHandler<FileChangedEventArgs>? FileCreated;

    /// <summary>Event fired when a file is deleted</summary>
    public event EventHandler<FileChangedEventArgs>? FileDeleted;

    /// <summary>Event fired when a file is renamed</summary>
    public event EventHandler<FileRenamedEventArgs>? FileRenamed;

    /// <summary>Start watching a folder for .map file changes</summary>
    public void WatchFolder(string folderPath, bool includeSubdirectories = true)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(FileWatcherService));
        if (!Directory.Exists(folderPath)) return;

        // Don't add duplicate watchers
        if (_watchers.ContainsKey(folderPath)) return;

        var watcher = new FileSystemWatcher(folderPath)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime,
            Filter = "*.map",
            IncludeSubdirectories = includeSubdirectories,
            EnableRaisingEvents = true
        };

        watcher.Changed += OnFileChanged;
        watcher.Created += OnFileCreated;
        watcher.Deleted += OnFileDeleted;
        watcher.Renamed += OnFileRenamed;

        _watchers[folderPath] = watcher;
    }

    /// <summary>Stop watching a folder</summary>
    public void UnwatchFolder(string folderPath)
    {
        if (_watchers.TryGetValue(folderPath, out var watcher))
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
            _watchers.Remove(folderPath);
        }
    }

    /// <summary>Stop watching all folders</summary>
    public void UnwatchAll()
    {
        foreach (var watcher in _watchers.Values)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }
        _watchers.Clear();
    }

    /// <summary>Get list of watched folders</summary>
    public IReadOnlyList<string> WatchedFolders => _watchers.Keys.ToList();

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        FileChanged?.Invoke(this, new FileChangedEventArgs(e.FullPath, e.Name ?? ""));
    }

    private void OnFileCreated(object sender, FileSystemEventArgs e)
    {
        FileCreated?.Invoke(this, new FileChangedEventArgs(e.FullPath, e.Name ?? ""));
    }

    private void OnFileDeleted(object sender, FileSystemEventArgs e)
    {
        FileDeleted?.Invoke(this, new FileChangedEventArgs(e.FullPath, e.Name ?? ""));
    }

    private void OnFileRenamed(object sender, RenamedEventArgs e)
    {
        FileRenamed?.Invoke(this, new FileRenamedEventArgs(e.FullPath, e.Name ?? "", e.OldFullPath, e.OldName ?? ""));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        UnwatchAll();
    }
}

public class FileChangedEventArgs : EventArgs
{
    public string FullPath { get; }
    public string FileName { get; }
    public DateTime Timestamp { get; }

    public FileChangedEventArgs(string fullPath, string fileName)
    {
        FullPath = fullPath;
        FileName = fileName;
        Timestamp = DateTime.Now;
    }
}

public class FileRenamedEventArgs : FileChangedEventArgs
{
    public string OldFullPath { get; }
    public string OldFileName { get; }

    public FileRenamedEventArgs(string fullPath, string fileName, string oldFullPath, string oldFileName)
        : base(fullPath, fileName)
    {
        OldFullPath = oldFullPath;
        OldFileName = oldFileName;
    }
}
