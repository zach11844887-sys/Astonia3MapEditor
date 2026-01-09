using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Fill (flood fill) tool for filling contiguous areas.
/// Uses 4-connected flood fill algorithm.
/// </summary>
public class FillTool : ToolBase
{
    public override string Name => "Fill";
    public override string Description => "Flood fill area (F)";
    public override char Shortcut => 'F';

    /// <summary>Maximum number of tiles to fill (safety limit)</summary>
    public int MaxFillSize { get; set; } = 10000;

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (button == MouseButton.Left && context.Document != null)
        {
            PerformFill(context, tileX, tileY);
        }
    }

    private void PerformFill(ToolContext context, int startX, int startY)
    {
        if (context.Document == null) return;

        var startField = context.Document.GetField(startX, startY);
        if (startField == null) return;

        // Get the target value to replace
        int targetValue = GetLayerSprite(startField, context.ActiveLayer);
        int fillValue = context.SelectedSpriteId;

        // Don't fill if already the same
        if (targetValue == fillValue)
        {
            context.UpdateStatus?.Invoke("Area already filled with this sprite");
            return;
        }

        // Perform flood fill
        var batch = new BatchTileCommand(context.Document, "Fill");
        var visited = new HashSet<(int, int)>();
        var queue = new Queue<(int x, int y)>();

        queue.Enqueue((startX, startY));
        visited.Add((startX, startY));

        int fillCount = 0;

        while (queue.Count > 0 && fillCount < MaxFillSize)
        {
            var (x, y) = queue.Dequeue();

            var field = context.Document.GetField(x, y);
            if (field == null) continue;

            // Check if this tile matches the target
            if (GetLayerSprite(field, context.ActiveLayer) != targetValue)
                continue;

            // Fill this tile
            var newField = (MapField)field.Clone();
            SetLayerSprite(newField, context.ActiveLayer, fillValue);
            batch.AddChange(x, y, newField);
            field.CopyFrom(newField); // Immediate visual feedback
            fillCount++;

            // Add neighbors (4-connected)
            foreach (var (nx, ny) in GetNeighbors(x, y))
            {
                if (!visited.Contains((nx, ny)) && context.Document.IsInBounds(nx, ny))
                {
                    visited.Add((nx, ny));
                    queue.Enqueue((nx, ny));
                }
            }
        }

        if (fillCount > 0)
        {
            context.CommandManager.Execute(batch);
            context.RequestRedraw?.Invoke();

            if (fillCount >= MaxFillSize)
            {
                context.UpdateStatus?.Invoke($"Filled {fillCount} tiles (limit reached)");
            }
            else
            {
                context.UpdateStatus?.Invoke($"Filled {fillCount} tiles");
            }
        }
    }

    private static IEnumerable<(int x, int y)> GetNeighbors(int x, int y)
    {
        yield return (x - 1, y);
        yield return (x + 1, y);
        yield return (x, y - 1);
        yield return (x, y + 1);
    }
}
