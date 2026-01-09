using System.Text.RegularExpressions;
using Astonia3.Editor.Core.Models.Entities;

namespace Astonia3.Editor.Core.Services.FileIO;

/// <summary>
/// Parser for Astonia 3 entity definition files (.chr and .itm).
/// Format: identifier followed by key=value pairs, terminated by semicolon.
/// </summary>
public static class EntityFileParser
{
    // Regex patterns
    private static readonly Regex IdentifierPattern = new(@"^([a-zA-Z_][a-zA-Z0-9_]*)\s*:\s*$", RegexOptions.Compiled);
    private static readonly Regex QuotedValuePattern = new(@"^(\w+)\s*=\s*""([^""]*)""\s*$", RegexOptions.Compiled);
    private static readonly Regex SimpleValuePattern = new(@"^(\w+)\s*=\s*(\S+)\s*$", RegexOptions.Compiled);
    private static readonly Regex FlagPattern = new(@"^flag\s*=\s*(\w+)\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Parse all character definitions from a .chr file.
    /// </summary>
    public static List<CharacterDefinition> ParseCharacterFile(string filePath)
    {
        var characters = new List<CharacterDefinition>();
        var lines = File.ReadAllLines(filePath);

        CharacterDefinition? current = null;
        int startLine = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();

            // Skip empty lines and comments
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            // Check for entry terminator
            if (line == ";")
            {
                if (current != null)
                {
                    current.SourceFile = filePath;
                    current.SourceLine = startLine + 1;
                    characters.Add(current);
                    current = null;
                }
                continue;
            }

            // Check for new identifier
            var idMatch = IdentifierPattern.Match(line);
            if (idMatch.Success)
            {
                // Save previous entry if exists
                if (current != null)
                {
                    current.SourceFile = filePath;
                    current.SourceLine = startLine + 1;
                    characters.Add(current);
                }

                current = new CharacterDefinition { Id = idMatch.Groups[1].Value };
                startLine = i;
                continue;
            }

            // Parse property if we have a current entry
            if (current != null)
            {
                ParseCharacterProperty(current, line);
            }
        }

        // Don't forget the last entry
        if (current != null)
        {
            current.SourceFile = filePath;
            current.SourceLine = startLine + 1;
            characters.Add(current);
        }

        return characters;
    }

    /// <summary>
    /// Parse all item definitions from a .itm file.
    /// </summary>
    public static List<ItemDefinition> ParseItemFile(string filePath)
    {
        var items = new List<ItemDefinition>();
        var lines = File.ReadAllLines(filePath);

        ItemDefinition? current = null;
        int startLine = 0;
        string? pendingModIndex = null;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();

            // Skip empty lines and comments
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            // Check for entry terminator
            if (line == ";")
            {
                if (current != null)
                {
                    current.SourceFile = filePath;
                    current.SourceLine = startLine + 1;
                    items.Add(current);
                    current = null;
                    pendingModIndex = null;
                }
                continue;
            }

            // Check for new identifier
            var idMatch = IdentifierPattern.Match(line);
            if (idMatch.Success)
            {
                // Save previous entry if exists
                if (current != null)
                {
                    current.SourceFile = filePath;
                    current.SourceLine = startLine + 1;
                    items.Add(current);
                }

                current = new ItemDefinition { Id = idMatch.Groups[1].Value };
                startLine = i;
                pendingModIndex = null;
                continue;
            }

            // Parse property if we have a current entry
            if (current != null)
            {
                pendingModIndex = ParseItemProperty(current, line, pendingModIndex);
            }
        }

        // Don't forget the last entry
        if (current != null)
        {
            current.SourceFile = filePath;
            current.SourceLine = startLine + 1;
            items.Add(current);
        }

        return items;
    }

    private static void ParseCharacterProperty(CharacterDefinition character, string line)
    {
        // Check for flag
        var flagMatch = FlagPattern.Match(line);
        if (flagMatch.Success)
        {
            character.Flags |= CharacterFlagsHelper.Parse(flagMatch.Groups[1].Value);
            return;
        }

        // Check for quoted value
        var quotedMatch = QuotedValuePattern.Match(line);
        if (quotedMatch.Success)
        {
            var key = quotedMatch.Groups[1].Value.ToUpperInvariant();
            var value = quotedMatch.Groups[2].Value;

            switch (key)
            {
                case "NAME":
                    character.Name = value;
                    break;
                case "DESCRIPTION":
                    character.Description = value;
                    break;
                case "ARG":
                    character.DriverArgs = value;
                    break;
            }
            return;
        }

        // Check for simple value
        var simpleMatch = SimpleValuePattern.Match(line);
        if (simpleMatch.Success)
        {
            var key = simpleMatch.Groups[1].Value.ToUpperInvariant();
            var value = simpleMatch.Groups[2].Value;

            // Try to parse as integer
            if (int.TryParse(value, out int intValue))
            {
                switch (key)
                {
                    case "SPRITE":
                        character.SpriteId = intValue;
                        break;
                    case "SOUND":
                        character.SoundId = intValue;
                        break;
                    case "DRIVER":
                        character.Driver = intValue;
                        break;
                    case "GROUP":
                        character.Group = intValue;
                        break;
                    case "CLASS":
                        character.Class = intValue;
                        break;
                    case "RESPAWN":
                        character.RespawnTime = intValue;
                        break;
                    case "GOLD_PROB":
                        character.GoldProbability = intValue;
                        break;
                    case "GOLD_BASE":
                        character.GoldBase = intValue;
                        break;
                    case "GOLD_RANDOM":
                        character.GoldRandom = intValue;
                        break;
                    case "SPECIAL_PROB":
                        character.SpecialProbability = intValue;
                        break;
                    case "SPECIAL_STRENGTH":
                        character.SpecialStrength = intValue;
                        break;
                    case "BALANCED":
                        character.Balanced = intValue != 0;
                        break;
                    default:
                        // Check for stat (V_*)
                        if (key.StartsWith("V_"))
                        {
                            character.Stats[key] = intValue;
                        }
                        break;
                }
            }
            else
            {
                // String value
                switch (key)
                {
                    case "ITEM":
                        character.Items.Add(value);
                        break;
                    case "SPELL":
                        character.Spells.Add(value);
                        break;
                    default:
                        // Check for equipment (WN_*)
                        if (key.StartsWith("WN_"))
                        {
                            character.Equipment[key] = value;
                        }
                        break;
                }
            }
        }
    }

    private static string? ParseItemProperty(ItemDefinition item, string line, string? pendingModIndex)
    {
        // Check for flag
        var flagMatch = FlagPattern.Match(line);
        if (flagMatch.Success)
        {
            item.Flags |= ItemFlagsHelper.Parse(flagMatch.Groups[1].Value);
            return pendingModIndex;
        }

        // Check for quoted value
        var quotedMatch = QuotedValuePattern.Match(line);
        if (quotedMatch.Success)
        {
            var key = quotedMatch.Groups[1].Value.ToUpperInvariant();
            var value = quotedMatch.Groups[2].Value;

            switch (key)
            {
                case "NAME":
                    item.Name = value;
                    break;
                case "DESCRIPTION":
                    item.Description = value;
                    break;
                case "ARG":
                    item.DriverArgs = value;
                    break;
            }
            return pendingModIndex;
        }

        // Check for simple value
        var simpleMatch = SimpleValuePattern.Match(line);
        if (simpleMatch.Success)
        {
            var key = simpleMatch.Groups[1].Value.ToUpperInvariant();
            var value = simpleMatch.Groups[2].Value;

            // Try to parse as integer
            if (int.TryParse(value, out int intValue))
            {
                switch (key)
                {
                    case "SPRITE":
                        item.SpriteId = intValue;
                        break;
                    case "VALUE":
                        item.Value = intValue;
                        break;
                    case "DRIVER":
                        item.Driver = intValue;
                        break;
                    case "QUALITY":
                        item.Quality = intValue;
                        break;
                    case "COMPLEXITY":
                        item.Complexity = intValue;
                        break;
                    case "MOD_VALUE":
                        if (!string.IsNullOrEmpty(pendingModIndex))
                        {
                            item.Modifiers.Add(new ItemModifier
                            {
                                StatName = pendingModIndex,
                                Value = intValue
                            });
                            return null;
                        }
                        break;
                }
            }
            else
            {
                switch (key)
                {
                    case "ID":
                        item.UniqueId = value;
                        break;
                    case "MOD_INDEX":
                        // Store for the next MOD_VALUE line
                        return value;
                }
            }
        }

        return pendingModIndex;
    }
}
