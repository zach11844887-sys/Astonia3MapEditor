using System.Text.Json;
using System.Text.Json.Serialization;

namespace Astonia3.Editor.Core.Models.Project;

/// <summary>
/// Settings for a local project with server sync configuration
/// </summary>
public class ProjectSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Display name for the project
    /// </summary>
    public string ProjectName { get; set; } = "";

    /// <summary>
    /// Local folder path where project files are stored
    /// </summary>
    public string LocalPath { get; set; } = "";

    /// <summary>
    /// SSH server hostname or IP
    /// </summary>
    public string ServerHost { get; set; } = "";

    /// <summary>
    /// SSH server port (default: 22)
    /// </summary>
    public int ServerPort { get; set; } = 22;

    /// <summary>
    /// SSH username for authentication
    /// </summary>
    public string ServerUsername { get; set; } = "";

    /// <summary>
    /// SSH password (stored in settings, should be handled securely)
    /// </summary>
    [JsonIgnore]
    public string ServerPassword { get; set; } = "";

    /// <summary>
    /// Path to zones folder on server (e.g., "/home/astonia/Astonia_3_Server/zones/")
    /// </summary>
    public string ServerZonesPath { get; set; } = "";

    /// <summary>
    /// Default zone ID for the project (e.g., 1)
    /// </summary>
    public int ZoneId { get; set; } = 1;

    /// <summary>
    /// Timestamp of last successful sync
    /// </summary>
    public DateTime? LastSyncTime { get; set; }

    /// <summary>
    /// Last sync direction (Pull or Push)
    /// </summary>
    public string? LastSyncDirection { get; set; }

    /// <summary>
    /// Whether to auto-reload maps on server after push
    /// </summary>
    public bool AutoReloadOnPush { get; set; } = true;

    /// <summary>
    /// File patterns to sync (default: *.map, *.chr, *.itm)
    /// </summary>
    public List<string> SyncPatterns { get; set; } = new() { "*.map", "*.chr", "*.itm" };

    /// <summary>
    /// Gets the full server path for a zone
    /// </summary>
    public string GetServerZonePath(int? zoneId = null)
    {
        var zone = zoneId ?? ZoneId;
        return $"{ServerZonesPath.TrimEnd('/')}/{zone}/";
    }

    /// <summary>
    /// Gets the local zone folder path
    /// </summary>
    public string GetLocalZonePath(int? zoneId = null)
    {
        var zone = zoneId ?? ZoneId;
        return Path.Combine(LocalPath, "zones", zone.ToString());
    }

    /// <summary>
    /// Check if the project has valid local path
    /// </summary>
    public bool HasValidLocalPath => !string.IsNullOrEmpty(LocalPath) && Directory.Exists(LocalPath);

    /// <summary>
    /// Check if server connection is configured
    /// </summary>
    public bool HasServerConfig => !string.IsNullOrEmpty(ServerHost) &&
                                    !string.IsNullOrEmpty(ServerUsername) &&
                                    !string.IsNullOrEmpty(ServerZonesPath);

    /// <summary>
    /// Save project settings to a file
    /// </summary>
    public void Save(string? path = null)
    {
        var filePath = path ?? GetDefaultProjectFilePath();
        if (string.IsNullOrEmpty(filePath)) return;

        try
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(filePath, json);
        }
        catch
        {
            // Silently fail if we can't save
        }
    }

    /// <summary>
    /// Load project settings from a file
    /// </summary>
    public static ProjectSettings Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<ProjectSettings>(json, JsonOptions) ?? new ProjectSettings();
            }
        }
        catch
        {
            // Return empty settings on error
        }

        return new ProjectSettings();
    }

    /// <summary>
    /// Get the default project file path within the local folder
    /// </summary>
    private string? GetDefaultProjectFilePath()
    {
        if (string.IsNullOrEmpty(LocalPath)) return null;
        return Path.Combine(LocalPath, ".astonia-project", "project.json");
    }

    /// <summary>
    /// Initialize project folder structure
    /// </summary>
    public void InitializeProjectFolder()
    {
        if (string.IsNullOrEmpty(LocalPath)) return;

        // Create main folders
        Directory.CreateDirectory(LocalPath);
        Directory.CreateDirectory(Path.Combine(LocalPath, "zones"));
        Directory.CreateDirectory(Path.Combine(LocalPath, "zones", ZoneId.ToString()));
        Directory.CreateDirectory(Path.Combine(LocalPath, "prefabs"));
        Directory.CreateDirectory(Path.Combine(LocalPath, "sprites"));
        Directory.CreateDirectory(Path.Combine(LocalPath, ".astonia-project"));

        // Save project settings
        Save();
    }
}
