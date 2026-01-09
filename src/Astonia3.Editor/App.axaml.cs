using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Astonia3.Editor.ViewModels;
using Astonia3.Editor.Views;
using Astonia3.Editor.Core.Services.FileIO;
using Astonia3.Editor.Core.Services.Sprites;
using Astonia3.Editor.Core.Services.Settings;

namespace Astonia3.Editor;

public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }
    public static PakFileService? SpriteService { get; private set; }
    public static EntityService? EntityService { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Create services
            var mapFileService = new MapFileService();
            SpriteService = new PakFileService();
            EntityService = new EntityService();

            // Create main view model
            var viewModel = new MainWindowViewModel(mapFileService, SpriteService, EntityService);

            // Create and show main window
            MainWindow = new MainWindow
            {
                DataContext = viewModel
            };

            desktop.MainWindow = MainWindow;
            desktop.ShutdownRequested += (s, e) =>
            {
                SpriteService?.Dispose();
            };

            // Automatically load sprites from last used location after window is shown
            MainWindow.Opened += async (s, e) =>
            {
                var settings = EditorSettings.Load();
                if (!string.IsNullOrEmpty(settings.LastSpritesFolder) && Directory.Exists(settings.LastSpritesFolder))
                {
                    await viewModel.LoadSpritesFromFolder(settings.LastSpritesFolder);
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
