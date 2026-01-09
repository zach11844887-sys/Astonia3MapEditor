using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Astonia3.Editor.Core.Services.Server;

namespace Astonia3.Editor.Views.Dialogs;

public partial class RemoteFolderDownloadDialog : Window
{
    private readonly SshReloadService _sshService;
    private readonly string _filePattern;
    private string _currentPath;
    private readonly string _localTempFolder;
    private readonly Stack<string> _navigationHistory = new();

    public ObservableCollection<FolderListItem> Folders { get; } = new();

    public RemoteFolderDownloadDialog()
    {
        InitializeComponent();
        _sshService = new SshReloadService();
        _filePattern = "*.*";
        _currentPath = "/";
        _localTempFolder = Path.Combine(Path.GetTempPath(), "Astonia3Editor");
    }

    public RemoteFolderDownloadDialog(SshReloadService sshService, string initialPath, string filePattern, string title)
    {
        InitializeComponent();
        _sshService = sshService;
        _filePattern = filePattern;
        _currentPath = initialPath;
        _localTempFolder = Path.Combine(Path.GetTempPath(), "Astonia3Editor");
        Directory.CreateDirectory(_localTempFolder);

        Title = title;
        FolderListBox.ItemsSource = Folders;
        PathTextBox.Text = _currentPath;

        _sshService.ErrorOccurred += (s, msg) => StatusText.Text = $"Error: {msg}";

        Loaded += (s, e) => LoadDirectory(_currentPath);
    }

    private void LoadDirectory(string path, bool addToHistory = true)
    {
        if (!_sshService.IsSftpConnected)
        {
            StatusText.Text = "SFTP not connected";
            return;
        }

        // Ensure forward slashes
        path = path.Replace('\\', '/');

        if (!_sshService.RemotePathExists(path))
        {
            StatusText.Text = $"Path not found: {path}";
            return;
        }

        if (addToHistory && !string.IsNullOrEmpty(_currentPath) && _currentPath != path)
        {
            _navigationHistory.Push(_currentPath);
        }

        StatusText.Text = $"Loading {path}...";
        Folders.Clear();

        var files = _sshService.ListFiles(path);
        var matchingFileCount = CountMatchingFiles(files);

        // Add directories
        foreach (var file in files.Where(f => f.IsDirectory))
        {
            Folders.Add(new FolderListItem
            {
                Name = file.Name,
                FullPath = file.FullPath,
                IsDirectory = true,
                Icon = "\U0001F4C1",
                FileCount = ""
            });
        }

        _currentPath = path;
        PathTextBox.Text = path;
        StatusText.Text = $"{Folders.Count} folders, {matchingFileCount} matching files in this directory";
        UpdateButtons();
    }

    private int CountMatchingFiles(List<SftpFileInfo> files)
    {
        var patterns = _filePattern.Split(';');
        int count = 0;

        foreach (var file in files.Where(f => !f.IsDirectory))
        {
            foreach (var pattern in patterns)
            {
                var ext = pattern.Replace("*", "").ToLower();
                if (file.Name.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                {
                    count++;
                    break;
                }
            }
        }

        return count;
    }

    private void UpdateButtons()
    {
        BackButton.IsEnabled = _navigationHistory.Count > 0;

        // Enable download if we have matching files in current directory
        var files = _sshService.ListFiles(_currentPath);
        var matchingCount = CountMatchingFiles(files);
        DownloadButton.IsEnabled = matchingCount > 0;
    }

    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        if (_navigationHistory.Count > 0)
        {
            var previousPath = _navigationHistory.Pop();
            LoadDirectory(previousPath, addToHistory: false);
        }
    }

    private void OnUpClick(object? sender, RoutedEventArgs e)
    {
        var parent = Path.GetDirectoryName(_currentPath.TrimEnd('/'));
        if (!string.IsNullOrEmpty(parent))
        {
            parent = parent.Replace('\\', '/');
            LoadDirectory(parent);
        }
        else
        {
            LoadDirectory("/");
        }
    }

    private void OnGoClick(object? sender, RoutedEventArgs e)
    {
        var path = PathTextBox.Text?.Trim();
        if (!string.IsNullOrEmpty(path))
        {
            path = path.Replace('\\', '/');
            LoadDirectory(path);
        }
    }

    private void OnFolderDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (FolderListBox.SelectedItem is FolderListItem item && item.IsDirectory)
        {
            LoadDirectory(item.FullPath);
        }
    }

    private void OnFolderSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Selection doesn't matter for folders - we download the current directory
    }

    private void OnDownloadClick(object? sender, RoutedEventArgs e)
    {
        var files = _sshService.ListFiles(_currentPath);
        var patterns = _filePattern.Split(';');
        var filesToDownload = new List<SftpFileInfo>();

        foreach (var file in files.Where(f => !f.IsDirectory))
        {
            foreach (var pattern in patterns)
            {
                var ext = pattern.Replace("*", "").ToLower();
                if (file.Name.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                {
                    filesToDownload.Add(file);
                    break;
                }
            }
        }

        if (filesToDownload.Count == 0)
        {
            StatusText.Text = "No matching files to download";
            return;
        }

        // Create local folder for downloads
        var folderName = Path.GetFileName(_currentPath.TrimEnd('/'));
        var localFolder = Path.Combine(_localTempFolder, folderName + "_" + DateTime.Now.Ticks);
        Directory.CreateDirectory(localFolder);

        ProgressBar.IsVisible = true;
        ProgressBar.Maximum = filesToDownload.Count;
        ProgressBar.Value = 0;
        DownloadButton.IsEnabled = false;

        int downloaded = 0;
        int failed = 0;

        foreach (var file in filesToDownload)
        {
            StatusText.Text = $"Downloading {file.Name}... ({downloaded + 1}/{filesToDownload.Count})";
            var localPath = Path.Combine(localFolder, file.Name);

            if (_sshService.DownloadFile(file.FullPath, localPath))
            {
                downloaded++;
            }
            else
            {
                failed++;
            }

            ProgressBar.Value = downloaded + failed;
        }

        ProgressBar.IsVisible = false;

        if (downloaded > 0)
        {
            StatusText.Text = $"Downloaded {downloaded} files" + (failed > 0 ? $" ({failed} failed)" : "");
            Close(localFolder);
        }
        else
        {
            StatusText.Text = "Download failed";
            DownloadButton.IsEnabled = true;
        }
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Close(null);
    }
}

public class FolderListItem
{
    public string Name { get; set; } = "";
    public string FullPath { get; set; } = "";
    public bool IsDirectory { get; set; }
    public string Icon { get; set; } = "";
    public string FileCount { get; set; } = "";
}
