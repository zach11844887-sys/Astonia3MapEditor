using Astonia3.Editor.Core.Models.Map;

namespace Astonia3.Editor.Core.Commands;

/// <summary>
/// Command to set a single tile's properties.
/// </summary>
public class SetTileCommand : IEditorCommand
{
    private readonly MapDocument _document;
    private readonly int _x;
    private readonly int _y;
    private readonly MapField _newField;
    private readonly MapField _oldField;

    public string Description => $"Set tile ({_x}, {_y})";

    public SetTileCommand(MapDocument document, int x, int y, MapField newField)
    {
        _document = document;
        _x = x;
        _y = y;
        _newField = (MapField)newField.Clone();

        var existingField = document.GetField(x, y);
        _oldField = existingField != null ? (MapField)existingField.Clone() : new MapField();
    }

    public void Execute()
    {
        var field = _document.GetField(_x, _y);
        if (field != null)
        {
            field.CopyFrom(_newField);
            _document.IsModified = true;
        }
    }

    public void Undo()
    {
        var field = _document.GetField(_x, _y);
        if (field != null)
        {
            field.CopyFrom(_oldField);
            _document.IsModified = true;
        }
    }
}

/// <summary>
/// Command to set a specific sprite layer on a tile.
/// </summary>
public class SetSpriteCommand : IEditorCommand
{
    private readonly MapDocument _document;
    private readonly int _x;
    private readonly int _y;
    private readonly int _layer;
    private readonly int _newSpriteId;
    private readonly int _oldSpriteId;

    public string Description => $"Set sprite on ({_x}, {_y}) layer {_layer}";

    public SetSpriteCommand(MapDocument document, int x, int y, int layer, int spriteId)
    {
        _document = document;
        _x = x;
        _y = y;
        _layer = layer;
        _newSpriteId = spriteId;

        var field = document.GetField(x, y);
        _oldSpriteId = field != null ? GetSpriteFromLayer(field, layer) : 0;
    }

    public void Execute()
    {
        var field = _document.GetField(_x, _y);
        if (field != null)
        {
            SetSpriteOnLayer(field, _layer, _newSpriteId);
            _document.IsModified = true;
        }
    }

    public void Undo()
    {
        var field = _document.GetField(_x, _y);
        if (field != null)
        {
            SetSpriteOnLayer(field, _layer, _oldSpriteId);
            _document.IsModified = true;
        }
    }

    private static int GetSpriteFromLayer(MapField field, int layer) => layer switch
    {
        0 => field.GroundSprite1,
        1 => field.GroundSprite2,
        2 => field.ForegroundSprite1,
        3 => field.ForegroundSprite2,
        _ => 0
    };

    private static void SetSpriteOnLayer(MapField field, int layer, int spriteId)
    {
        switch (layer)
        {
            case 0: field.GroundSprite1 = spriteId; break;
            case 1: field.GroundSprite2 = spriteId; break;
            case 2: field.ForegroundSprite1 = spriteId; break;
            case 3: field.ForegroundSprite2 = spriteId; break;
        }
    }
}

/// <summary>
/// Command to modify flags on a tile.
/// </summary>
public class SetFlagsCommand : IEditorCommand
{
    private readonly MapDocument _document;
    private readonly int _x;
    private readonly int _y;
    private readonly MapFlags _newFlags;
    private readonly MapFlags _oldFlags;

    public string Description => $"Set flags on ({_x}, {_y})";

    public SetFlagsCommand(MapDocument document, int x, int y, MapFlags flags)
    {
        _document = document;
        _x = x;
        _y = y;
        _newFlags = flags;

        var field = document.GetField(x, y);
        _oldFlags = field?.Flags ?? MapFlags.None;
    }

    public void Execute()
    {
        var field = _document.GetField(_x, _y);
        if (field != null)
        {
            field.Flags = _newFlags;
            _document.IsModified = true;
        }
    }

    public void Undo()
    {
        var field = _document.GetField(_x, _y);
        if (field != null)
        {
            field.Flags = _oldFlags;
            _document.IsModified = true;
        }
    }
}

/// <summary>
/// Command for batch tile changes (brush strokes, fill operations, etc.)
/// </summary>
public class BatchTileCommand : IEditorCommand
{
    private readonly MapDocument _document;
    private readonly List<(int x, int y, MapField oldField, MapField newField)> _changes;
    private readonly string _description;
    private DateTime _timestamp;

    public string Description => _description;

    public BatchTileCommand(MapDocument document, string description)
    {
        _document = document;
        _description = description;
        _changes = new List<(int, int, MapField, MapField)>();
        _timestamp = DateTime.UtcNow;
    }

    public void AddChange(int x, int y, MapField newField)
    {
        var existingField = _document.GetField(x, y);
        if (existingField == null) return;

        // Check if we already have a change for this tile
        var existingIndex = _changes.FindIndex(c => c.x == x && c.y == y);
        if (existingIndex >= 0)
        {
            // Update the new field but keep the original old field
            var existing = _changes[existingIndex];
            _changes[existingIndex] = (x, y, existing.oldField, (MapField)newField.Clone());
        }
        else
        {
            _changes.Add((x, y, (MapField)existingField.Clone(), (MapField)newField.Clone()));
        }
    }

    public void Execute()
    {
        foreach (var (x, y, _, newField) in _changes)
        {
            var field = _document.GetField(x, y);
            field?.CopyFrom(newField);
        }
        _document.IsModified = true;
    }

    public void Undo()
    {
        foreach (var (x, y, oldField, _) in _changes)
        {
            var field = _document.GetField(x, y);
            field?.CopyFrom(oldField);
        }
        _document.IsModified = true;
    }

    public bool CanMergeWith(IEditorCommand other)
    {
        // Merge brush strokes that happen within 500ms
        if (other is BatchTileCommand batch && batch._description == _description)
        {
            return (batch._timestamp - _timestamp).TotalMilliseconds < 500;
        }
        return false;
    }

    public void MergeWith(IEditorCommand other)
    {
        if (other is BatchTileCommand batch)
        {
            foreach (var change in batch._changes)
            {
                AddChange(change.x, change.y, change.newField);
            }
            _timestamp = batch._timestamp;
        }
    }

    public int ChangeCount => _changes.Count;
}
