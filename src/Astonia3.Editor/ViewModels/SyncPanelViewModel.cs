using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Astonia3.Editor.Core.Models.Project;
using Astonia3.Editor.Core.Services.Sync;
using Astonia3.Editor.Core.Services.Server;

namespace Astonia3.Editor.ViewModels;

/// <summary>
/// ViewModel for the sync panel UI
/// </summary>
public partial class SyncPanelViewModel : ViewModelBase
{
    private readonly ProjectSyncService _syncService;
    private readonly SshReloadService _sshService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProject))]
    [NotifyPropertyChangedFor(nameof(CanSync))]
    private string _projectPath = "";

    [ObservableProperty]
    private string _projectName = "";

    [ObservableProperty]
    private string _serverHost = "";

    [ObservableProperty]
    private int _serverPort = 22;

    [ObservableProperty]
    private string _serverUsername = "";

    [ObservableProperty]
    private string _serverPassword = "";

    [ObservableProperty]
    private string _serverZonesPath = "";

    [ObservableProperty]
    private int _zoneId = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSync))]
    [NotifyPropertyChangedFor(nameof(CanPull))]
    [NotifyPropertyChangedFor(nameof(CanPush))]
    private bool _isSyncing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSync))]
    private bool _isConnected;

    [ObservableProperty]
    private string _statusMessage = "Not connected";

    [ObservableProperty]
    private string _statusColor = "#969696";

    [ObservableProperty]
    private int _syncProgress;

    [ObservableProperty]
    private string _currentOperation = "";

    [ObservableProperty]
    private int _localChangesCount;

    [ObservableProperty]
    private int _serverChangesCount;

    [ObservableProperty]
    private int _conflictsCount;

    [ObservableProperty]
    private string? _lastSyncTime;

    [ObservableProperty]
    private ObservableCollection<FileSyncInfoViewModel> _modifiedFiles = new();

    [ObservableProperty]
    private bool _autoReloadOnPush = true;

    public bool HasProject => !string.IsNullOrEmpty(ProjectPath) && Directory.Exists(ProjectPath);
    public bool CanSync => HasProject && !IsSyncing;
    public bool CanPull => CanSync && (ServerChangesCount > 0 || !ModifiedFiles.Any());
    public bool CanPush => CanSync && LocalChangesCount > 0;

    public SyncPanelViewModel()
    {
        _sshService = new SshReloadService();
        _syncService = new ProjectSyncService(_sshService);

        // Subscribe to events
        _syncService.StatusChanged += (s, msg) => StatusMessage = msg;
        _syncService.ErrorOccurred += (s, msg) =>
        {
            StatusMessage = msg;
            StatusColor = "#F14C4C"; // Red
        };
        _syncService.SyncStateChanged += OnSyncStateChanged;
    }

    public SyncPanelViewModel(SshReloadService sshService)
    {
        _sshService = sshService;
        _syncService = new ProjectSyncService(_sshService);

        // Subscribe to events
        _syncService.StatusChanged += (s, msg) => StatusMessage = msg;
        _syncService.ErrorOccurred += (s, msg) =>
        {
            StatusMessage = msg;
            StatusColor = "#F14C4C"; // Red
        };
        _syncService.SyncStateChanged += OnSyncStateChanged;
    }

    /// <summary>
    /// Load settings from an existing project
    /// </summary>
    public void LoadFromProject(string projectPath)
    {
        var projectFile = Path.Combine(projectPath, ".astonia-project", "project.json");
        if (File.Exists(projectFile))
        {
            var settings = ProjectSettings.Load(projectFile);
            LoadFromSettings(settings);
        }
        else
        {
            ProjectPath = projectPath;
            ProjectName = Path.GetFileName(projectPath);
        }
    }

    /// <summary>
    /// Load from ProjectSettings
    /// </summary>
    public void LoadFromSettings(ProjectSettings settings)
    {
        ProjectPath = settings.LocalPath;
        ProjectName = settings.ProjectName;
        ServerHost = settings.ServerHost;
        ServerPort = settings.ServerPort;
        ServerUsername = settings.ServerUsername;
        ServerPassword = settings.ServerPassword;
        ServerZonesPath = settings.ServerZonesPath;
        ZoneId = settings.ZoneId;
        AutoReloadOnPush = settings.AutoReloadOnPush;

        if (settings.LastSyncTime.HasValue)
        {
            LastSyncTime = settings.LastSyncTime.Value.ToLocalTime().ToString("g");
        }

        _syncService.SetSettings(settings);
    }

    /// <summary>
    /// Create ProjectSettings from current values
    /// </summary>
    private ProjectSettings CreateSettings()
    {
        return new ProjectSettings
        {
            LocalPath = ProjectPath,
            ProjectName = ProjectName,
            ServerHost = ServerHost,
            ServerPort = ServerPort,
            ServerUsername = ServerUsername,
            ServerPassword = ServerPassword,
            ServerZonesPath = ServerZonesPath,
            ZoneId = ZoneId,
            AutoReloadOnPush = AutoReloadOnPush
        };
    }

    [RelayCommand]
    private async Task SelectProjectFolder()
    {
        // This will be implemented in the View with folder dialog
        // The View should call SetProjectFolder after dialog
    }

    /// <summary>
    /// Called from View after folder selection
    /// </summary>
    public void SetProjectFolder(string folderPath)
    {
        ProjectPath = folderPath;
        ProjectName = Path.GetFileName(folderPath);

        var settings = CreateSettings();
        settings.InitializeProjectFolder();
        _syncService.SetSettings(settings);

        StatusMessage = "Project folder set";
        StatusColor = "#89D185"; // Green
    }

    [RelayCommand]
    private void SaveSettings()
    {
        var settings = CreateSettings();
        settings.Save();
        _syncService.SetSettings(settings);
        StatusMessage = "Settings saved";
    }

    [RelayCommand]
    private async Task TestConnection()
    {
        IsSyncing = true;
        StatusMessage = "Testing connection...";
        StatusColor = "#007ACC"; // Blue

        var settings = CreateSettings();
        _syncService.SetSettings(settings);

        try
        {
            var success = await _syncService.TestConnectionAsync();
            IsConnected = success;

            if (success)
            {
                StatusMessage = "Connection successful";
                StatusColor = "#89D185"; // Green
            }
            else
            {
                StatusMessage = "Connection failed";
                StatusColor = "#F14C4C"; // Red
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            StatusColor = "#F14C4C"; // Red
            IsConnected = false;
        }
        finally
        {
            IsSyncing = false;
        }
    }

    [RelayCommand]
    private async Task RefreshStatus()
    {
        if (!HasProject) return;

        IsSyncing = true;
        CurrentOperation = "Checking status...";

        var progress = new Progress<SyncProgress>(p =>
        {
            SyncProgress = p.PercentComplete;
            CurrentOperation = $"Checking: {p.FileName}";
        });

        await _syncService.RefreshSyncStateAsync(progress);

        IsSyncing = false;
        CurrentOperation = "";
    }

    [RelayCommand]
    private async Task Pull()
    {
        if (!CanPull) return;

        IsSyncing = true;
        CurrentOperation = "Pulling from server...";

        var progress = new Progress<SyncProgress>(p =>
        {
            SyncProgress = p.PercentComplete;
            CurrentOperation = $"Downloading: {p.FileName}";
        });

        var result = await _syncService.PullFromServerAsync(progress);

        if (result.Success)
        {
            StatusMessage = $"Pulled {result.FilesTransferred} files";
            StatusColor = "#89D185"; // Green
        }
        else
        {
            StatusMessage = $"Pull failed: {result.Message}";
            StatusColor = "#F14C4C"; // Red
        }

        IsSyncing = false;
        CurrentOperation = "";
    }

    [RelayCommand]
    private async Task Push()
    {
        if (!CanPush) return;

        IsSyncing = true;
        CurrentOperation = "Pushing to server...";

        var progress = new Progress<SyncProgress>(p =>
        {
            SyncProgress = p.PercentComplete;
            CurrentOperation = $"Uploading: {p.FileName}";
        });

        var result = await _syncService.PushToServerAsync(progress, AutoReloadOnPush);

        if (result.Success)
        {
            StatusMessage = $"Pushed {result.FilesTransferred} files";
            StatusColor = "#89D185"; // Green
        }
        else
        {
            StatusMessage = $"Push failed: {result.Message}";
            StatusColor = "#F14C4C"; // Red
        }

        IsSyncing = false;
        CurrentOperation = "";
    }

    private void OnSyncStateChanged(object? sender, SyncState state)
    {
        LocalChangesCount = state.LocalModifiedCount;
        ServerChangesCount = state.ServerChangedCount;
        ConflictsCount = state.ConflictCount;
        StatusMessage = state.StatusMessage;
        StatusColor = state.GetStatusColor();

        // Update modified files list
        ModifiedFiles.Clear();
        foreach (var file in state.FileStatuses.Values.Where(f => f.Status != FileSyncStatus.Synced))
        {
            ModifiedFiles.Add(new FileSyncInfoViewModel(file));
        }

        if (state.LastChecked.HasValue)
        {
            LastSyncTime = state.LastChecked.Value.ToLocalTime().ToString("g");
        }
    }
}

/// <summary>
/// ViewModel wrapper for FileSyncInfo for display in list
/// </summary>
public partial class FileSyncInfoViewModel : ViewModelBase
{
    private readonly FileSyncInfo _info;

    public string FileName => _info.FileName;
    public string RelativePath => _info.RelativePath;
    public FileSyncStatus Status => _info.Status;

    public string StatusText => Status switch
    {
        FileSyncStatus.Synced => "Synced",
        FileSyncStatus.LocalModified => "Modified locally",
        FileSyncStatus.ServerNewer => "Server newer",
        FileSyncStatus.Conflict => "CONFLICT",
        FileSyncStatus.LocalOnly => "New (local)",
        FileSyncStatus.ServerOnly => "New (server)",
        _ => "Unknown"
    };

    public string StatusIcon => Status switch
    {
        FileSyncStatus.Synced => "check",
        FileSyncStatus.LocalModified => "arrow-up",
        FileSyncStatus.ServerNewer => "arrow-down",
        FileSyncStatus.Conflict => "warning",
        FileSyncStatus.LocalOnly => "plus",
        FileSyncStatus.ServerOnly => "download",
        _ => "question"
    };

    public string StatusColor => Status switch
    {
        FileSyncStatus.Synced => "#89D185",
        FileSyncStatus.LocalModified => "#CCA700",
        FileSyncStatus.ServerNewer => "#007ACC",
        FileSyncStatus.Conflict => "#F14C4C",
        FileSyncStatus.LocalOnly => "#CCA700",
        FileSyncStatus.ServerOnly => "#007ACC",
        _ => "#969696"
    };

    [ObservableProperty]
    private bool _isSelected;

    public FileSyncInfoViewModel(FileSyncInfo info)
    {
        _info = info;
        _isSelected = info.IsSelected;
    }
}
