using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Astonia3.Editor.ViewModels;
using Astonia3.Editor.Views.Controls;
using Astonia3.Editor.Views.Dialogs;
using Astonia3.Editor.Core.Commands;
using Astonia3.Editor.Core.Services.Prefabs;
using ToolMouseButton = Astonia3.Editor.Core.Tools.MouseButton;

namespace Astonia3.Editor.Views;

public partial class MainWindow : Window
{
    private MapCanvas? _mapCanvas;
    private MinimapControl? _minimap;

    public MainWindow()
    {
        InitializeComponent();

        // Wire up events after the window is loaded
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Find the MapCanvas control
        _mapCanvas = this.FindControl<MapCanvas>("MapCanvas");
        _minimap = this.FindControl<MinimapControl>("Minimap");

        if (_mapCanvas != null && App.SpriteService != null)
        {
            // Initialize the canvas with the sprite service
            _mapCanvas.Initialize(App.SpriteService);

            // Wire up tile events
            _mapCanvas.TileHovered += OnTileHovered;
            _mapCanvas.TileMouseDown += OnTileMouseDown;
            _mapCanvas.TileMouseUp += OnTileMouseUp;
            _mapCanvas.TileMouseMove += OnTileMouseMove;
            _mapCanvas.ZoomChanged += OnZoomChanged;
            _mapCanvas.ViewportChanged += OnViewportChanged;
            _mapCanvas.SpritePlaced += OnSpritePlaced;
            _mapCanvas.PrefabPlaced += OnPrefabPlaced;
        }

        if (_minimap != null)
        {
            _minimap.NavigateRequested += OnMinimapNavigate;
        }

        // Subscribe to ViewModel events
        if (DataContext is MainWindowViewModel vm)
        {
            vm.RedrawRequested += OnRedrawRequested;
        }

        // Wire up menu item for connection dialog
        var connectionMenuItem = this.FindControl<MenuItem>("ConnectionSettingsMenuItem");
        if (connectionMenuItem != null)
        {
            connectionMenuItem.Click += OnConnectionSettingsClick;
        }

        // Wire up menu item for remote file browser
        var openFromServerMenuItem = this.FindControl<MenuItem>("OpenFromServerMenuItem");
        if (openFromServerMenuItem != null)
        {
            openFromServerMenuItem.Click += OnOpenFromServerClick;
        }

        // Wire up menu items for loading from server
        var loadSpritesFromServerMenuItem = this.FindControl<MenuItem>("LoadSpritesFromServerMenuItem");
        if (loadSpritesFromServerMenuItem != null)
        {
            loadSpritesFromServerMenuItem.Click += OnLoadSpritesFromServerClick;
        }

        var loadEntitiesFromServerMenuItem = this.FindControl<MenuItem>("LoadEntitiesFromServerMenuItem");
        if (loadEntitiesFromServerMenuItem != null)
        {
            loadEntitiesFromServerMenuItem.Click += OnLoadEntitiesFromServerClick;
        }
    }

    private async void OnConnectionSettingsClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            var dialog = new ServerConnectionDialog(vm.Server);
            await dialog.ShowDialog(this);
        }
    }

    private async void OnOpenFromServerClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        if (!vm.Server.IsConnected)
        {
            // Show connection dialog first
            var connDialog = new ServerConnectionDialog(vm.Server);
            await connDialog.ShowDialog(this);

            if (!vm.Server.IsConnected)
                return;
        }

        // Open remote file browser
        var initialPath = vm.Server.ServerBasePath + "/zones";
        var dialog = new RemoteFileBrowserDialog(vm.Server.SshService, initialPath);
        var result = await dialog.ShowDialog<bool?>(this);

        if (result == true && !string.IsNullOrEmpty(dialog.DownloadedFilePath))
        {
            // Open the downloaded file
            await vm.OpenMapFromPath(dialog.DownloadedFilePath, dialog.RemoteFilePath);
        }
    }

    private async void OnLoadSpritesFromServerClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        if (!vm.Server.IsConnected)
        {
            var connDialog = new ServerConnectionDialog(vm.Server);
            await connDialog.ShowDialog(this);
            if (!vm.Server.IsConnected)
                return;
        }

        // Open remote folder browser for pak folder
        var initialPath = vm.Server.ServerBasePath + "/pak";
        var dialog = new RemoteFolderDownloadDialog(vm.Server.SshService, initialPath, "*.pak", "Select Pak Folder");
        var result = await dialog.ShowDialog<string?>(this);

        if (!string.IsNullOrEmpty(result))
        {
            // Load sprites from the downloaded folder
            await vm.LoadSpritesFromFolder(result);
        }
    }

    private async void OnLoadEntitiesFromServerClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        if (!vm.Server.IsConnected)
        {
            var connDialog = new ServerConnectionDialog(vm.Server);
            await connDialog.ShowDialog(this);
            if (!vm.Server.IsConnected)
                return;
        }

        // Open remote folder browser for zone folder
        var initialPath = vm.Server.ServerBasePath + "/zones";
        var dialog = new RemoteFolderDownloadDialog(vm.Server.SshService, initialPath, "*.chr;*.itm", "Select Zone Folder");
        var result = await dialog.ShowDialog<string?>(this);

        if (!string.IsNullOrEmpty(result))
        {
            // Load entities from the downloaded folder
            await vm.LoadEntitiesFromFolder(result);
        }
    }

    private void OnTileHovered(object? sender, TileEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            // Update modifiers on hover too
            vm.SetModifiers(
                e.Modifiers.HasFlag(KeyModifiers.Control),
                e.Modifiers.HasFlag(KeyModifiers.Shift),
                e.Modifiers.HasFlag(KeyModifiers.Alt)
            );
            vm.UpdateHoveredTile(e.TileX, e.TileY);
        }
    }

    private void OnTileMouseDown(object? sender, TileMouseEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && e.TileX >= 0 && e.TileY >= 0)
        {
            vm.SetModifiers(
                e.Modifiers.HasFlag(KeyModifiers.Control),
                e.Modifiers.HasFlag(KeyModifiers.Shift),
                e.Modifiers.HasFlag(KeyModifiers.Alt)
            );
            var button = e.Button == TileMouseButton.Left ? ToolMouseButton.Left :
                         e.Button == TileMouseButton.Right ? ToolMouseButton.Right : ToolMouseButton.Middle;
            vm.HandleMouseDown(e.TileX, e.TileY, button);
        }
    }

    private void OnTileMouseUp(object? sender, TileMouseEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.SetModifiers(
                e.Modifiers.HasFlag(KeyModifiers.Control),
                e.Modifiers.HasFlag(KeyModifiers.Shift),
                e.Modifiers.HasFlag(KeyModifiers.Alt)
            );
            var button = e.Button == TileMouseButton.Left ? ToolMouseButton.Left :
                         e.Button == TileMouseButton.Right ? ToolMouseButton.Right : ToolMouseButton.Middle;
            vm.HandleMouseUp(e.TileX, e.TileY, button);
            _mapCanvas?.InvalidateVisual();
        }
    }

    private void OnTileMouseMove(object? sender, TileEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.SetModifiers(
                e.Modifiers.HasFlag(KeyModifiers.Control),
                e.Modifiers.HasFlag(KeyModifiers.Shift),
                e.Modifiers.HasFlag(KeyModifiers.Alt)
            );
            vm.HandleMouseMove(e.TileX, e.TileY);
            _mapCanvas?.InvalidateVisual();
        }
    }

    private void OnZoomChanged(object? sender, float zoom)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.ZoomLevel = zoom;
        }
    }

    private void OnRedrawRequested(object? sender, EventArgs e)
    {
        _mapCanvas?.InvalidateVisual();
        _minimap?.InvalidateMinimap();
    }

    private void OnViewportChanged(object? sender, ViewportEventArgs e)
    {
        if (_minimap != null)
        {
            _minimap.ViewportX = e.X;
            _minimap.ViewportY = e.Y;
            _minimap.ViewportWidth = e.Width;
            _minimap.ViewportHeight = e.Height;
            _minimap.InvalidateVisual();
        }
    }

    private void OnMinimapNavigate(object? sender, MinimapNavigateEventArgs e)
    {
        _mapCanvas?.NavigateToTile(e.TileX, e.TileY);
    }

    private void OnSpritePlaced(object? sender, SpritePlacedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.ActiveDocument == null) return;

        // Create and execute a command to place the sprite
        var command = new SetSpriteCommand(vm.ActiveDocument, e.TileX, e.TileY, e.Layer, e.SpriteId);
        vm.CommandManager.Execute(command);

        // Trigger a redraw
        _mapCanvas?.InvalidateVisual();
    }

    private async void OnPrefabPlaced(object? sender, PrefabPlacedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.ActiveDocument == null) return;

        // Load the prefab data
        var prefabFile = await vm.PrefabBrowser.PrefabService.LoadPrefabDataAsync(e.PrefabId);
        if (prefabFile == null) return;

        // Create and execute a command to place the prefab
        var command = new PlacePrefabCommand(vm.ActiveDocument, e.TileX, e.TileY, prefabFile);
        vm.CommandManager.Execute(command);

        // Trigger a redraw
        _mapCanvas?.InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Don't handle shortcuts if focus is on a text input control
        var focusedElement = FocusManager?.GetFocusedElement();
        if (focusedElement is TextBox || focusedElement is Avalonia.Controls.TextBlock)
        {
            return; // Let the text control handle the input
        }

        if (DataContext is MainWindowViewModel vm)
        {
            // Update modifiers
            vm.SetModifiers(
                e.KeyModifiers.HasFlag(KeyModifiers.Control),
                e.KeyModifiers.HasFlag(KeyModifiers.Shift),
                e.KeyModifiers.HasFlag(KeyModifiers.Alt)
            );

            // Handle tool shortcuts (single letter keys)
            if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) &&
                !e.KeyModifiers.HasFlag(KeyModifiers.Alt))
            {
                // Convert Key to char for tool shortcuts
                char? shortcutChar = e.Key switch
                {
                    Key.B => 'B',
                    Key.S => 'S',
                    Key.F => 'F',
                    Key.I => 'I',
                    Key.R => 'R',
                    Key.L => 'L',
                    Key.E => 'E',
                    Key.X => 'X', // Eraser
                    _ => null
                };

                if (shortcutChar.HasValue && vm.HandleToolShortcut(shortcutChar.Value))
                {
                    e.Handled = true;
                    return;
                }
            }

            // Layer switching with number keys
            if (!e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                int? layer = e.Key switch
                {
                    Key.D1 or Key.NumPad1 => 0,
                    Key.D2 or Key.NumPad2 => 1,
                    Key.D3 or Key.NumPad3 => 2,
                    Key.D4 or Key.NumPad4 => 3,
                    _ => null
                };

                if (layer.HasValue)
                {
                    vm.SetActiveLayerCommand.Execute(layer.Value);
                    e.Handled = true;
                    return;
                }
            }

            // Forward key to active tool (for selection operations, etc.)
            ConsoleKey? consoleKey = e.Key switch
            {
                Key.Delete => ConsoleKey.Delete,
                Key.Escape => ConsoleKey.Escape,
                Key.C when e.KeyModifiers.HasFlag(KeyModifiers.Control) => ConsoleKey.C,
                Key.V when e.KeyModifiers.HasFlag(KeyModifiers.Control) => ConsoleKey.V,
                Key.X when e.KeyModifiers.HasFlag(KeyModifiers.Control) => ConsoleKey.X,
                // Transform keys for select tool (when select tool is active)
                Key.R when vm.ActiveTool?.Name == "Select" => ConsoleKey.R,
                Key.H when vm.ActiveTool?.Name == "Select" => ConsoleKey.H,
                Key.V when vm.ActiveTool?.Name == "Select" && !e.KeyModifiers.HasFlag(KeyModifiers.Control) => ConsoleKey.V,
                _ => null
            };

            if (consoleKey.HasValue)
            {
                vm.HandleKeyDown(consoleKey.Value);
                _mapCanvas?.InvalidateVisual();
                e.Handled = true;
            }
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);

        if (DataContext is MainWindowViewModel vm)
        {
            vm.SetModifiers(
                e.KeyModifiers.HasFlag(KeyModifiers.Control),
                e.KeyModifiers.HasFlag(KeyModifiers.Shift),
                e.KeyModifiers.HasFlag(KeyModifiers.Alt)
            );
        }
    }
}
