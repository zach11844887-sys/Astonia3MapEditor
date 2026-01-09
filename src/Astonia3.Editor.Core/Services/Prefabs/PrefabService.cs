using System.Text.Json;
using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Models.Prefabs;
using SkiaSharp;

namespace Astonia3.Editor.Core.Services.Prefabs;

/// <summary>
/// Service for managing prefabs (saved tile arrangements).
/// </summary>
public class PrefabService
{
    private readonly List<Prefab> _prefabs = [];
    private readonly Dictionary<string, PrefabFile> _loadedPrefabs = [];
    private string? _projectPath;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>All loaded prefabs</summary>
    public IReadOnlyList<Prefab> Prefabs => _prefabs;

    /// <summary>Available categories</summary>
    public IReadOnlyList<string> Categories => _prefabs
        .Select(p => p.Category)
        .Distinct()
        .OrderBy(c => c)
        .ToList();

    /// <summary>Get prefabs grouped by category</summary>
    public IReadOnlyList<PrefabCategory> CategorizedPrefabs => Categories
        .Select(c => new PrefabCategory
        {
            Name = c,
            Prefabs = _prefabs.Where(p => p.Category == c).ToList()
        })
        .ToList();

    /// <summary>Fired when prefabs are loaded or changed</summary>
    public event EventHandler? PrefabsChanged;

    /// <summary>
    /// Load prefabs from a project folder.
    /// </summary>
    public async Task LoadPrefabsAsync(string projectPath)
    {
        _projectPath = projectPath;
        _prefabs.Clear();
        _loadedPrefabs.Clear();

        var prefabsFolder = Path.Combine(projectPath, "prefabs");
        if (!Directory.Exists(prefabsFolder))
        {
            Directory.CreateDirectory(prefabsFolder);
            PrefabsChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        // Find all .prefab.json files
        var prefabFiles = Directory.GetFiles(prefabsFolder, "*.prefab.json", SearchOption.AllDirectories);

        foreach (var file in prefabFiles)
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var prefabFile = JsonSerializer.Deserialize<PrefabFile>(json, JsonOptions);

                if (prefabFile?.Info != null)
                {
                    // Set the ID based on filename if not set
                    if (string.IsNullOrEmpty(prefabFile.Info.Id))
                    {
                        prefabFile.Info.Id = Path.GetFileNameWithoutExtension(file).Replace(".prefab", "");
                    }

                    // Set category from folder name if not set
                    var parentFolder = Path.GetDirectoryName(file);
                    if (parentFolder != null && parentFolder != prefabsFolder)
                    {
                        var categoryName = Path.GetFileName(parentFolder);
                        if (string.IsNullOrEmpty(prefabFile.Info.Category) || prefabFile.Info.Category == "Uncategorized")
                        {
                            prefabFile.Info.Category = categoryName;
                        }
                    }

                    _prefabs.Add(prefabFile.Info);
                    _loadedPrefabs[prefabFile.Info.Id] = prefabFile;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load prefab {file}: {ex.Message}");
            }
        }

        PrefabsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Get the full prefab data for a prefab ID.
    /// </summary>
    public async Task<PrefabFile?> LoadPrefabDataAsync(string prefabId)
    {
        if (_loadedPrefabs.TryGetValue(prefabId, out var cached))
        {
            return cached;
        }

        if (_projectPath == null) return null;

        var prefab = _prefabs.FirstOrDefault(p => p.Id == prefabId);
        if (prefab == null) return null;

        var filePath = GetPrefabFilePath(prefab);
        if (!File.Exists(filePath)) return null;

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            var prefabFile = JsonSerializer.Deserialize<PrefabFile>(json, JsonOptions);
            if (prefabFile != null)
            {
                _loadedPrefabs[prefabId] = prefabFile;
            }
            return prefabFile;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Create a prefab from a selection in a map document.
    /// </summary>
    public async Task<Prefab> CreateFromSelectionAsync(
        MapDocument document,
        int startX, int startY,
        int endX, int endY,
        string name,
        string category)
    {
        if (_projectPath == null)
            throw new InvalidOperationException("No project path set. Load prefabs first.");

        // Normalize coordinates
        var minX = Math.Min(startX, endX);
        var maxX = Math.Max(startX, endX);
        var minY = Math.Min(startY, endY);
        var maxY = Math.Max(startY, endY);

        var width = maxX - minX + 1;
        var height = maxY - minY + 1;

        // Generate unique ID
        var id = GenerateId(name);

        var prefab = new Prefab
        {
            Id = id,
            Name = name,
            Category = category,
            Width = width,
            Height = height,
            CreatedAt = DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow
        };

        var tiles = new List<PrefabTileData>();

        // Extract tile data from the selection
        for (var y = minY; y <= maxY; y++)
        {
            for (var x = minX; x <= maxX; x++)
            {
                var field = document.GetField(x, y);
                if (field == null) continue;

                // Only include tiles that have content
                if (field.GroundSprite1 == 0 && field.GroundSprite2 == 0 &&
                    field.ForegroundSprite1 == 0 && field.ForegroundSprite2 == 0 &&
                    field.Flags == 0)
                {
                    continue;
                }

                tiles.Add(new PrefabTileData
                {
                    X = x - minX,
                    Y = y - minY,
                    Sprites =
                    [
                        field.GroundSprite1,
                        field.GroundSprite2,
                        field.ForegroundSprite1,
                        field.ForegroundSprite2
                    ],
                    Flags = (uint)field.Flags
                });
            }
        }

        var prefabFile = new PrefabFile
        {
            Version = "1.0",
            Info = prefab,
            Tiles = tiles
        };

        // Save the prefab
        await SavePrefabAsync(prefabFile);

        // Add to the list
        _prefabs.Add(prefab);
        _loadedPrefabs[id] = prefabFile;

        PrefabsChanged?.Invoke(this, EventArgs.Empty);

        return prefab;
    }

    /// <summary>
    /// Save a prefab to disk.
    /// </summary>
    public async Task SavePrefabAsync(PrefabFile prefabFile)
    {
        if (_projectPath == null)
            throw new InvalidOperationException("No project path set.");

        prefabFile.Info.ModifiedAt = DateTime.UtcNow;

        var filePath = GetPrefabFilePath(prefabFile.Info);
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(prefabFile, JsonOptions);
        await File.WriteAllTextAsync(filePath, json);

        _loadedPrefabs[prefabFile.Info.Id] = prefabFile;
    }

    /// <summary>
    /// Delete a prefab.
    /// </summary>
    public async Task DeletePrefabAsync(string prefabId)
    {
        var prefab = _prefabs.FirstOrDefault(p => p.Id == prefabId);
        if (prefab == null) return;

        var filePath = GetPrefabFilePath(prefab);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        // Delete thumbnail if exists
        if (!string.IsNullOrEmpty(prefab.ThumbnailPath))
        {
            var thumbPath = Path.Combine(_projectPath!, "prefabs", prefab.ThumbnailPath);
            if (File.Exists(thumbPath))
            {
                File.Delete(thumbPath);
            }
        }

        _prefabs.Remove(prefab);
        _loadedPrefabs.Remove(prefabId);

        await Task.CompletedTask;
        PrefabsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Rename a prefab.
    /// </summary>
    public async Task RenamePrefabAsync(string prefabId, string newName)
    {
        var prefab = _prefabs.FirstOrDefault(p => p.Id == prefabId);
        if (prefab == null) return;

        if (_loadedPrefabs.TryGetValue(prefabId, out var prefabFile))
        {
            prefab.Name = newName;
            prefabFile.Info.Name = newName;
            await SavePrefabAsync(prefabFile);
        }

        PrefabsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Generate a thumbnail for a prefab.
    /// </summary>
    public SKBitmap? GenerateThumbnail(PrefabFile prefabFile, ISpriteService spriteService, int size = 96)
    {
        if (prefabFile.Tiles.Count == 0) return null;

        var info = prefabFile.Info;

        // Calculate the bounds needed for rendering
        const int tileWidth = 40;
        const int tileHeight = 20;

        // Calculate isometric bounds
        var isoWidth = (info.Width + info.Height) * tileWidth / 2;
        var isoHeight = (info.Width + info.Height) * tileHeight / 2;

        // Add padding for sprites that extend beyond tile bounds
        var padding = 100;
        var bitmapWidth = isoWidth + padding * 2;
        var bitmapHeight = isoHeight + padding * 2;

        using var bitmap = new SKBitmap(bitmapWidth, bitmapHeight);
        using var canvas = new SKCanvas(bitmap);

        canvas.Clear(SKColors.Transparent);

        // Calculate offset to center the prefab
        var offsetX = padding + (info.Height - 1) * tileWidth / 2;
        var offsetY = padding;

        // Render tiles in correct order (back to front)
        foreach (var tile in prefabFile.Tiles.OrderBy(t => t.X + t.Y).ThenBy(t => t.Y))
        {
            var screenX = offsetX + (tile.X - tile.Y) * tileWidth / 2;
            var screenY = offsetY + (tile.X + tile.Y) * tileHeight / 2;

            // Render each layer
            for (var layer = 0; layer < 4; layer++)
            {
                var spriteId = tile.Sprites[layer];
                if (spriteId == 0) continue;

                var sprite = spriteService.GetSprite(spriteId);
                if (sprite?.Bitmap == null) continue;

                var drawX = screenX - sprite.OffsetX;
                var drawY = screenY - sprite.OffsetY;

                canvas.DrawBitmap(sprite.Bitmap, drawX, drawY);
            }
        }

        // Scale to thumbnail size
        var scaled = new SKBitmap(size, size);
        using (var scaledCanvas = new SKCanvas(scaled))
        {
            scaledCanvas.Clear(SKColors.Transparent);

            // Calculate scale to fit
            var scaleX = (float)size / bitmapWidth;
            var scaleY = (float)size / bitmapHeight;
            var scale = Math.Min(scaleX, scaleY) * 0.9f; // 90% to add some margin

            var destWidth = bitmapWidth * scale;
            var destHeight = bitmapHeight * scale;
            var destX = (size - destWidth) / 2;
            var destY = (size - destHeight) / 2;

            var destRect = new SKRect(destX, destY, destX + destWidth, destY + destHeight);
            scaledCanvas.DrawBitmap(bitmap, destRect);
        }

        return scaled;
    }

    /// <summary>
    /// Save a thumbnail for a prefab.
    /// </summary>
    public async Task SaveThumbnailAsync(Prefab prefab, SKBitmap thumbnail)
    {
        if (_projectPath == null) return;

        var thumbFileName = $"{prefab.Id}.thumb.png";
        var categoryFolder = Path.Combine(_projectPath, "prefabs", prefab.Category);

        if (!Directory.Exists(categoryFolder))
        {
            Directory.CreateDirectory(categoryFolder);
        }

        var thumbPath = Path.Combine(categoryFolder, thumbFileName);

        using var image = SKImage.FromBitmap(thumbnail);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        await using var stream = File.OpenWrite(thumbPath);
        data.SaveTo(stream);

        prefab.ThumbnailPath = Path.Combine(prefab.Category, thumbFileName);

        // Update the prefab file
        if (_loadedPrefabs.TryGetValue(prefab.Id, out var prefabFile))
        {
            prefabFile.Info.ThumbnailPath = prefab.ThumbnailPath;
            await SavePrefabAsync(prefabFile);
        }
    }

    /// <summary>
    /// Load a thumbnail for a prefab.
    /// </summary>
    public SKBitmap? LoadThumbnail(Prefab prefab)
    {
        if (_projectPath == null || string.IsNullOrEmpty(prefab.ThumbnailPath))
            return null;

        var thumbPath = Path.Combine(_projectPath, "prefabs", prefab.ThumbnailPath);
        if (!File.Exists(thumbPath)) return null;

        try
        {
            return SKBitmap.Decode(thumbPath);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Search prefabs by name or tags.
    /// </summary>
    public IEnumerable<Prefab> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return _prefabs;

        var lowerQuery = query.ToLowerInvariant();

        return _prefabs.Where(p =>
            p.Name.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase) ||
            p.Category.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase) ||
            p.Description.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase) ||
            p.Tags.Any(t => t.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase))
        );
    }

    private string GetPrefabFilePath(Prefab prefab)
    {
        var categoryFolder = Path.Combine(_projectPath!, "prefabs", prefab.Category);
        return Path.Combine(categoryFolder, $"{prefab.Id}.prefab.json");
    }

    private string GenerateId(string name)
    {
        // Convert name to a valid ID (lowercase, underscores)
        var baseId = new string(name.ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '_')
            .ToArray())
            .Trim('_');

        // Ensure uniqueness
        var id = baseId;
        var counter = 1;
        while (_prefabs.Any(p => p.Id == id))
        {
            id = $"{baseId}_{counter}";
            counter++;
        }

        return id;
    }
}

/// <summary>
/// Interface for sprite access (to avoid circular dependency).
/// </summary>
public interface ISpriteService
{
    Models.Sprites.Sprite? GetSprite(int id);
}
