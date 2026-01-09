namespace Astonia3.Editor.Core.Rendering;

/// <summary>
/// Isometric coordinate conversion utilities.
/// Based on FDX=40, FDY=20 from Astonia 3's sprite.h.
///
/// Astonia 3 uses a diamond/rhombus isometric projection where:
/// - Each tile is 40 pixels wide (FDX)
/// - Each tile is 20 pixels tall (FDY)
/// - The grid is rotated 45 degrees
/// </summary>
public static class IsometricHelper
{
    /// <summary>Field width in pixels (FDX from sprite.h)</summary>
    public const int TileWidth = 40;

    /// <summary>Field height in pixels (FDY from sprite.h)</summary>
    public const int TileHeight = 20;

    /// <summary>Half tile width for calculations</summary>
    public const int HalfTileWidth = TileWidth / 2;  // 20

    /// <summary>Half tile height for calculations</summary>
    public const int HalfTileHeight = TileHeight / 2;  // 10

    /// <summary>
    /// Convert map coordinates to screen position.
    /// The isometric projection formula:
    /// screenX = (mapX - mapY) * (TileWidth / 2)
    /// screenY = (mapX + mapY) * (TileHeight / 2)
    /// </summary>
    /// <param name="mapX">Map X coordinate</param>
    /// <param name="mapY">Map Y coordinate</param>
    /// <param name="offsetX">Viewport X offset (scroll)</param>
    /// <param name="offsetY">Viewport Y offset (scroll)</param>
    /// <returns>Screen coordinates (x, y)</returns>
    public static (float screenX, float screenY) MapToScreen(int mapX, int mapY, float offsetX = 0, float offsetY = 0)
    {
        float screenX = (mapX - mapY) * HalfTileWidth - offsetX;
        float screenY = (mapX + mapY) * HalfTileHeight - offsetY;
        return (screenX, screenY);
    }

    /// <summary>
    /// Convert map coordinates to screen position with zoom.
    /// </summary>
    public static (float screenX, float screenY) MapToScreen(int mapX, int mapY, float offsetX, float offsetY, float zoom)
    {
        float screenX = ((mapX - mapY) * HalfTileWidth - offsetX) * zoom;
        float screenY = ((mapX + mapY) * HalfTileHeight - offsetY) * zoom;
        return (screenX, screenY);
    }

    /// <summary>
    /// Convert screen coordinates to map position.
    /// Inverse of MapToScreen.
    /// </summary>
    /// <param name="screenX">Screen X coordinate</param>
    /// <param name="screenY">Screen Y coordinate</param>
    /// <param name="offsetX">Viewport X offset (scroll)</param>
    /// <param name="offsetY">Viewport Y offset (scroll)</param>
    /// <returns>Map coordinates (x, y)</returns>
    public static (int mapX, int mapY) ScreenToMap(float screenX, float screenY, float offsetX = 0, float offsetY = 0)
    {
        // Adjust for offset
        screenX += offsetX;
        screenY += offsetY;

        // Inverse isometric projection
        float fx = screenX / TileWidth + screenY / TileHeight;
        float fy = screenY / TileHeight - screenX / TileWidth;

        return ((int)MathF.Floor(fx), (int)MathF.Floor(fy));
    }

    /// <summary>
    /// Convert screen coordinates to map position with zoom.
    /// </summary>
    public static (int mapX, int mapY) ScreenToMap(float screenX, float screenY, float offsetX, float offsetY, float zoom)
    {
        // Remove zoom from screen coordinates first
        screenX /= zoom;
        screenY /= zoom;

        return ScreenToMap(screenX, screenY, offsetX, offsetY);
    }

    /// <summary>
    /// Get the rendering order for tiles (back to front, left to right).
    /// This ensures correct overlap for isometric rendering.
    /// Tiles are rendered in diagonal stripes from top-left to bottom-right.
    /// </summary>
    /// <param name="startX">Starting X coordinate</param>
    /// <param name="startY">Starting Y coordinate</param>
    /// <param name="width">Number of tiles in X direction</param>
    /// <param name="height">Number of tiles in Y direction</param>
    /// <returns>Enumerable of (x, y) in render order</returns>
    public static IEnumerable<(int x, int y)> GetRenderOrder(int startX, int startY, int width, int height)
    {
        // Render in diagonal stripes for correct isometric overlap
        // Sum of coordinates increases as we go "deeper" into the scene
        for (int sum = 0; sum <= width + height - 2; sum++)
        {
            for (int x = Math.Max(0, sum - height + 1); x <= Math.Min(sum, width - 1); x++)
            {
                int y = sum - x;
                yield return (startX + x, startY + y);
            }
        }
    }

    /// <summary>
    /// Calculate the visible tile range for a viewport.
    /// Returns the min/max tile coordinates that are visible.
    /// </summary>
    /// <param name="viewportWidth">Viewport width in pixels</param>
    /// <param name="viewportHeight">Viewport height in pixels</param>
    /// <param name="scrollX">Horizontal scroll offset</param>
    /// <param name="scrollY">Vertical scroll offset</param>
    /// <param name="zoom">Zoom level</param>
    /// <param name="mapWidth">Total map width in tiles</param>
    /// <param name="mapHeight">Total map height in tiles</param>
    /// <returns>Tuple of (minX, minY, maxX, maxY)</returns>
    public static (int minX, int minY, int maxX, int maxY) GetVisibleRange(
        float viewportWidth, float viewportHeight,
        float scrollX, float scrollY,
        float zoom,
        int mapWidth, int mapHeight)
    {
        // Convert viewport corners to map coordinates
        var (tlX, tlY) = ScreenToMap(0, 0, scrollX, scrollY, zoom);
        var (trX, trY) = ScreenToMap(viewportWidth, 0, scrollX, scrollY, zoom);
        var (blX, blY) = ScreenToMap(0, viewportHeight, scrollX, scrollY, zoom);
        var (brX, brY) = ScreenToMap(viewportWidth, viewportHeight, scrollX, scrollY, zoom);

        // Add margin for sprites that extend beyond tile bounds
        int margin = 5;

        int minX = Math.Max(0, Min(tlX, trX, blX, brX) - margin);
        int minY = Math.Max(0, Min(tlY, trY, blY, brY) - margin);
        int maxX = Math.Min(mapWidth - 1, Max(tlX, trX, blX, brX) + margin);
        int maxY = Math.Min(mapHeight - 1, Max(tlY, trY, blY, brY) + margin);

        return (minX, minY, maxX, maxY);
    }

    /// <summary>
    /// Calculate the center scroll position to focus on a specific tile.
    /// </summary>
    public static (float scrollX, float scrollY) GetScrollToCenterTile(
        int mapX, int mapY,
        float viewportWidth, float viewportHeight,
        float zoom)
    {
        var (screenX, screenY) = MapToScreen(mapX, mapY);

        // Calculate scroll to center this tile in the viewport
        float scrollX = screenX - (viewportWidth / zoom) / 2;
        float scrollY = screenY - (viewportHeight / zoom) / 2;

        return (scrollX, scrollY);
    }

    /// <summary>
    /// Get the tile diamond polygon points for drawing tile outlines.
    /// </summary>
    /// <param name="screenX">Center screen X</param>
    /// <param name="screenY">Center screen Y</param>
    /// <param name="zoom">Zoom level</param>
    /// <returns>Array of 4 points forming the diamond</returns>
    public static (float x, float y)[] GetTileDiamond(float screenX, float screenY, float zoom = 1.0f)
    {
        float hw = HalfTileWidth * zoom;
        float hh = HalfTileHeight * zoom;

        return
        [
            (screenX, screenY - hh),      // Top
            (screenX + hw, screenY),       // Right
            (screenX, screenY + hh),       // Bottom
            (screenX - hw, screenY)        // Left
        ];
    }

    /// <summary>
    /// Check if a screen point is inside a tile diamond.
    /// </summary>
    public static bool IsPointInTile(float pointX, float pointY, float tileScreenX, float tileScreenY, float zoom = 1.0f)
    {
        // Transform point relative to tile center
        float dx = Math.Abs(pointX - tileScreenX) / (HalfTileWidth * zoom);
        float dy = Math.Abs(pointY - tileScreenY) / (HalfTileHeight * zoom);

        // Point is inside if dx + dy <= 1 (diamond shape)
        return dx + dy <= 1.0f;
    }

    private static int Min(params int[] values) => values.Min();
    private static int Max(params int[] values) => values.Max();
}
