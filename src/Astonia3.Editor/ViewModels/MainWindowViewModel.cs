using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Models.AutoTile;
using Astonia3.Editor.Core.Services.FileIO;
using Astonia3.Editor.Core.Services.Sprites;
using Astonia3.Editor.Core.Services.AutoTile;
using Astonia3.Editor.Core.Commands;
using Astonia3.Editor.Core.Tools;
using Astonia3.Editor.Core.Services.Settings;
using Astonia3.Editor.Core.Services.Export;

namespace Astonia3.Editor.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IMapFileService _mapFileService;
    private readonly IPakFileService _spriteService;
    private readonly IEntityService _entityService;
    private readonly AutoTileService _autoTileService;
    private readonly CommandManager _commandManager;
    private readonly ToolManager _toolManager;

    [ObservableProperty]
    private ObservableCollection<MapDocument> _openDocuments = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveDocument))]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    private MapDocument? _activeDocument;

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private int _hoveredTileX = -1;

    [ObservableProperty]
    private int _hoveredTileY = -1;

    [ObservableProperty]
    private float _zoomLevel = 1.0f;

    [ObservableProperty]
    private bool _showGrid = false;

    [ObservableProperty]
    private bool _showFlagOverlay = false;

    [ObservableProperty]
    private int _loadedSpriteCount = 0;

    [ObservableProperty]
    private bool _isLoadingSprites = false;

    [ObservableProperty]
    private string _spriteLoadProgress = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveToolName))]
    private ITool? _activeTool;

    [ObservableProperty]
    private int _activeLayer = 0;

    [ObservableProperty]
    private bool _layer0Visible = true;

    [ObservableProperty]
    private bool _layer1Visible = true;

    [ObservableProperty]
    private bool _layer2Visible = true;

    [ObservableProperty]
    private bool _layer3Visible = true;

    [ObservableProperty]
    private bool _showCollisionOverlay = false;

    [ObservableProperty]
    private int _selectedSpriteId = 1;

    [ObservableProperty]
    private EntityBrowserViewModel _entityBrowser;

    [ObservableProperty]
    private SpriteBrowserViewModel _spriteBrowser;

    [ObservableProperty]
    private InspectorViewModel _inspector;

    [ObservableProperty]
    private ServerViewModel _server;

    [ObservableProperty]
    private SyncPanelViewModel _syncPanel;

    [ObservableProperty]
    private PrefabBrowserViewModel _prefabBrowser;

    [ObservableProperty]
    private ObservableCollection<AutoTileSet> _autoTileSets = [];

    [ObservableProperty]
    private AutoTileSet? _selectedAutoTileSet;

    public bool HasActiveDocument => ActiveDocument != null;
    public string ActiveToolName => ActiveTool?.Name ?? "None";
    public CommandManager CommandManager => _commandManager;
    public ToolManager ToolManager => _toolManager;
    public ReadOnlyCollection<ITool> AvailableTools => _toolManager.Tools;

    public string WindowTitle => ActiveDocument != null
        ? $"Astonia 3 Map Editor - {ActiveDocument.FileName}{(ActiveDocument.IsModified ? "*" : "")}{(ActiveDocument.IsRemote ? " [Remote]" : "")}"
        : "Astonia 3 Map Editor";

    public IPakFileService SpriteService => _spriteService;
    public IEntityService EntityService => _entityService;

    public MainWindowViewModel(IMapFileService mapFileService, IPakFileService spriteService, IEntityService entityService)
    {
        _mapFileService = mapFileService;
        _spriteService = spriteService;
        _entityService = entityService;
        _autoTileService = new AutoTileService();
        _commandManager = new CommandManager();
        _toolManager = new ToolManager(_commandManager, _autoTileService);
        _entityBrowser = new EntityBrowserViewModel(entityService);
        _spriteBrowser = new SpriteBrowserViewModel(spriteService);
        _inspector = new InspectorViewModel(spriteService);
        _server = new ServerViewModel();
        _syncPanel = new SyncPanelViewModel(_server.SshService);
        _prefabBrowser = new PrefabBrowserViewModel();

        // Subscribe to tool manager events
        _toolManager.ActiveToolChanged += OnActiveToolChanged;
        _toolManager.Context.UpdateStatus = (msg) => StatusText = msg;
        _toolManager.Context.RequestRedraw = () => RedrawRequested?.Invoke(this, EventArgs.Empty);

        // Subscribe to sprite selection
        _spriteBrowser.SpriteSelected += OnSpriteSelected;

        // Subscribe to auto-tile set changes
        _autoTileService.TileSetsChanged += OnAutoTileSetsChanged;

        // Set initial active tool
        ActiveTool = _toolManager.ActiveTool;
    }

    private void OnSpriteSelected(object? sender, int spriteId)
    {
        SetSelectedSprite(spriteId);
        StatusText = $"Selected sprite: {spriteId}";
    }

    /// <summary>Event fired when the map canvas needs redrawing</summary>
    public event EventHandler? RedrawRequested;

    private void OnActiveToolChanged(object? sender, ToolChangedEventArgs e)
    {
        ActiveTool = e.NewTool;
        StatusText = $"Tool: {e.NewTool?.Name ?? "None"}";
    }

    [RelayCommand]
    private void NewMap()
    {
        var document = _mapFileService.CreateNew();
        document.FilePath = $"Untitled_{OpenDocuments.Count + 1}.map";
        OpenDocuments.Add(document);
        ActiveDocument = document;
        StatusText = "Created new map";
    }

    [RelayCommand]
    private async Task OpenMap()
    {
        var topLevel = TopLevel.GetTopLevel(App.MainWindow);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open Map File",
            AllowMultiple = true,
            FileTypeFilter =
            [
                new FilePickerFileType("Map Files") { Patterns = ["*.map"] },
                new FilePickerFileType("All Files") { Patterns = ["*.*"] }
            ]
        });

        foreach (var file in files)
        {
            try
            {
                var path = file.Path.LocalPath;

                // Check if already open
                var existing = OpenDocuments.FirstOrDefault(d => d.FilePath == path);
                if (existing != null)
                {
                    ActiveDocument = existing;
                    continue;
                }

                StatusText = $"Loading {Path.GetFileName(path)}...";
                var document = await _mapFileService.LoadAsync(path);
                OpenDocuments.Add(document);
                ActiveDocument = document;
                StatusText = $"Loaded {document.FileName} ({document.NonEmptyFieldCount} fields)";
            }
            catch (Exception ex)
            {
                StatusText = $"Error loading file: {ex.Message}";
            }
        }
    }

    [RelayCommand]
    private async Task ExportToImage()
    {
        if (ActiveDocument == null)
        {
            StatusText = "No map to export";
            return;
        }

        var topLevel = TopLevel.GetTopLevel(App.MainWindow);
        if (topLevel == null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Map as Image",
            DefaultExtension = "png",
            SuggestedFileName = Path.GetFileNameWithoutExtension(ActiveDocument.FileName) + "_export",
            FileTypeChoices =
            [
                new FilePickerFileType("PNG Image") { Patterns = ["*.png"] },
                new FilePickerFileType("JPEG Image") { Patterns = ["*.jpg", "*.jpeg"] }
            ]
        });

        if (file == null) return;

        try
        {
            StatusText = "Exporting map...";
            var exportService = new MapExportService(_spriteService);
            var options = new MapExportOptions
            {
                Format = file.Path.LocalPath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                         file.Path.LocalPath.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                    ? SkiaSharp.SKEncodedImageFormat.Jpeg
                    : SkiaSharp.SKEncodedImageFormat.Png,
                BackgroundColor = SkiaSharp.SKColors.Black
            };

            var (width, height) = exportService.CalculateImageSize(ActiveDocument, options);
            StatusText = $"Exporting {width}x{height} image...";

            await exportService.ExportToFileAsync(ActiveDocument, file.Path.LocalPath, options);
            StatusText = $"Exported to {Path.GetFileName(file.Path.LocalPath)}";
        }
        catch (Exception ex)
        {
            StatusText = $"Export failed: {ex.Message}";
        }
    }

    /// <summary>Open a map from a specific path (used by remote file browser)</summary>
    public async Task OpenMapFromPath(string localPath, string? remotePath = null)
    {
        try
        {
            // Check if already open
            var existing = OpenDocuments.FirstOrDefault(d => d.FilePath == localPath);
            if (existing != null)
            {
                ActiveDocument = existing;
                return;
            }

            StatusText = $"Loading {Path.GetFileName(localPath)}...";
            var document = await _mapFileService.LoadAsync(localPath);

            // Track the remote path for saving back to server
            if (!string.IsNullOrEmpty(remotePath))
            {
                document.RemotePath = remotePath;
            }

            OpenDocuments.Add(document);
            ActiveDocument = document;
            StatusText = $"Loaded {document.FileName} ({document.NonEmptyFieldCount} fields)";
        }
        catch (Exception ex)
        {
            StatusText = $"Error loading file: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(HasActiveDocument))]
    private async Task Save()
    {
        if (ActiveDocument == null) return;

        if (ActiveDocument.FilePath.StartsWith("Untitled"))
        {
            await SaveAs();
            return;
        }

        try
        {
            StatusText = $"Saving {ActiveDocument.FileName}...";
            await _mapFileService.SaveAsync(ActiveDocument);
            StatusText = $"Saved {ActiveDocument.FileName}";
            OnPropertyChanged(nameof(WindowTitle));

            // If this is a remote file, upload it back to the server
            if (ActiveDocument.IsRemote && Server.IsConnected)
            {
                StatusText = $"Uploading {ActiveDocument.FileName} to server...";
                if (Server.SshService.UploadFile(ActiveDocument.FilePath, ActiveDocument.RemotePath!))
                {
                    StatusText = $"Uploaded {ActiveDocument.FileName} to server";
                    // Trigger server reload
                    Server.OnMapSaved(ActiveDocument.RemotePath!);
                }
                else
                {
                    StatusText = $"Saved locally, but upload to server failed";
                }
            }
            else if (ActiveDocument.FilePath != null)
            {
                // Local file - trigger server auto-reload if enabled
                Server.OnMapSaved(ActiveDocument.FilePath);
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Error saving: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(HasActiveDocument))]
    private async Task SaveAs()
    {
        if (ActiveDocument == null) return;

        var topLevel = TopLevel.GetTopLevel(App.MainWindow);
        if (topLevel == null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save Map As",
            DefaultExtension = "map",
            SuggestedFileName = ActiveDocument.FileName,
            FileTypeChoices =
            [
                new FilePickerFileType("Map Files") { Patterns = ["*.map"] }
            ]
        });

        if (file != null)
        {
            try
            {
                var path = file.Path.LocalPath;
                StatusText = $"Saving {Path.GetFileName(path)}...";
                await _mapFileService.SaveAsAsync(ActiveDocument, path);
                StatusText = $"Saved {ActiveDocument.FileName}";
                OnPropertyChanged(nameof(WindowTitle));
            }
            catch (Exception ex)
            {
                StatusText = $"Error saving: {ex.Message}";
            }
        }
    }

    [RelayCommand]
    private async Task LoadSprites()
    {
        var topLevel = TopLevel.GetTopLevel(App.MainWindow);
        if (topLevel == null) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Pak Folder (containing .pak files)",
            AllowMultiple = false
        });

        if (folders.Count == 0) return;

        var folder = folders[0].Path.LocalPath;
        await LoadSpritesFromFolder(folder);
    }

    public async Task LoadSpritesFromFolder(string folder)
    {
        if (!Directory.Exists(folder)) return;

        IsLoadingSprites = true;
        StatusText = "Loading sprites...";

        var progress = new Progress<(int loaded, int total, string currentFile)>(p =>
        {
            SpriteLoadProgress = $"Loading {p.currentFile} ({p.loaded}/{p.total})";
            LoadedSpriteCount = _spriteService.LoadedSpriteCount;
        });

        try
        {
            var count = await _spriteService.LoadAllPaksAsync(folder, progress);
            LoadedSpriteCount = count;
            SpriteBrowser.RefreshSprites();
            StatusText = $"Loaded {count} sprites";

            // Save the folder path for next session
            var settings = EditorSettings.Load();
            settings.LastSpritesFolder = folder;
            settings.Save();
        }
        catch (Exception ex)
        {
            StatusText = $"Error loading sprites: {ex.Message}";
        }
        finally
        {
            IsLoadingSprites = false;
            SpriteLoadProgress = "";
        }
    }

    [RelayCommand]
    private async Task LoadEntities()
    {
        var topLevel = TopLevel.GetTopLevel(App.MainWindow);
        if (topLevel == null) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Zone Folder (containing .chr and .itm files)",
            AllowMultiple = false
        });

        if (folders.Count == 0) return;

        var folder = folders[0].Path.LocalPath;
        await LoadEntitiesFromFolder(folder);
    }

    public async Task LoadEntitiesFromFolder(string folder)
    {
        if (!Directory.Exists(folder)) return;

        StatusText = "Loading entities...";

        var progress = new Progress<string>(msg =>
        {
            StatusText = msg;
        });

        try
        {
            var (characters, items) = await _entityService.LoadZoneFolderAsync(folder, progress);
            EntityBrowser.NotifyEntitiesLoaded();
            StatusText = $"Loaded {characters} characters and {items} items";
        }
        catch (Exception ex)
        {
            StatusText = $"Error loading entities: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CloseDocument(MapDocument? document)
    {
        document ??= ActiveDocument;
        if (document == null) return;

        // TODO: Check for unsaved changes and prompt

        OpenDocuments.Remove(document);
        if (ActiveDocument == document)
        {
            ActiveDocument = OpenDocuments.FirstOrDefault();
        }

        StatusText = $"Closed {document.FileName}";
    }

    [RelayCommand]
    private void Exit()
    {
        // TODO: Check for unsaved changes
        App.MainWindow?.Close();
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        if (_commandManager.Undo())
        {
            RedrawRequested?.Invoke(this, EventArgs.Empty);
            StatusText = $"Undo: {_commandManager.UndoDescription ?? "done"}";
            NotifyUndoRedoChanged();
        }
    }

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo()
    {
        if (_commandManager.Redo())
        {
            RedrawRequested?.Invoke(this, EventArgs.Empty);
            StatusText = $"Redo: {_commandManager.RedoDescription ?? "done"}";
            NotifyUndoRedoChanged();
        }
    }

    private bool CanUndo() => _commandManager.CanUndo;
    private bool CanRedo() => _commandManager.CanRedo;

    private void NotifyUndoRedoChanged()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void SelectTool(ITool? tool)
    {
        if (tool != null)
        {
            _toolManager.ActiveTool = tool;
        }
    }

    [RelayCommand]
    private void SelectToolByName(string? toolName)
    {
        if (!string.IsNullOrEmpty(toolName))
        {
            var tool = _toolManager.GetTool(toolName);
            if (tool != null)
            {
                _toolManager.ActiveTool = tool;
            }
        }
    }

    [RelayCommand]
    private void SetActiveLayer(int layer)
    {
        ActiveLayer = Math.Clamp(layer, 0, 3);
        _toolManager.SetActiveLayer(ActiveLayer);
        var layerName = ActiveLayer switch
        {
            0 => "Ground 1",
            1 => "Ground 2",
            2 => "Foreground 1",
            3 => "Foreground 2",
            _ => "Unknown"
        };
        StatusText = $"Active layer: {layerName}";
    }

    [RelayCommand]
    private void ToggleLayerVisibility(int layer)
    {
        switch (layer)
        {
            case 0: Layer0Visible = !Layer0Visible; break;
            case 1: Layer1Visible = !Layer1Visible; break;
            case 2: Layer2Visible = !Layer2Visible; break;
            case 3: Layer3Visible = !Layer3Visible; break;
        }
        RedrawRequested?.Invoke(this, EventArgs.Empty);
    }

    public bool[] GetLayerVisibility() => [Layer0Visible, Layer1Visible, Layer2Visible, Layer3Visible];

    public void SetSelectedSprite(int spriteId)
    {
        SelectedSpriteId = spriteId;
        _toolManager.SetSelectedSprite(spriteId);
    }

    public bool HandleToolShortcut(char key)
    {
        return _toolManager.HandleShortcutKey(key);
    }

    [RelayCommand]
    private void ZoomIn()
    {
        ZoomLevel = Math.Min(ZoomLevel * 1.25f, 4.0f);
        if (ActiveDocument != null)
            ActiveDocument.Zoom = ZoomLevel;
        StatusText = $"Zoom: {ZoomLevel:P0}";
    }

    [RelayCommand]
    private void ZoomOut()
    {
        ZoomLevel = Math.Max(ZoomLevel / 1.25f, 0.25f);
        if (ActiveDocument != null)
            ActiveDocument.Zoom = ZoomLevel;
        StatusText = $"Zoom: {ZoomLevel:P0}";
    }

    [RelayCommand]
    private void ResetZoom()
    {
        ZoomLevel = 1.0f;
        if (ActiveDocument != null)
            ActiveDocument.Zoom = ZoomLevel;
        StatusText = "Zoom: 100%";
    }

    [RelayCommand]
    private void ToggleGrid()
    {
        ShowGrid = !ShowGrid;
        StatusText = ShowGrid ? "Grid enabled" : "Grid disabled";
    }

    [RelayCommand]
    private void ToggleFlagOverlay()
    {
        ShowFlagOverlay = !ShowFlagOverlay;
        StatusText = ShowFlagOverlay ? "Flag overlay enabled" : "Flag overlay disabled";
    }

    public void UpdateHoveredTile(int x, int y)
    {
        HoveredTileX = x;
        HoveredTileY = y;
        Inspector.UpdateFromTile(x, y, ActiveDocument);
    }

    public void HandleTileInfo(int x, int y)
    {
        if (ActiveDocument == null) return;

        var field = ActiveDocument.GetField(x, y);
        if (field == null) return;

        // Update status with tile info
        var flags = MapFlagsHelper.GetFlagLetters(field.Flags);
        StatusText = $"Tile ({x}, {y}) - GS1:{field.GroundSprite1} GS2:{field.GroundSprite2} FS1:{field.ForegroundSprite1} FS2:{field.ForegroundSprite2} Flags:[{flags}]";
    }

    public void HandleMouseDown(int tileX, int tileY, MouseButton button)
    {
        _toolManager.HandleMouseDown(tileX, tileY, button);
        NotifyUndoRedoChanged();
    }

    public void HandleMouseMove(int tileX, int tileY)
    {
        UpdateHoveredTile(tileX, tileY);
        _toolManager.HandleMouseMove(tileX, tileY);
    }

    public void HandleMouseUp(int tileX, int tileY, MouseButton button)
    {
        _toolManager.HandleMouseUp(tileX, tileY, button);
        NotifyUndoRedoChanged();
    }

    public void HandleKeyDown(ConsoleKey key)
    {
        _toolManager.HandleKeyDown(key);
        NotifyUndoRedoChanged();
    }

    public void SetModifiers(bool ctrl, bool shift, bool alt)
    {
        _toolManager.SetModifiers(ctrl, shift, alt);
    }

    partial void OnActiveDocumentChanged(MapDocument? value)
    {
        OnPropertyChanged(nameof(WindowTitle));
        _toolManager.SetDocument(value);
        _commandManager.Clear(); // Clear undo history when switching documents
        NotifyUndoRedoChanged();
        if (value != null)
        {
            ZoomLevel = value.Zoom;
        }
    }

    partial void OnActiveLayerChanged(int value)
    {
        _toolManager.SetActiveLayer(value);
    }

    partial void OnSelectedSpriteIdChanged(int value)
    {
        _toolManager.SetSelectedSprite(value);
    }

    partial void OnSelectedAutoTileSetChanged(AutoTileSet? value)
    {
        _autoTileService.SelectedTileSet = value;
        if (value != null)
        {
            StatusText = $"Selected auto-tile: {value.Name}";
        }
    }

    private void OnAutoTileSetsChanged(object? sender, EventArgs e)
    {
        AutoTileSets.Clear();
        foreach (var tileSet in _autoTileService.TileSets)
        {
            AutoTileSets.Add(tileSet);
        }
    }

    public async Task LoadAutoTileSets(string projectPath)
    {
        await _autoTileService.LoadTileSetsAsync(projectPath);
    }

    public AutoTileService AutoTileService => _autoTileService;
}
