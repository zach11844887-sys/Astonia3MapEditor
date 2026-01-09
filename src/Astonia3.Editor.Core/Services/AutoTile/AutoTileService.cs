using System.Text.Json;
using Astonia3.Editor.Core.Models.AutoTile;
using Astonia3.Editor.Core.Models.Map;

namespace Astonia3.Editor.Core.Services.AutoTile;

/// <summary>
/// Service for managing auto-tile sets and applying auto-tile logic.
/// </summary>
public class AutoTileService
{
    private readonly List<AutoTileSet> _tileSets = new();
    private string? _projectPath;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>All loaded auto-tile sets</summary>
    public IReadOnlyList<AutoTileSet> TileSets => _tileSets;

    /// <summary>Currently selected auto-tile set for painting</summary>
    public AutoTileSet? SelectedTileSet { get; set; }

    /// <summary>Fired when tile sets change</summary>
    public event EventHandler? TileSetsChanged;

    /// <summary>
    /// Load auto-tile sets from a project folder.
    /// </summary>
    public async Task LoadTileSetsAsync(string projectPath)
    {
        _projectPath = projectPath;
        _tileSets.Clear();

        var autoTileFolder = Path.Combine(projectPath, "autotiles");
        if (!Directory.Exists(autoTileFolder))
        {
            Directory.CreateDirectory(autoTileFolder);
            // Create some default presets
            await CreateDefaultPresetsAsync(autoTileFolder);
        }

        var files = Directory.GetFiles(autoTileFolder, "*.autotile.json");
        foreach (var file in files)
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var tileSet = JsonSerializer.Deserialize<AutoTileSet>(json, JsonOptions);
                if (tileSet != null)
                {
                    _tileSets.Add(tileSet);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load auto-tile {file}: {ex.Message}");
            }
        }

        TileSetsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Save an auto-tile set.
    /// </summary>
    public async Task SaveTileSetAsync(AutoTileSet tileSet)
    {
        if (_projectPath == null) return;

        var autoTileFolder = Path.Combine(_projectPath, "autotiles");
        if (!Directory.Exists(autoTileFolder))
        {
            Directory.CreateDirectory(autoTileFolder);
        }

        var filePath = Path.Combine(autoTileFolder, $"{tileSet.Id}.autotile.json");
        var json = JsonSerializer.Serialize(tileSet, JsonOptions);
        await File.WriteAllTextAsync(filePath, json);

        if (!_tileSets.Contains(tileSet))
        {
            _tileSets.Add(tileSet);
        }

        TileSetsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Calculate the appropriate sprite for a tile based on neighbors.
    /// </summary>
    public int GetSpriteForPosition(MapDocument document, int x, int y, AutoTileSet tileSet)
    {
        var mask = GetNeighborMask(document, x, y, tileSet);
        return tileSet.Sprites[(int)mask];
    }

    /// <summary>
    /// Check which neighbors have the same terrain type.
    /// </summary>
    public NeighborMask GetNeighborMask(MapDocument document, int x, int y, AutoTileSet tileSet)
    {
        var mask = NeighborMask.None;

        // Check each cardinal direction
        if (IsSameTerrain(document, x, y - 1, tileSet)) mask |= NeighborMask.North;
        if (IsSameTerrain(document, x + 1, y, tileSet)) mask |= NeighborMask.East;
        if (IsSameTerrain(document, x, y + 1, tileSet)) mask |= NeighborMask.South;
        if (IsSameTerrain(document, x - 1, y, tileSet)) mask |= NeighborMask.West;

        return mask;
    }

    /// <summary>
    /// Check if a tile belongs to the same terrain type.
    /// </summary>
    private bool IsSameTerrain(MapDocument document, int x, int y, AutoTileSet tileSet)
    {
        if (!document.IsInBounds(x, y)) return false;

        var field = document.GetField(x, y);
        if (field == null) return false;

        int spriteId = GetSpriteFromLayer(field, tileSet.Layer);

        // Check if the sprite is any of the terrain's sprites
        return tileSet.Sprites.Contains(spriteId) || spriteId == tileSet.InteriorSprite;
    }

    /// <summary>
    /// Update all neighboring tiles after placing a tile.
    /// </summary>
    public void UpdateNeighbors(MapDocument document, int x, int y, AutoTileSet tileSet, Action<int, int, int> setSprite)
    {
        // Update the 4 cardinal neighbors
        var neighbors = new[] { (x, y - 1), (x + 1, y), (x, y + 1), (x - 1, y) };

        foreach (var (nx, ny) in neighbors)
        {
            if (!document.IsInBounds(nx, ny)) continue;

            var field = document.GetField(nx, ny);
            if (field == null) continue;

            int currentSprite = GetSpriteFromLayer(field, tileSet.Layer);

            // Only update if the neighbor has the same terrain
            if (tileSet.Sprites.Contains(currentSprite) || currentSprite == tileSet.InteriorSprite)
            {
                int newSprite = GetSpriteForPosition(document, nx, ny, tileSet);
                setSprite(nx, ny, newSprite);
            }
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

    private async Task CreateDefaultPresetsAsync(string folder)
    {
        // Create a simple grass preset as an example
        var grass = new AutoTileSet
        {
            Id = "grass_example",
            Name = "Grass (Example)",
            Category = "Terrain",
            Layer = 0,
            PreviewColor = 0xFF228B22, // Forest green
            // Users should replace these with actual sprite IDs
            InteriorSprite = 1
        };

        // All sprites set to 1 as a placeholder
        for (int i = 0; i < 16; i++)
        {
            grass.Sprites[i] = 1;
        }

        var filePath = Path.Combine(folder, "grass_example.autotile.json");
        var json = JsonSerializer.Serialize(grass, JsonOptions);
        await File.WriteAllTextAsync(filePath, json);
    }
}
