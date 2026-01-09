using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Astonia3.Editor.Core.Models.Prefabs;
using Astonia3.Editor.Core.Services.Prefabs;
using Astonia3.Editor.Core.Services.DragDrop;
using Astonia3.Editor.Views.Panels;
using SkiaSharp;

namespace Astonia3.Editor.ViewModels;

public partial class PrefabBrowserViewModel : ViewModelBase
{
    private readonly PrefabService _prefabService;

    [ObservableProperty]
    private ObservableCollection<PrefabCategoryViewModel> _categories = [];

    [ObservableProperty]
    private ObservableCollection<PrefabEntryViewModel> _filteredPrefabs = [];

    [ObservableProperty]
    private PrefabEntryViewModel? _selectedPrefab;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private string? _selectedCategory;

    [ObservableProperty]
    private bool _isLoaded;

    [ObservableProperty]
    private string _statusText = "No prefabs loaded";

    public PrefabService PrefabService => _prefabService;

    public PrefabBrowserViewModel()
    {
        _prefabService = new PrefabService();
        _prefabService.PrefabsChanged += OnPrefabsChanged;
    }

    public async Task LoadPrefabsAsync(string projectPath)
    {
        await _prefabService.LoadPrefabsAsync(projectPath);
        IsLoaded = true;
    }

    private void OnPrefabsChanged(object? sender, EventArgs e)
    {
        RefreshCategories();
        RefreshFilteredPrefabs();
    }

    private void RefreshCategories()
    {
        Categories.Clear();

        // Add "All" category
        Categories.Add(new PrefabCategoryViewModel
        {
            Name = "All",
            Count = _prefabService.Prefabs.Count,
            IsSelected = SelectedCategory == null || SelectedCategory == "All"
        });

        // Add each category
        foreach (var category in _prefabService.CategorizedPrefabs)
        {
            Categories.Add(new PrefabCategoryViewModel
            {
                Name = category.Name,
                Count = category.Count,
                IsSelected = SelectedCategory == category.Name
            });
        }
    }

    private void RefreshFilteredPrefabs()
    {
        FilteredPrefabs.Clear();

        IEnumerable<Prefab> prefabs = _prefabService.Prefabs;

        // Filter by search query
        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            prefabs = _prefabService.Search(SearchQuery);
        }

        // Filter by category
        if (!string.IsNullOrEmpty(SelectedCategory) && SelectedCategory != "All")
        {
            prefabs = prefabs.Where(p => p.Category == SelectedCategory);
        }

        foreach (var prefab in prefabs)
        {
            var vm = new PrefabEntryViewModel(prefab)
            {
                Thumbnail = _prefabService.LoadThumbnail(prefab)
            };
            FilteredPrefabs.Add(vm);
        }

        UpdateStatusText();
    }

    private void UpdateStatusText()
    {
        var total = _prefabService.Prefabs.Count;
        var showing = FilteredPrefabs.Count;

        if (total == 0)
        {
            StatusText = "No prefabs loaded";
        }
        else if (showing == total)
        {
            StatusText = $"{total} prefab{(total != 1 ? "s" : "")}";
        }
        else
        {
            StatusText = $"Showing {showing} of {total} prefabs";
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        RefreshFilteredPrefabs();
    }

    partial void OnSelectedCategoryChanged(string? value)
    {
        // Update category selection state
        foreach (var cat in Categories)
        {
            cat.IsSelected = cat.Name == value || (value == null && cat.Name == "All");
        }

        RefreshFilteredPrefabs();
    }

    [RelayCommand]
    private void SelectCategory(PrefabCategoryViewModel category)
    {
        SelectedCategory = category.Name == "All" ? null : category.Name;
    }

    [RelayCommand]
    private void SelectPrefab(PrefabEntryViewModel prefab)
    {
        // Deselect previous
        if (SelectedPrefab != null)
        {
            SelectedPrefab.IsSelected = false;
        }

        SelectedPrefab = prefab;
        prefab.IsSelected = true;
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchQuery = string.Empty;
    }

    [RelayCommand]
    private async Task DeletePrefab(PrefabEntryViewModel prefabVm)
    {
        await _prefabService.DeletePrefabAsync(prefabVm.Prefab.Id);
    }

    public void StartPrefabDrag(PrefabEntryViewModel prefabVm)
    {
        var dragService = SpriteBrowserView.DragDropService;

        // Use the thumbnail as the preview
        dragService.StartPrefabDrag(
            prefabVm.Prefab.Id,
            prefabVm.Thumbnail,
            prefabVm.Prefab.Width,
            prefabVm.Prefab.Height
        );
    }
}

public partial class PrefabCategoryViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private int _count;

    [ObservableProperty]
    private bool _isSelected;
}

public partial class PrefabEntryViewModel : ViewModelBase
{
    public Prefab Prefab { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private SKBitmap? _thumbnail;

    public string Id => Prefab.Id;
    public string Name => Prefab.Name;
    public string Category => Prefab.Category;
    public int Width => Prefab.Width;
    public int Height => Prefab.Height;
    public string SizeText => $"{Width}x{Height}";

    public PrefabEntryViewModel(Prefab prefab)
    {
        Prefab = prefab;
    }
}
