using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Astonia3.Editor.Core.Services.Server;
using Astonia3.Editor.Core.Services.Settings;

namespace Astonia3.Editor.ViewModels;

public partial class ServerViewModel : ViewModelBase
{
    private readonly SshReloadService _sshService;
    private readonly FileWatcherService _fileWatcherService;
    private readonly EditorSettings _settings;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectionStatusText))]
    [NotifyPropertyChangedFor(nameof(CanConnect))]
    [NotifyPropertyChangedFor(nameof(CanDisconnect))]
    private bool _isConnected;

    [ObservableProperty]
    private string _serverHost = "";

    [ObservableProperty]
    private int _sshPort = 22;

    [ObservableProperty]
    private string _sshUsername = "";

    [ObservableProperty]
    private string _sshPassword = "";

    [ObservableProperty]
    private string _sshKeyPath = "";

    [ObservableProperty]
    private bool _useKeyAuth;

    [ObservableProperty]
    private string _serverBasePath = "";

    [ObservableProperty]
    private int _areaId = 1;

    [ObservableProperty]
    private string _statusMessage = "Not connected";

    [ObservableProperty]
    private bool _autoReloadOnSave = true;

    [ObservableProperty]
    private string? _watchedFolder;

    [ObservableProperty]
    private bool _isWatching;

    public string ConnectionStatusText => IsConnected
        ? $"SSH: {SshUsername}@{ServerHost}"
        : "Not connected";

    public bool CanConnect => !IsConnected;
    public bool CanDisconnect => IsConnected;

    public SshReloadService SshService => _sshService;
    public FileWatcherService FileWatcherService => _fileWatcherService;

    public ServerViewModel()
    {
        _sshService = new SshReloadService();
        _fileWatcherService = new FileWatcherService();
        _settings = EditorSettings.Load();

        // Load saved settings
        LoadSettings();

        _sshService.StatusChanged += (s, msg) => StatusMessage = msg;
        _sshService.ErrorOccurred += (s, msg) => StatusMessage = $"Error: {msg}";
        _fileWatcherService.FileChanged += OnExternalFileChanged;
    }

    private void LoadSettings()
    {
        ServerHost = _settings.ServerHost;
        SshPort = _settings.SshPort;
        SshUsername = _settings.Username;
        SshPassword = _settings.Password;
        ServerBasePath = _settings.ServerBasePath;
        AreaId = _settings.AreaId;

        // Use sensible defaults for port and area
        if (SshPort <= 0) SshPort = 22;
        if (AreaId <= 0) AreaId = 1;
    }

    public void SaveSettings()
    {
        _settings.ServerHost = ServerHost;
        _settings.SshPort = SshPort;
        _settings.Username = SshUsername;
        _settings.Password = SshPassword;
        _settings.ServerBasePath = ServerBasePath;
        _settings.AreaId = AreaId;
        _settings.Save();
    }

    private void OnExternalFileChanged(object? sender, FileChangedEventArgs e)
    {
        StatusMessage = $"External change: {e.FileName}";
        ExternalChangeDetected?.Invoke(this, e);
    }

    public event EventHandler<FileChangedEventArgs>? ExternalChangeDetected;

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private void Connect()
    {
        StatusMessage = $"Connecting to {SshUsername}@{ServerHost}:{SshPort}...";

        bool success;
        if (UseKeyAuth && !string.IsNullOrEmpty(SshKeyPath))
        {
            success = _sshService.ConnectWithKey(ServerHost, SshPort, SshUsername, SshKeyPath);
        }
        else
        {
            success = _sshService.Connect(ServerHost, SshPort, SshUsername, SshPassword);
        }

        IsConnected = success;

        if (success)
        {
            // Test the connection
            if (_sshService.TestConnection())
            {
                StatusMessage = $"Connected to {SshUsername}@{ServerHost}";
                // Save settings on successful connection
                SaveSettings();
            }
            else
            {
                StatusMessage = "Connected but test command failed";
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private void Disconnect()
    {
        _sshService.Disconnect();
        IsConnected = false;
    }

    [RelayCommand]
    private void ReloadMap(string? mapPath)
    {
        if (!IsConnected)
        {
            StatusMessage = "Not connected to server";
            return;
        }

        if (string.IsNullOrEmpty(mapPath))
        {
            StatusMessage = "No map file specified";
            return;
        }

        var fileName = Path.GetFileName(mapPath);
        var serverPath = ConvertToServerPath(mapPath);

        StatusMessage = $"Reloading {fileName}...";
        var success = _sshService.ReloadMap(serverPath, AreaId);

        if (success)
        {
            StatusMessage = $"Reloaded: {fileName}";
        }
    }

    private string ConvertToServerPath(string localPath)
    {
        // Extract the relative path from zones/... onwards
        var normalized = localPath.Replace('\\', '/');
        var zonesIndex = normalized.IndexOf("zones/", StringComparison.OrdinalIgnoreCase);

        if (zonesIndex >= 0)
        {
            var relativePath = normalized.Substring(zonesIndex);
            return $"{ServerBasePath}/{relativePath}";
        }

        // Fallback: just use the filename in the default zones path
        return $"{ServerBasePath}/zones/{AreaId}/{Path.GetFileName(localPath)}";
    }

    [RelayCommand]
    private void StartWatching(string? folderPath)
    {
        if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
        {
            StatusMessage = "Invalid folder path";
            return;
        }

        _fileWatcherService.WatchFolder(folderPath);
        WatchedFolder = folderPath;
        IsWatching = true;
        StatusMessage = $"Watching: {folderPath}";
    }

    [RelayCommand]
    private void StopWatching()
    {
        _fileWatcherService.UnwatchAll();
        WatchedFolder = null;
        IsWatching = false;
        StatusMessage = "Stopped watching";
    }

    /// <summary>Called when a map is saved - triggers auto-reload if enabled</summary>
    public void OnMapSaved(string mapPath)
    {
        if (AutoReloadOnSave && IsConnected)
        {
            ReloadMap(mapPath);
        }
    }
}
