using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Tool for painting collision (MoveBlock) flags on tiles.
/// Left click to set blocked, right click to clear.
/// </summary>
public class CollisionTool : ToolBase
{
    public override string Name => "Collision";
    public override string Description => "Paint collision (C) - Left=Block, Right=Walkable";
    public override char Shortcut => 'C';

    private bool _isPainting;
    private bool _isBlocking; // true = painting blocked, false = painting walkable
    private BatchTileCommand? _currentBatch;

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (context.Document == null) return;

        if (button == MouseButton.Left || button == MouseButton.Right)
        {
            _isPainting = true;
            _isBlocking = button == MouseButton.Left;
            _currentBatch = new BatchTileCommand(context.Document, _isBlocking ? "Paint blocked" : "Paint walkable");

            PaintTile(context, tileX, tileY);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (_isPainting && _currentBatch != null)
        {
            PaintTile(context, tileX, tileY);
        }

        base.OnMouseMove(context, tileX, tileY);
    }

    public override void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if (_isPainting && _currentBatch != null)
        {
            if (_currentBatch.ChangeCount > 0)
            {
                context.CommandManager.Execute(_currentBatch);
                context.UpdateStatus?.Invoke($"Set {_currentBatch.ChangeCount} tiles to {(_isBlocking ? "blocked" : "walkable")}");
            }

            _currentBatch = null;
            _isPainting = false;
        }

        base.OnMouseUp(context, tileX, tileY, button);
    }

    private void PaintTile(ToolContext context, int tileX, int tileY)
    {
        if (context.Document == null || _currentBatch == null) return;
        if (!context.Document.IsInBounds(tileX, tileY)) return;

        var field = context.Document.GetField(tileX, tileY);
        if (field == null) return;

        // Check if change is needed
        bool isCurrentlyBlocked = field.Flags.HasFlag(MapFlags.MoveBlock);
        if (isCurrentlyBlocked == _isBlocking) return;

        // Create new field with updated flags
        var newField = (MapField)field.Clone();
        if (_isBlocking)
        {
            newField.Flags |= MapFlags.MoveBlock;
        }
        else
        {
            newField.Flags &= ~MapFlags.MoveBlock;
        }

        _currentBatch.AddChange(tileX, tileY, newField);
        field.Flags = newField.Flags;

        context.RequestRedraw?.Invoke();
    }

    public override void OnDeactivate(ToolContext context)
    {
        _isPainting = false;
        _currentBatch = null;
        base.OnDeactivate(context);
    }
}
