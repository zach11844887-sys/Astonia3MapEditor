using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Astonia3.Editor.ViewModels;

namespace Astonia3.Editor.Views.Panels;

public partial class SyncPanelView : UserControl
{
    public SyncPanelView()
    {
        InitializeComponent();
    }

    private async void OnBrowseFolderClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Project Folder",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            var folder = folders[0];
            var path = folder.TryGetLocalPath();

            if (!string.IsNullOrEmpty(path) && DataContext is SyncPanelViewModel vm)
            {
                vm.SetProjectFolder(path);
            }
        }
    }
}
