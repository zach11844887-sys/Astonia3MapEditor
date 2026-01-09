using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Models.Prefabs;

namespace Astonia3.Editor.Core.Commands;

/// <summary>
/// Command for placing a prefab on the map with undo support.
/// </summary>
public class PlacePrefabCommand : IEditorCommand
{
    private readonly MapDocument _document;
    private readonly int _originX;
    private readonly int _originY;
    private readonly PrefabFile _prefab;
    private readonly List<(int x, int y, MapField oldField)> _previousTiles = [];

    public string Description => $"Place prefab '{_prefab.Info.Name}' at ({_originX}, {_originY})";

    public PlacePrefabCommand(MapDocument document, int originX, int originY, PrefabFile prefab)
    {
        _document = document;
        _originX = originX;
        _originY = originY;
        _prefab = prefab;

        // Store the previous state of all affected tiles
        foreach (var tile in prefab.Tiles)
        {
            var mapX = originX + tile.X;
            var mapY = originY + tile.Y;

            var existingField = document.GetField(mapX, mapY);
            if (existingField != null)
            {
                _previousTiles.Add((mapX, mapY, (MapField)existingField.Clone()));
            }
        }
    }

    public void Execute()
    {
        foreach (var tile in _prefab.Tiles)
        {
            var mapX = _originX + tile.X;
            var mapY = _originY + tile.Y;

            var field = _document.GetField(mapX, mapY);
            if (field == null) continue;

            // Set sprite layers
            if (tile.Sprites.Length > 0) field.GroundSprite1 = tile.Sprites[0];
            if (tile.Sprites.Length > 1) field.GroundSprite2 = tile.Sprites[1];
            if (tile.Sprites.Length > 2) field.ForegroundSprite1 = tile.Sprites[2];
            if (tile.Sprites.Length > 3) field.ForegroundSprite2 = tile.Sprites[3];

            // Set flags
            field.Flags = (MapFlags)tile.Flags;
        }

        _document.IsModified = true;
    }

    public void Undo()
    {
        foreach (var (x, y, oldField) in _previousTiles)
        {
            var field = _document.GetField(x, y);
            field?.CopyFrom(oldField);
        }

        _document.IsModified = true;
    }
}
