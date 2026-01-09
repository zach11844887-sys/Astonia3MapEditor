namespace Astonia3.Editor.Core.Services.FileIO;

/// <summary>
/// Parser for Astonia 3 map file format.
/// Format is key-value pairs with field="X,Y" coordinates.
///
/// Example format:
/// field="0,0"
/// gsprite=12000
/// fsprite=21411
/// flag=MF_SIGHTBLOCK
/// flag=MF_MOVEBLOCK
///
/// field="1,0"
/// gsprite=12001
/// </summary>
public class MapFileParser
{
    /// <summary>
    /// Parse a map file content and yield key-value pairs.
    /// Handles quoted values and multiple flags per field.
    /// </summary>
    /// <param name="content">The full content of the map file</param>
    /// <returns>Enumerable of (key, value) tuples</returns>
    public IEnumerable<(string key, string value)> Parse(string content)
    {
        using var reader = new StringReader(content);
        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            // Skip empty lines and comments
            line = line.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#') || line.StartsWith("//"))
                continue;

            // Parse key=value format
            var equalsIndex = line.IndexOf('=');
            if (equalsIndex <= 0)
                continue;

            var key = line[..equalsIndex].Trim().ToLowerInvariant();
            var value = line[(equalsIndex + 1)..].Trim();

            // Remove quotes if present
            if (value.StartsWith('"') && value.EndsWith('"'))
            {
                value = value[1..^1];
            }

            yield return (key, value);
        }
    }

    /// <summary>
    /// Parse coordinates from a "X,Y" format string
    /// </summary>
    public static (int x, int y)? ParseCoordinates(string value)
    {
        var parts = value.Split(',');
        if (parts.Length != 2)
            return null;

        if (int.TryParse(parts[0].Trim(), out int x) &&
            int.TryParse(parts[1].Trim(), out int y))
        {
            return (x, y);
        }

        return null;
    }

    /// <summary>
    /// Parse an integer value, returning 0 on failure
    /// </summary>
    public static int ParseInt(string value)
    {
        return int.TryParse(value, out int result) ? result : 0;
    }

    /// <summary>
    /// Parse a hexadecimal value (with or without 0x prefix)
    /// </summary>
    public static uint ParseHex(string value)
    {
        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            value = value[2..];

        return uint.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out uint result)
            ? result
            : 0;
    }
}

/// <summary>
/// Writer for Astonia 3 map file format
/// </summary>
public class MapFileWriter
{
    private readonly StreamWriter _writer;

    public MapFileWriter(StreamWriter writer)
    {
        _writer = writer;
    }

    /// <summary>Write a field coordinate line</summary>
    public void WriteField(int x, int y)
    {
        _writer.WriteLine($"field=\"{x},{y}\"");
    }

    /// <summary>Write a gsprite value</summary>
    public void WriteGSprite(int value)
    {
        if (value != 0)
            _writer.WriteLine($"gsprite={value}");
    }

    /// <summary>Write an fsprite value</summary>
    public void WriteFSprite(int value)
    {
        if (value != 0)
            _writer.WriteLine($"fsprite={value}");
    }

    /// <summary>Write an item reference</summary>
    public void WriteItem(string? itemId)
    {
        if (!string.IsNullOrEmpty(itemId))
            _writer.WriteLine($"it={itemId}");
    }

    /// <summary>Write a character reference</summary>
    public void WriteCharacter(string? charId)
    {
        if (!string.IsNullOrEmpty(charId))
            _writer.WriteLine($"ch={charId}");
    }

    /// <summary>Write a flag value</summary>
    public void WriteFlag(string flagName)
    {
        _writer.WriteLine($"flag={flagName}");
    }

    /// <summary>Write an empty line (field separator)</summary>
    public void WriteEmptyLine()
    {
        _writer.WriteLine();
    }

    /// <summary>Flush the writer</summary>
    public void Flush()
    {
        _writer.Flush();
    }
}
