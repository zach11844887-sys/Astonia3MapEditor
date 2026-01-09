using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Astonia3.Editor.Core.Models.Entities;
using Astonia3.Editor.Core.Services.FileIO;

namespace Astonia3.Editor.ViewModels;

public partial class EntityBrowserViewModel : ViewModelBase
{
    private readonly IEntityService _entityService;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private ObservableCollection<CharacterDefinition> _filteredCharacters = new();

    [ObservableProperty]
    private ObservableCollection<ItemDefinition> _filteredItems = new();

    [ObservableProperty]
    private CharacterDefinition? _selectedCharacter;

    [ObservableProperty]
    private ItemDefinition? _selectedItem;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusText = "No entities loaded";

    [ObservableProperty]
    private int _selectedTab = 0; // 0 = Characters, 1 = Items

    public EntityBrowserViewModel(IEntityService entityService)
    {
        _entityService = entityService;
        RefreshLists();
    }

    partial void OnSearchQueryChanged(string value)
    {
        RefreshLists();
    }

    partial void OnSelectedTabChanged(int value)
    {
        RefreshLists();
    }

    private void RefreshLists()
    {
        var query = SearchQuery?.Trim() ?? string.Empty;

        // Filter characters
        FilteredCharacters.Clear();
        foreach (var character in _entityService.SearchCharacters(query).Take(500))
        {
            FilteredCharacters.Add(character);
        }

        // Filter items
        FilteredItems.Clear();
        foreach (var item in _entityService.SearchItems(query).Take(500))
        {
            FilteredItems.Add(item);
        }

        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var charCount = _entityService.CharacterCount;
        var itemCount = _entityService.ItemCount;

        if (charCount == 0 && itemCount == 0)
        {
            StatusText = "No entities loaded";
        }
        else
        {
            var showing = SelectedTab == 0 ? FilteredCharacters.Count : FilteredItems.Count;
            var total = SelectedTab == 0 ? charCount : itemCount;
            var type = SelectedTab == 0 ? "characters" : "items";

            if (string.IsNullOrEmpty(SearchQuery))
            {
                StatusText = $"{total} {type}";
            }
            else
            {
                StatusText = $"Showing {showing} of {total} {type}";
            }
        }
    }

    [RelayCommand]
    public void Refresh()
    {
        RefreshLists();
    }

    [RelayCommand]
    public void ClearSearch()
    {
        SearchQuery = string.Empty;
    }

    [RelayCommand]
    public void SelectCharacter(CharacterDefinition? character)
    {
        SelectedCharacter = character;
        SelectedItem = null;
        CharacterSelected?.Invoke(this, character);
    }

    [RelayCommand]
    public void SelectItem(ItemDefinition? item)
    {
        SelectedItem = item;
        SelectedCharacter = null;
        ItemSelected?.Invoke(this, item);
    }

    public void NotifyEntitiesLoaded()
    {
        RefreshLists();
    }

    // Events for when entities are selected (for placing on map)
    public event EventHandler<CharacterDefinition?>? CharacterSelected;
    public event EventHandler<ItemDefinition?>? ItemSelected;
}
