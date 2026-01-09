using CommunityToolkit.Mvvm.ComponentModel;
using Astonia3.Editor.Core.Models.Map;
using Astonia3.Editor.Core.Services.Sprites;

namespace Astonia3.Editor.ViewModels;

public partial class InspectorViewModel : ViewModelBase
{
    private readonly IPakFileService? _spriteService;

    [ObservableProperty]
    private int _tileX = -1;

    [ObservableProperty]
    private int _tileY = -1;

    [ObservableProperty]
    private MapField? _currentField;

    [ObservableProperty]
    private string _groundSprite1Info = "(none)";

    [ObservableProperty]
    private string _groundSprite2Info = "(none)";

    [ObservableProperty]
    private string _foregroundSprite1Info = "(none)";

    [ObservableProperty]
    private string _foregroundSprite2Info = "(none)";

    [ObservableProperty]
    private string _flagsDisplay = "(no flags set)";

    [ObservableProperty]
    private string _flagLetters = "";

    [ObservableProperty]
    private string _itemInfo = "(none)";

    [ObservableProperty]
    private string _characterInfo = "(none)";

    [ObservableProperty]
    private bool _hasData = false;

    public InspectorViewModel()
    {
    }

    public InspectorViewModel(IPakFileService spriteService)
    {
        _spriteService = spriteService;
    }

    public void UpdateFromTile(int x, int y, MapDocument? document)
    {
        TileX = x;
        TileY = y;

        if (document == null || x < 0 || y < 0 || !document.IsInBounds(x, y))
        {
            ClearDisplay();
            return;
        }

        var field = document.GetField(x, y);
        if (field == null)
        {
            ClearDisplay();
            return;
        }

        CurrentField = field;
        HasData = true;

        // Update sprite info
        GroundSprite1Info = FormatSpriteInfo(field.GroundSprite1);
        GroundSprite2Info = FormatSpriteInfo(field.GroundSprite2);
        ForegroundSprite1Info = FormatSpriteInfo(field.ForegroundSprite1);
        ForegroundSprite2Info = FormatSpriteInfo(field.ForegroundSprite2);

        // Update flags
        if (field.Flags != MapFlags.None)
        {
            var activeFlags = MapFlagsHelper.GetActiveFlags(field.Flags).ToList();
            FlagsDisplay = string.Join(", ", activeFlags);
            FlagLetters = MapFlagsHelper.GetFlagLetters(field.Flags);
        }
        else
        {
            FlagsDisplay = "(no flags set)";
            FlagLetters = "";
        }

        // Update entity info
        ItemInfo = !string.IsNullOrEmpty(field.ItemUniqueId) ? field.ItemUniqueId : "(none)";
        CharacterInfo = !string.IsNullOrEmpty(field.CharacterUniqueId) ? field.CharacterUniqueId : "(none)";
    }

    private string FormatSpriteInfo(int spriteId)
    {
        if (spriteId == 0)
            return "(none)";

        if (_spriteService != null)
        {
            var sprite = _spriteService.GetSprite(spriteId);
            if (sprite != null)
            {
                return $"{spriteId} ({sprite.Width}x{sprite.Height})";
            }
        }

        return spriteId.ToString();
    }

    private void ClearDisplay()
    {
        CurrentField = null;
        HasData = false;
        GroundSprite1Info = "(none)";
        GroundSprite2Info = "(none)";
        ForegroundSprite1Info = "(none)";
        ForegroundSprite2Info = "(none)";
        FlagsDisplay = "(no flags set)";
        FlagLetters = "";
        ItemInfo = "(none)";
        CharacterInfo = "(none)";
    }
}
