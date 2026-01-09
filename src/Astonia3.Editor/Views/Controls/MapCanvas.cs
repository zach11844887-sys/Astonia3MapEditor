using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using SkiaSharp;
using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Rendering;
using Astonia3.Editor.Core.Services.Sprites;
using Astonia3.Editor.Core.Services.DragDrop;
using Astonia3.Editor.Views.Panels;
using MapRenderOptions = Astonia3.Editor.Core.Rendering.RenderOptions;

namespace Astonia3.Editor.Views.Controls;

/// <summary>
/// Custom Avalonia control for rendering the isometric map using SkiaSharp.
/// Handles mouse input for panning, zooming, and tile interaction.
/// </summary>
public class MapCanvas : Control
{
    private MapRenderer? _renderer;
    private IPakFileService? _spriteService;

    // Render state
    private float _scrollX = 0;
    private float _scrollY = 0;
    private float _zoom = 1.0f;
    private int _hoveredTileX = -1;
    private int _hoveredTileY = -1;

    // Render throttling
    private DateTime _lastRenderRequest = DateTime.MinValue;
    private bool _renderPending = false;
    private const int RenderThrottleMs = 16; // ~60fps max

    // Mouse interaction state
    private bool _isPanning = false;
    private Point _lastMousePosition;

    // Drag-drop state
    private bool _isDragOver = false;
    private int _dragTileX = -1;
    private int _dragTileY = -1;
    private DragPayload? _currentDragPayload;

    #region Dependency Properties

    public static readonly StyledProperty<MapDocument?> DocumentProperty =
        AvaloniaProperty.Register<MapCanvas, MapDocument?>(nameof(Document));

    public MapDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public static readonly StyledProperty<float> ZoomProperty =
        AvaloniaProperty.Register<MapCanvas, float>(nameof(Zoom), 1.0f);

    public float Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, Math.Clamp(value, 0.25f, 4.0f));
    }

    public static readonly StyledProperty<bool> ShowGridProperty =
        AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowGrid), false);

    public bool ShowGrid
    {
        get => GetValue(ShowGridProperty);
        set => SetValue(ShowGridProperty, value);
    }

    public static readonly StyledProperty<bool> ShowFlagOverlayProperty =
        AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowFlagOverlay), false);

    public bool ShowFlagOverlay
    {
        get => GetValue(ShowFlagOverlayProperty);
        set => SetValue(ShowFlagOverlayProperty, value);
    }

    public static readonly StyledProperty<bool> Layer0VisibleProperty =
        AvaloniaProperty.Register<MapCanvas, bool>(nameof(Layer0Visible), true);

    public bool Layer0Visible
    {
        get => GetValue(Layer0VisibleProperty);
        set => SetValue(Layer0VisibleProperty, value);
    }

    public static readonly StyledProperty<bool> Layer1VisibleProperty =
        AvaloniaProperty.Register<MapCanvas, bool>(nameof(Layer1Visible), true);

    public bool Layer1Visible
    {
        get => GetValue(Layer1VisibleProperty);
        set => SetValue(Layer1VisibleProperty, value);
    }

    public static readonly StyledProperty<bool> Layer2VisibleProperty =
        AvaloniaProperty.Register<MapCanvas, bool>(nameof(Layer2Visible), true);

    public bool Layer2Visible
    {
        get => GetValue(Layer2VisibleProperty);
        set => SetValue(Layer2VisibleProperty, value);
    }

    public static readonly StyledProperty<bool> Layer3VisibleProperty =
        AvaloniaProperty.Register<MapCanvas, bool>(nameof(Layer3Visible), true);

    public bool Layer3Visible
    {
        get => GetValue(Layer3VisibleProperty);
        set => SetValue(Layer3VisibleProperty, value);
    }

    public static readonly StyledProperty<bool> ShowCollisionOverlayProperty =
        AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowCollisionOverlay), false);

    public bool ShowCollisionOverlay
    {
        get => GetValue(ShowCollisionOverlayProperty);
        set => SetValue(ShowCollisionOverlayProperty, value);
    }

    #endregion

    #region Events

    public event EventHandler<TileEventArgs>? TileHovered;
    public event EventHandler<TileMouseEventArgs>? TileMouseDown;
    public event EventHandler<TileMouseEventArgs>? TileMouseUp;
    public event EventHandler<TileEventArgs>? TileMouseMove;
    public event EventHandler<float>? ZoomChanged;
    public event EventHandler<ViewportEventArgs>? ViewportChanged;
    public event EventHandler<SpritePlacedEventArgs>? SpritePlaced;
    public event EventHandler<PrefabPlacedEventArgs>? PrefabPlaced;

    #endregion

    // Track mouse button states
    private bool _isLeftButtonDown = false;
    private bool _isRightButtonDown = false;

    public MapCanvas()
    {
        ClipToBounds = true;
        Focusable = true;

        // Subscribe to property changes
        this.GetObservable(DocumentProperty).Subscribe(_ => InvalidateVisual());
        this.GetObservable(ZoomProperty).Subscribe(z =>
        {
            _zoom = z;
            InvalidateVisual();
            ZoomChanged?.Invoke(this, z);
        });
        this.GetObservable(ShowGridProperty).Subscribe(_ =>
        {
            if (_renderer != null) _renderer.ShowGrid = ShowGrid;
            InvalidateVisual();
        });
        this.GetObservable(ShowFlagOverlayProperty).Subscribe(_ =>
        {
            if (_renderer != null) _renderer.ShowFlagOverlay = ShowFlagOverlay;
            InvalidateVisual();
        });

        // Subscribe to drag-drop events
        SpriteBrowserView.DragDropService.DragStarted += OnDragStarted;
        SpriteBrowserView.DragDropService.DragEnded += OnDragEnded;
    }

    private void OnDragStarted(object? sender, Core.Services.DragDrop.DragEventArgs e)
    {
        _isDragOver = true;
        _currentDragPayload = e.Payload;
        RequestRender();
    }

    private void OnDragEnded(object? sender, Core.Services.DragDrop.DragEventArgs e)
    {
        if (e.Cancelled)
        {
            _isDragOver = false;
            _currentDragPayload = null;
            _dragTileX = -1;
            _dragTileY = -1;
            RequestRender();
            return;
        }

        // Handle the drop
        if (_currentDragPayload != null && _dragTileX >= 0 && _dragTileY >= 0)
        {
            HandleDrop(_dragTileX, _dragTileY, _currentDragPayload);
        }

        _isDragOver = false;
        _currentDragPayload = null;
        _dragTileX = -1;
        _dragTileY = -1;
        RequestRender();
    }

    private void HandleDrop(int tileX, int tileY, DragPayload payload)
    {
        if (Document == null) return;

        switch (payload.Type)
        {
            case DragPayloadType.Sprite when payload.SpriteId.HasValue:
                SpritePlaced?.Invoke(this, new SpritePlacedEventArgs(
                    tileX, tileY, payload.SpriteId.Value, payload.TargetLayer
                ));
                break;

            case DragPayloadType.Entity when !string.IsNullOrEmpty(payload.EntityId):
                // TODO: Handle entity drop
                break;

            case DragPayloadType.Prefab when !string.IsNullOrEmpty(payload.PrefabId):
                PrefabPlaced?.Invoke(this, new PrefabPlacedEventArgs(
                    tileX, tileY, payload.PrefabId
                ));
                break;
        }
    }

    public void Initialize(IPakFileService spriteService)
    {
        _spriteService = spriteService;
        _renderer = new MapRenderer(spriteService);
        InvalidateVisual();
    }

    /// <summary>
    /// Throttled invalidation to prevent excessive redraws during rapid updates
    /// </summary>
    private void RequestRender()
    {
        var now = DateTime.UtcNow;
        var elapsed = (now - _lastRenderRequest).TotalMilliseconds;

        if (elapsed >= RenderThrottleMs)
        {
            _lastRenderRequest = now;
            _renderPending = false;
            InvalidateVisual();
        }
        else if (!_renderPending)
        {
            _renderPending = true;
            var delay = RenderThrottleMs - (int)elapsed;
            Dispatcher.UIThread.InvokeAsync(async () =>
            {
                await Task.Delay(delay);
                if (_renderPending)
                {
                    _renderPending = false;
                    _lastRenderRequest = DateTime.UtcNow;
                    InvalidateVisual();
                }
            });
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        // Draw a background first using standard Avalonia drawing
        // This ensures something is visible even if SkiaSharp fails
        context.FillRectangle(
            new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A)),
            new Rect(0, 0, bounds.Width, bounds.Height));

        // Use custom drawing operation for SkiaSharp
        try
        {
            context.Custom(new MapCanvasDrawOperation(
                new Rect(0, 0, bounds.Width, bounds.Height),
                this
            ));
        }
        catch (Exception ex)
        {
            // If SkiaSharp rendering fails, draw fallback text
            var formattedText = new FormattedText(
                $"Render error: {ex.Message}",
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                Typeface.Default,
                14,
                Brushes.Red);

            context.DrawText(formattedText, new Point(10, 30));
        }
    }

    private void RenderMap(SKCanvas canvas, Rect bounds)
    {
        RenderMapWithState(canvas, bounds, Document, _scrollX, _scrollY, _zoom, _hoveredTileX, _hoveredTileY, ShowGrid, ShowFlagOverlay);
    }

    private void RenderMapWithState(SKCanvas canvas, Rect bounds, MapDocument? document,
        float scrollX, float scrollY, float zoom, int hoveredTileX, int hoveredTileY,
        bool showGrid, bool showFlagOverlay)
    {
        if (_renderer == null || document == null)
        {
            // Draw placeholder
            canvas.Clear(new SKColor(0x1A, 0x1A, 0x1A));

            using var paint = new SKPaint
            {
                Color = new SKColor(0x50, 0x50, 0x50),
                TextSize = 20,
                IsAntialias = true,
                TextAlign = SKTextAlign.Center
            };

            // Show which is null
            string msg = _renderer == null ? "Renderer is null" : "Document is null";
            canvas.DrawText(
                msg,
                (float)bounds.Width / 2,
                (float)bounds.Height / 2,
                paint
            );
            return;
        }

        // Update renderer settings using captured values
        _renderer.ShowGrid = showGrid;
        _renderer.ShowFlagOverlay = showFlagOverlay;
        _renderer.ShowGroundLayer1 = Layer0Visible;
        _renderer.ShowGroundLayer2 = Layer1Visible;
        _renderer.ShowForegroundLayer1 = Layer2Visible;
        _renderer.ShowForegroundLayer2 = Layer3Visible;
        _renderer.ShowCollisionOverlay = ShowCollisionOverlay;

        // Create render options
        var options = new MapRenderOptions
        {
            ViewportWidth = (float)bounds.Width,
            ViewportHeight = (float)bounds.Height,
            ScrollX = scrollX,
            ScrollY = scrollY,
            Zoom = zoom,
            HoveredTileX = hoveredTileX,
            HoveredTileY = hoveredTileY
        };

        // Render the map
        _renderer.Render(canvas, document, options);
    }

    #region Mouse Handling

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();

        var point = e.GetCurrentPoint(this);
        _lastMousePosition = point.Position;

        if (point.Properties.IsMiddleButtonPressed)
        {
            // Middle button - start panning
            _isPanning = true;
            e.Pointer.Capture(this);
        }
        else if (point.Properties.IsRightButtonPressed)
        {
            // Right button - start panning
            _isRightButtonDown = true;
            _isPanning = true;
            e.Pointer.Capture(this);
        }
        else if (point.Properties.IsLeftButtonPressed)
        {
            _isLeftButtonDown = true;
            e.Pointer.Capture(this);

            // Forward to tool handler
            var (tileX, tileY) = ScreenToTile(point.Position);
            TileMouseDown?.Invoke(this, new TileMouseEventArgs(
                tileX, tileY, TileMouseButton.Left, e.KeyModifiers
            ));
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        var point = e.GetCurrentPoint(this);
        var (tileX, tileY) = ScreenToTile(point.Position);

        // Handle drag drop completion
        if (_isDragOver && SpriteBrowserView.DragDropService.IsDragging)
        {
            _dragTileX = tileX;
            _dragTileY = tileY;
            SpriteBrowserView.DragDropService.EndDrag(tileX, tileY);
            e.Handled = true;
            e.Pointer.Capture(null);
            return;
        }

        if (_isLeftButtonDown)
        {
            _isLeftButtonDown = false;
            TileMouseUp?.Invoke(this, new TileMouseEventArgs(
                tileX, tileY, TileMouseButton.Left, e.KeyModifiers
            ));
        }

        if (_isRightButtonDown)
        {
            _isRightButtonDown = false;
        }

        if (_isPanning)
        {
            _isPanning = false;
        }

        e.Pointer.Capture(null);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        var point = e.GetCurrentPoint(this);
        var currentPosition = point.Position;

        if (_isPanning)
        {
            // Pan the view
            var delta = currentPosition - _lastMousePosition;
            _scrollX -= (float)delta.X / _zoom;
            _scrollY -= (float)delta.Y / _zoom;
            _lastMousePosition = currentPosition;
            RequestRender(); // Use throttled rendering for panning
            NotifyViewportChanged();
        }
        else
        {
            // Update hovered tile
            var (tileX, tileY) = ScreenToTile(currentPosition);

            // Update drag position if dragging
            if (_isDragOver && SpriteBrowserView.DragDropService.IsDragging)
            {
                _dragTileX = tileX;
                _dragTileY = tileY;
                SpriteBrowserView.DragDropService.UpdatePosition(currentPosition.X, currentPosition.Y, tileX, tileY);
                RequestRender();
            }

            // Always fire move event for tools (for brush strokes, etc.)
            if (_isLeftButtonDown && !_isDragOver)
            {
                TileMouseMove?.Invoke(this, new TileEventArgs(tileX, tileY, e.KeyModifiers));
            }

            if (tileX != _hoveredTileX || tileY != _hoveredTileY)
            {
                _hoveredTileX = tileX;
                _hoveredTileY = tileY;

                if (Document?.IsInBounds(tileX, tileY) == true)
                {
                    TileHovered?.Invoke(this, new TileEventArgs(tileX, tileY, e.KeyModifiers));
                }
                else
                {
                    TileHovered?.Invoke(this, new TileEventArgs(-1, -1, e.KeyModifiers));
                }

                RequestRender(); // Use throttled rendering for hover updates
            }
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        // Zoom in/out with mouse wheel
        var delta = e.Delta.Y;
        var zoomFactor = delta > 0 ? 1.15f : 1 / 1.15f;

        // Zoom towards mouse position
        var mousePos = e.GetPosition(this);
        var (tileX, tileY) = ScreenToTile(mousePos);

        var newZoom = Math.Clamp(_zoom * zoomFactor, 0.25f, 4.0f);
        if (Math.Abs(newZoom - _zoom) > 0.001f)
        {
            // Adjust scroll to zoom towards mouse position
            var (oldScreenX, oldScreenY) = IsometricHelper.MapToScreen(tileX, tileY, _scrollX, _scrollY, _zoom);

            _zoom = newZoom;
            Zoom = newZoom;

            // Recalculate to keep mouse position stable
            var (newScreenX, newScreenY) = IsometricHelper.MapToScreen(tileX, tileY, _scrollX, _scrollY, _zoom);

            InvalidateVisual();
            NotifyViewportChanged();
        }

        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Arrow key panning
        float panAmount = 20 / _zoom;

        switch (e.Key)
        {
            case Key.Left:
                _scrollX -= panAmount;
                InvalidateVisual();
                NotifyViewportChanged();
                e.Handled = true;
                break;
            case Key.Right:
                _scrollX += panAmount;
                InvalidateVisual();
                NotifyViewportChanged();
                e.Handled = true;
                break;
            case Key.Up:
                _scrollY -= panAmount;
                InvalidateVisual();
                NotifyViewportChanged();
                e.Handled = true;
                break;
            case Key.Down:
                _scrollY += panAmount;
                InvalidateVisual();
                NotifyViewportChanged();
                e.Handled = true;
                break;
            case Key.Home:
                // Center on map
                CenterOnTile(Document?.Width / 2 ?? 128, Document?.Height / 2 ?? 128);
                NotifyViewportChanged();
                e.Handled = true;
                break;
        }
    }

    #endregion

    #region Helper Methods

    private (int tileX, int tileY) ScreenToTile(Point screenPos)
    {
        // Adjust for viewport center offset
        float centerX = (float)Bounds.Width / 2;
        float centerY = (float)Bounds.Height / 4;

        float adjustedX = (float)screenPos.X - centerX;
        float adjustedY = (float)screenPos.Y - centerY;

        return IsometricHelper.ScreenToMap(adjustedX, adjustedY, _scrollX, _scrollY, _zoom);
    }

    public void CenterOnTile(int tileX, int tileY)
    {
        var (scrollX, scrollY) = IsometricHelper.GetScrollToCenterTile(
            tileX, tileY,
            (float)Bounds.Width,
            (float)Bounds.Height,
            _zoom
        );

        _scrollX = scrollX;
        _scrollY = scrollY;
        InvalidateVisual();
    }

    public void ResetView()
    {
        _scrollX = 0;
        _scrollY = 0;
        Zoom = 1.0f;
        InvalidateVisual();
        NotifyViewportChanged();
    }

    public void NavigateToTile(int tileX, int tileY)
    {
        CenterOnTile(tileX, tileY);
        NotifyViewportChanged();
    }

    private void NotifyViewportChanged()
    {
        const int FDX = 40;
        const int FDY = 20;

        // Calculate viewport position in pixel coordinates
        var vpX = _scrollX * FDX * _zoom;
        var vpY = _scrollY * FDY * _zoom;
        var vpWidth = Bounds.Width;
        var vpHeight = Bounds.Height;

        ViewportChanged?.Invoke(this, new ViewportEventArgs(vpX, vpY, vpWidth, vpHeight));
    }

    #endregion

    /// <summary>
    /// Custom drawing operation for SkiaSharp rendering
    /// </summary>
    private class MapCanvasDrawOperation : ICustomDrawOperation
    {
        private readonly Rect _bounds;
        private readonly MapCanvas _canvas;
        private readonly MapDocument? _document;
        private readonly float _scrollX;
        private readonly float _scrollY;
        private readonly float _zoom;
        private readonly int _hoveredTileX;
        private readonly int _hoveredTileY;
        private readonly bool _showGrid;
        private readonly bool _showFlagOverlay;

        public MapCanvasDrawOperation(Rect bounds, MapCanvas canvas)
        {
            _bounds = bounds;
            _canvas = canvas;
            // Capture ALL state on UI thread to avoid cross-thread property access
            _document = canvas.Document;
            _scrollX = canvas._scrollX;
            _scrollY = canvas._scrollY;
            _zoom = canvas._zoom;
            _hoveredTileX = canvas._hoveredTileX;
            _hoveredTileY = canvas._hoveredTileY;
            _showGrid = canvas.ShowGrid;
            _showFlagOverlay = canvas.ShowFlagOverlay;
        }

        public Rect Bounds => _bounds;

        public void Dispose() { }

        public bool Equals(ICustomDrawOperation? other)
        {
            return other is MapCanvasDrawOperation op && op._bounds == _bounds;
        }

        public bool HitTest(Point p) => _bounds.Contains(p);

        public void Render(ImmediateDrawingContext context)
        {
            try
            {
                var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
                if (leaseFeature == null)
                {
                    System.Diagnostics.Debug.WriteLine("MapCanvas: ISkiaSharpApiLeaseFeature is null!");
                    return;
                }

                using var lease = leaseFeature.Lease();
                var canvas = lease.SkCanvas;

                if (canvas == null)
                {
                    System.Diagnostics.Debug.WriteLine("MapCanvas: SkCanvas is null!");
                    return;
                }

                canvas.Save();
                // Use captured state instead of accessing canvas properties
                _canvas.RenderMapWithState(canvas, _bounds, _document, _scrollX, _scrollY, _zoom, _hoveredTileX, _hoveredTileY, _showGrid, _showFlagOverlay);
                canvas.Restore();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"MapCanvas render error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine(ex.StackTrace);
            }
        }
    }
}

/// <summary>
/// Event args for tile interactions
/// </summary>
public class TileEventArgs : EventArgs
{
    public int TileX { get; }
    public int TileY { get; }
    public KeyModifiers Modifiers { get; }

    public TileEventArgs(int tileX, int tileY, KeyModifiers modifiers = KeyModifiers.None)
    {
        TileX = tileX;
        TileY = tileY;
        Modifiers = modifiers;
    }
}

/// <summary>
/// Mouse button for tile events
/// </summary>
public enum TileMouseButton
{
    Left,
    Right,
    Middle
}

/// <summary>
/// Event args for tile mouse events with button info
/// </summary>
public class TileMouseEventArgs : TileEventArgs
{
    public TileMouseButton Button { get; }

    public TileMouseEventArgs(int tileX, int tileY, TileMouseButton button, KeyModifiers modifiers = KeyModifiers.None)
        : base(tileX, tileY, modifiers)
    {
        Button = button;
    }
}

/// <summary>
/// Event args for viewport change events
/// </summary>
public class ViewportEventArgs : EventArgs
{
    public double X { get; }
    public double Y { get; }
    public double Width { get; }
    public double Height { get; }

    public ViewportEventArgs(double x, double y, double width, double height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }
}

/// <summary>
/// Event args for sprite placement via drag-and-drop
/// </summary>
public class SpritePlacedEventArgs : EventArgs
{
    public int TileX { get; }
    public int TileY { get; }
    public int SpriteId { get; }
    public int Layer { get; }

    public SpritePlacedEventArgs(int tileX, int tileY, int spriteId, int layer)
    {
        TileX = tileX;
        TileY = tileY;
        SpriteId = spriteId;
        Layer = layer;
    }
}

/// <summary>
/// Event args for prefab placement via drag-and-drop
/// </summary>
public class PrefabPlacedEventArgs : EventArgs
{
    public int TileX { get; }
    public int TileY { get; }
    public string PrefabId { get; }

    public PrefabPlacedEventArgs(int tileX, int tileY, string prefabId)
    {
        TileX = tileX;
        TileY = tileY;
        PrefabId = prefabId;
    }
}
