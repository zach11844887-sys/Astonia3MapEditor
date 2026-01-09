using Astonia3.Editor.Core.Models.Sprites;

namespace Astonia3.Editor.Core.Services.Sprites;

/// <summary>
/// Service for loading sprites from Astonia 3 .pak files
/// </summary>
public interface IPakFileService
{
    /// <summary>
    /// Load all sprites from a .pak file
    /// </summary>
    /// <param name="filePath">Path to the .pak file</param>
    /// <returns>Dictionary of sprite ID to Sprite</returns>
    Task<Dictionary<int, Sprite>> LoadPakAsync(string filePath);

    /// <summary>
    /// Load sprites from all .pak files in a directory
    /// </summary>
    /// <param name="directory">Directory containing .pak files</param>
    /// <param name="progress">Optional progress callback</param>
    /// <returns>Total number of sprites loaded</returns>
    Task<int> LoadAllPaksAsync(string directory, IProgress<(int loaded, int total, string currentFile)>? progress = null);

    /// <summary>
    /// Get a loaded sprite by ID
    /// </summary>
    Sprite? GetSprite(int spriteId);

    /// <summary>
    /// Check if a sprite is loaded
    /// </summary>
    bool HasSprite(int spriteId);

    /// <summary>
    /// Get all loaded sprite IDs
    /// </summary>
    IEnumerable<int> GetLoadedSpriteIds();

    /// <summary>
    /// Get the total number of loaded sprites
    /// </summary>
    int LoadedSpriteCount { get; }

    /// <summary>
    /// Clear all loaded sprites from memory
    /// </summary>
    void Clear();
}
