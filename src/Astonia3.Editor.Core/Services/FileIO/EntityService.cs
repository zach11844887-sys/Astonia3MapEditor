using System.Collections.ObjectModel;
using Astonia3.Editor.Core.Models.Entities;

namespace Astonia3.Editor.Core.Services.FileIO;

/// <summary>
/// Service for loading and managing character and item definitions.
/// </summary>
public interface IEntityService
{
    /// <summary>All loaded characters</summary>
    ReadOnlyCollection<CharacterDefinition> Characters { get; }

    /// <summary>All loaded items</summary>
    ReadOnlyCollection<ItemDefinition> Items { get; }

    /// <summary>Number of loaded characters</summary>
    int CharacterCount { get; }

    /// <summary>Number of loaded items</summary>
    int ItemCount { get; }

    /// <summary>Load all entity files from a zone folder</summary>
    Task<(int characters, int items)> LoadZoneFolderAsync(string folderPath, IProgress<string>? progress = null);

    /// <summary>Load a single .chr file</summary>
    Task<int> LoadCharacterFileAsync(string filePath);

    /// <summary>Load a single .itm file</summary>
    Task<int> LoadItemFileAsync(string filePath);

    /// <summary>Get a character by ID</summary>
    CharacterDefinition? GetCharacter(string id);

    /// <summary>Get an item by ID</summary>
    ItemDefinition? GetItem(string id);

    /// <summary>Search characters by name or ID</summary>
    IEnumerable<CharacterDefinition> SearchCharacters(string query);

    /// <summary>Search items by name or ID</summary>
    IEnumerable<ItemDefinition> SearchItems(string query);

    /// <summary>Clear all loaded entities</summary>
    void Clear();
}

/// <summary>
/// Implementation of entity service.
/// </summary>
public class EntityService : IEntityService
{
    private readonly List<CharacterDefinition> _characters = new();
    private readonly List<ItemDefinition> _items = new();
    private readonly Dictionary<string, CharacterDefinition> _characterIndex = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ItemDefinition> _itemIndex = new(StringComparer.OrdinalIgnoreCase);

    public ReadOnlyCollection<CharacterDefinition> Characters => _characters.AsReadOnly();
    public ReadOnlyCollection<ItemDefinition> Items => _items.AsReadOnly();
    public int CharacterCount => _characters.Count;
    public int ItemCount => _items.Count;

    public async Task<(int characters, int items)> LoadZoneFolderAsync(string folderPath, IProgress<string>? progress = null)
    {
        if (!Directory.Exists(folderPath))
            throw new DirectoryNotFoundException($"Zone folder not found: {folderPath}");

        int totalCharacters = 0;
        int totalItems = 0;

        // Find all .chr files
        var chrFiles = Directory.GetFiles(folderPath, "*.chr", SearchOption.AllDirectories);
        foreach (var file in chrFiles)
        {
            progress?.Report($"Loading {Path.GetFileName(file)}...");
            var count = await LoadCharacterFileAsync(file);
            totalCharacters += count;
        }

        // Find all .itm files
        var itmFiles = Directory.GetFiles(folderPath, "*.itm", SearchOption.AllDirectories);
        foreach (var file in itmFiles)
        {
            progress?.Report($"Loading {Path.GetFileName(file)}...");
            var count = await LoadItemFileAsync(file);
            totalItems += count;
        }

        // Also check for generic zone folder
        var parentFolder = Path.GetDirectoryName(folderPath);
        if (parentFolder != null)
        {
            var genericFolder = Path.Combine(parentFolder, "generic");
            if (Directory.Exists(genericFolder) && !folderPath.EndsWith("generic", StringComparison.OrdinalIgnoreCase))
            {
                var (gc, gi) = await LoadZoneFolderAsync(genericFolder, progress);
                totalCharacters += gc;
                totalItems += gi;
            }
        }

        return (totalCharacters, totalItems);
    }

    public Task<int> LoadCharacterFileAsync(string filePath)
    {
        return Task.Run(() =>
        {
            try
            {
                var characters = EntityFileParser.ParseCharacterFile(filePath);
                foreach (var character in characters)
                {
                    // Avoid duplicates - newer file wins
                    if (_characterIndex.TryGetValue(character.Id, out var existing))
                    {
                        _characters.Remove(existing);
                    }

                    _characters.Add(character);
                    _characterIndex[character.Id] = character;
                }
                return characters.Count;
            }
            catch (Exception)
            {
                // Log error but continue
                return 0;
            }
        });
    }

    public Task<int> LoadItemFileAsync(string filePath)
    {
        return Task.Run(() =>
        {
            try
            {
                var items = EntityFileParser.ParseItemFile(filePath);
                foreach (var item in items)
                {
                    // Avoid duplicates - newer file wins
                    if (_itemIndex.TryGetValue(item.Id, out var existing))
                    {
                        _items.Remove(existing);
                    }

                    _items.Add(item);
                    _itemIndex[item.Id] = item;
                }
                return items.Count;
            }
            catch (Exception)
            {
                // Log error but continue
                return 0;
            }
        });
    }

    public CharacterDefinition? GetCharacter(string id)
    {
        return _characterIndex.TryGetValue(id, out var character) ? character : null;
    }

    public ItemDefinition? GetItem(string id)
    {
        return _itemIndex.TryGetValue(id, out var item) ? item : null;
    }

    public IEnumerable<CharacterDefinition> SearchCharacters(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return _characters;

        query = query.Trim();

        return _characters.Where(c =>
            c.Id.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            c.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            c.Description.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    public IEnumerable<ItemDefinition> SearchItems(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return _items;

        query = query.Trim();

        return _items.Where(i =>
            i.Id.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            i.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            i.Description.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    public void Clear()
    {
        _characters.Clear();
        _items.Clear();
        _characterIndex.Clear();
        _itemIndex.Clear();
    }
}
