using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Astonia3.Editor.Core.Models.Map;

/// <summary>
/// Represents a complete map document with all tiles.
/// Based on MFILE struct from Astonia 3 edit.h.
/// Default map size is 256x256 as per Astonia 3 standard.
/// </summary>
public class MapDocument : INotifyPropertyChanged
{
    public const int DefaultWidth = 256;
    public const int DefaultHeight = 256;

    private string _filePath = string.Empty;
    private string? _remotePath;
    private bool _isModified;
    private bool _isLoaded;
    private int _viewOffsetX;
    private int _viewOffsetY;
    private float _zoom = 1.0f;

    /// <summary>Full file path to the map file</summary>
    public string FilePath
    {
        get => _filePath;
        set => SetField(ref _filePath, value);
    }

    /// <summary>Remote server path (if downloaded from server via SFTP)</summary>
    public string? RemotePath
    {
        get => _remotePath;
        set => SetField(ref _remotePath, value);
    }

    /// <summary>Whether this file was downloaded from a remote server</summary>
    public bool IsRemote => !string.IsNullOrEmpty(RemotePath);

    /// <summary>File name only (without path)</summary>
    public string FileName => Path.GetFileName(FilePath);

    /// <summary>Map width in tiles</summary>
    public int Width { get; private set; } = DefaultWidth;

    /// <summary>Map height in tiles</summary>
    public int Height { get; private set; } = DefaultHeight;

    /// <summary>Array of all map fields (tiles)</summary>
    public MapField[] Fields { get; private set; }

    /// <summary>Whether the document has unsaved changes</summary>
    public bool IsModified
    {
        get => _isModified;
        set => SetField(ref _isModified, value);
    }

    /// <summary>Whether the document has been loaded from a file</summary>
    public bool IsLoaded
    {
        get => _isLoaded;
        set => SetField(ref _isLoaded, value);
    }

    /// <summary>Current viewport X offset (for scrolling)</summary>
    public int ViewOffsetX
    {
        get => _viewOffsetX;
        set => SetField(ref _viewOffsetX, value);
    }

    /// <summary>Current viewport Y offset (for scrolling)</summary>
    public int ViewOffsetY
    {
        get => _viewOffsetY;
        set => SetField(ref _viewOffsetY, value);
    }

    /// <summary>Current zoom level (1.0 = 100%)</summary>
    public float Zoom
    {
        get => _zoom;
        set => SetField(ref _zoom, Math.Clamp(value, 0.25f, 4.0f));
    }

    /// <summary>Associated character definition files</summary>
    public List<string> CharacterFiles { get; } = [];

    /// <summary>Associated item definition files</summary>
    public List<string> ItemFiles { get; } = [];

    /// <summary>Total number of non-empty fields</summary>
    public int NonEmptyFieldCount => Fields.Count(f => !f.IsEmpty);

    public MapDocument() : this(DefaultWidth, DefaultHeight)
    {
    }

    public MapDocument(int width, int height)
    {
        Width = width;
        Height = height;
        Fields = new MapField[Width * Height];

        // Initialize all fields
        for (int i = 0; i < Fields.Length; i++)
        {
            Fields[i] = new MapField();
        }
    }

    /// <summary>Get a field at the specified coordinates</summary>
    /// <param name="x">X coordinate (0 to Width-1)</param>
    /// <param name="y">Y coordinate (0 to Height-1)</param>
    /// <returns>The field at the coordinates, or null if out of bounds</returns>
    public MapField? GetField(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return null;
        return Fields[x + y * Width];
    }

    /// <summary>Set a field at the specified coordinates</summary>
    /// <param name="x">X coordinate (0 to Width-1)</param>
    /// <param name="y">Y coordinate (0 to Height-1)</param>
    /// <param name="field">The field data to set</param>
    /// <returns>True if successful, false if out of bounds</returns>
    public bool SetField(int x, int y, MapField field)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return false;

        Fields[x + y * Width] = field;
        IsModified = true;
        return true;
    }

    /// <summary>Check if coordinates are within map bounds</summary>
    public bool IsInBounds(int x, int y)
    {
        return x >= 0 && y >= 0 && x < Width && y < Height;
    }

    /// <summary>Get the index into the Fields array for given coordinates</summary>
    public int GetIndex(int x, int y)
    {
        return x + y * Width;
    }

    /// <summary>Get coordinates from a Fields array index</summary>
    public (int x, int y) GetCoordinates(int index)
    {
        return (index % Width, index / Width);
    }

    /// <summary>Resize the map (destructive - clears data outside new bounds)</summary>
    public void Resize(int newWidth, int newHeight)
    {
        var newFields = new MapField[newWidth * newHeight];

        for (int i = 0; i < newFields.Length; i++)
        {
            newFields[i] = new MapField();
        }

        // Copy existing data that fits within new bounds
        int copyWidth = Math.Min(Width, newWidth);
        int copyHeight = Math.Min(Height, newHeight);

        for (int y = 0; y < copyHeight; y++)
        {
            for (int x = 0; x < copyWidth; x++)
            {
                var oldField = GetField(x, y);
                if (oldField != null)
                {
                    newFields[x + y * newWidth].CopyFrom(oldField);
                }
            }
        }

        Width = newWidth;
        Height = newHeight;
        Fields = newFields;
        IsModified = true;
    }

    /// <summary>Clear all fields to default values</summary>
    public void Clear()
    {
        foreach (var field in Fields)
        {
            field.Clear();
        }
        IsModified = true;
    }

    /// <summary>Iterate over all fields with coordinates</summary>
    public IEnumerable<(int x, int y, MapField field)> EnumerateFields()
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                yield return (x, y, Fields[x + y * Width]);
            }
        }
    }

    /// <summary>Iterate over all non-empty fields with coordinates</summary>
    public IEnumerable<(int x, int y, MapField field)> EnumerateNonEmptyFields()
    {
        return EnumerateFields().Where(f => !f.field.IsEmpty);
    }

    #region INotifyPropertyChanged

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    #endregion

    /// <summary>Returns the file name for display purposes</summary>
    public override string ToString() => FileName;
}
