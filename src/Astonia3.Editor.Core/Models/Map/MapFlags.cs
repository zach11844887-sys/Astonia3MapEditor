namespace Astonia3.Editor.Core.Models.Map;

/// <summary>
/// Map tile flags - matches MF_* definitions from Astonia 3 server.h
/// </summary>
[Flags]
public enum MapFlags : uint
{
    None = 0,

    /// <summary>MF_MOVEBLOCK - Cannot walk through this tile</summary>
    MoveBlock = 1 << 0,

    /// <summary>MF_SIGHTBLOCK - Blocks line of sight</summary>
    SightBlock = 1 << 1,

    /// <summary>MF_INDOORS - Indoor area (no weather effects)</summary>
    Indoors = 1 << 2,

    /// <summary>MF_RESTAREA - Safe zone for resting</summary>
    RestArea = 1 << 3,

    /// <summary>MF_SOUNDBLOCK - Blocks sound propagation</summary>
    SoundBlock = 1 << 4,

    /// <summary>MF_SHOUTBLOCK - Blocks ALL sounds including shouts</summary>
    ShoutBlock = 1 << 5,

    /// <summary>MF_CLAN - Clan area, allows kills during clan wars</summary>
    Clan = 1 << 6,

    /// <summary>MF_ARENA - Anyone may kill anyone (PvP zone)</summary>
    Arena = 1 << 7,

    /// <summary>MF_PEACE - No fighting allowed at all</summary>
    Peace = 1 << 8,

    /// <summary>MF_NEUTRAL - NPCs won't attack peaceful characters</summary>
    Neutral = 1 << 9,

    /// <summary>MF_FIRETHRU - Fireball flies through MF_MOVEBLOCK tiles</summary>
    FireThru = 1 << 10,

    /// <summary>MF_SLOWDEATH - Players take damage on this tile (drowning, lava)</summary>
    SlowDeath = 1 << 11,

    /// <summary>MF_NOLIGHT - No light from characters or items</summary>
    NoLight = 1 << 12,

    /// <summary>MF_NOMAGIC - No magic or stat bonuses work here</summary>
    NoMagic = 1 << 13,

    /// <summary>MF_UNDERWATER - Tile is underwater</summary>
    Underwater = 1 << 14,

    /// <summary>MF_NOREGEN - No health/mana regeneration</summary>
    NoRegen = 1 << 15,

    /// <summary>MF_RES2 - Reserved for future use</summary>
    Reserved2 = 1 << 16
}

/// <summary>
/// Human-readable flag info for UI display
/// </summary>
public record FlagInfo(string Letter, string Name, string Description, MapFlags Mask);

/// <summary>
/// Helper class for working with map flags
/// </summary>
public static class MapFlagsHelper
{
    /// <summary>
    /// All available flags with display information
    /// Matches eflags[] array from edit.c
    /// </summary>
    public static readonly FlagInfo[] AllFlags =
    [
        new("M", "MF_MOVEBLOCK", "Blocks movement", MapFlags.MoveBlock),
        new("S", "MF_SIGHTBLOCK", "Blocks line of sight", MapFlags.SightBlock),
        new("I", "MF_INDOORS", "Indoor area", MapFlags.Indoors),
        new("R", "MF_RESTAREA", "Rest/safe area", MapFlags.RestArea),
        new("D", "MF_SOUNDBLOCK", "Blocks sound", MapFlags.SoundBlock),
        new("T", "MF_SHOUTBLOCK", "Blocks all sounds", MapFlags.ShoutBlock),
        new("C", "MF_CLAN", "Clan territory", MapFlags.Clan),
        new("A", "MF_ARENA", "PvP arena", MapFlags.Arena),
        new("P", "MF_PEACE", "No fighting zone", MapFlags.Peace),
        new("N", "MF_NEUTRAL", "NPCs non-hostile", MapFlags.Neutral),
        new("F", "MF_FIRETHRU", "Fireballs pass through", MapFlags.FireThru),
        new("H", "MF_SLOWDEATH", "Damage over time", MapFlags.SlowDeath),
        new("L", "MF_NOLIGHT", "No light allowed", MapFlags.NoLight),
        new("G", "MF_NOMAGIC", "Magic disabled", MapFlags.NoMagic),
        new("U", "MF_UNDERWATER", "Underwater tile", MapFlags.Underwater),
        new("O", "MF_NOREGEN", "No regeneration", MapFlags.NoRegen),
        new("2", "MF_RES2", "Reserved", MapFlags.Reserved2)
    ];

    /// <summary>
    /// Parse a flag name string to its enum value
    /// </summary>
    public static MapFlags ParseFlag(string flagName)
    {
        var flag = AllFlags.FirstOrDefault(f =>
            f.Name.Equals(flagName, StringComparison.OrdinalIgnoreCase));
        return flag?.Mask ?? MapFlags.None;
    }

    /// <summary>
    /// Get all active flag names for a flags value
    /// </summary>
    public static IEnumerable<string> GetActiveFlags(MapFlags flags)
    {
        foreach (var flag in AllFlags)
        {
            if (flags.HasFlag(flag.Mask))
                yield return flag.Name;
        }
    }

    /// <summary>
    /// Get short letter codes for active flags (for compact display)
    /// </summary>
    public static string GetFlagLetters(MapFlags flags)
    {
        return string.Concat(AllFlags.Where(f => flags.HasFlag(f.Mask)).Select(f => f.Letter));
    }
}
