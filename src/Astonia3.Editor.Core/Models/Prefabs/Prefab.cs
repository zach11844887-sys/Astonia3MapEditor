namespace Astonia3.Editor.Core.Models.Prefabs;

/// <summary>
/// Metadata for a prefab (saved tile arrangement).
/// </summary>
public class Prefab
{
    /// <summary>Unique identifier for the prefab</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Display name of the prefab</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Category for organization (e.g., "Buildings", "Walls", "Decorations")</summary>
    public string Category { get; set; } = "Uncategorized";

    /// <summary>Optional description</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Width in tiles</summary>
    public int Width { get; set; }

    /// <summary>Height in tiles</summary>
    public int Height { get; set; }

    /// <summary>When the prefab was created</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>When the prefab was last modified</summary>
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Tags for search/filtering</summary>
    public List<string> Tags { get; set; } = [];

    /// <summary>Path to the thumbnail image (relative to prefab folder)</summary>
    public string? ThumbnailPath { get; set; }
}

/// <summary>
/// Tile data stored in a prefab.
/// </summary>
public class PrefabTileData
{
    /// <summary>X offset from prefab origin (0-based)</summary>
    public int X { get; set; }

    /// <summary>Y offset from prefab origin (0-based)</summary>
    public int Y { get; set; }

    /// <summary>Sprite IDs for each layer [Ground1, Ground2, Foreground1, Foreground2]</summary>
    public int[] Sprites { get; set; } = [0, 0, 0, 0];

    /// <summary>Tile flags</summary>
    public uint Flags { get; set; }

    /// <summary>Optional item reference</summary>
    public string? ItemRef { get; set; }

    /// <summary>Optional character reference</summary>
    public string? CharRef { get; set; }
}

/// <summary>
/// Complete prefab file with metadata and tile data.
/// </summary>
public class PrefabFile
{
    /// <summary>File format version</summary>
    public string Version { get; set; } = "1.0";

    /// <summary>Prefab metadata</summary>
    public Prefab Info { get; set; } = new();

    /// <summary>Tile data for the prefab</summary>
    public List<PrefabTileData> Tiles { get; set; } = [];
}

/// <summary>
/// Category grouping for prefabs.
/// </summary>
public class PrefabCategory
{
    public string Name { get; set; } = string.Empty;
    public List<Prefab> Prefabs { get; set; } = [];
    public int Count => Prefabs.Count;
}
