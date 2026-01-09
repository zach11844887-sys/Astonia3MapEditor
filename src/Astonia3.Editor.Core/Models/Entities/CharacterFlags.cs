namespace Astonia3.Editor.Core.Models.Entities;

/// <summary>
/// Character flags from Astonia 3 (CF_* constants)
/// </summary>
[Flags]
public enum CharacterFlags : uint
{
    None = 0,

    /// <summary>Character is currently alive</summary>
    Alive = 1 << 0,

    /// <summary>Character cannot be attacked</summary>
    NoAttack = 1 << 1,

    /// <summary>Character is immortal (cannot die)</summary>
    Immortal = 1 << 2,

    /// <summary>Character has a quest</summary>
    Quest = 1 << 3,

    /// <summary>Character is a quest item giver</summary>
    QuestItem = 1 << 4,

    /// <summary>Character is undead</summary>
    Undead = 1 << 5,

    /// <summary>Character respawns after death</summary>
    Respawn = 1 << 6,

    /// <summary>Character is male</summary>
    Male = 1 << 7,

    /// <summary>Character has infrared vision</summary>
    Infrared = 1 << 8,

    /// <summary>Character has a name displayed</summary>
    HasName = 1 << 9,

    /// <summary>Character is a player</summary>
    Player = 1 << 10,

    /// <summary>Character is usable (can be interacted with)</summary>
    Usable = 1 << 11,

    /// <summary>Character is invisible</summary>
    Invisible = 1 << 12,

    /// <summary>Character is a shopkeeper</summary>
    Shopkeeper = 1 << 13,

    /// <summary>Character offers training</summary>
    Trainer = 1 << 14,

    /// <summary>Character can teleport</summary>
    Teleporter = 1 << 15
}

/// <summary>
/// Helper methods for character flags
/// </summary>
public static class CharacterFlagsHelper
{
    private static readonly Dictionary<string, CharacterFlags> FlagMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CF_ALIVE"] = CharacterFlags.Alive,
        ["CF_NOATTACK"] = CharacterFlags.NoAttack,
        ["CF_IMMORTAL"] = CharacterFlags.Immortal,
        ["CF_QUEST"] = CharacterFlags.Quest,
        ["CF_QUESTITEM"] = CharacterFlags.QuestItem,
        ["CF_UNDEAD"] = CharacterFlags.Undead,
        ["CF_RESPAWN"] = CharacterFlags.Respawn,
        ["CF_MALE"] = CharacterFlags.Male,
        ["CF_INFRARED"] = CharacterFlags.Infrared,
        ["CF_HASNAME"] = CharacterFlags.HasName,
        ["CF_PLAYER"] = CharacterFlags.Player,
        ["CF_USABLE"] = CharacterFlags.Usable,
        ["CF_INVISIBLE"] = CharacterFlags.Invisible,
        ["CF_SHOPKEEPER"] = CharacterFlags.Shopkeeper,
        ["CF_TRAINER"] = CharacterFlags.Trainer,
        ["CF_TELEPORTER"] = CharacterFlags.Teleporter
    };

    public static CharacterFlags Parse(string flagName)
    {
        return FlagMap.TryGetValue(flagName, out var flag) ? flag : CharacterFlags.None;
    }

    public static IEnumerable<string> GetFlagNames(CharacterFlags flags)
    {
        foreach (var kvp in FlagMap)
        {
            if (flags.HasFlag(kvp.Value))
                yield return kvp.Key;
        }
    }
}
