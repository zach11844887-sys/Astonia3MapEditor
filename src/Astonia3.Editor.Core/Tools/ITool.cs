using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Commands;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Interface for map editing tools (Brush, Fill, Select, etc.)
/// </summary>
public interface ITool
{
    /// <summary>Tool name for display</summary>
    string Name { get; }

    /// <summary>Tool description/tooltip</summary>
    string Description { get; }

    /// <summary>Keyboard shortcut key</summary>
    char Shortcut { get; }

    /// <summary>Called when the tool is selected</summary>
    void OnActivate(ToolContext context);

    /// <summary>Called when the tool is deselected</summary>
    void OnDeactivate(ToolContext context);

    /// <summary>Called when mouse button is pressed on the map</summary>
    void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button);

    /// <summary>Called when mouse moves over the map</summary>
    void OnMouseMove(ToolContext context, int tileX, int tileY);

    /// <summary>Called when mouse button is released</summary>
    void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button);

    /// <summary>Called when a key is pressed while tool is active</summary>
    void OnKeyDown(ToolContext context, ConsoleKey key);
}

/// <summary>
/// Mouse button enumeration
/// </summary>
public enum MouseButton
{
    Left,
    Right,
    Middle
}

/// <summary>
/// Context passed to tools containing document, services, and current state
/// </summary>
public class ToolContext
{
    /// <summary>The active map document</summary>
    public MapDocument? Document { get; set; }

    /// <summary>Command manager for undo/redo</summary>
    public CommandManager CommandManager { get; set; } = null!;

    /// <summary>Currently selected sprite ID for painting</summary>
    public int SelectedSpriteId { get; set; }

    /// <summary>Currently active layer (0-3)</summary>
    public int ActiveLayer { get; set; }

    /// <summary>Whether Shift key is held</summary>
    public bool IsShiftHeld { get; set; }

    /// <summary>Whether Ctrl key is held</summary>
    public bool IsCtrlHeld { get; set; }

    /// <summary>Whether Alt key is held</summary>
    public bool IsAltHeld { get; set; }

    /// <summary>Current brush field template</summary>
    public MapField BrushTemplate { get; set; } = new();

    /// <summary>Callback to request a canvas redraw</summary>
    public Action? RequestRedraw { get; set; }

    /// <summary>Callback to update status text</summary>
    public Action<string>? UpdateStatus { get; set; }
}

/// <summary>
/// Base class for tools with common functionality
/// </summary>
public abstract class ToolBase : ITool
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract char Shortcut { get; }

    protected bool IsDrawing { get; set; }
    protected int LastTileX { get; set; } = -1;
    protected int LastTileY { get; set; } = -1;

    public virtual void OnActivate(ToolContext context)
    {
        IsDrawing = false;
        LastTileX = -1;
        LastTileY = -1;
    }

    public virtual void OnDeactivate(ToolContext context)
    {
        IsDrawing = false;
    }

    public virtual void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if (button == MouseButton.Left)
        {
            IsDrawing = true;
            LastTileX = tileX;
            LastTileY = tileY;
        }
    }

    public virtual void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        LastTileX = tileX;
        LastTileY = tileY;
    }

    public virtual void OnMouseUp(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        if (button == MouseButton.Left)
        {
            IsDrawing = false;
        }
    }

    public virtual void OnKeyDown(ToolContext context, ConsoleKey key) { }

    /// <summary>Helper to get sprite ID from the appropriate layer</summary>
    protected static int GetLayerSprite(MapField field, int layer) => layer switch
    {
        0 => field.GroundSprite1,
        1 => field.GroundSprite2,
        2 => field.ForegroundSprite1,
        3 => field.ForegroundSprite2,
        _ => 0
    };

    /// <summary>Helper to set sprite ID on the appropriate layer</summary>
    protected static void SetLayerSprite(MapField field, int layer, int spriteId)
    {
        switch (layer)
        {
            case 0: field.GroundSprite1 = spriteId; break;
            case 1: field.GroundSprite2 = spriteId; break;
            case 2: field.ForegroundSprite1 = spriteId; break;
            case 3: field.ForegroundSprite2 = spriteId; break;
        }
    }
}
