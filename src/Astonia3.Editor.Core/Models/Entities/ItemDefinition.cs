namespace Astonia3.Editor.Core.Models.Entities;

/// <summary>
/// Represents an item definition from a .itm file.
/// </summary>
public class ItemDefinition
{
    /// <summary>Unique identifier (e.g., "knight_teleport")</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Display name</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description text</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Sprite ID for rendering</summary>
    public int SpriteId { get; set; }

    /// <summary>Item flags</summary>
    public ItemFlags Flags { get; set; }

    /// <summary>Value in gold</summary>
    public int Value { get; set; }

    /// <summary>Item driver number</summary>
    public int Driver { get; set; }

    /// <summary>Driver arguments</summary>
    public string DriverArgs { get; set; } = string.Empty;

    /// <summary>Unique ID for keys/doors</summary>
    public string UniqueId { get; set; } = string.Empty;

    /// <summary>Item quality</summary>
    public int Quality { get; set; }

    /// <summary>Item complexity</summary>
    public int Complexity { get; set; }

    /// <summary>Stat modifiers (mod_index -> mod_value)</summary>
    public List<ItemModifier> Modifiers { get; set; } = new();

    /// <summary>Source file path</summary>
    public string SourceFile { get; set; } = string.Empty;

    /// <summary>Line number in source file</summary>
    public int SourceLine { get; set; }

    // Flag helpers
    public bool CanTake => Flags.HasFlag(ItemFlags.Take);
    public bool BlocksMovement => Flags.HasFlag(ItemFlags.MoveBlock);
    public bool BlocksSight => Flags.HasFlag(ItemFlags.SightBlock);
    public bool IsUsable => Flags.HasFlag(ItemFlags.Use);
    public bool IsDoor => Flags.HasFlag(ItemFlags.Door);
    public bool IsMoney => Flags.HasFlag(ItemFlags.Money);
    public bool IsQuest => Flags.HasFlag(ItemFlags.Quest);

    public bool IsEquippable => Flags.HasFlag(ItemFlags.WnRHand) ||
                                 Flags.HasFlag(ItemFlags.WnLHand) ||
                                 Flags.HasFlag(ItemFlags.WnBody) ||
                                 Flags.HasFlag(ItemFlags.WnHead) ||
                                 Flags.HasFlag(ItemFlags.WnRRing) ||
                                 Flags.HasFlag(ItemFlags.WnLRing) ||
                                 Flags.HasFlag(ItemFlags.WnAmulet) ||
                                 Flags.HasFlag(ItemFlags.WnCloak) ||
                                 Flags.HasFlag(ItemFlags.WnGloves) ||
                                 Flags.HasFlag(ItemFlags.WnBoots) ||
                                 Flags.HasFlag(ItemFlags.WnBelt) ||
                                 Flags.HasFlag(ItemFlags.WnShield);

    public override string ToString()
    {
        return $"{Id}: {Name} (Sprite: {SpriteId})";
    }
}

/// <summary>
/// Represents a stat modifier on an item.
/// </summary>
public class ItemModifier
{
    /// <summary>The stat being modified (e.g., "V_STEALTH")</summary>
    public string StatName { get; set; } = string.Empty;

    /// <summary>The modifier value</summary>
    public int Value { get; set; }

    public override string ToString()
    {
        var sign = Value >= 0 ? "+" : "";
        return $"{StatName} {sign}{Value}";
    }
}
