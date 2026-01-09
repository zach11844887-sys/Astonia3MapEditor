using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Eraser tool for clearing tiles on the map.
/// Can erase specific layers or entire tiles.
/// </summary>
public class EraserTool : ToolBase
{
    public override string Name => "Eraser";
    public override string Description => "Erase tiles or layers (X)";
    public override char Shortcut => 'X';

    private BatchTileCommand? _currentStroke;

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (button == MouseButton.Left && context.Document != null)
        {
            _currentStroke = new BatchTileCommand(context.Document, "Erase");
            EraseTile(context, tileX, tileY);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (IsDrawing && context.Document != null && _currentStroke != null)
        {
            // Interpolate for smooth erasing
            var points = GetLinePoints(LastTileX, LastTileY, tileX, tileY);
            foreach (var (x, y) in points)
            {
                if (context.Document.IsInBounds(x, y))
                {
                    EraseTile(context, x, y);
                }
            }
        }

        base.OnMouseMove(context, tileX, tileY);
    }

    public override void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if (button == MouseButton.Left && _currentStroke != null)
        {
            if (_currentStroke.ChangeCount > 0)
            {
                context.CommandManager.Execute(_currentStroke);
                context.UpdateStatus?.Invoke($"Erased {_currentStroke.ChangeCount} tiles");
            }
            _currentStroke = null;
        }

        base.OnMouseUp(context, tileX, tileY, button);
    }

    private void EraseTile(ToolContext context, int x, int y)
    {
        if (context.Document == null || _currentStroke == null) return;

        var field = context.Document.GetField(x, y);
        if (field == null) return;

        var newField = (MapField)field.Clone();

        if (context.IsShiftHeld)
        {
            // Shift+Erase: Clear entire tile
            newField.Clear();
        }
        else
        {
            // Normal: Clear only active layer
            SetLayerSprite(newField, context.ActiveLayer, 0);
        }

        _currentStroke.AddChange(x, y, newField);

        // Apply immediately for visual feedback
        field.CopyFrom(newField);
        context.RequestRedraw?.Invoke();
    }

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
            if (e2 > -dy) { err -= dy; x0 += sx; }
            if (e2 < dx) { err += dx; y0 += sy; }
        }
    }
}
