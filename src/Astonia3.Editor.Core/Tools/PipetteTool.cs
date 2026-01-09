using Astonia3.Editor.Core.Models.Map;

namespace Astonia3.Editor.Core.Tools;

/// <summary>
/// Pipette/eyedropper tool for sampling tiles.
/// Picks up sprite IDs and properties from clicked tiles.
/// </summary>
public class PipetteTool : ToolBase
{
    public override string Name => "Pipette";
    public override string Description => "Sample tile properties (I)";
    public override char Shortcut => 'I';

    /// <summary>Event fired when a sprite is sampled</summary>
    public event EventHandler<PipetteSampleEventArgs>? SpriteSampled;

    public override void OnMouseDown(ToolContext context, int tileX, int tileY, MouseButton button)
    {
        base.OnMouseDown(context, tileX, tileY, button);

        if (button == MouseButton.Left && context.Document != null)
        {
            SampleTile(context, tileX, tileY);
        }
    }

    public override void OnMouseMove(ToolContext context, int tileX, int tileY)
    {
        // Allow sampling while dragging
        if (IsDrawing && context.Document != null)
        {
            SampleTile(context, tileX, tileY);
        }

        base.OnMouseMove(context, tileX, tileY);
    }

    private void SampleTile(ToolContext context, int x, int y)
    {
        if (context.Document == null) return;

        var field = context.Document.GetField(x, y);
        if (field == null) return;

        // Get sprite from active layer
        int sampledSprite = GetLayerSprite(field, context.ActiveLayer);

        // If active layer is empty, try to find any non-zero sprite
        if (sampledSprite == 0)
        {
            for (int layer = 3; layer >= 0; layer--)
            {
                sampledSprite = GetLayerSprite(field, layer);
                if (sampledSprite != 0)
                {
                    context.ActiveLayer = layer;
                    break;
                }
            }
        }

        // Update context with sampled sprite
        context.SelectedSpriteId = sampledSprite;

        // Copy to brush template
        context.BrushTemplate.CopyFrom(field);

        // Fire event for UI to update
        SpriteSampled?.Invoke(this, new PipetteSampleEventArgs(
            x, y,
            sampledSprite,
            context.ActiveLayer,
            field.Flags,
            field.ItemUniqueId,
            field.CharacterUniqueId
        ));

        var layerName = context.ActiveLayer switch
        {
            0 => "Ground 1",
            1 => "Ground 2",
            2 => "Foreground 1",
            3 => "Foreground 2",
            _ => "Unknown"
        };

        context.UpdateStatus?.Invoke($"Sampled sprite {sampledSprite} from ({x}, {y}) [{layerName}]");
    }
}

/// <summary>
/// Event args for pipette sampling
/// </summary>
public class PipetteSampleEventArgs : EventArgs
{
    public int TileX { get; }
    public int TileY { get; }
    public int SpriteId { get; }
    public int Layer { get; }
    public MapFlags Flags { get; }
    public string? ItemId { get; }
    public string? CharacterId { get; }

    public PipetteSampleEventArgs(int x, int y, int spriteId, int layer, MapFlags flags, string? itemId, string? characterId)
    {
        TileX = x;
        TileY = y;
        SpriteId = spriteId;
        Layer = layer;
        Flags = flags;
        ItemId = itemId;
        CharacterId = characterId;
    }
}
