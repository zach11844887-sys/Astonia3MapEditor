using System.Text.Json;

namespace Astonia3.Editor.Core.Services.Settings;

/// <summary>
/// Application settings that persist between sessions
/// </summary>
public class EditorSettings
{
    private static readonly string SettingsFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Astonia3Editor");

    private static readonly string SettingsFile = Path.Combine(SettingsFolder, "settings.json");

    // Connection settings
    public string ServerHost { get; set; } = "";
    public int SshPort { get; set; } = 22;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string ServerBasePath { get; set; } = "";
    public int AreaId { get; set; } = 1;

    // Recent paths
    public string? LastSpritesFolder { get; set; }
    public string? LastEntitiesFolder { get; set; }
    public string? LastMapFolder { get; set; }

    /// <summary>
    /// Load settings from disk, or return defaults if not found
    /// </summary>
    public static EditorSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var json = File.ReadAllText(SettingsFile);
                return JsonSerializer.Deserialize<EditorSettings>(json) ?? new EditorSettings();
            }
        }
        catch
        {
            // If loading fails, return defaults
        }

        return new EditorSettings();
    }

    /// <summary>
    /// Save settings to disk
    /// </summary>
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsFolder);

            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(SettingsFile, json);
        }
        catch
        {
            // Silently fail if we can't save settings
        }
    }
}
