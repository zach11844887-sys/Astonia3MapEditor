namespace Astonia3.Editor.Core.Models.AutoTile;

/// <summary>
/// Represents a set of auto-tiles that connect together.
/// Uses a simplified 4-bit neighbor system (N, E, S, W).
/// </summary>
public class AutoTileSet
{
    /// <summary>Unique identifier</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Display name</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Category for organization</summary>
    public string Category { get; set; } = "Terrain";

    /// <summary>
    /// Sprite IDs for each configuration.
    /// Index is 4-bit neighbor mask: N(8) + E(4) + S(2) + W(1)
    /// 0 = no neighbors, 15 = all neighbors
    /// </summary>
    public int[] Sprites { get; set; } = new int[16];

    /// <summary>Sprite ID for center/interior fill (all 8 neighbors)</summary>
    public int InteriorSprite { get; set; }

    /// <summary>Target layer (0-3)</summary>
    public int Layer { get; set; } = 0;

    /// <summary>Color for preview in UI</summary>
    public uint PreviewColor { get; set; } = 0xFF008000; // Green
}

/// <summary>
/// Neighbor directions for auto-tile calculation.
/// </summary>
[Flags]
public enum NeighborMask
{
    None = 0,
    West = 1,   // Left
    South = 2,  // Down
    East = 4,   // Right
    North = 8,  // Up

    // Combinations
    All = North | East | South | West
}

/// <summary>
/// Built-in terrain presets using common sprite patterns.
/// </summary>
public static class AutoTilePresets
{
    /// <summary>
    /// Create a grass terrain auto-tile set using sequential sprite IDs.
    /// </summary>
    public static AutoTileSet CreateSequential(string name, int baseSprite, int layer = 0)
    {
        return new AutoTileSet
        {
            Id = name.ToLowerInvariant().Replace(" ", "_"),
            Name = name,
            Layer = layer,
            // Standard mapping for sequential sprites:
            // 0=isolated, 1-15=various connections
            Sprites =
            [
                baseSprite,      // 0: No neighbors (isolated)
                baseSprite + 1,  // 1: W only
                baseSprite + 2,  // 2: S only
                baseSprite + 3,  // 3: S+W
                baseSprite + 4,  // 4: E only
                baseSprite + 5,  // 5: E+W (horizontal)
                baseSprite + 6,  // 6: E+S
                baseSprite + 7,  // 7: E+S+W
                baseSprite + 8,  // 8: N only
                baseSprite + 9,  // 9: N+W
                baseSprite + 10, // 10: N+S (vertical)
                baseSprite + 11, // 11: N+S+W
                baseSprite + 12, // 12: N+E
                baseSprite + 13, // 13: N+E+W
                baseSprite + 14, // 14: N+E+S
                baseSprite + 15  // 15: All (cross/plus)
            ],
            InteriorSprite = baseSprite + 15
        };
    }

    /// <summary>
    /// Create an auto-tile with a single sprite that always connects.
    /// </summary>
    public static AutoTileSet CreateSingle(string name, int spriteId, int layer = 0)
    {
        var set = new AutoTileSet
        {
            Id = name.ToLowerInvariant().Replace(" ", "_"),
            Name = name,
            Layer = layer,
            InteriorSprite = spriteId
        };

        for (int i = 0; i < 16; i++)
        {
            set.Sprites[i] = spriteId;
        }

        return set;
    }
}
