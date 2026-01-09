using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Models.AutoTile;
using Astonia3.Editor.Core.Commands;
using Astonia3.Editor.Core.Services.AutoTile;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Auto-tile tool that automatically selects the correct sprite based on neighbors.
/// Paints terrain that connects seamlessly with adjacent tiles.
/// </summary>
public class AutoTileTool : ToolBase
{
    public override string Name => "Auto-Tile";
    public override string Description => "Paint with automatic tile connections (T)";
    public override char Shortcut => 'T';

    private readonly AutoTileService _autoTileService;
    private BatchTileCommand? _currentStroke;

    public AutoTileTool(AutoTileService autoTileService)
    {
        _autoTileService = autoTileService;
    }

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (context.Document == null) return;

        var tileSet = _autoTileService.SelectedTileSet;
        if (tileSet == null)
        {
            context.UpdateStatus?.Invoke("No auto-tile set selected");
            return;
        }

        if (button == MouseButton.Left)
        {
            // Start a new auto-tile stroke
            _currentStroke = new BatchTileCommand(context.Document, $"Auto-tile: {tileSet.Name}");
            PaintAutoTile(context, tileX, tileY, tileSet);
        }
        else if (button == MouseButton.Right)
        {
            // Erase auto-tile (set to 0 and update neighbors)
            _currentStroke = new BatchTileCommand(context.Document, $"Erase auto-tile: {tileSet.Name}");
            EraseAutoTile(context, tileX, tileY, tileSet);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (IsDrawing && context.Document != null && _currentStroke != null)
        {
            var tileSet = _autoTileService.SelectedTileSet;
            if (tileSet == null) return;

            // Interpolate between last position and current for smooth strokes
            var points = GetLinePoints(LastTileX, LastTileY, tileX, tileY);
            foreach (var (x, y) in points)
            {
                if (context.Document.IsInBounds(x, y))
                {
                    PaintAutoTile(context, x, y, tileSet);
                }
            }
        }

        base.OnMouseMove(context, tileX, tileY);
    }

    public override void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if ((button == MouseButton.Left || button == MouseButton.Right) && _currentStroke != null)
        {
            // Commit the stroke to the undo stack
            if (_currentStroke.ChangeCount > 0)
            {
                context.CommandManager.Execute(_currentStroke);
                context.UpdateStatus?.Invoke($"Auto-tiled {_currentStroke.ChangeCount} tiles");
            }
            _currentStroke = null;
        }

        base.OnMouseUp(context, tileX, tileY, button);
    }

    private void PaintAutoTile(ToolContext context, int x, int y, AutoTileSet tileSet)
    {
        if (context.Document == null || _currentStroke == null) return;

        var field = context.Document.GetField(x, y);
        if (field == null) return;

        // First, paint this tile with a placeholder (any tile from the set)
        var newField = (MapField)field.Clone();
        SetLayerSprite(newField, tileSet.Layer, tileSet.InteriorSprite);
        _currentStroke.AddChange(x, y, newField);
        field.CopyFrom(newField);

        // Now calculate the correct sprite based on neighbors
        int correctSprite = _autoTileService.GetSpriteForPosition(context.Document, x, y, tileSet);
        newField = (MapField)field.Clone();
        SetLayerSprite(newField, tileSet.Layer, correctSprite);
        _currentStroke.AddChange(x, y, newField);
        field.CopyFrom(newField);

        // Update all neighboring tiles
        UpdateNeighborTiles(context, x, y, tileSet);

        context.RequestRedraw?.Invoke();
    }

    private void EraseAutoTile(ToolContext context, int x, int y, AutoTileSet tileSet)
    {
        if (context.Document == null || _currentStroke == null) return;

        var field = context.Document.GetField(x, y);
        if (field == null) return;

        // Check if this tile has any of the auto-tile sprites
        int currentSprite = GetLayerSprite(field, tileSet.Layer);
        if (!tileSet.Sprites.Contains(currentSprite) && currentSprite != tileSet.InteriorSprite)
        {
            return; // Not an auto-tile, skip
        }

        // Erase by setting to 0
        var newField = (MapField)field.Clone();
        SetLayerSprite(newField, tileSet.Layer, 0);
        _currentStroke.AddChange(x, y, newField);
        field.CopyFrom(newField);

        // Update all neighboring tiles
        UpdateNeighborTiles(context, x, y, tileSet);

        context.RequestRedraw?.Invoke();
    }

    private void UpdateNeighborTiles(ToolContext context, int x, int y, AutoTileSet tileSet)
    {
        if (context.Document == null || _currentStroke == null) return;

        // Check all 4 cardinal neighbors
        var neighbors = new[] { (x, y - 1), (x + 1, y), (x, y + 1), (x - 1, y) };

        foreach (var (nx, ny) in neighbors)
        {
            if (!context.Document.IsInBounds(nx, ny)) continue;

            var neighborField = context.Document.GetField(nx, ny);
            if (neighborField == null) continue;

            int currentSprite = GetLayerSprite(neighborField, tileSet.Layer);

            // Only update if the neighbor has one of our auto-tile sprites
            if (tileSet.Sprites.Contains(currentSprite) || currentSprite == tileSet.InteriorSprite)
            {
                int newSprite = _autoTileService.GetSpriteForPosition(context.Document, nx, ny, tileSet);
                if (newSprite != currentSprite)
                {
                    var newNeighborField = (MapField)neighborField.Clone();
                    SetLayerSprite(newNeighborField, tileSet.Layer, newSprite);
                    _currentStroke.AddChange(nx, ny, newNeighborField);
                    neighborField.CopyFrom(newNeighborField);
                }
            }
        }
    }

    /// <summary>
    /// Bresenham's line algorithm for interpolating between two points
    /// </summary>
    private static IEnumerable<(int x, int y)> GetLinePoints(int x0, int y0, int x1, int y1)
    {
        int dx = Math.Abs(x1 - x0);
        int dy = Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            yield return (x0, y0);

            if (x0 == x1 && y0 == y1) break;

            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }
}
