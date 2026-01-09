using SkiaSharp;

namespace Astonia3.Editor.Core.Models.Sprites;

/// <summary>
/// Represents a sprite loaded from .pak files.
/// Based on sprite handling in Astonia 3's sprite.c and dd.c.
/// </summary>
public class Sprite : IDisposable
{
    /// <summary>Unique sprite ID</summary>
    public int Id { get; set; }

    /// <summary>Sprite width in pixels</summary>
    public int Width { get; set; }

    /// <summary>Sprite height in pixels</summary>
    public int Height { get; set; }

    /// <summary>X offset for rendering (sprite anchor point)</summary>
    public int OffsetX { get; set; }

    /// <summary>Y offset for rendering (sprite anchor point)</summary>
    public int OffsetY { get; set; }

    /// <summary>The actual bitmap image</summary>
    public SKBitmap? Bitmap { get; set; }

    /// <summary>Source pak file this sprite was loaded from</summary>
    public string? SourcePak { get; set; }

    /// <summary>Whether this sprite has transparency</summary>
    public bool HasAlpha { get; set; }

    /// <summary>Whether this is a valid, loaded sprite</summary>
    public bool IsLoaded => Bitmap != null;

    /// <summary>Check if sprite is empty (no image data)</summary>
    public bool IsEmpty => Width == 0 || Height == 0 || Bitmap == null;

    public void Dispose()
    {
        Bitmap?.Dispose();
        Bitmap = null;
    }
}

/// <summary>
/// Sprite variant with color modifications.
/// Based on complex_sprite struct from client.h.
/// </summary>
public class SpriteVariant
{
    /// <summary>Base sprite ID</summary>
    public int BaseSpriteId { get; set; }

    /// <summary>Custom name for this variant</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Color replacement values (shadows, midtones, highlights)</summary>
    public ushort Color1 { get; set; }
    public ushort Color2 { get; set; }
    public ushort Color3 { get; set; }

    /// <summary>Color balance adjustments</summary>
    public float ColorRed { get; set; }
    public float ColorGreen { get; set; }
    public float ColorBlue { get; set; }

    /// <summary>Light level (0-255)</summary>
    public byte Light { get; set; } = 255;

    /// <summary>Saturation (0-255, 128 = normal)</summary>
    public byte Saturation { get; set; } = 128;

    /// <summary>Scale percentage (100 = normal)</summary>
    public int Scale { get; set; } = 100;

    /// <summary>Shine/glow effect</summary>
    public byte Shine { get; set; }
}

/// <summary>
/// Information about a sprite category for browsing
/// </summary>
public record SpriteCategoryInfo(string Name, int StartId, int EndId, string Description);

/// <summary>
/// Helper for sprite ID categorization based on Astonia 3 conventions
/// </summary>
public static class SpriteCategories
{
    public static readonly SpriteCategoryInfo[] Categories =
    [
        new("Empty/System", 0, 999, "System sprites and placeholders"),
        new("Characters", 1000, 9999, "Character and NPC sprites"),
        new("Items", 10000, 19999, "Items, weapons, armor"),
        new("Ground Tiles", 12000, 13999, "Grass, dirt, stone, floors"),
        new("Walls & Objects", 14000, 19999, "Walls, furniture, decorations"),
        new("Buildings", 20000, 29999, "Building structures and parts"),
        new("Nature", 30000, 39999, "Trees, plants, water"),
        new("Dungeon", 40000, 49999, "Dungeon walls and objects"),
        new("Special", 50000, 59999, "Special effects and misc"),
        new("UI/Effects", 60000, 65535, "UI elements and visual effects")
    ];

    public static SpriteCategoryInfo? GetCategory(int spriteId)
    {
        return Categories.FirstOrDefault(c => spriteId >= c.StartId && spriteId <= c.EndId);
    }
}
