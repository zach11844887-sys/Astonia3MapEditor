using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Selection tool for selecting rectangular areas.
/// Supports copy, paste, delete, and move operations.
/// </summary>
public class SelectTool : ToolBase
{
    public override string Name => "Select";
    public override string Description => "Select area (S) - Ctrl+C copy, Ctrl+V paste";
    public override char Shortcut => 'S';

    private int _startX;
    private int _startY;
    private bool _isSelecting;

    /// <summary>Current selection bounds</summary>
    public (int x1, int y1, int x2, int y2)? Selection { get; private set; }

    /// <summary>Clipboard contents</summary>
    public MapField[,]? Clipboard { get; private set; }
    public int ClipboardWidth { get; private set; }
    public int ClipboardHeight { get; private set; }

    /// <summary>Event fired when selection changes</summary>
    public event EventHandler<SelectionChangedEventArgs>? SelectionChanged;

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (button == MouseButton.Left)
        {
            _startX = tileX;
            _startY = tileY;
            _isSelecting = true;
            Selection = (tileX, tileY, tileX, tileY);
            UpdateSelectionFlags(context, true);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (_isSelecting)
        {
            ClearSelectionFlags(context);
            Selection = (
                Math.Min(_startX, tileX),
                Math.Min(_startY, tileY),
                Math.Max(_startX, tileX),
                Math.Max(_startY, tileY)
            );
            UpdateSelectionFlags(context, true);
            context.RequestRedraw?.Invoke();
        }

        base.OnMouseMove(context, tileX, tileY);
    }

    public override void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if (button == MouseButton.Left && _isSelecting)
        {
            _isSelecting = false;

            if (Selection.HasValue)
            {
                var sel = Selection.Value;
                int width = sel.x2 - sel.x1 + 1;
                int height = sel.y2 - sel.y1 + 1;
                context.UpdateStatus?.Invoke($"Selected {width}x{height} area");

                SelectionChanged?.Invoke(this, new SelectionChangedEventArgs(
                    sel.x1, sel.y1, sel.x2, sel.y2
                ));
            }
        }

        base.OnMouseUp(context, tileX, tileY, button);
    }

    public override void OnKeyDown(ToolContext context, ConsoleKey key)
    {
        if (context.IsCtrlHeld)
        {
            switch (key)
            {
                case ConsoleKey.C:
                    CopySelection(context);
                    break;
                case ConsoleKey.X:
                    CutSelection(context);
                    break;
                case ConsoleKey.V:
                    PasteClipboard(context);
                    break;
            }
        }
        else if (key == ConsoleKey.Delete)
        {
            DeleteSelection(context);
        }
        else if (key == ConsoleKey.Escape)
        {
            ClearSelection(context);
        }
    }

    public void CopySelection(ToolContext context)
    {
        if (context.Document == null || !Selection.HasValue) return;

        var sel = Selection.Value;
        int width = sel.x2 - sel.x1 + 1;
        int height = sel.y2 - sel.y1 + 1;

        Clipboard = new MapField[width, height];
        ClipboardWidth = width;
        ClipboardHeight = height;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var field = context.Document.GetField(sel.x1 + x, sel.y1 + y);
                Clipboard[x, y] = field != null ? (MapField)field.Clone() : new MapField();
            }
        }

        context.UpdateStatus?.Invoke($"Copied {width}x{height} area to clipboard");
    }

    public void CutSelection(ToolContext context)
    {
        CopySelection(context);
        DeleteSelection(context);
    }

    public void PasteClipboard(ToolContext context)
    {
        if (context.Document == null || Clipboard == null) return;

        // Paste at current selection start or last clicked position
        int pasteX = Selection?.x1 ?? LastTileX;
        int pasteY = Selection?.y1 ?? LastTileY;

        if (pasteX < 0 || pasteY < 0) return;

        var batch = new BatchTileCommand(context.Document, "Paste");
        int count = 0;

        for (int y = 0; y < ClipboardHeight; y++)
        {
            for (int x = 0; x < ClipboardWidth; x++)
            {
                int targetX = pasteX + x;
                int targetY = pasteY + y;

                if (!context.Document.IsInBounds(targetX, targetY)) continue;

                var field = context.Document.GetField(targetX, targetY);
                if (field == null) continue;

                batch.AddChange(targetX, targetY, Clipboard[x, y]);
                field.CopyFrom(Clipboard[x, y]);
                count++;
            }
        }

        if (count > 0)
        {
            context.CommandManager.Execute(batch);
            context.RequestRedraw?.Invoke();
            context.UpdateStatus?.Invoke($"Pasted {count} tiles");
        }
    }

    public void DeleteSelection(ToolContext context)
    {
        if (context.Document == null || !Selection.HasValue) return;

        var sel = Selection.Value;
        var batch = new BatchTileCommand(context.Document, "Delete selection");
        int count = 0;

        for (int y = sel.y1; y <= sel.y2; y++)
        {
            for (int x = sel.x1; x <= sel.x2; x++)
            {
                if (!context.Document.IsInBounds(x, y)) continue;

                var field = context.Document.GetField(x, y);
                if (field == null) continue;

                var newField = new MapField();
                batch.AddChange(x, y, newField);
                field.Clear();
                count++;
            }
        }

        if (count > 0)
        {
            context.CommandManager.Execute(batch);
            context.RequestRedraw?.Invoke();
            context.UpdateStatus?.Invoke($"Deleted {count} tiles");
        }
    }

    public void ClearSelection(ToolContext context)
    {
        ClearSelectionFlags(context);
        Selection = null;
        context.RequestRedraw?.Invoke();
        context.UpdateStatus?.Invoke("Selection cleared");
    }

    private void UpdateSelectionFlags(ToolContext context, bool selected)
    {
        if (context.Document == null || !Selection.HasValue) return;

        var sel = Selection.Value;
        for (int y = sel.y1; y <= sel.y2; y++)
        {
            for (int x = sel.x1; x <= sel.x2; x++)
            {
                var field = context.Document.GetField(x, y);
                if (field != null)
                {
                    if (selected)
                        field.ExtendedFlags |= EditorFlags.Selected;
                    else
                        field.ExtendedFlags &= ~EditorFlags.Selected;
                }
            }
        }
    }

    private void ClearSelectionFlags(ToolContext context)
    {
        if (context.Document == null) return;

        // Clear all selection flags
        foreach (var (_, _, field) in context.Document.EnumerateFields())
        {
            field.ExtendedFlags &= ~EditorFlags.Selected;
        }
    }

    public override void OnDeactivate(ToolContext context)
    {
        ClearSelectionFlags(context);
        _isSelecting = false;
        base.OnDeactivate(context);
    }
}

public class SelectionChangedEventArgs : EventArgs
{
    public int X1 { get; }
    public int Y1 { get; }
    public int X2 { get; }
    public int Y2 { get; }
    public int Width => X2 - X1 + 1;
    public int Height => Y2 - Y1 + 1;

    public SelectionChangedEventArgs(int x1, int y1, int x2, int y2)
    {
        X1 = x1; Y1 = y1; X2 = x2; Y2 = y2;
    }
}
