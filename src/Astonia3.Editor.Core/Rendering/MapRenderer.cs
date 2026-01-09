using SkiaSharp;
using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Models.Sprites;
using Astonia3.Editor.Core.Services.Sprites;

namespace Astonia3.Editor.Core.Rendering;

/// <summary>
/// Renders the isometric map using SkiaSharp.
/// </summary>
public class MapRenderer
{
    private readonly IPakFileService _spriteService;

    // Layer visibility
    public bool ShowGroundLayer1 { get; set; } = true;
    public bool ShowGroundLayer2 { get; set; } = true;
    public bool ShowForegroundLayer1 { get; set; } = true;
    public bool ShowForegroundLayer2 { get; set; } = true;
    public bool ShowItems { get; set; } = true;
    public bool ShowCharacters { get; set; } = true;
    public bool ShowGrid { get; set; } = false;
    public bool ShowFlagOverlay { get; set; } = false;
    public bool ShowCollisionOverlay { get; set; } = false;

    // Grid and overlay colors
    private readonly SKPaint _gridPaint = new()
    {
        Color = new SKColor(100, 100, 100, 80),
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 1,
        IsAntialias = true
    };

    private readonly SKPaint _selectionPaint = new()
    {
        Color = new SKColor(0, 122, 204, 150),
        Style = SKPaintStyle.Fill,
        IsAntialias = true
    };

    private readonly SKPaint _hoverPaint = new()
    {
        Color = new SKColor(255, 255, 255, 50),
        Style = SKPaintStyle.Fill,
        IsAntialias = true
    };

    private readonly SKPaint _flagOverlayPaint = new()
    {
        Style = SKPaintStyle.Fill,
        IsAntialias = true
    };

    private readonly SKPaint _collisionBlockedPaint = new()
    {
        Color = new SKColor(255, 0, 0, 120), // Red for blocked
        Style = SKPaintStyle.Fill,
        IsAntialias = true
    };

    private readonly SKPaint _collisionWalkablePaint = new()
    {
        Color = new SKColor(0, 255, 0, 60), // Green for walkable
        Style = SKPaintStyle.Fill,
        IsAntialias = true
    };

    private readonly SKPaint _textPaint = new()
    {
        Color = SKColors.White,
        TextSize = 10,
        IsAntialias = true
    };

    // Flag colors for overlay
    private static readonly Dictionary<MapFlags, SKColor> FlagColors = new()
    {
        { MapFlags.MoveBlock, new SKColor(255, 0, 0, 100) },      // Red
        { MapFlags.SightBlock, new SKColor(255, 165, 0, 100) },   // Orange
        { MapFlags.Indoors, new SKColor(128, 0, 128, 100) },      // Purple
        { MapFlags.Peace, new SKColor(0, 255, 0, 100) },          // Green
        { MapFlags.Arena, new SKColor(255, 0, 255, 100) },        // Magenta
        { MapFlags.SlowDeath, new SKColor(139, 69, 19, 100) },    // Brown
        { MapFlags.Underwater, new SKColor(0, 0, 255, 100) },     // Blue
    };

    public MapRenderer(IPakFileService spriteService)
    {
        _spriteService = spriteService;
    }

    // Performance constant - limits tiles rendered when zoomed out very far
    // Increased for better fullscreen display at 100% zoom
    private const int MaxTilesPerFrame = 20000;

    /// <summary>
    /// Render the map to a SkiaSharp canvas.
    /// </summary>
    public void Render(
        SKCanvas canvas,
        MapDocument document,
        RenderOptions options)
    {
        canvas.Clear(new SKColor(0x1A, 0x1A, 0x1A)); // Dark background

        if (document == null)
            return;

        // Account for center offset in visible range calculation
        float centerX = options.ViewportWidth / 2;
        float centerY = options.ViewportHeight / 4;

        // Calculate visible tile range - adjust for center offset
        var (minX, minY, maxX, maxY) = IsometricHelper.GetVisibleRange(
            options.ViewportWidth,
            options.ViewportHeight,
            options.ScrollX - centerX / options.Zoom,
            options.ScrollY - centerY / options.Zoom,
            options.Zoom,
            document.Width,
            document.Height
        );

        // Calculate visible tile count
        int visibleWidth = maxX - minX + 1;
        int visibleHeight = maxY - minY + 1;
        int totalVisibleTiles = visibleWidth * visibleHeight;

        // Calculate step to skip tiles if too many are visible (for performance only)
        int step = 1;
        if (totalVisibleTiles > MaxTilesPerFrame)
        {
            step = Math.Max(2, (int)Math.Ceiling(Math.Sqrt((double)totalVisibleTiles / MaxTilesPerFrame)));
        }

        // Render tiles in isometric order
        int tilesRendered = 0;
        for (int sum = 0; sum <= visibleWidth + visibleHeight - 2; sum++)
        {
            for (int xi = Math.Max(0, sum - visibleHeight + 1); xi <= Math.Min(sum, visibleWidth - 1); xi++)
            {
                int yi = sum - xi;
                int x = minX + xi;
                int y = minY + yi;

                if (x < 0 || y < 0 || x >= document.Width || y >= document.Height)
                    continue;

                // Skip tiles based on step when too zoomed out
                if (step > 1 && (xi % step != 0 || yi % step != 0))
                {
                    // Always render hovered tile
                    if (!(x == options.HoveredTileX && y == options.HoveredTileY))
                        continue;
                }

                var field = document.GetField(x, y);
                if (field == null)
                    continue;

                // Calculate screen position
                var (screenX, screenY) = IsometricHelper.MapToScreen(x, y, options.ScrollX, options.ScrollY, options.Zoom);
                screenX += centerX;
                screenY += centerY;

                // Always render full detail - all 4 layers, skip missing sprites silently
                RenderFieldFast(canvas, field, screenX, screenY, options.Zoom);

                // Render grid overlay
                if (ShowGrid)
                {
                    RenderTileOutline(canvas, screenX, screenY, options.Zoom, _gridPaint);
                }

                // Render flag overlay
                if (ShowFlagOverlay && field.Flags != MapFlags.None)
                {
                    RenderFlagOverlay(canvas, field, screenX, screenY, options.Zoom);
                }

                // Render collision overlay
                if (ShowCollisionOverlay)
                {
                    RenderCollisionOverlay(canvas, field, screenX, screenY, options.Zoom);
                }

                // Render hover highlight
                if (x == options.HoveredTileX && y == options.HoveredTileY)
                {
                    RenderTileFill(canvas, screenX, screenY, options.Zoom, _hoverPaint);
                }

                // Render selection highlight
                if (field.ExtendedFlags.HasFlag(EditorFlags.Selected))
                {
                    RenderTileFill(canvas, screenX, screenY, options.Zoom, _selectionPaint);
                }

                tilesRendered++;
                if (tilesRendered >= MaxTilesPerFrame)
                    break;
            }
            if (tilesRendered >= MaxTilesPerFrame)
                break;
        }

        // Draw coordinate at cursor position
        if (options.HoveredTileX >= 0 && options.HoveredTileY >= 0)
        {
            var (hx, hy) = IsometricHelper.MapToScreen(
                options.HoveredTileX, options.HoveredTileY,
                options.ScrollX, options.ScrollY, options.Zoom);
            hx += centerX;
            hy += centerY;

            string coordText = $"({options.HoveredTileX}, {options.HoveredTileY})";
            canvas.DrawText(coordText, hx - 20, hy - 15, _textPaint);
        }
    }

    /// <summary>
    /// Fast full-detail rendering - all 4 layers, skips missing sprites silently (no placeholders)
    /// Matches original Astonia client layer offsets from game.c:
    /// - gsprite (ground 1): scry - 10
    /// - gsprite2 (ground 2): scry (no offset)
    /// - fsprite (foreground 1): scry - 9
    /// - fsprite2 (foreground 2): scry + 1
    /// </summary>
    private void RenderFieldFast(SKCanvas canvas, MapField field, float screenX, float screenY, float zoom)
    {
        // Layer 0: Ground sprite 1 - offset -10 in Y (rendered 10 pixels UP)
        if (ShowGroundLayer1 && field.GroundSprite1 > 0)
        {
            RenderSpriteFast(canvas, field.GroundSprite1, screenX, screenY - 10 * zoom, zoom);
        }

        // Layer 1: Ground sprite 2 - no offset
        if (ShowGroundLayer2 && field.GroundSprite2 > 0)
        {
            RenderSpriteFast(canvas, field.GroundSprite2, screenX, screenY, zoom);
        }

        // Layer 2: Foreground sprite 1 - offset -9 in Y (rendered 9 pixels UP)
        if (ShowForegroundLayer1 && field.ForegroundSprite1 > 0)
        {
            RenderSpriteFast(canvas, field.ForegroundSprite1, screenX, screenY - 9 * zoom, zoom);
        }

        // Layer 3: Foreground sprite 2 - offset +1 in Y (rendered 1 pixel DOWN)
        if (ShowForegroundLayer2 && field.ForegroundSprite2 > 0)
        {
            RenderSpriteFast(canvas, field.ForegroundSprite2, screenX, screenY + 1 * zoom, zoom);
        }

        // Render item indicator
        if (ShowItems && !string.IsNullOrEmpty(field.ItemUniqueId))
        {
            RenderEntityIndicator(canvas, screenX, screenY, zoom, SKColors.Yellow, "I");
        }

        // Render character indicator
        if (ShowCharacters && !string.IsNullOrEmpty(field.CharacterUniqueId))
        {
            RenderEntityIndicator(canvas, screenX, screenY, zoom, SKColors.Cyan, "C");
        }
    }

    /// <summary>
    /// Fast sprite rendering - skips missing sprites silently (no placeholder diamonds)
    /// </summary>
    private void RenderSpriteFast(SKCanvas canvas, int spriteId, float screenX, float screenY, float zoom)
    {
        var sprite = _spriteService.GetSprite(spriteId);
        if (sprite?.Bitmap == null)
            return; // Skip missing sprites silently - no red diamonds

        float renderX = screenX - sprite.OffsetX * zoom;
        float renderY = screenY - sprite.OffsetY * zoom;
        float width = sprite.Width * zoom;
        float height = sprite.Height * zoom;

        var destRect = new SKRect(renderX, renderY, renderX + width, renderY + height);
        canvas.DrawBitmap(sprite.Bitmap, destRect);
    }

    private void RenderField(SKCanvas canvas, MapField field, float screenX, float screenY, float zoom)
    {
        // Layer 0: Ground sprite 1
        if (ShowGroundLayer1 && field.GroundSprite1 > 0)
        {
            RenderSprite(canvas, field.GroundSprite1, screenX, screenY, zoom);
        }

        // Layer 1: Ground sprite 2
        if (ShowGroundLayer2 && field.GroundSprite2 > 0)
        {
            RenderSprite(canvas, field.GroundSprite2, screenX, screenY, zoom);
        }

        // Layer 2: Foreground sprite 1
        if (ShowForegroundLayer1 && field.ForegroundSprite1 > 0)
        {
            RenderSprite(canvas, field.ForegroundSprite1, screenX, screenY, zoom);
        }

        // Layer 3: Foreground sprite 2
        if (ShowForegroundLayer2 && field.ForegroundSprite2 > 0)
        {
            RenderSprite(canvas, field.ForegroundSprite2, screenX, screenY, zoom);
        }

        // Render item indicator (if no sprite loaded, show placeholder)
        if (ShowItems && !string.IsNullOrEmpty(field.ItemUniqueId))
        {
            RenderEntityIndicator(canvas, screenX, screenY, zoom, SKColors.Yellow, "I");
        }

        // Render character indicator
        if (ShowCharacters && !string.IsNullOrEmpty(field.CharacterUniqueId))
        {
            RenderEntityIndicator(canvas, screenX, screenY, zoom, SKColors.Cyan, "C");
        }
    }

    private (int found, int missing) RenderFieldWithTracking(SKCanvas canvas, MapField field, float screenX, float screenY, float zoom)
    {
        int found = 0;
        int missing = 0;

        // Layer 0: Ground sprite 1
        if (ShowGroundLayer1 && field.GroundSprite1 > 0)
        {
            if (RenderSpriteWithTracking(canvas, field.GroundSprite1, screenX, screenY, zoom))
                found++;
            else
                missing++;
        }

        // Layer 1: Ground sprite 2
        if (ShowGroundLayer2 && field.GroundSprite2 > 0)
        {
            if (RenderSpriteWithTracking(canvas, field.GroundSprite2, screenX, screenY, zoom))
                found++;
            else
                missing++;
        }

        // Layer 2: Foreground sprite 1
        if (ShowForegroundLayer1 && field.ForegroundSprite1 > 0)
        {
            if (RenderSpriteWithTracking(canvas, field.ForegroundSprite1, screenX, screenY, zoom))
                found++;
            else
                missing++;
        }

        // Layer 3: Foreground sprite 2
        if (ShowForegroundLayer2 && field.ForegroundSprite2 > 0)
        {
            if (RenderSpriteWithTracking(canvas, field.ForegroundSprite2, screenX, screenY, zoom))
                found++;
            else
                missing++;
        }

        // Render item indicator
        if (ShowItems && !string.IsNullOrEmpty(field.ItemUniqueId))
        {
            RenderEntityIndicator(canvas, screenX, screenY, zoom, SKColors.Yellow, "I");
        }

        // Render character indicator
        if (ShowCharacters && !string.IsNullOrEmpty(field.CharacterUniqueId))
        {
            RenderEntityIndicator(canvas, screenX, screenY, zoom, SKColors.Cyan, "C");
        }

        return (found, missing);
    }

    private bool RenderSpriteWithTracking(SKCanvas canvas, int spriteId, float screenX, float screenY, float zoom)
    {
        var sprite = _spriteService.GetSprite(spriteId);
        if (sprite?.Bitmap == null)
        {
            RenderMissingSprite(canvas, screenX, screenY, zoom, spriteId);
            return false;
        }

        // Calculate render position (apply sprite offset)
        float renderX = screenX - sprite.OffsetX * zoom;
        float renderY = screenY - sprite.OffsetY * zoom;
        float width = sprite.Width * zoom;
        float height = sprite.Height * zoom;

        var destRect = new SKRect(renderX, renderY, renderX + width, renderY + height);
        canvas.DrawBitmap(sprite.Bitmap, destRect);
        return true;
    }

    private void RenderSprite(SKCanvas canvas, int spriteId, float screenX, float screenY, float zoom)
    {
        var sprite = _spriteService.GetSprite(spriteId);
        if (sprite?.Bitmap == null)
        {
            // Draw placeholder for missing sprite
            RenderMissingSprite(canvas, screenX, screenY, zoom, spriteId);
            return;
        }

        // Calculate render position (apply sprite offset)
        float renderX = screenX - sprite.OffsetX * zoom;
        float renderY = screenY - sprite.OffsetY * zoom;
        float width = sprite.Width * zoom;
        float height = sprite.Height * zoom;

        var destRect = new SKRect(renderX, renderY, renderX + width, renderY + height);
        canvas.DrawBitmap(sprite.Bitmap, destRect);
    }

    private void RenderMissingSprite(SKCanvas canvas, float screenX, float screenY, float zoom, int spriteId)
    {
        // Draw a small colored diamond to indicate a sprite should be here
        float size = 8 * zoom;
        using var paint = new SKPaint
        {
            Color = new SKColor(255, 100, 100, 150),
            Style = SKPaintStyle.Fill
        };

        using var path = new SKPath();
        path.MoveTo(screenX, screenY - size);
        path.LineTo(screenX + size, screenY);
        path.LineTo(screenX, screenY + size);
        path.LineTo(screenX - size, screenY);
        path.Close();

        canvas.DrawPath(path, paint);

        // Draw sprite ID text for debugging
        if (zoom >= 0.5f)
        {
            using var textPaint = new SKPaint
            {
                Color = SKColors.White,
                TextSize = 8 * zoom,
                IsAntialias = true
            };
            canvas.DrawText(spriteId.ToString(), screenX - 10 * zoom, screenY + 3 * zoom, textPaint);
        }
    }

    private void RenderEntityIndicator(SKCanvas canvas, float screenX, float screenY, float zoom, SKColor color, string label)
    {
        float size = 6 * zoom;

        using var paint = new SKPaint
        {
            Color = color,
            Style = SKPaintStyle.Fill
        };

        canvas.DrawCircle(screenX, screenY - 5 * zoom, size, paint);

        using var textPaint = new SKPaint
        {
            Color = SKColors.Black,
            TextSize = 8 * zoom,
            IsAntialias = true,
            TextAlign = SKTextAlign.Center
        };
        canvas.DrawText(label, screenX, screenY - 2 * zoom, textPaint);
    }

    private void RenderTileOutline(SKCanvas canvas, float screenX, float screenY, float zoom, SKPaint paint)
    {
        var points = IsometricHelper.GetTileDiamond(screenX, screenY, zoom);

        using var path = new SKPath();
        path.MoveTo(points[0].x, points[0].y);
        path.LineTo(points[1].x, points[1].y);
        path.LineTo(points[2].x, points[2].y);
        path.LineTo(points[3].x, points[3].y);
        path.Close();

        canvas.DrawPath(path, paint);
    }

    private void RenderTileFill(SKCanvas canvas, float screenX, float screenY, float zoom, SKPaint paint)
    {
        var points = IsometricHelper.GetTileDiamond(screenX, screenY, zoom);

        using var path = new SKPath();
        path.MoveTo(points[0].x, points[0].y);
        path.LineTo(points[1].x, points[1].y);
        path.LineTo(points[2].x, points[2].y);
        path.LineTo(points[3].x, points[3].y);
        path.Close();

        canvas.DrawPath(path, paint);
    }

    private void RenderFlagOverlay(SKCanvas canvas, MapField field, float screenX, float screenY, float zoom)
    {
        // Find the highest priority flag to display
        foreach (var (flag, color) in FlagColors)
        {
            if (field.Flags.HasFlag(flag))
            {
                _flagOverlayPaint.Color = color;
                RenderTileFill(canvas, screenX, screenY, zoom, _flagOverlayPaint);

                // Draw flag letter
                string letter = MapFlagsHelper.AllFlags.FirstOrDefault(f => f.Mask == flag)?.Letter ?? "?";
                using var textPaint = new SKPaint
                {
                    Color = SKColors.White,
                    TextSize = 10 * zoom,
                    IsAntialias = true,
                    TextAlign = SKTextAlign.Center
                };
                canvas.DrawText(letter, screenX, screenY + 4 * zoom, textPaint);
                break;
            }
        }
    }

    private void RenderCollisionOverlay(SKCanvas canvas, MapField field, float screenX, float screenY, float zoom)
    {
        bool isBlocked = field.Flags.HasFlag(MapFlags.MoveBlock);

        if (isBlocked)
        {
            RenderTileFill(canvas, screenX, screenY, zoom, _collisionBlockedPaint);

            // Draw "X" for blocked tiles
            using var xPaint = new SKPaint
            {
                Color = SKColors.White,
                TextSize = 12 * zoom,
                IsAntialias = true,
                TextAlign = SKTextAlign.Center,
                FakeBoldText = true
            };
            canvas.DrawText("X", screenX, screenY + 5 * zoom, xPaint);
        }
        else
        {
            // Only show walkable overlay if tile has any content
            if (field.GroundSprite1 > 0 || field.GroundSprite2 > 0)
            {
                RenderTileFill(canvas, screenX, screenY, zoom, _collisionWalkablePaint);
            }
        }
    }

    public void Dispose()
    {
        _gridPaint.Dispose();
        _selectionPaint.Dispose();
        _hoverPaint.Dispose();
        _flagOverlayPaint.Dispose();
        _collisionBlockedPaint.Dispose();
        _collisionWalkablePaint.Dispose();
        _textPaint.Dispose();
    }
}

/// <summary>
/// Options for map rendering
/// </summary>
public class RenderOptions
{
    public float ViewportWidth { get; set; }
    public float ViewportHeight { get; set; }
    public float ScrollX { get; set; }
    public float ScrollY { get; set; }
    public float Zoom { get; set; } = 1.0f;

    public int HoveredTileX { get; set; } = -1;
    public int HoveredTileY { get; set; } = -1;

    public int SelectedTileX { get; set; } = -1;
    public int SelectedTileY { get; set; } = -1;
}
