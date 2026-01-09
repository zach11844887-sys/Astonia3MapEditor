namespace Astonia3.Editor.Core.Models.Entities;

/// <summary>
/// Represents a character/NPC definition from a .chr file.
/// </summary>
public class CharacterDefinition
{
    /// <summary>Unique identifier (e.g., "knight_castle_mage")</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Display name</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description text</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Sprite ID for rendering</summary>
    public int SpriteId { get; set; }

    /// <summary>Sound ID</summary>
    public int SoundId { get; set; }

    /// <summary>Character flags</summary>
    public CharacterFlags Flags { get; set; }

    /// <summary>AI driver number</summary>
    public int Driver { get; set; }

    /// <summary>AI driver arguments</summary>
    public string DriverArgs { get; set; } = string.Empty;

    /// <summary>Group membership</summary>
    public int Group { get; set; }

    /// <summary>Character class</summary>
    public int Class { get; set; }

    /// <summary>Respawn time in seconds</summary>
    public int RespawnTime { get; set; }

    /// <summary>Character stats (V_* values)</summary>
    public Dictionary<string, int> Stats { get; set; } = new();

    /// <summary>Equipment worn (WN_* = item reference)</summary>
    public Dictionary<string, string> Equipment { get; set; } = new();

    /// <summary>Items carried</summary>
    public List<string> Items { get; set; } = new();

    /// <summary>Spells known</summary>
    public List<string> Spells { get; set; } = new();

    /// <summary>Gold drop probability (0-100)</summary>
    public int GoldProbability { get; set; }

    /// <summary>Base gold drop amount</summary>
    public int GoldBase { get; set; }

    /// <summary>Random gold drop amount</summary>
    public int GoldRandom { get; set; }

    /// <summary>Special drop probability (0-100)</summary>
    public int SpecialProbability { get; set; }

    /// <summary>Special drop strength</summary>
    public int SpecialStrength { get; set; }

    /// <summary>Whether stats are balanced</summary>
    public bool Balanced { get; set; }

    /// <summary>Source file path</summary>
    public string SourceFile { get; set; } = string.Empty;

    /// <summary>Line number in source file</summary>
    public int SourceLine { get; set; }

    // Common stats accessors
    public int HP => Stats.GetValueOrDefault("V_HP", 0);
    public int Endurance => Stats.GetValueOrDefault("V_ENDURANCE", 0);
    public int Mana => Stats.GetValueOrDefault("V_MANA", 0);
    public int Wisdom => Stats.GetValueOrDefault("V_WIS", 0);
    public int Intelligence => Stats.GetValueOrDefault("V_INT", 0);
    public int Agility => Stats.GetValueOrDefault("V_AGI", 0);
    public int Strength => Stats.GetValueOrDefault("V_STR", 0);

    public override string ToString()
    {
        return $"{Id}: {Name} (Sprite: {SpriteId})";
    }
}
