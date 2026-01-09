using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Ellipse tool for drawing ellipses/circles.
/// Uses midpoint ellipse algorithm.
/// Hold Shift for filled ellipse, otherwise draws outline.
/// </summary>
public class EllipseTool : ToolBase
{
    public override string Name => "Ellipse";
    public override string Description => "Draw ellipse (E) - Shift for filled";
    public override char Shortcut => 'E';

    private int _startX;
    private int _startY;
    private bool _isDrawingEllipse;

    /// <summary>Preview ellipse bounds for UI rendering</summary>
    public (int x1, int y1, int x2, int y2)? PreviewBounds { get; private set; }

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (button == MouseButton.Left)
        {
            _startX = tileX;
            _startY = tileY;
            _isDrawingEllipse = true;
            PreviewBounds = (tileX, tileY, tileX, tileY);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (_isDrawingEllipse)
        {
            PreviewBounds = (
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
        if (button == MouseButton.Left && _isDrawingEllipse && context.Document != null)
        {
            DrawEllipse(context, _startX, _startY, tileX, tileY, context.IsShiftHeld);
            _isDrawingEllipse = false;
            PreviewBounds = null;
            context.RequestRedraw?.Invoke();
        }

        base.OnMouseUp(context, tileX, tileY, button);
    }

    private void DrawEllipse(ToolContext context, int x1, int y1, int x2, int y2, bool filled)
    {
        if (context.Document == null) return;

        // Normalize coordinates
        int minX = Math.Min(x1, x2);
        int minY = Math.Min(y1, y2);
        int maxX = Math.Max(x1, x2);
        int maxY = Math.Max(y1, y2);

        int width = maxX - minX;
        int height = maxY - minY;

        if (width == 0 && height == 0)
        {
            // Single point
            DrawTile(context, minX, minY);
            return;
        }

        var batch = new BatchTileCommand(context.Document, filled ? "Filled ellipse" : "Ellipse");
        var drawnPoints = new HashSet<(int, int)>();

        // Calculate center and radii
        float centerX = (minX + maxX) / 2.0f;
        float centerY = (minY + maxY) / 2.0f;
        float radiusX = width / 2.0f;
        float radiusY = height / 2.0f;

        if (filled)
        {
            // Filled ellipse - scan line approach
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x - centerX) / (radiusX == 0 ? 0.5f : radiusX);
                    float dy = (y - centerY) / (radiusY == 0 ? 0.5f : radiusY);

                    if (dx * dx + dy * dy <= 1.0f)
                    {
                        if (drawnPoints.Add((x, y)))
                        {
                            DrawTileWithBatch(context, batch, x, y);
                        }
                    }
                }
            }
        }
        else
        {
            // Outline ellipse using midpoint algorithm
            foreach (var (px, py) in GetEllipsePoints(minX, minY, maxX, maxY))
            {
                if (drawnPoints.Add((px, py)))
                {
                    DrawTileWithBatch(context, batch, px, py);
                }
            }
        }

        if (batch.ChangeCount > 0)
        {
            context.CommandManager.Execute(batch);
            context.UpdateStatus?.Invoke($"Drew ellipse ({batch.ChangeCount} tiles)");
        }
    }

    private void DrawTile(ToolContext context, int x, int y)
    {
        if (context.Document == null || !context.Document.IsInBounds(x, y)) return;

        var field = context.Document.GetField(x, y);
        if (field == null) return;

        var newField = (MapField)field.Clone();
        SetLayerSprite(newField, context.ActiveLayer, context.SelectedSpriteId);

        var cmd = new SetTileCommand(context.Document, x, y, newField);
        context.CommandManager.Execute(cmd);
        field.CopyFrom(newField);
    }

    private void DrawTileWithBatch(ToolContext context, BatchTileCommand batch, int x, int y)
    {
        if (context.Document == null || !context.Document.IsInBounds(x, y)) return;

        var field = context.Document.GetField(x, y);
        if (field == null) return;

        var newField = (MapField)field.Clone();
        SetLayerSprite(newField, context.ActiveLayer, context.SelectedSpriteId);
        batch.AddChange(x, y, newField);
        field.CopyFrom(newField);
    }

    /// <summary>
    /// Midpoint ellipse algorithm - generates outline points
    /// </summary>
    private static IEnumerable<(int x, int y)> GetEllipsePoints(int x1, int y1, int x2, int y2)
    {
        int width = x2 - x1;
        int height = y2 - y1;

        float centerX = (x1 + x2) / 2.0f;
        float centerY = (y1 + y2) / 2.0f;
        float a = width / 2.0f;
        float b = height / 2.0f;

        if (a < 0.5f) a = 0.5f;
        if (b < 0.5f) b = 0.5f;

        // Use parametric form for better coverage
        int steps = Math.Max(8, (int)(Math.PI * (a + b)));

        for (int i = 0; i < steps; i++)
        {
            double angle = 2 * Math.PI * i / steps;
            int px = (int)Math.Round(centerX + a * Math.Cos(angle));
            int py = (int)Math.Round(centerY + b * Math.Sin(angle));
            yield return (px, py);
        }
    }

    public override void OnDeactivate(ToolContext context)
    {
        _isDrawingEllipse = false;
        PreviewBounds = null;
        base.OnDeactivate(context);
    }
}
