using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Astonia3.Editor.Core.Models.Sprites;
using Astonia3.Editor.Core.Services.Sprites;

namespace Astonia3.Editor.ViewModels;

/// <summary>
/// Represents a sprite entry in the browser
/// </summary>
public partial class SpriteEntry : ViewModelBase
{
    [ObservableProperty]
    private int _id;

    [ObservableProperty]
    private Sprite? _sprite;

    [ObservableProperty]
    private bool _isSelected;

    public int Width => Sprite?.Width ?? 0;
    public int Height => Sprite?.Height ?? 0;
}

public partial class SpriteBrowserViewModel : ViewModelBase
{
    private readonly IPakFileService _spriteService;
    private List<SpriteEntry> _allSprites = new();
    private List<SpriteEntry> _filteredList = new(); // Full filtered list before pagination

    [ObservableProperty]
    private ObservableCollection<SpriteEntry> _filteredSprites = new();

    [ObservableProperty]
    private SpriteEntry? _selectedSprite;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private int _minSpriteId = 0;

    [ObservableProperty]
    private int _maxSpriteId = 100000;

    [ObservableProperty]
    private string _statusText = "No sprites loaded";

    [ObservableProperty]
    private int _gridSize = 48;

    [ObservableProperty]
    private int _currentPage = 0;

    [ObservableProperty]
    private int _pageSize = 500;

    [ObservableProperty]
    private int _totalPages = 1;

    public bool CanGoNextPage => CurrentPage < TotalPages - 1;
    public bool CanGoPreviousPage => CurrentPage > 0;

    public SpriteBrowserViewModel(IPakFileService spriteService)
    {
        _spriteService = spriteService;
    }

    partial void OnSearchQueryChanged(string value)
    {
        CurrentPage = 0;
        ApplyFilter();
    }

    partial void OnMinSpriteIdChanged(int value)
    {
        CurrentPage = 0;
        ApplyFilter();
    }

    partial void OnMaxSpriteIdChanged(int value)
    {
        CurrentPage = 0;
        ApplyFilter();
    }

    partial void OnCurrentPageChanged(int value)
    {
        ApplyPagination();
        OnPropertyChanged(nameof(CanGoNextPage));
        OnPropertyChanged(nameof(CanGoPreviousPage));
    }

    public void RefreshSprites()
    {
        _allSprites.Clear();

        // Get all loaded sprite IDs
        var spriteIds = _spriteService.GetLoadedSpriteIds().OrderBy(id => id).ToList();

        foreach (var id in spriteIds)
        {
            var sprite = _spriteService.GetSprite(id);
            _allSprites.Add(new SpriteEntry
            {
                Id = id,
                Sprite = sprite
            });
        }

        ApplyFilter();
        UpdateStatus();
    }

    private void ApplyFilter()
    {
        _filteredList.Clear();

        var query = SearchQuery?.Trim() ?? string.Empty;
        bool hasIdQuery = int.TryParse(query, out int searchId);

        foreach (var entry in _allSprites)
        {
            // Filter by ID range
            if (entry.Id < MinSpriteId || entry.Id > MaxSpriteId)
                continue;

            // Filter by search query (if numeric, match ID prefix)
            if (!string.IsNullOrEmpty(query))
            {
                if (hasIdQuery)
                {
                    // Match if ID starts with the search number
                    if (!entry.Id.ToString().StartsWith(query))
                        continue;
                }
            }

            _filteredList.Add(entry);
        }

        // Calculate total pages
        TotalPages = Math.Max(1, (int)Math.Ceiling(_filteredList.Count / (double)PageSize));
        CurrentPage = Math.Min(CurrentPage, TotalPages - 1);

        OnPropertyChanged(nameof(CanGoNextPage));
        OnPropertyChanged(nameof(CanGoPreviousPage));

        ApplyPagination();
    }

    private void ApplyPagination()
    {
        FilteredSprites.Clear();

        int skip = CurrentPage * PageSize;
        var pageItems = _filteredList.Skip(skip).Take(PageSize);

        foreach (var entry in pageItems)
        {
            FilteredSprites.Add(entry);
        }

        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var total = _allSprites.Count;
        var filtered = _filteredList.Count;
        var showing = FilteredSprites.Count;

        if (total == 0)
        {
            StatusText = "No sprites loaded";
        }
        else if (TotalPages <= 1)
        {
            StatusText = $"{filtered} sprites";
        }
        else
        {
            int startId = CurrentPage * PageSize + 1;
            int endId = Math.Min(startId + showing - 1, filtered);
            StatusText = $"Page {CurrentPage + 1}/{TotalPages} ({startId}-{endId} of {filtered})";
        }
    }

    [RelayCommand]
    public void NextPage()
    {
        if (CanGoNextPage)
        {
            CurrentPage++;
        }
    }

    [RelayCommand]
    public void PreviousPage()
    {
        if (CanGoPreviousPage)
        {
            CurrentPage--;
        }
    }

    [RelayCommand]
    public void FirstPage()
    {
        CurrentPage = 0;
    }

    [RelayCommand]
    public void LastPage()
    {
        CurrentPage = TotalPages - 1;
    }

    [RelayCommand]
    public void SelectSprite(SpriteEntry? entry)
    {
        if (SelectedSprite != null)
            SelectedSprite.IsSelected = false;

        SelectedSprite = entry;

        if (SelectedSprite != null)
            SelectedSprite.IsSelected = true;

        SpriteSelected?.Invoke(this, entry?.Id ?? 0);
    }

    [RelayCommand]
    public void ClearSearch()
    {
        SearchQuery = string.Empty;
    }

    [RelayCommand]
    public void ZoomIn()
    {
        GridSize = Math.Min(GridSize + 16, 128);
    }

    [RelayCommand]
    public void ZoomOut()
    {
        GridSize = Math.Max(GridSize - 16, 32);
    }

    /// <summary>Event fired when a sprite is selected</summary>
    public event EventHandler<int>? SpriteSelected;
}
