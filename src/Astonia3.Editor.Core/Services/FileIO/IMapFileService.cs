using Astonia3.Editor.Core.Models.Map;

namespace Astonia3.Editor.Core.Services.FileIO;

/// <summary>
/// Service interface for loading and saving map files
/// </summary>
public interface IMapFileService
{
    /// <summary>
    /// Load a map document from a file path
    /// </summary>
    /// <param name="filePath">Path to the .map file</param>
    /// <returns>The loaded map document</returns>
    Task<MapDocument> LoadAsync(string filePath);

    /// <summary>
    /// Save a map document to its current file path
    /// </summary>
    /// <param name="document">The document to save</param>
    Task SaveAsync(MapDocument document);

    /// <summary>
    /// Save a map document to a new file path
    /// </summary>
    /// <param name="document">The document to save</param>
    /// <param name="filePath">The new file path</param>
    Task SaveAsAsync(MapDocument document, string filePath);

    /// <summary>
    /// Create a new empty map document
    /// </summary>
    /// <param name="width">Map width in tiles</param>
    /// <param name="height">Map height in tiles</param>
    /// <returns>A new empty map document</returns>
    MapDocument CreateNew(int width = MapDocument.DefaultWidth, int height = MapDocument.DefaultHeight);
}
