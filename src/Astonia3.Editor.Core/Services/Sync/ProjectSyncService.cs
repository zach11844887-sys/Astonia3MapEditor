using System.Security.Cryptography;
using Astonia3.Editor.Core.Models.Project;
using Astonia3.Editor.Core.Services.Server;

namespace Astonia3.Editor.Core.Services.Sync;

/// <summary>
/// Service for syncing project files between local folder and server
/// </summary>
public class ProjectSyncService : IDisposable
{
    private readonly SshReloadService _sshService;
    private ProjectSettings _settings;
    private SyncState _syncState;
    private bool _disposed;

    public ProjectSettings Settings => _settings;
    public SyncState SyncState => _syncState;

    public event EventHandler<SyncProgress>? ProgressChanged;
    public event EventHandler<SyncState>? SyncStateChanged;
    public event EventHandler<string>? StatusChanged;
    public event EventHandler<string>? ErrorOccurred;

    public ProjectSyncService(SshReloadService sshService)
    {
        _sshService = sshService;
        _settings = new ProjectSettings();
        _syncState = new SyncState();

        // Forward events
        _sshService.StatusChanged += (s, msg) => StatusChanged?.Invoke(this, msg);
        _sshService.ErrorOccurred += (s, msg) => ErrorOccurred?.Invoke(this, msg);
    }

    /// <summary>
    /// Load project settings from a folder
    /// </summary>
    public void LoadProject(string projectPath)
    {
        var projectFile = Path.Combine(projectPath, ".astonia-project", "project.json");
        if (File.Exists(projectFile))
        {
            _settings = ProjectSettings.Load(projectFile);
        }
        else
        {
            _settings = new ProjectSettings { LocalPath = projectPath };
        }
    }

    /// <summary>
    /// Set project settings directly
    /// </summary>
    public void SetSettings(ProjectSettings settings)
    {
        _settings = settings;
    }

    /// <summary>
    /// Connect to the server using current settings
    /// </summary>
    public async Task<bool> ConnectAsync()
    {
        if (!_settings.HasServerConfig)
        {
            ErrorOccurred?.Invoke(this, "Server not configured");
            return false;
        }

        return await Task.Run(() => _sshService.Connect(
            _settings.ServerHost,
            _settings.ServerPort,
            _settings.ServerUsername,
            _settings.ServerPassword
        ));
    }

    /// <summary>
    /// Test the server connection
    /// </summary>
    public async Task<bool> TestConnectionAsync()
    {
        if (!_sshService.IsConnected)
        {
            if (!await ConnectAsync())
                return false;
        }

        return await Task.Run(() => _sshService.TestConnection());
    }

    /// <summary>
    /// Refresh the sync state by comparing local and server files
    /// </summary>
    public async Task RefreshSyncStateAsync(IProgress<SyncProgress>? progress = null)
    {
        _syncState.Clear();
        _syncState.IsSyncing = true;
        _syncState.StatusMessage = "Checking files...";
        SyncStateChanged?.Invoke(this, _syncState);

        try
        {
            if (!_settings.HasValidLocalPath)
            {
                _syncState.StatusMessage = "No local project folder";
                return;
            }

            if (!_sshService.IsConnected && !await ConnectAsync())
            {
                _syncState.StatusMessage = "Could not connect to server";
                return;
            }

            var serverPath = _settings.GetServerZonePath();
            var localPath = _settings.GetLocalZonePath();

            // Ensure local folder exists
            Directory.CreateDirectory(localPath);

            // Get server files
            var serverFiles = await Task.Run(() => _sshService.ListFiles(serverPath));
            var serverFileMap = serverFiles.ToDictionary(f => f.Name.ToLowerInvariant(), f => f);

            // Get local files
            var localFiles = GetLocalFiles(localPath);
            var localFileMap = localFiles.ToDictionary(f => Path.GetFileName(f).ToLowerInvariant(), f => f);

            var allFiles = serverFileMap.Keys.Union(localFileMap.Keys).Distinct().ToList();
            var currentFile = 0;

            foreach (var fileName in allFiles)
            {
                currentFile++;
                progress?.Report(new SyncProgress
                {
                    FileName = fileName,
                    Action = SyncAction.Comparing,
                    CurrentFile = currentFile,
                    TotalFiles = allFiles.Count
                });

                var hasServer = serverFileMap.TryGetValue(fileName, out var serverFile);
                var hasLocal = localFileMap.TryGetValue(fileName, out var localFile);

                var syncInfo = new FileSyncInfo
                {
                    RelativePath = $"zones/{_settings.ZoneId}/{fileName}"
                };

                if (hasServer && hasLocal)
                {
                    var localInfo = new FileInfo(localFile!);
                    syncInfo.LocalModified = localInfo.LastWriteTimeUtc;
                    syncInfo.LocalSize = localInfo.Length;
                    syncInfo.ServerModified = serverFile!.LastModified;
                    syncInfo.ServerSize = serverFile.Size;

                    // Compare sizes first (quick check)
                    if (localInfo.Length == serverFile.Size)
                    {
                        // Same size - likely synced
                        syncInfo.Status = FileSyncStatus.Synced;
                    }
                    else if (localInfo.LastWriteTimeUtc > (_settings.LastSyncTime ?? DateTime.MinValue))
                    {
                        // Local is newer than last sync
                        if (serverFile.LastModified > (_settings.LastSyncTime ?? DateTime.MinValue))
                        {
                            syncInfo.Status = FileSyncStatus.Conflict;
                        }
                        else
                        {
                            syncInfo.Status = FileSyncStatus.LocalModified;
                        }
                    }
                    else
                    {
                        syncInfo.Status = FileSyncStatus.ServerNewer;
                    }
                }
                else if (hasServer && !hasLocal)
                {
                    syncInfo.ServerModified = serverFile!.LastModified;
                    syncInfo.ServerSize = serverFile.Size;
                    syncInfo.Status = FileSyncStatus.ServerOnly;
                }
                else if (!hasServer && hasLocal)
                {
                    var localInfo = new FileInfo(localFile!);
                    syncInfo.LocalModified = localInfo.LastWriteTimeUtc;
                    syncInfo.LocalSize = localInfo.Length;
                    syncInfo.Status = FileSyncStatus.LocalOnly;
                }

                _syncState.SetFileStatus(syncInfo.RelativePath, syncInfo);
            }

            _syncState.LastChecked = DateTime.UtcNow;
            _syncState.StatusMessage = GetStatusSummary();
        }
        catch (Exception ex)
        {
            _syncState.StatusMessage = $"Error: {ex.Message}";
            ErrorOccurred?.Invoke(this, ex.Message);
        }
        finally
        {
            _syncState.IsSyncing = false;
            SyncStateChanged?.Invoke(this, _syncState);
        }
    }

    /// <summary>
    /// Pull files from server to local
    /// </summary>
    public async Task<SyncResult> PullFromServerAsync(IProgress<SyncProgress>? progress = null)
    {
        var result = new SyncResult();
        var startTime = DateTime.UtcNow;

        _syncState.IsSyncing = true;
        _syncState.StatusMessage = "Pulling from server...";
        SyncStateChanged?.Invoke(this, _syncState);

        try
        {
            if (!_sshService.IsConnected && !await ConnectAsync())
            {
                result.Success = false;
                result.Message = "Could not connect to server";
                return result;
            }

            var serverPath = _settings.GetServerZonePath();
            var localPath = _settings.GetLocalZonePath();

            // Ensure local folder exists
            Directory.CreateDirectory(localPath);

            // Get all files to pull
            var filesToPull = _syncState.GetFilesToPull().ToList();

            // If sync state is empty, pull everything
            if (!filesToPull.Any())
            {
                var serverFiles = await Task.Run(() => _sshService.ListFiles(serverPath));
                filesToPull = serverFiles
                    .Where(f => !f.IsDirectory && MatchesSyncPattern(f.Name))
                    .Select(f => new FileSyncInfo
                    {
                        RelativePath = $"zones/{_settings.ZoneId}/{f.Name}",
                        Status = FileSyncStatus.ServerOnly
                    })
                    .ToList();
            }

            var currentFile = 0;
            foreach (var file in filesToPull)
            {
                currentFile++;
                var fileName = file.FileName;

                progress?.Report(new SyncProgress
                {
                    FileName = fileName,
                    Action = SyncAction.Downloading,
                    CurrentFile = currentFile,
                    TotalFiles = filesToPull.Count
                });

                var remotePath = $"{serverPath}{fileName}";
                var localFilePath = Path.Combine(localPath, fileName);

                var success = await Task.Run(() => _sshService.DownloadFile(remotePath, localFilePath));

                if (success)
                {
                    result.FilesTransferred++;
                }
                else
                {
                    result.FilesFailed++;
                    result.Errors.Add($"Failed to download: {fileName}");
                }
            }

            _settings.LastSyncTime = DateTime.UtcNow;
            _settings.LastSyncDirection = "Pull";
            _settings.Save();

            result.Success = result.FilesFailed == 0;
            result.Message = $"Downloaded {result.FilesTransferred} files";
            result.Duration = DateTime.UtcNow - startTime;

            // Refresh state
            await RefreshSyncStateAsync(progress);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = ex.Message;
            result.Errors.Add(ex.Message);
            ErrorOccurred?.Invoke(this, ex.Message);
        }
        finally
        {
            _syncState.IsSyncing = false;
            SyncStateChanged?.Invoke(this, _syncState);
        }

        return result;
    }

    /// <summary>
    /// Push local files to server
    /// </summary>
    public async Task<SyncResult> PushToServerAsync(IProgress<SyncProgress>? progress = null, bool reloadMaps = true)
    {
        var result = new SyncResult();
        var startTime = DateTime.UtcNow;

        _syncState.IsSyncing = true;
        _syncState.StatusMessage = "Pushing to server...";
        SyncStateChanged?.Invoke(this, _syncState);

        try
        {
            if (!_sshService.IsConnected && !await ConnectAsync())
            {
                result.Success = false;
                result.Message = "Could not connect to server";
                return result;
            }

            var serverPath = _settings.GetServerZonePath();
            var localPath = _settings.GetLocalZonePath();

            // Get files to push
            var filesToPush = _syncState.GetFilesToPush().ToList();

            // If no files in sync state, push all local files
            if (!filesToPush.Any())
            {
                var localFiles = GetLocalFiles(localPath);
                filesToPush = localFiles
                    .Select(f => new FileSyncInfo
                    {
                        RelativePath = $"zones/{_settings.ZoneId}/{Path.GetFileName(f)}",
                        Status = FileSyncStatus.LocalModified
                    })
                    .ToList();
            }

            var currentFile = 0;
            var pushedMaps = new List<string>();

            foreach (var file in filesToPush)
            {
                currentFile++;
                var fileName = file.FileName;

                progress?.Report(new SyncProgress
                {
                    FileName = fileName,
                    Action = SyncAction.Uploading,
                    CurrentFile = currentFile,
                    TotalFiles = filesToPush.Count
                });

                var localFilePath = Path.Combine(localPath, fileName);
                var remotePath = $"{serverPath}{fileName}";

                if (!File.Exists(localFilePath))
                {
                    result.FilesFailed++;
                    result.Errors.Add($"Local file not found: {fileName}");
                    continue;
                }

                var success = await Task.Run(() => _sshService.UploadFile(localFilePath, remotePath));

                if (success)
                {
                    result.FilesTransferred++;
                    if (fileName.EndsWith(".map", StringComparison.OrdinalIgnoreCase))
                    {
                        pushedMaps.Add(remotePath);
                    }
                }
                else
                {
                    result.FilesFailed++;
                    result.Errors.Add($"Failed to upload: {fileName}");
                }
            }

            // Reload maps on server if requested
            if (reloadMaps && _settings.AutoReloadOnPush && pushedMaps.Any())
            {
                foreach (var mapPath in pushedMaps)
                {
                    await Task.Run(() => _sshService.ReloadMap(mapPath, _settings.ZoneId));
                }
            }

            _settings.LastSyncTime = DateTime.UtcNow;
            _settings.LastSyncDirection = "Push";
            _settings.Save();

            result.Success = result.FilesFailed == 0;
            result.Message = $"Uploaded {result.FilesTransferred} files";
            result.Duration = DateTime.UtcNow - startTime;

            // Refresh state
            await RefreshSyncStateAsync(progress);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = ex.Message;
            result.Errors.Add(ex.Message);
            ErrorOccurred?.Invoke(this, ex.Message);
        }
        finally
        {
            _syncState.IsSyncing = false;
            SyncStateChanged?.Invoke(this, _syncState);
        }

        return result;
    }

    /// <summary>
    /// Get local files matching sync patterns
    /// </summary>
    private List<string> GetLocalFiles(string folderPath)
    {
        var files = new List<string>();

        if (!Directory.Exists(folderPath))
            return files;

        foreach (var pattern in _settings.SyncPatterns)
        {
            files.AddRange(Directory.GetFiles(folderPath, pattern));
        }

        return files.Distinct().ToList();
    }

    /// <summary>
    /// Check if a filename matches any sync pattern
    /// </summary>
    private bool MatchesSyncPattern(string fileName)
    {
        var lowerName = fileName.ToLowerInvariant();
        return _settings.SyncPatterns.Any(p =>
        {
            var pattern = p.TrimStart('*').ToLowerInvariant();
            return lowerName.EndsWith(pattern);
        });
    }

    /// <summary>
    /// Get a summary status message
    /// </summary>
    private string GetStatusSummary()
    {
        if (_syncState.IsFullySynced)
            return "All files synced";

        var parts = new List<string>();

        if (_syncState.LocalModifiedCount > 0)
            parts.Add($"{_syncState.LocalModifiedCount} local changes");

        if (_syncState.ServerChangedCount > 0)
            parts.Add($"{_syncState.ServerChangedCount} server changes");

        if (_syncState.ConflictCount > 0)
            parts.Add($"{_syncState.ConflictCount} conflicts");

        return string.Join(", ", parts);
    }

    /// <summary>
    /// Compute MD5 hash of a file (for comparison)
    /// </summary>
    private static string ComputeFileHash(string filePath)
    {
        using var md5 = MD5.Create();
        using var stream = File.OpenRead(filePath);
        var hash = md5.ComputeHash(stream);
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        // Don't dispose _sshService as we don't own it
    }
}
