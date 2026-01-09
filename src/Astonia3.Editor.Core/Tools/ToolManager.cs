using System.Collections.ObjectModel;
using Astonia3.Editor.Core.Commands;
using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Services.AutoTile;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Manages the collection of available tools and the currently active tool.
/// </summary>
public class ToolManager
{
    private readonly List<ITool> _tools = new();
    private ITool? _activeTool;
    private ITool? _previousTool;
    private readonly ToolContext _context;
    private readonly AutoTileService? _autoTileService;

    /// <summary>All available tools</summary>
    public ReadOnlyCollection<ITool> Tools => _tools.AsReadOnly();

    /// <summary>The currently active tool</summary>
    public ITool? ActiveTool
    {
        get => _activeTool;
        set
        {
            if (_activeTool == value) return;

            _previousTool = _activeTool;
            _activeTool?.OnDeactivate(_context);
            _activeTool = value;
            _activeTool?.OnActivate(_context);
            ActiveToolChanged?.Invoke(this, new ToolChangedEventArgs(_previousTool, _activeTool));
        }
    }

    /// <summary>The shared tool context</summary>
    public ToolContext Context => _context;

    /// <summary>The auto-tile service for auto-tile tools</summary>
    public AutoTileService? AutoTileService => _autoTileService;

    /// <summary>Event fired when the active tool changes</summary>
    public event EventHandler<ToolChangedEventArgs>? ActiveToolChanged;

    public ToolManager(CommandManager commandManager, AutoTileService? autoTileService = null)
    {
        _autoTileService = autoTileService;
        _context = new ToolContext
        {
            CommandManager = commandManager,
            BrushTemplate = new MapField()
        };

        // Register all tools
        RegisterTool(new BrushTool());
        RegisterTool(new EraserTool());
        RegisterTool(new FillTool());
        RegisterTool(new PipetteTool());
        RegisterTool(new SelectTool());
        RegisterTool(new RectangleTool());
        RegisterTool(new LineTool());
        RegisterTool(new EllipseTool());
        RegisterTool(new CollisionTool());

        // Register auto-tile tool if service is available
        if (_autoTileService != null)
        {
            RegisterTool(new AutoTileTool(_autoTileService));
        }

        // Default to brush tool
        ActiveTool = _tools.FirstOrDefault();
    }

    /// <summary>Register a tool with the manager</summary>
    public void RegisterTool(ITool tool)
    {
        _tools.Add(tool);
    }

    /// <summary>Get a tool by type</summary>
    public T? GetTool<T>() where T : ITool
    {
        return _tools.OfType<T>().FirstOrDefault();
    }

    /// <summary>Get a tool by name</summary>
    public ITool? GetTool(string name)
    {
        return _tools.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Get a tool by shortcut key</summary>
    public ITool? GetToolByShortcut(char shortcut)
    {
        return _tools.FirstOrDefault(t => char.ToUpperInvariant(t.Shortcut) == char.ToUpperInvariant(shortcut));
    }

    /// <summary>Switch back to the previous tool</summary>
    public void SwitchToPreviousTool()
    {
        if (_previousTool != null)
        {
            ActiveTool = _previousTool;
        }
    }

    /// <summary>Set the active document for all tools</summary>
    public void SetDocument(MapDocument? document)
    {
        _context.Document = document;
    }

    /// <summary>Set the selected sprite ID</summary>
    public void SetSelectedSprite(int spriteId)
    {
        _context.SelectedSpriteId = spriteId;
    }

    /// <summary>Set the active layer (0-3)</summary>
    public void SetActiveLayer(int layer)
    {
        _context.ActiveLayer = Math.Clamp(layer, 0, 3);
    }

    /// <summary>Set modifier key states</summary>
    public void SetModifiers(bool ctrl, bool shift, bool alt)
    {
        _context.IsCtrlHeld = ctrl;
        _context.IsShiftHeld = shift;
        _context.IsAltHeld = alt;
    }

    /// <summary>Forward mouse down event to active tool</summary>
    public void HandleMouseDown(int tileX, int tileY, MouseButton button)
    {
        _activeTool?.OnMouseDown(_context, tileX, tileY, button);
    }

    /// <summary>Forward mouse move event to active tool</summary>
    public void HandleMouseMove(int tileX, int tileY)
    {
        _activeTool?.OnMouseMove(_context, tileX, tileY);
    }

    /// <summary>Forward mouse up event to active tool</summary>
    public void HandleMouseUp(int tileX, int tileY, MouseButton button)
    {
        _activeTool?.OnMouseUp(_context, tileX, tileY, button);
    }

    /// <summary>Forward key down event to active tool</summary>
    public void HandleKeyDown(ConsoleKey key)
    {
        _activeTool?.OnKeyDown(_context, key);
    }

    /// <summary>Handle tool shortcut key</summary>
    public bool HandleShortcutKey(char key)
    {
        var tool = GetToolByShortcut(key);
        if (tool != null)
        {
            ActiveTool = tool;
            return true;
        }
        return false;
    }
}

/// <summary>Event args for tool change events</summary>
public class ToolChangedEventArgs : EventArgs
{
    public ITool? PreviousTool { get; }
    public ITool? NewTool { get; }

    public ToolChangedEventArgs(ITool? previous, ITool? newTool)
    {
        PreviousTool = previous;
        NewTool = newTool;
    }
}
