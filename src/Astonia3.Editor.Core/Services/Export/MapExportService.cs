using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Rendering;
using Astonia3.Editor.Core.Services.Sprites;
using SkiaSharp;

namespace Astonia3.Editor.Core.Services.Export;

/// <summary>
/// Export options for map image export.
/// </summary>
public class MapExportOptions
{
    /// <summary>Scale factor (1.0 = 100%, 2.0 = 200%, etc.)</summary>
    public float Scale { get; set; } = 1.0f;

    /// <summary>Include grid overlay</summary>
    public bool ShowGrid { get; set; } = false;

    /// <summary>Include flag overlay</summary>
    public bool ShowFlags { get; set; } = false;

    /// <summary>Include collision overlay</summary>
    public bool ShowCollision { get; set; } = false;

    /// <summary>Background color (transparent by default)</summary>
    public SKColor BackgroundColor { get; set; } = SKColors.Transparent;

    /// <summary>Image format</summary>
    public SKEncodedImageFormat Format { get; set; } = SKEncodedImageFormat.Png;

    /// <summary>Quality (1-100, for JPEG)</summary>
    public int Quality { get; set; } = 95;

    /// <summary>Export only a specific region (null = entire map)</summary>
    public (int x1, int y1, int x2, int y2)? Region { get; set; }
}

/// <summary>
/// Service for exporting maps to image files.
/// </summary>
public class MapExportService
{
    private readonly IPakFileService _spriteService;

    // Isometric tile dimensions
    private const int TileWidth = 40;
    private const int TileHeight = 20;

    public MapExportService(IPakFileService spriteService)
    {
        _spriteService = spriteService;
    }

    /// <summary>
    /// Export a map document to an image file.
    /// </summary>
    public async Task<bool> ExportToFileAsync(MapDocument document, string filePath, MapExportOptions? options = null)
    {
        options ??= new MapExportOptions();

        using var bitmap = RenderMap(document, options);
        if (bitmap == null) return false;

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(options.Format, options.Quality);

        await using var stream = File.Create(filePath);
        data.SaveTo(stream);

        return true;
    }

    /// <summary>
    /// Export a map document to a byte array.
    /// </summary>
    public byte[]? ExportToBytes(MapDocument document, MapExportOptions? options = null)
    {
        options ??= new MapExportOptions();

        using var bitmap = RenderMap(document, options);
        if (bitmap == null) return null;

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(options.Format, options.Quality);

        return data.ToArray();
    }

    /// <summary>
    /// Render the map to a bitmap.
    /// </summary>
    public SKBitmap? RenderMap(MapDocument document, MapExportOptions? options = null)
    {
        options ??= new MapExportOptions();

        // Determine region to export
        int startX = 0, startY = 0;
        int endX = document.Width - 1;
        int endY = document.Height - 1;

        if (options.Region.HasValue)
        {
            var region = options.Region.Value;
            startX = Math.Max(0, region.x1);
            startY = Math.Max(0, region.y1);
            endX = Math.Min(document.Width - 1, region.x2);
            endY = Math.Min(document.Height - 1, region.y2);
        }

        int regionWidth = endX - startX + 1;
        int regionHeight = endY - startY + 1;

        // Calculate isometric dimensions
        // In isometric view, width and height are calculated based on diamond shape
        int isoWidth = (regionWidth + regionHeight) * TileWidth / 2;
        int isoHeight = (regionWidth + regionHeight) * TileHeight / 2;

        // Add padding for sprites that extend beyond tile bounds
        int padding = 200;
        int bitmapWidth = (int)((isoWidth + padding * 2) * options.Scale);
        int bitmapHeight = (int)((isoHeight + padding * 2) * options.Scale);

        var bitmap = new SKBitmap(bitmapWidth, bitmapHeight);
        using var canvas = new SKCanvas(bitmap);

        canvas.Clear(options.BackgroundColor);
        canvas.Scale(options.Scale);

        // Calculate offset to position the map
        float offsetX = padding + (regionHeight - 1) * TileWidth / 2f;
        float offsetY = padding;

        // Render tiles in correct isometric order (back to front)
        for (int y = startY; y <= endY; y++)
        {
            for (int x = startX; x <= endX; x++)
            {
                var field = document.GetField(x, y);
                if (field == null) continue;

                // Convert to local coordinates
                int localX = x - startX;
                int localY = y - startY;

                // Calculate isometric screen position
                float screenX = offsetX + (localX - localY) * TileWidth / 2f;
                float screenY = offsetY + (localX + localY) * TileHeight / 2f;

                // Render ground layers
                if (field.GroundSprite1 > 0)
                    RenderSprite(canvas, field.GroundSprite1, screenX, screenY);
                if (field.GroundSprite2 > 0)
                    RenderSprite(canvas, field.GroundSprite2, screenX, screenY);

                // Render foreground layers
                if (field.ForegroundSprite1 > 0)
                    RenderSprite(canvas, field.ForegroundSprite1, screenX, screenY);
                if (field.ForegroundSprite2 > 0)
                    RenderSprite(canvas, field.ForegroundSprite2, screenX, screenY);

                // Render grid if requested
                if (options.ShowGrid)
                {
                    RenderTileOutline(canvas, screenX, screenY);
                }

                // Render collision overlay if requested
                if (options.ShowCollision)
                {
                    if (field.Flags.HasFlag(MapFlags.MoveBlock))
                    {
                        RenderCollisionOverlay(canvas, screenX, screenY, true);
                    }
                }

                // Render flag overlay if requested
                if (options.ShowFlags && field.Flags != MapFlags.None)
                {
                    RenderFlagOverlay(canvas, field, screenX, screenY);
                }
            }
        }

        return bitmap;
    }

    private void RenderSprite(SKCanvas canvas, int spriteId, float screenX, float screenY)
    {
        var sprite = _spriteService.GetSprite(spriteId);
        if (sprite?.Bitmap == null) return;

        float drawX = screenX - sprite.OffsetX;
        float drawY = screenY - sprite.OffsetY;

        canvas.DrawBitmap(sprite.Bitmap, drawX, drawY);
    }

    private void RenderTileOutline(SKCanvas canvas, float screenX, float screenY)
    {
        using var paint = new SKPaint
        {
            Color = new SKColor(100, 100, 100, 150),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1,
            IsAntialias = true
        };

        using var path = new SKPath();
        path.MoveTo(screenX, screenY);
        path.LineTo(screenX + TileWidth / 2f, screenY + TileHeight / 2f);
        path.LineTo(screenX, screenY + TileHeight);
        path.LineTo(screenX - TileWidth / 2f, screenY + TileHeight / 2f);
        path.Close();

        canvas.DrawPath(path, paint);
    }

    private void RenderCollisionOverlay(SKCanvas canvas, float screenX, float screenY, bool blocked)
    {
        using var paint = new SKPaint
        {
            Color = blocked ? new SKColor(255, 0, 0, 120) : new SKColor(0, 255, 0, 60),
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };

        using var path = new SKPath();
        path.MoveTo(screenX, screenY);
        path.LineTo(screenX + TileWidth / 2f, screenY + TileHeight / 2f);
        path.LineTo(screenX, screenY + TileHeight);
        path.LineTo(screenX - TileWidth / 2f, screenY + TileHeight / 2f);
        path.Close();

        canvas.DrawPath(path, paint);
    }

    private void RenderFlagOverlay(SKCanvas canvas, MapField field, float screenX, float screenY)
    {
        // Use first active flag color
        var flagColors = new Dictionary<MapFlags, SKColor>
        {
            { MapFlags.MoveBlock, new SKColor(255, 0, 0, 100) },
            { MapFlags.SightBlock, new SKColor(255, 128, 0, 100) },
            { MapFlags.Peace, new SKColor(0, 255, 0, 100) },
            { MapFlags.Arena, new SKColor(255, 0, 255, 100) },
            { MapFlags.SlowDeath, new SKColor(128, 0, 0, 100) },
            { MapFlags.Indoors, new SKColor(0, 128, 255, 100) }
        };

        foreach (var (flag, color) in flagColors)
        {
            if (field.Flags.HasFlag(flag))
            {
                using var paint = new SKPaint
                {
                    Color = color,
                    Style = SKPaintStyle.Fill,
                    IsAntialias = true
                };

                using var path = new SKPath();
                path.MoveTo(screenX, screenY);
                path.LineTo(screenX + TileWidth / 2f, screenY + TileHeight / 2f);
                path.LineTo(screenX, screenY + TileHeight);
                path.LineTo(screenX - TileWidth / 2f, screenY + TileHeight / 2f);
                path.Close();

                canvas.DrawPath(path, paint);
                break;
            }
        }
    }

    /// <summary>
    /// Calculate the estimated image size for the given options.
    /// </summary>
    public (int width, int height) CalculateImageSize(MapDocument document, MapExportOptions? options = null)
    {
        options ??= new MapExportOptions();

        int regionWidth = document.Width;
        int regionHeight = document.Height;

        if (options.Region.HasValue)
        {
            var region = options.Region.Value;
            regionWidth = Math.Min(document.Width, region.x2) - Math.Max(0, region.x1) + 1;
            regionHeight = Math.Min(document.Height, region.y2) - Math.Max(0, region.y1) + 1;
        }

        int isoWidth = (regionWidth + regionHeight) * TileWidth / 2;
        int isoHeight = (regionWidth + regionHeight) * TileHeight / 2;
        int padding = 200;

        return (
            (int)((isoWidth + padding * 2) * options.Scale),
            (int)((isoHeight + padding * 2) * options.Scale)
        );
    }
}
