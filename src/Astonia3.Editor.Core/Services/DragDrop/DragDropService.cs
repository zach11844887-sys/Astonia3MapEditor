using SkiaSharp;

namespace Astonia3.Editor.Core.Services.DragDrop;

/// <summary>
/// Type of payload being dragged
/// </summary>
public enum DragPayloadType
{
    None,
    Sprite,
    Prefab,
    Entity
}

/// <summary>
/// Data being dragged
/// </summary>
public class DragPayload
{
    /// <summary>Type of content being dragged</summary>
    public DragPayloadType Type { get; init; }

    /// <summary>Sprite ID if dragging a sprite</summary>
    public int? SpriteId { get; init; }

    /// <summary>Prefab ID if dragging a prefab</summary>
    public string? PrefabId { get; init; }

    /// <summary>Entity ID if dragging an entity</summary>
    public string? EntityId { get; init; }

    /// <summary>Entity type (Character or Item) if dragging entity</summary>
    public string? EntityType { get; init; }

    /// <summary>Preview image for the drag operation</summary>
    public SKBitmap? PreviewImage { get; init; }

    /// <summary>Width of the payload in tiles (1 for single sprite, >1 for prefab)</summary>
    public int TileWidth { get; init; } = 1;

    /// <summary>Height of the payload in tiles</summary>
    public int TileHeight { get; init; } = 1;

    /// <summary>Hotspot offset X (where the cursor is relative to the image)</summary>
    public int OffsetX { get; init; }

    /// <summary>Hotspot offset Y</summary>
    public int OffsetY { get; init; }

    /// <summary>Target layer for sprite placement (0-3)</summary>
    public int TargetLayer { get; set; }
}

/// <summary>
/// Event args for drag events
/// </summary>
public class DragEventArgs : EventArgs
{
    public DragPayload Payload { get; }
    public double ScreenX { get; set; }
    public double ScreenY { get; set; }
    public int TileX { get; set; }
    public int TileY { get; set; }
    public bool Cancelled { get; set; }

    public DragEventArgs(DragPayload payload)
    {
        Payload = payload;
    }
}

/// <summary>
/// Service for managing drag-and-drop operations across the editor
/// </summary>
public class DragDropService
{
    private DragPayload? _currentPayload;
    private double _currentX;
    private double _currentY;
    private int _currentTileX = -1;
    private int _currentTileY = -1;

    /// <summary>Current drag payload, or null if not dragging</summary>
    public DragPayload? CurrentPayload => _currentPayload;

    /// <summary>Whether a drag operation is in progress</summary>
    public bool IsDragging => _currentPayload != null;

    /// <summary>Current cursor X position in screen coordinates</summary>
    public double CurrentX => _currentX;

    /// <summary>Current cursor Y position in screen coordinates</summary>
    public double CurrentY => _currentY;

    /// <summary>Current tile X under the cursor</summary>
    public int CurrentTileX => _currentTileX;

    /// <summary>Current tile Y under the cursor</summary>
    public int CurrentTileY => _currentTileY;

    /// <summary>Fired when a drag operation starts</summary>
    public event EventHandler<DragEventArgs>? DragStarted;

    /// <summary>Fired when the drag position changes</summary>
    public event EventHandler<DragEventArgs>? DragMoved;

    /// <summary>Fired when a drag operation ends (drop or cancel)</summary>
    public event EventHandler<DragEventArgs>? DragEnded;

    /// <summary>Start dragging a sprite</summary>
    public void StartSpriteDrag(int spriteId, SKBitmap? preview, int offsetX = 0, int offsetY = 0, int targetLayer = 0)
    {
        _currentPayload = new DragPayload
        {
            Type = DragPayloadType.Sprite,
            SpriteId = spriteId,
            PreviewImage = preview,
            OffsetX = offsetX,
            OffsetY = offsetY,
            TargetLayer = targetLayer,
            TileWidth = 1,
            TileHeight = 1
        };

        DragStarted?.Invoke(this, new DragEventArgs(_currentPayload));
    }

    /// <summary>Start dragging a prefab</summary>
    public void StartPrefabDrag(string prefabId, SKBitmap? preview, int tileWidth, int tileHeight)
    {
        _currentPayload = new DragPayload
        {
            Type = DragPayloadType.Prefab,
            PrefabId = prefabId,
            PreviewImage = preview,
            TileWidth = tileWidth,
            TileHeight = tileHeight
        };

        DragStarted?.Invoke(this, new DragEventArgs(_currentPayload));
    }

    /// <summary>Start dragging an entity (character or item)</summary>
    public void StartEntityDrag(string entityId, string entityType, SKBitmap? preview)
    {
        _currentPayload = new DragPayload
        {
            Type = DragPayloadType.Entity,
            EntityId = entityId,
            EntityType = entityType,
            PreviewImage = preview,
            TileWidth = 1,
            TileHeight = 1
        };

        DragStarted?.Invoke(this, new DragEventArgs(_currentPayload));
    }

    /// <summary>Update the drag position</summary>
    public void UpdatePosition(double screenX, double screenY, int tileX, int tileY)
    {
        if (_currentPayload == null) return;

        _currentX = screenX;
        _currentY = screenY;
        _currentTileX = tileX;
        _currentTileY = tileY;

        var args = new DragEventArgs(_currentPayload)
        {
            ScreenX = screenX,
            ScreenY = screenY,
            TileX = tileX,
            TileY = tileY
        };

        DragMoved?.Invoke(this, args);
    }

    /// <summary>End the drag with a successful drop</summary>
    public void EndDrag(int tileX, int tileY)
    {
        if (_currentPayload == null) return;

        var args = new DragEventArgs(_currentPayload)
        {
            ScreenX = _currentX,
            ScreenY = _currentY,
            TileX = tileX,
            TileY = tileY,
            Cancelled = false
        };

        var payload = _currentPayload;
        _currentPayload = null;
        _currentTileX = -1;
        _currentTileY = -1;

        DragEnded?.Invoke(this, args);
    }

    /// <summary>Cancel the current drag operation</summary>
    public void CancelDrag()
    {
        if (_currentPayload == null) return;

        var args = new DragEventArgs(_currentPayload)
        {
            Cancelled = true
        };

        _currentPayload = null;
        _currentTileX = -1;
        _currentTileY = -1;

        DragEnded?.Invoke(this, args);
    }

    /// <summary>Set the target layer for sprite placement</summary>
    public void SetTargetLayer(int layer)
    {
        if (_currentPayload != null)
        {
            _currentPayload.TargetLayer = layer;
        }
    }
}
