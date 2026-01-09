using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Brush tool for painting tiles on the map.
/// Supports single click and drag painting with line interpolation.
/// </summary>
public class BrushTool : ToolBase
{
    public override string Name => "Brush";
    public override string Description => "Paint tiles on the map (B)";
    public override char Shortcut => 'B';

    private BatchTileCommand? _currentStroke;
    private int _strokeStartX;
    private int _strokeStartY;

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (button == MouseButton.Left && context.Document != null)
        {
            // Start a new brush stroke
            _currentStroke = new BatchTileCommand(context.Document, "Brush stroke");
            _strokeStartX = tileX;
            _strokeStartY = tileY;

            // Paint the first tile
            PaintTile(context, tileX, tileY);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (IsDrawing && context.Document != null && _currentStroke != null)
        {
            // Interpolate between last position and current for smooth strokes
            var points = GetLinePoints(LastTileX, LastTileY, tileX, tileY);
            foreach (var (x, y) in points)
            {
                if (context.Document.IsInBounds(x, y))
                {
                    PaintTile(context, x, y);
                }
            }
        }

        base.OnMouseMove(context, tileX, tileY);
    }

    public override void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if (button == MouseButton.Left && _currentStroke != null)
        {
            // Commit the stroke to the undo stack
            if (_currentStroke.ChangeCount > 0)
            {
                context.CommandManager.Execute(_currentStroke);
                context.UpdateStatus?.Invoke($"Painted {_currentStroke.ChangeCount} tiles");
            }
            _currentStroke = null;
        }

        base.OnMouseUp(context, tileX, tileY, button);
    }

    private void PaintTile(ToolContext context, int x, int y)
    {
        if (context.Document == null || _currentStroke == null) return;

        var field = context.Document.GetField(x, y);
        if (field == null) return;

        // Create new field with the brush applied
        var newField = (MapField)field.Clone();

        if (context.SelectedSpriteId > 0)
        {
            SetLayerSprite(newField, context.ActiveLayer, context.SelectedSpriteId);
        }
        else
        {
            // Use brush template
            SetLayerSprite(newField, context.ActiveLayer, GetLayerSprite(context.BrushTemplate, context.ActiveLayer));
        }

        // Add to batch (this doesn't execute yet, just records)
        _currentStroke.AddChange(x, y, newField);

        // Apply immediately for visual feedback
        field.CopyFrom(newField);
        context.RequestRedraw?.Invoke();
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
