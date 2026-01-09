namespace Astonia3.Editor.Core.Models.Map;

/// <summary>
/// Represents a single field/tile in the map.
/// Based on MFIELD struct from Astonia 3 edit.h:
/// struct mfield {
///     unsigned int flags;
///     int sprite[4];  // [0]=gsprite1, [1]=gsprite2, [2]=fsprite1, [3]=fsprite2
///     EITEM *itm;
///     ECHAR *chr;
///     unsigned int ex_flags;
/// }
/// </summary>
public class MapField : ICloneable
{
    /// <summary>Map flags (MF_MOVEBLOCK, MF_SIGHTBLOCK, etc.)</summary>
    public MapFlags Flags { get; set; } = MapFlags.None;

    /// <summary>Ground sprite layer 1 (lower 16 bits of gsprite)</summary>
    public int GroundSprite1 { get; set; }

    /// <summary>Ground sprite layer 2 (upper 16 bits of gsprite)</summary>
    public int GroundSprite2 { get; set; }

    /// <summary>Foreground sprite layer 1 (lower 16 bits of fsprite)</summary>
    public int ForegroundSprite1 { get; set; }

    /// <summary>Foreground sprite layer 2 (upper 16 bits of fsprite)</summary>
    public int ForegroundSprite2 { get; set; }

    /// <summary>Item unique identifier (references .itm file)</summary>
    public string? ItemUniqueId { get; set; }

    /// <summary>Character unique identifier (references .chr file)</summary>
    public string? CharacterUniqueId { get; set; }

    /// <summary>Extended flags for editor use (not saved to file)</summary>
    public EditorFlags ExtendedFlags { get; set; } = EditorFlags.None;

    /// <summary>Combined gsprite value as stored in map file</summary>
    public int CombinedGSprite
    {
        get => GroundSprite1 | (GroundSprite2 << 16);
        set
        {
            GroundSprite1 = value & 0xFFFF;
            GroundSprite2 = (value >> 16) & 0xFFFF;
        }
    }

    /// <summary>Combined fsprite value as stored in map file</summary>
    public int CombinedFSprite
    {
        get => ForegroundSprite1 | (ForegroundSprite2 << 16);
        set
        {
            ForegroundSprite1 = value & 0xFFFF;
            ForegroundSprite2 = (value >> 16) & 0xFFFF;
        }
    }

    /// <summary>Check if this field has no data (all default values)</summary>
    public bool IsEmpty =>
        Flags == MapFlags.None &&
        GroundSprite1 == 0 && GroundSprite2 == 0 &&
        ForegroundSprite1 == 0 && ForegroundSprite2 == 0 &&
        string.IsNullOrEmpty(ItemUniqueId) &&
        string.IsNullOrEmpty(CharacterUniqueId);

    /// <summary>Check if this field has any sprites</summary>
    public bool HasSprites =>
        GroundSprite1 != 0 || GroundSprite2 != 0 ||
        ForegroundSprite1 != 0 || ForegroundSprite2 != 0;

    /// <summary>Check if this field has any entities</summary>
    public bool HasEntities =>
        !string.IsNullOrEmpty(ItemUniqueId) ||
        !string.IsNullOrEmpty(CharacterUniqueId);

    /// <summary>Create a deep copy of this field</summary>
    public object Clone()
    {
        return new MapField
        {
            Flags = this.Flags,
            GroundSprite1 = this.GroundSprite1,
            GroundSprite2 = this.GroundSprite2,
            ForegroundSprite1 = this.ForegroundSprite1,
            ForegroundSprite2 = this.ForegroundSprite2,
            ItemUniqueId = this.ItemUniqueId,
            CharacterUniqueId = this.CharacterUniqueId,
            ExtendedFlags = this.ExtendedFlags
        };
    }

    /// <summary>Copy values from another field</summary>
    public void CopyFrom(MapField other)
    {
        Flags = other.Flags;
        GroundSprite1 = other.GroundSprite1;
        GroundSprite2 = other.GroundSprite2;
        ForegroundSprite1 = other.ForegroundSprite1;
        ForegroundSprite2 = other.ForegroundSprite2;
        ItemUniqueId = other.ItemUniqueId;
        CharacterUniqueId = other.CharacterUniqueId;
        ExtendedFlags = other.ExtendedFlags;
    }

    /// <summary>Clear all field data to default values</summary>
    public void Clear()
    {
        Flags = MapFlags.None;
        GroundSprite1 = 0;
        GroundSprite2 = 0;
        ForegroundSprite1 = 0;
        ForegroundSprite2 = 0;
        ItemUniqueId = null;
        CharacterUniqueId = null;
        ExtendedFlags = EditorFlags.None;
    }

    /// <summary>Check if this field equals another (for change detection)</summary>
    public bool Equals(MapField? other)
    {
        if (other is null) return false;
        return Flags == other.Flags &&
               GroundSprite1 == other.GroundSprite1 &&
               GroundSprite2 == other.GroundSprite2 &&
               ForegroundSprite1 == other.ForegroundSprite1 &&
               ForegroundSprite2 == other.ForegroundSprite2 &&
               ItemUniqueId == other.ItemUniqueId &&
               CharacterUniqueId == other.CharacterUniqueId;
    }

    public override bool Equals(object? obj) => Equals(obj as MapField);

    public override int GetHashCode() => HashCode.Combine(
        Flags, GroundSprite1, GroundSprite2,
        ForegroundSprite1, ForegroundSprite2,
        ItemUniqueId, CharacterUniqueId);
}

/// <summary>
/// Editor-specific flags (not saved to map files)
/// </summary>
[Flags]
public enum EditorFlags : uint
{
    None = 0,

    /// <summary>Tile is currently selected</summary>
    Selected = 1 << 0,

    /// <summary>Tile is highlighted (hover)</summary>
    Highlighted = 1 << 1,

    /// <summary>Tile has been modified since last save</summary>
    Modified = 1 << 2,

    /// <summary>Tile is part of clipboard copy</summary>
    Copied = 1 << 3,

    /// <summary>Tile is not part of selection (used for sparse clipboard)</summary>
    NotInSelection = 1 << 4
}
