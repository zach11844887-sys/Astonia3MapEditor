namespace Astonia3.Editor.Core.Models.Project;

/// <summary>
/// Status of a file relative to server
/// </summary>
public enum FileSyncStatus
{
    /// <summary>Local and server versions match</summary>
    Synced,

    /// <summary>Local file has been modified since last sync</summary>
    LocalModified,

    /// <summary>Server has a newer version</summary>
    ServerNewer,

    /// <summary>Both local and server have changes (conflict)</summary>
    Conflict,

    /// <summary>File exists locally but not on server</summary>
    LocalOnly,

    /// <summary>File exists on server but not locally</summary>
    ServerOnly,

    /// <summary>Status unknown (not checked)</summary>
    Unknown
}

/// <summary>
/// Information about a single file's sync status
/// </summary>
public class FileSyncInfo
{
    /// <summary>
    /// Relative path from project root (e.g., "zones/1/above1.map")
    /// </summary>
    public string RelativePath { get; set; } = "";

    /// <summary>
    /// File name only
    /// </summary>
    public string FileName => Path.GetFileName(RelativePath);

    /// <summary>
    /// Current sync status
    /// </summary>
    public FileSyncStatus Status { get; set; } = FileSyncStatus.Unknown;

    /// <summary>
    /// Local file's last modified time
    /// </summary>
    public DateTime? LocalModified { get; set; }

    /// <summary>
    /// Server file's last modified time
    /// </summary>
    public DateTime? ServerModified { get; set; }

    /// <summary>
    /// Local file size in bytes
    /// </summary>
    public long? LocalSize { get; set; }

    /// <summary>
    /// Server file size in bytes
    /// </summary>
    public long? ServerSize { get; set; }

    /// <summary>
    /// Hash of local file for comparison
    /// </summary>
    public string? LocalHash { get; set; }

    /// <summary>
    /// Hash of server file for comparison
    /// </summary>
    public string? ServerHash { get; set; }

    /// <summary>
    /// Whether this file should be included in sync
    /// </summary>
    public bool IsSelected { get; set; } = true;
}

/// <summary>
/// Represents the overall sync state of a project
/// </summary>
public class SyncState
{
    /// <summary>
    /// Status of individual files
    /// </summary>
    public Dictionary<string, FileSyncInfo> FileStatuses { get; } = new();

    /// <summary>
    /// When the sync state was last refreshed
    /// </summary>
    public DateTime? LastChecked { get; set; }

    /// <summary>
    /// Whether a sync operation is currently in progress
    /// </summary>
    public bool IsSyncing { get; set; }

    /// <summary>
    /// Current sync operation progress (0-100)
    /// </summary>
    public int Progress { get; set; }

    /// <summary>
    /// Current status message
    /// </summary>
    public string StatusMessage { get; set; } = "Not checked";

    /// <summary>
    /// Whether there are local modifications to push
    /// </summary>
    public bool HasLocalChanges => FileStatuses.Values.Any(f =>
        f.Status == FileSyncStatus.LocalModified ||
        f.Status == FileSyncStatus.LocalOnly);

    /// <summary>
    /// Whether there are server changes to pull
    /// </summary>
    public bool HasServerChanges => FileStatuses.Values.Any(f =>
        f.Status == FileSyncStatus.ServerNewer ||
        f.Status == FileSyncStatus.ServerOnly);

    /// <summary>
    /// Whether there are conflicts that need resolution
    /// </summary>
    public bool HasConflicts => FileStatuses.Values.Any(f =>
        f.Status == FileSyncStatus.Conflict);

    /// <summary>
    /// Whether everything is synced
    /// </summary>
    public bool IsFullySynced => FileStatuses.Count > 0 &&
        FileStatuses.Values.All(f => f.Status == FileSyncStatus.Synced);

    /// <summary>
    /// Count of files with local modifications
    /// </summary>
    public int LocalModifiedCount => FileStatuses.Values.Count(f =>
        f.Status == FileSyncStatus.LocalModified ||
        f.Status == FileSyncStatus.LocalOnly);

    /// <summary>
    /// Count of files with server changes
    /// </summary>
    public int ServerChangedCount => FileStatuses.Values.Count(f =>
        f.Status == FileSyncStatus.ServerNewer ||
        f.Status == FileSyncStatus.ServerOnly);

    /// <summary>
    /// Count of files with conflicts
    /// </summary>
    public int ConflictCount => FileStatuses.Values.Count(f =>
        f.Status == FileSyncStatus.Conflict);

    /// <summary>
    /// Get files that need to be pushed (local changes)
    /// </summary>
    public IEnumerable<FileSyncInfo> GetFilesToPush() => FileStatuses.Values
        .Where(f => f.IsSelected && (f.Status == FileSyncStatus.LocalModified || f.Status == FileSyncStatus.LocalOnly));

    /// <summary>
    /// Get files that need to be pulled (server changes)
    /// </summary>
    public IEnumerable<FileSyncInfo> GetFilesToPull() => FileStatuses.Values
        .Where(f => f.IsSelected && (f.Status == FileSyncStatus.ServerNewer || f.Status == FileSyncStatus.ServerOnly));

    /// <summary>
    /// Clear all file statuses
    /// </summary>
    public void Clear()
    {
        FileStatuses.Clear();
        LastChecked = null;
        Progress = 0;
        StatusMessage = "Not checked";
    }

    /// <summary>
    /// Add or update a file's status
    /// </summary>
    public void SetFileStatus(string relativePath, FileSyncInfo info)
    {
        FileStatuses[relativePath] = info;
    }

    /// <summary>
    /// Get overall status color for UI
    /// </summary>
    public string GetStatusColor()
    {
        if (IsSyncing) return "#007ACC"; // Blue - syncing
        if (HasConflicts) return "#F14C4C"; // Red - conflicts
        if (HasLocalChanges || HasServerChanges) return "#CCA700"; // Yellow - changes pending
        if (IsFullySynced) return "#89D185"; // Green - synced
        return "#969696"; // Gray - unknown
    }
}

/// <summary>
/// Progress information for sync operations
/// </summary>
public class SyncProgress
{
    public string FileName { get; set; } = "";
    public SyncAction Action { get; set; }
    public int CurrentFile { get; set; }
    public int TotalFiles { get; set; }
    public long BytesTransferred { get; set; }
    public long TotalBytes { get; set; }

    public int PercentComplete => TotalFiles > 0 ? (CurrentFile * 100) / TotalFiles : 0;
}

/// <summary>
/// Type of sync action being performed
/// </summary>
public enum SyncAction
{
    Checking,
    Downloading,
    Uploading,
    Comparing,
    Complete
}

/// <summary>
/// Result of a sync operation
/// </summary>
public class SyncResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public int FilesTransferred { get; set; }
    public int FilesFailed { get; set; }
    public List<string> Errors { get; set; } = new();
    public TimeSpan Duration { get; set; }
}
