using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Astonia3.Editor.ViewModels;

namespace Astonia3.Editor.Views.Panels;

public partial class PrefabBrowserView : UserControl
{
    private Point _dragStartPoint;
    private bool _isDragPotential;
    private PrefabEntryViewModel? _dragPrefabEntry;

    private const double DragThreshold = 5;

    public PrefabBrowserView()
    {
        InitializeComponent();

        AddHandler(PointerMovedEvent, OnPointerMoved, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnPointerReleased, handledEventsToo: true);
    }

    private void OnPrefabPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Button button) return;
        if (button.Tag is not PrefabEntryViewModel prefabEntry) return;

        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        _dragStartPoint = e.GetPosition(this);
        _isDragPotential = true;
        _dragPrefabEntry = prefabEntry;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDragPotential || _dragPrefabEntry == null) return;

        var currentPoint = e.GetPosition(this);
        var delta = currentPoint - _dragStartPoint;

        var distance = Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
        if (distance > DragThreshold)
        {
            StartDrag(_dragPrefabEntry);
            _isDragPotential = false;
            _dragPrefabEntry = null;
        }
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDragPotential = false;
        _dragPrefabEntry = null;
    }

    private void StartDrag(PrefabEntryViewModel prefabEntry)
    {
        if (DataContext is PrefabBrowserViewModel vm)
        {
            vm.StartPrefabDrag(prefabEntry);
        }
    }
}
