using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Selection tool for selecting rectangular areas.
/// Supports multi-select, copy, paste, delete, move, and transform operations.
/// </summary>
public class SelectTool : ToolBase
{
    public override string Name => "Select";
    public override string Description => "Select area (S) - Shift+drag to add, Ctrl+C/V/X, R rotate, H/V flip";
    public override char Shortcut => 'S';

    private int _startX;
    private int _startY;
    private bool _isSelecting;

    /// <summary>Current selection bounds (bounding box of all selected tiles)</summary>
    public (int x1, int y1, int x2, int y2)? Selection { get; private set; }

    /// <summary>Set of individually selected tile coordinates</summary>
    private HashSet<(int x, int y)> _selectedTiles = new();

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
            // If Shift is NOT held, clear existing selection
            if (!context.IsShiftHeld)
            {
                ClearSelectionFlags(context);
                _selectedTiles.Clear();
            }

            _startX = tileX;
            _startY = tileY;
            _isSelecting = true;

            // Add the initial tile
            _selectedTiles.Add((tileX, tileY));
            UpdateBoundingBox();
            UpdateSelectionFlags(context);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        if (_isSelecting)
        {
            // Calculate rectangle from start to current
            int minX = Math.Min(_startX, tileX);
            int maxX = Math.Max(_startX, tileX);
            int minY = Math.Min(_startY, tileY);
            int maxY = Math.Max(_startY, tileY);

            // If not extending (no shift), clear and rebuild selection
            if (!context.IsShiftHeld)
            {
                ClearSelectionFlags(context);
                _selectedTiles.Clear();
            }

            // Add all tiles in the rectangle
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    _selectedTiles.Add((x, y));
                }
            }

            UpdateBoundingBox();
            UpdateSelectionFlags(context);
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
                context.UpdateStatus?.Invoke($"Selected {_selectedTiles.Count} tiles ({width}x{height} bounds)");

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
        else
        {
            switch (key)
            {
                case ConsoleKey.Delete:
                    DeleteSelection(context);
                    break;
                case ConsoleKey.Escape:
                    ClearSelection(context);
                    break;
                case ConsoleKey.R:
                    RotateSelection(context, clockwise: true);
                    break;
                case ConsoleKey.H:
                    FlipSelectionHorizontal(context);
                    break;
                case ConsoleKey.V when !context.IsCtrlHeld:
                    FlipSelectionVertical(context);
                    break;
            }
        }
    }

    private void UpdateBoundingBox()
    {
        if (_selectedTiles.Count == 0)
        {
            Selection = null;
            return;
        }

        int minX = int.MaxValue, minY = int.MaxValue;
        int maxX = int.MinValue, maxY = int.MinValue;

        foreach (var (x, y) in _selectedTiles)
        {
            minX = Math.Min(minX, x);
            minY = Math.Min(minY, y);
            maxX = Math.Max(maxX, x);
            maxY = Math.Max(maxY, y);
        }

        Selection = (minX, minY, maxX, maxY);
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
                // Only copy tiles that are actually selected
                if (_selectedTiles.Contains((sel.x1 + x, sel.y1 + y)))
                {
                    var field = context.Document.GetField(sel.x1 + x, sel.y1 + y);
                    Clipboard[x, y] = field != null ? (MapField)field.Clone() : new MapField();
                }
                else
                {
                    // Mark as empty (not part of selection)
                    Clipboard[x, y] = new MapField { ExtendedFlags = EditorFlags.NotInSelection };
                }
            }
        }

        context.UpdateStatus?.Invoke($"Copied {_selectedTiles.Count} tiles to clipboard");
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
                // Skip tiles that weren't part of the original selection
                if (Clipboard[x, y].ExtendedFlags.HasFlag(EditorFlags.NotInSelection))
                    continue;

                int targetX = pasteX + x;
                int targetY = pasteY + y;

                if (!context.Document.IsInBounds(targetX, targetY)) continue;

                var field = context.Document.GetField(targetX, targetY);
                if (field == null) continue;

                var tileToPlace = (MapField)Clipboard[x, y].Clone();
                tileToPlace.ExtendedFlags &= ~EditorFlags.NotInSelection;

                batch.AddChange(targetX, targetY, tileToPlace);
                field.CopyFrom(tileToPlace);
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
        if (context.Document == null || _selectedTiles.Count == 0) return;

        var batch = new BatchTileCommand(context.Document, "Delete selection");
        int count = 0;

        foreach (var (x, y) in _selectedTiles)
        {
            if (!context.Document.IsInBounds(x, y)) continue;

            var field = context.Document.GetField(x, y);
            if (field == null) continue;

            var newField = new MapField();
            batch.AddChange(x, y, newField);
            field.Clear();
            count++;
        }

        if (count > 0)
        {
            context.CommandManager.Execute(batch);
            context.RequestRedraw?.Invoke();
            context.UpdateStatus?.Invoke($"Deleted {count} tiles");
        }
    }

    public void RotateSelection(ToolContext context, bool clockwise)
    {
        if (context.Document == null || !Selection.HasValue || _selectedTiles.Count == 0) return;

        var sel = Selection.Value;
        int width = sel.x2 - sel.x1 + 1;
        int height = sel.y2 - sel.y1 + 1;

        // Copy current tiles
        var tiles = new Dictionary<(int x, int y), MapField>();
        foreach (var (x, y) in _selectedTiles)
        {
            var field = context.Document.GetField(x, y);
            if (field != null)
            {
                tiles[(x - sel.x1, y - sel.y1)] = (MapField)field.Clone();
            }
        }

        // Create batch command
        var batch = new BatchTileCommand(context.Document, clockwise ? "Rotate CW" : "Rotate CCW");

        // Clear original tiles first
        foreach (var (x, y) in _selectedTiles)
        {
            var field = context.Document.GetField(x, y);
            if (field != null)
            {
                batch.AddChange(x, y, new MapField());
            }
        }

        // Place rotated tiles
        var newSelectedTiles = new HashSet<(int x, int y)>();
        foreach (var ((localX, localY), tileData) in tiles)
        {
            int newLocalX, newLocalY;
            if (clockwise)
            {
                // 90° CW: (x, y) -> (height-1-y, x)
                newLocalX = height - 1 - localY;
                newLocalY = localX;
            }
            else
            {
                // 90° CCW: (x, y) -> (y, width-1-x)
                newLocalX = localY;
                newLocalY = width - 1 - localX;
            }

            int targetX = sel.x1 + newLocalX;
            int targetY = sel.y1 + newLocalY;

            if (context.Document.IsInBounds(targetX, targetY))
            {
                var field = context.Document.GetField(targetX, targetY);
                if (field != null)
                {
                    batch.AddChange(targetX, targetY, tileData);
                    newSelectedTiles.Add((targetX, targetY));
                }
            }
        }

        // Execute and update
        context.CommandManager.Execute(batch);

        // Update selection
        ClearSelectionFlags(context);
        _selectedTiles = newSelectedTiles;
        UpdateBoundingBox();
        UpdateSelectionFlags(context);

        context.RequestRedraw?.Invoke();
        context.UpdateStatus?.Invoke($"Rotated {tiles.Count} tiles {(clockwise ? "clockwise" : "counter-clockwise")}");
    }

    public void FlipSelectionHorizontal(ToolContext context)
    {
        if (context.Document == null || !Selection.HasValue || _selectedTiles.Count == 0) return;

        var sel = Selection.Value;
        int width = sel.x2 - sel.x1 + 1;

        // Copy current tiles
        var tiles = new Dictionary<(int x, int y), MapField>();
        foreach (var (x, y) in _selectedTiles)
        {
            var field = context.Document.GetField(x, y);
            if (field != null)
            {
                tiles[(x - sel.x1, y - sel.y1)] = (MapField)field.Clone();
            }
        }

        var batch = new BatchTileCommand(context.Document, "Flip Horizontal");

        // Clear original tiles
        foreach (var (x, y) in _selectedTiles)
        {
            var field = context.Document.GetField(x, y);
            if (field != null)
            {
                batch.AddChange(x, y, new MapField());
            }
        }

        // Place flipped tiles
        var newSelectedTiles = new HashSet<(int x, int y)>();
        foreach (var ((localX, localY), tileData) in tiles)
        {
            int newLocalX = width - 1 - localX;
            int targetX = sel.x1 + newLocalX;
            int targetY = sel.y1 + localY;

            if (context.Document.IsInBounds(targetX, targetY))
            {
                var field = context.Document.GetField(targetX, targetY);
                if (field != null)
                {
                    batch.AddChange(targetX, targetY, tileData);
                    newSelectedTiles.Add((targetX, targetY));
                }
            }
        }

        context.CommandManager.Execute(batch);

        ClearSelectionFlags(context);
        _selectedTiles = newSelectedTiles;
        UpdateBoundingBox();
        UpdateSelectionFlags(context);

        context.RequestRedraw?.Invoke();
        context.UpdateStatus?.Invoke($"Flipped {tiles.Count} tiles horizontally");
    }

    public void FlipSelectionVertical(ToolContext context)
    {
        if (context.Document == null || !Selection.HasValue || _selectedTiles.Count == 0) return;

        var sel = Selection.Value;
        int height = sel.y2 - sel.y1 + 1;

        // Copy current tiles
        var tiles = new Dictionary<(int x, int y), MapField>();
        foreach (var (x, y) in _selectedTiles)
        {
            var field = context.Document.GetField(x, y);
            if (field != null)
            {
                tiles[(x - sel.x1, y - sel.y1)] = (MapField)field.Clone();
            }
        }

        var batch = new BatchTileCommand(context.Document, "Flip Vertical");

        // Clear original tiles
        foreach (var (x, y) in _selectedTiles)
        {
            var field = context.Document.GetField(x, y);
            if (field != null)
            {
                batch.AddChange(x, y, new MapField());
            }
        }

        // Place flipped tiles
        var newSelectedTiles = new HashSet<(int x, int y)>();
        foreach (var ((localX, localY), tileData) in tiles)
        {
            int newLocalY = height - 1 - localY;
            int targetX = sel.x1 + localX;
            int targetY = sel.y1 + newLocalY;

            if (context.Document.IsInBounds(targetX, targetY))
            {
                var field = context.Document.GetField(targetX, targetY);
                if (field != null)
                {
                    batch.AddChange(targetX, targetY, tileData);
                    newSelectedTiles.Add((targetX, targetY));
                }
            }
        }

        context.CommandManager.Execute(batch);

        ClearSelectionFlags(context);
        _selectedTiles = newSelectedTiles;
        UpdateBoundingBox();
        UpdateSelectionFlags(context);

        context.RequestRedraw?.Invoke();
        context.UpdateStatus?.Invoke($"Flipped {tiles.Count} tiles vertically");
    }

    public void ClearSelection(ToolContext context)
    {
        ClearSelectionFlags(context);
        _selectedTiles.Clear();
        Selection = null;
        context.RequestRedraw?.Invoke();
        context.UpdateStatus?.Invoke("Selection cleared");
    }

    private void UpdateSelectionFlags(ToolContext context)
    {
        if (context.Document == null) return;

        foreach (var (x, y) in _selectedTiles)
        {
            var field = context.Document.GetField(x, y);
            if (field != null)
            {
                field.ExtendedFlags |= EditorFlags.Selected;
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
        _selectedTiles.Clear();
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
