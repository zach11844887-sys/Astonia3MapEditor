using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Astonia3.Editor.ViewModels;
using Astonia3.Editor.Core.Services.DragDrop;

namespace Astonia3.Editor.Views.Panels;

public partial class SpriteBrowserView : UserControl
{
    private Point _dragStartPoint;
    private bool _isDragPotential;
    private SpriteEntry? _dragSpriteEntry;

    // Minimum distance to move before drag starts
    private const double DragThreshold = 5;

    // Static drag service shared across the application
    private static DragDropService? _dragDropService;
    public static DragDropService DragDropService => _dragDropService ??= new DragDropService();

    public SpriteBrowserView()
    {
        InitializeComponent();

        // Handle pointer move and release at the control level for drag detection
        AddHandler(PointerMovedEvent, OnPointerMoved, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnPointerReleased, handledEventsToo: true);
    }

    private void OnSpritePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Button button) return;
        if (button.Tag is not SpriteEntry spriteEntry) return;

        // Only start drag on left button
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        // Store start position and entry for potential drag
        _dragStartPoint = e.GetPosition(this);
        _isDragPotential = true;
        _dragSpriteEntry = spriteEntry;

        // Don't mark as handled - let the click still work for selection
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDragPotential || _dragSpriteEntry == null) return;

        var currentPoint = e.GetPosition(this);
        var delta = currentPoint - _dragStartPoint;

        // Check if we've moved enough to start a drag (convert to Vector for Length)
        var distance = Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
        if (distance > DragThreshold)
        {
            StartDrag(_dragSpriteEntry);
            _isDragPotential = false;
            _dragSpriteEntry = null;
        }
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDragPotential = false;
        _dragSpriteEntry = null;
    }

    private void StartDrag(SpriteEntry spriteEntry)
    {
        if (spriteEntry.Sprite?.Bitmap == null) return;

        // Get the active layer from the main view model
        var activeLayer = 0;
        if (DataContext is SpriteBrowserViewModel vm)
        {
            // Try to get the main window view model to get the active layer
            var mainWindow = this.FindAncestorOfType<Window>();
            if (mainWindow?.DataContext is MainWindowViewModel mainVm)
            {
                activeLayer = mainVm.ActiveLayer;
            }
        }

        // Start the drag with sprite info
        DragDropService.StartSpriteDrag(
            spriteEntry.Id,
            spriteEntry.Sprite.Bitmap,
            spriteEntry.Sprite.OffsetX,
            spriteEntry.Sprite.OffsetY,
            activeLayer
        );
    }
}
