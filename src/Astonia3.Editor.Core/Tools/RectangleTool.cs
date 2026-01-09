using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Rectangle tool for drawing filled or outline rectangles.
/// Hold Shift for filled rectangle, otherwise draws outline.
/// </summary>
public class RectangleTool : ToolBase
{
    public override string Name => "Rectangle";
    public override string Description => "Draw rectangle (R) - Shift for filled";
    public override char Shortcut => 'R';

    private int _startX;
    private int _startY;
    private bool _isDrawingRect;

    /// <summary>Preview rectangle coordinates for UI rendering</summary>
    public (int x1, int y1, int x2, int y2)? PreviewRect { get; private set; }

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (button == MouseButton.Left)
        {
            _startX = tileX;
            _startY = tileY;
            _isDrawingRect = true;
            PreviewRect = (tileX, tileY, tileX, tileY);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (_isDrawingRect)
        {
            PreviewRect = (
                Math.Min(_startX, tileX),
                Math.Min(_startY, tileY),
                Math.Max(_startX, tileX),
                Math.Max(_startY, tileY)
            );
            context.RequestRedraw?.Invoke();
        }

        base.OnMouseMove(context, tileX, tileY);
    }

    public override void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if (button == MouseButton.Left && _isDrawingRect && context.Document != null)
        {
            DrawRectangle(context, _startX, _startY, tileX, tileY, context.IsShiftHeld);
            _isDrawingRect = false;
            PreviewRect = null;
            context.RequestRedraw?.Invoke();
        }

        base.OnMouseUp(context, tileX, tileY, button);
    }

    private void DrawRectangle(ToolContext context, int x1, int y1, int x2, int y2, bool filled)
    {
        if (context.Document == null) return;

        // Normalize coordinates
        int minX = Math.Min(x1, x2);
        int minY = Math.Min(y1, y2);
        int maxX = Math.Max(x1, x2);
        int maxY = Math.Max(y1, y2);

        var batch = new BatchTileCommand(context.Document, filled ? "Filled rectangle" : "Rectangle");
        int count = 0;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (!context.Document.IsInBounds(x, y)) continue;

                // For outline, only draw edges
                bool isEdge = x == minX || x == maxX || y == minY || y == maxY;
                if (!filled && !isEdge) continue;

                var field = context.Document.GetField(x, y);
                if (field == null) continue;

                var newField = (MapField)field.Clone();
                SetLayerSprite(newField, context.ActiveLayer, context.SelectedSpriteId);
                batch.AddChange(x, y, newField);
                field.CopyFrom(newField);
                count++;
            }
        }

        if (count > 0)
        {
            context.CommandManager.Execute(batch);
            context.UpdateStatus?.Invoke($"Drew rectangle ({maxX - minX + 1}x{maxY - minY + 1}, {count} tiles)");
        }
    }

    public override void OnDeactivate(ToolContext context)
    {
        _isDrawingRect = false;
        PreviewRect = null;
        base.OnDeactivate(context);
    }
}
