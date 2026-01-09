namespace Astonia3.Editor.Core.Models.Entities;

/// <summary>
/// Item flags from Astonia 3 (IF_* constants)
/// </summary>
[Flags]
public enum ItemFlags : uint
{
    None = 0,

    /// <summary>Item can be picked up</summary>
    Take = 1 << 0,

    /// <summary>Item is a weapon for right hand</summary>
    WnRHand = 1 << 1,

    /// <summary>Item is a weapon for left hand</summary>
    WnLHand = 1 << 2,

    /// <summary>Item is body armor</summary>
    WnBody = 1 << 3,

    /// <summary>Item is a helmet</summary>
    WnHead = 1 << 4,

    /// <summary>Item is a ring for right hand</summary>
    WnRRing = 1 << 5,

    /// <summary>Item is a ring for left hand</summary>
    WnLRing = 1 << 6,

    /// <summary>Item is an amulet</summary>
    WnAmulet = 1 << 7,

    /// <summary>Item is a cloak</summary>
    WnCloak = 1 << 8,

    /// <summary>Item is gloves</summary>
    WnGloves = 1 << 9,

    /// <summary>Item is boots</summary>
    WnBoots = 1 << 10,

    /// <summary>Item is a belt</summary>
    WnBelt = 1 << 11,

    /// <summary>Item is a shield</summary>
    WnShield = 1 << 12,

    /// <summary>Item blocks movement</summary>
    MoveBlock = 1 << 13,

    /// <summary>Item blocks sight</summary>
    SightBlock = 1 << 14,

    /// <summary>Item blocks sound</summary>
    SoundBlock = 1 << 15,

    /// <summary>Item can be used</summary>
    Use = 1 << 16,

    /// <summary>Item is a door</summary>
    Door = 1 << 17,

    /// <summary>Item triggers on step</summary>
    StepAction = 1 << 18,

    /// <summary>Item is money</summary>
    Money = 1 << 19,

    /// <summary>Item is a quest item</summary>
    Quest = 1 << 20,

    /// <summary>Item is unique</summary>
    Unique = 1 << 21,

    /// <summary>Item is hidden</summary>
    Hidden = 1 << 22,

    /// <summary>Item is labelled</summary>
    Labelled = 1 << 23
}

/// <summary>
/// Helper methods for item flags
/// </summary>
public static class ItemFlagsHelper
{
    private static readonly Dictionary<string, ItemFlags> FlagMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["IF_TAKE"] = ItemFlags.Take,
        ["IF_WNRHAND"] = ItemFlags.WnRHand,
        ["IF_WNLHAND"] = ItemFlags.WnLHand,
        ["IF_WNBODY"] = ItemFlags.WnBody,
        ["IF_WNHEAD"] = ItemFlags.WnHead,
        ["IF_WNRRING"] = ItemFlags.WnRRing,
        ["IF_WNLRING"] = ItemFlags.WnLRing,
        ["IF_WNAMULET"] = ItemFlags.WnAmulet,
        ["IF_WNCLOAK"] = ItemFlags.WnCloak,
        ["IF_WNGLOVES"] = ItemFlags.WnGloves,
        ["IF_WNBOOTS"] = ItemFlags.WnBoots,
        ["IF_WNBELT"] = ItemFlags.WnBelt,
        ["IF_WNSHIELD"] = ItemFlags.WnShield,
        ["IF_MOVEBLOCK"] = ItemFlags.MoveBlock,
        ["IF_SIGHTBLOCK"] = ItemFlags.SightBlock,
        ["IF_SOUNDBLOCK"] = ItemFlags.SoundBlock,
        ["IF_USE"] = ItemFlags.Use,
        ["IF_DOOR"] = ItemFlags.Door,
        ["IF_STEPACTION"] = ItemFlags.StepAction,
        ["IF_MONEY"] = ItemFlags.Money,
        ["IF_QUEST"] = ItemFlags.Quest,
        ["IF_UNIQUE"] = ItemFlags.Unique,
        ["IF_HIDDEN"] = ItemFlags.Hidden,
        ["IF_LABELLED"] = ItemFlags.Labelled
    };

    public static ItemFlags Parse(string flagName)
    {
        return FlagMap.TryGetValue(flagName, out var flag) ? flag : ItemFlags.None;
    }

    public static IEnumerable<string> GetFlagNames(ItemFlags flags)
    {
        foreach (var kvp in FlagMap)
        {
            if (flags.HasFlag(kvp.Value))
                yield return kvp.Key;
        }
    }
}
