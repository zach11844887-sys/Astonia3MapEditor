using Astonia3.Editor.Core.Models.Map;

namespace Astonia3.Editor.Core.Services.FileIO;

/// <summary>
/// Implementation of map file loading and saving.
/// Supports the Astonia 3 .map file format.
/// </summary>
public class MapFileService : IMapFileService
{
    /// <inheritdoc/>
    public async Task<MapDocument> LoadAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Map file not found: {filePath}");

        var document = new MapDocument
        {
            FilePath = filePath
        };

        var content = await File.ReadAllTextAsync(filePath);
        var parser = new MapFileParser();

        int currentX = 0;
        int currentY = 0;
        MapField? currentField = null;

        foreach (var (key, value) in parser.Parse(content))
        {
            switch (key)
            {
                case "field":
                    // Parse field coordinates
                    var coords = MapFileParser.ParseCoordinates(value);
                    if (coords.HasValue)
                    {
                        currentX = coords.Value.x;
                        currentY = coords.Value.y;
                        currentField = document.GetField(currentX, currentY);
                    }
                    break;

                case "gsprite":
                    if (currentField != null)
                    {
                        currentField.CombinedGSprite = MapFileParser.ParseInt(value);
                    }
                    break;

                case "fsprite":
                    if (currentField != null)
                    {
                        currentField.CombinedFSprite = MapFileParser.ParseInt(value);
                    }
                    break;

                case "it":
                    if (currentField != null)
                    {
                        currentField.ItemUniqueId = value;
                    }
                    break;

                case "ch":
                    if (currentField != null)
                    {
                        currentField.CharacterUniqueId = value;
                    }
                    break;

                case "flag":
                    if (currentField != null)
                    {
                        var flag = MapFlagsHelper.ParseFlag(value);
                        currentField.Flags |= flag;
                    }
                    break;

                case "origin":
                    // Handle origin offset for older map formats
                    var originCoords = MapFileParser.ParseCoordinates(value);
                    if (originCoords.HasValue)
                    {
                        document.ViewOffsetX = originCoords.Value.x;
                        document.ViewOffsetY = originCoords.Value.y;
                    }
                    break;
            }
        }

        document.IsLoaded = true;
        document.IsModified = false;

        // Try to find associated .chr and .itm files in the same directory
        LoadAssociatedFiles(document);

        return document;
    }

    /// <inheritdoc/>
    public async Task SaveAsync(MapDocument document)
    {
        if (string.IsNullOrEmpty(document.FilePath))
            throw new InvalidOperationException("Document has no file path. Use SaveAsAsync instead.");

        await SaveAsAsync(document, document.FilePath);
    }

    /// <inheritdoc/>
    public async Task SaveAsAsync(MapDocument document, string filePath)
    {
        // Ensure directory exists
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fileStream = File.Create(filePath);
        await using var streamWriter = new StreamWriter(fileStream);
        var writer = new MapFileWriter(streamWriter);

        // Write each non-empty field
        foreach (var (x, y, field) in document.EnumerateNonEmptyFields())
        {
            // Write field coordinate
            writer.WriteField(x, y);

            // Write sprites
            if (field.CombinedGSprite != 0)
                writer.WriteGSprite(field.CombinedGSprite);

            if (field.CombinedFSprite != 0)
                writer.WriteFSprite(field.CombinedFSprite);

            // Write entity references
            writer.WriteItem(field.ItemUniqueId);
            writer.WriteCharacter(field.CharacterUniqueId);

            // Write all active flags
            foreach (var flagName in MapFlagsHelper.GetActiveFlags(field.Flags))
            {
                writer.WriteFlag(flagName);
            }

            // Add blank line between fields
            writer.WriteEmptyLine();
        }

        writer.Flush();

        document.FilePath = filePath;
        document.IsModified = false;
    }

    /// <inheritdoc/>
    public MapDocument CreateNew(int width = MapDocument.DefaultWidth, int height = MapDocument.DefaultHeight)
    {
        return new MapDocument(width, height)
        {
            FilePath = "Untitled.map",
            IsModified = false,
            IsLoaded = true
        };
    }

    /// <summary>
    /// Find and register associated .chr and .itm files in the same directory
    /// </summary>
    private void LoadAssociatedFiles(MapDocument document)
    {
        var directory = Path.GetDirectoryName(document.FilePath);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            return;

        var baseName = Path.GetFileNameWithoutExtension(document.FilePath);

        // Find .chr files
        foreach (var chrFile in Directory.GetFiles(directory, "*.chr"))
        {
            document.CharacterFiles.Add(chrFile);
        }

        // Find .itm files
        foreach (var itmFile in Directory.GetFiles(directory, "*.itm"))
        {
            document.ItemFiles.Add(itmFile);
        }
    }
}
