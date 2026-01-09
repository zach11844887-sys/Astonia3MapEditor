using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using SkiaSharp;
using Astonia3.Editor.Core.Models.Map;

namespace Astonia3.Editor.Views.Controls;

/// <summary>
/// A minimap control that shows an overview of the entire map
/// with the current viewport indicated.
/// </summary>
public class MinimapControl : Control
{
    private SKBitmap? _cachedBitmap;
    private bool _isDirty = true;
    private bool _isDragging;

    public static readonly StyledProperty<MapDocument?> DocumentProperty =
        AvaloniaProperty.Register<MinimapControl, MapDocument?>(nameof(Document));

    public static readonly StyledProperty<double> ViewportXProperty =
        AvaloniaProperty.Register<MinimapControl, double>(nameof(ViewportX));

    public static readonly StyledProperty<double> ViewportYProperty =
        AvaloniaProperty.Register<MinimapControl, double>(nameof(ViewportY));

    public static readonly StyledProperty<double> ViewportWidthProperty =
        AvaloniaProperty.Register<MinimapControl, double>(nameof(ViewportWidth), 100);

    public static readonly StyledProperty<double> ViewportHeightProperty =
        AvaloniaProperty.Register<MinimapControl, double>(nameof(ViewportHeight), 100);

    public static readonly StyledProperty<float> MapZoomProperty =
        AvaloniaProperty.Register<MinimapControl, float>(nameof(MapZoom), 1.0f);

    public MapDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public double ViewportX
    {
        get => GetValue(ViewportXProperty);
        set => SetValue(ViewportXProperty, value);
    }

    public double ViewportY
    {
        get => GetValue(ViewportYProperty);
        set => SetValue(ViewportYProperty, value);
    }

    public double ViewportWidth
    {
        get => GetValue(ViewportWidthProperty);
        set => SetValue(ViewportWidthProperty, value);
    }

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    public float MapZoom
    {
        get => GetValue(MapZoomProperty);
        set => SetValue(MapZoomProperty, value);
    }

    /// <summary>Event raised when the user clicks to navigate</summary>
    public event EventHandler<MinimapNavigateEventArgs>? NavigateRequested;

    static MinimapControl()
    {
        AffectsRender<MinimapControl>(
            DocumentProperty,
            ViewportXProperty,
            ViewportYProperty,
            ViewportWidthProperty,
            ViewportHeightProperty,
            MapZoomProperty);
    }

    public MinimapControl()
    {
        ClipToBounds = true;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DocumentProperty)
        {
            _isDirty = true;
            InvalidateMinimap();
        }
    }

    public void InvalidateMinimap()
    {
        _isDirty = true;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        // Draw background
        context.DrawRectangle(
            new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A)),
            null,
            new Rect(0, 0, bounds.Width, bounds.Height));

        var doc = Document;
        if (doc == null)
        {
            DrawCenteredText(context, "No map loaded", bounds);
            return;
        }

        // Calculate scale to fit map in minimap
        var mapWidth = doc.Width;
        var mapHeight = doc.Height;

        if (mapWidth <= 0 || mapHeight <= 0) return;

        var scaleX = bounds.Width / mapWidth;
        var scaleY = bounds.Height / mapHeight;
        var scale = Math.Min(scaleX, scaleY);

        var offsetX = (bounds.Width - mapWidth * scale) / 2;
        var offsetY = (bounds.Height - mapHeight * scale) / 2;

        // Regenerate cached bitmap if dirty
        if (_isDirty || _cachedBitmap == null ||
            _cachedBitmap.Width != (int)bounds.Width ||
            _cachedBitmap.Height != (int)bounds.Height)
        {
            RegenerateBitmap(doc, (int)bounds.Width, (int)bounds.Height, scale, offsetX, offsetY);
            _isDirty = false;
        }

        // Draw cached bitmap
        if (_cachedBitmap != null)
        {
            using var stream = _cachedBitmap.Encode(SKEncodedImageFormat.Png, 100);
            using var memStream = new System.IO.MemoryStream();
            stream.SaveTo(memStream);
            memStream.Position = 0;

            var bitmap = new Avalonia.Media.Imaging.Bitmap(memStream);
            context.DrawImage(bitmap, new Rect(0, 0, bounds.Width, bounds.Height));
        }

        // Draw viewport rectangle
        DrawViewportRect(context, doc, scale, offsetX, offsetY);
    }

    private void RegenerateBitmap(MapDocument doc, int width, int height, double scale, double offsetX, double offsetY)
    {
        _cachedBitmap?.Dispose();
        _cachedBitmap = new SKBitmap(width, height);

        using var canvas = new SKCanvas(_cachedBitmap);
        canvas.Clear(new SKColor(0x1A, 0x1A, 0x1A));

        // Draw map outline
        var mapRect = new SKRect(
            (float)offsetX,
            (float)offsetY,
            (float)(offsetX + doc.Width * scale),
            (float)(offsetY + doc.Height * scale));

        using var outlinePaint = new SKPaint
        {
            Color = new SKColor(0x3F, 0x3F, 0x46),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1
        };
        canvas.DrawRect(mapRect, outlinePaint);

        // Draw tiles (simplified - just show which tiles have data)
        using var tilePaint = new SKPaint
        {
            Style = SKPaintStyle.Fill
        };

        // Color based on tile content
        var groundColor = new SKColor(0x4A, 0x4A, 0x4A);        // Dark gray for ground
        var foregroundColor = new SKColor(0x6A, 0x8A, 0x6A);    // Green-ish for objects
        var blockColor = new SKColor(0x8A, 0x4A, 0x4A);         // Red-ish for blocked

        for (int y = 0; y < doc.Height; y++)
        {
            for (int x = 0; x < doc.Width; x++)
            {
                var field = doc.GetField(x, y);
                if (field == null) continue;

                // Skip completely empty tiles
                if (field.GroundSprite1 == 0 && field.GroundSprite2 == 0 &&
                    field.ForegroundSprite1 == 0 && field.ForegroundSprite2 == 0)
                    continue;

                var px = (float)(offsetX + x * scale);
                var py = (float)(offsetY + y * scale);
                var pw = Math.Max(1, (float)scale);
                var ph = Math.Max(1, (float)scale);

                // Choose color based on content
                if ((field.Flags & MapFlags.MoveBlock) != 0)
                    tilePaint.Color = blockColor;
                else if (field.ForegroundSprite1 != 0 || field.ForegroundSprite2 != 0)
                    tilePaint.Color = foregroundColor;
                else
                    tilePaint.Color = groundColor;

                canvas.DrawRect(px, py, pw, ph, tilePaint);
            }
        }
    }

    private void DrawViewportRect(DrawingContext context, MapDocument doc, double scale, double offsetX, double offsetY)
    {
        // Calculate viewport position in minimap coordinates
        // ViewportX/Y are in pixel coordinates on the MapCanvas
        // We need to convert to tile coordinates, then to minimap coordinates

        const int FDX = 40;
        const int FDY = 20;

        // Approximate tile position from viewport pixel position
        var tileX = ViewportX / (FDX * MapZoom);
        var tileY = ViewportY / (FDY * MapZoom);
        var tileW = ViewportWidth / (FDX * MapZoom);
        var tileH = ViewportHeight / (FDY * MapZoom);

        var vpX = offsetX + tileX * scale;
        var vpY = offsetY + tileY * scale;
        var vpW = tileW * scale;
        var vpH = tileH * scale;

        // Draw viewport rectangle
        var viewportRect = new Rect(vpX, vpY, Math.Max(10, vpW), Math.Max(10, vpH));

        context.DrawRectangle(
            null,
            new Pen(new SolidColorBrush(Color.FromRgb(0x00, 0x7A, 0xCC)), 2),
            viewportRect);

        // Draw semi-transparent fill
        context.DrawRectangle(
            new SolidColorBrush(Color.FromArgb(0x20, 0x00, 0x7A, 0xCC)),
            null,
            viewportRect);
    }

    private void DrawCenteredText(DrawingContext context, string text, Rect bounds)
    {
        var typeface = new Typeface("Segoe UI");
        var formattedText = new FormattedText(
            text,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            12,
            new SolidColorBrush(Color.FromRgb(0x50, 0x50, 0x50)));

        var x = (bounds.Width - formattedText.Width) / 2;
        var y = (bounds.Height - formattedText.Height) / 2;
        context.DrawText(formattedText, new Point(x, y));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isDragging = true;
            e.Pointer.Capture(this);
            NavigateToPoint(e.GetPosition(this));
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_isDragging)
        {
            NavigateToPoint(e.GetPosition(this));
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (_isDragging)
        {
            _isDragging = false;
            e.Pointer.Capture(null);
        }
    }

    private void NavigateToPoint(Point point)
    {
        var doc = Document;
        if (doc == null) return;

        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        // Calculate scale
        var scaleX = bounds.Width / doc.Width;
        var scaleY = bounds.Height / doc.Height;
        var scale = Math.Min(scaleX, scaleY);

        var offsetX = (bounds.Width - doc.Width * scale) / 2;
        var offsetY = (bounds.Height - doc.Height * scale) / 2;

        // Convert minimap point to tile coordinates
        var tileX = (point.X - offsetX) / scale;
        var tileY = (point.Y - offsetY) / scale;

        // Clamp to map bounds
        tileX = Math.Clamp(tileX, 0, doc.Width - 1);
        tileY = Math.Clamp(tileY, 0, doc.Height - 1);

        NavigateRequested?.Invoke(this, new MinimapNavigateEventArgs((int)tileX, (int)tileY));
    }
}

public class MinimapNavigateEventArgs : EventArgs
{
    public int TileX { get; }
    public int TileY { get; }

    public MinimapNavigateEventArgs(int tileX, int tileY)
    {
        TileX = tileX;
        TileY = tileY;
    }
}
