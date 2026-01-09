using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Line tool for drawing straight lines.
/// Uses Bresenham's line algorithm.
/// </summary>
public class LineTool : ToolBase
{
    public override string Name => "Line";
    public override string Description => "Draw straight line (L)";
    public override char Shortcut => 'L';

    private int _startX;
    private int _startY;
    private bool _isDrawingLine;

    /// <summary>Preview line for UI rendering</summary>
    public (int x1, int y1, int x2, int y2)? PreviewLine { get; private set; }

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (button == MouseButton.Left)
        {
            _startX = tileX;
            _startY = tileY;
            _isDrawingLine = true;
            PreviewLine = (tileX, tileY, tileX, tileY);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (_isDrawingLine)
        {
            PreviewLine = (_startX, _startY, tileX, tileY);
            context.RequestRedraw?.Invoke();
        }

        base.OnMouseMove(context, tileX, tileY);
    }

    public override void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if (button == MouseButton.Left && _isDrawingLine && context.Document != null)
        {
            DrawLine(context, _startX, _startY, tileX, tileY);
            _isDrawingLine = false;
            PreviewLine = null;
            context.RequestRedraw?.Invoke();
        }

        base.OnMouseUp(context, tileX, tileY, button);
    }

    private void DrawLine(ToolContext context, int x1, int y1, int x2, int y2)
    {
        if (context.Document == null) return;

        var batch = new BatchTileCommand(context.Document, "Line");
        int count = 0;

        foreach (var (x, y) in GetLinePoints(x1, y1, x2, y2))
        {
            if (!context.Document.IsInBounds(x, y)) continue;

            var field = context.Document.GetField(x, y);
            if (field == null) continue;

            var newField = (MapField)field.Clone();
            SetLayerSprite(newField, context.ActiveLayer, context.SelectedSpriteId);
            batch.AddChange(x, y, newField);
            field.CopyFrom(newField);
            count++;
        }

        if (count > 0)
        {
            context.CommandManager.Execute(batch);
            context.UpdateStatus?.Invoke($"Drew line ({count} tiles)");
        }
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

    public override void OnDeactivate(ToolContext context)
    {
        _isDrawingLine = false;
        PreviewLine = null;
        base.OnDeactivate(context);
    }
}
