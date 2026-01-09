using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Astonia3.Editor.Core.Services.Server;

namespace Astonia3.Editor.Views.Dialogs;

public partial class RemoteFileBrowserDialog : Window
{
    private readonly SshReloadService _sshService;
    private string _currentPath;
    private readonly string _localTempFolder;
    private readonly Stack<string> _navigationHistory = new();

    public ObservableCollection<FileListItem> Files { get; } = new();

    /// <summary>Path to the downloaded file (if user downloaded one)</summary>
    public string? DownloadedFilePath { get; private set; }

    /// <summary>Remote path of the downloaded file</summary>
    public string? RemoteFilePath { get; private set; }

    public RemoteFileBrowserDialog()
    {
        InitializeComponent();
        _sshService = new SshReloadService();
        _currentPath = "/";
        _localTempFolder = Path.Combine(Path.GetTempPath(), "Astonia3Editor");
        Directory.CreateDirectory(_localTempFolder);
    }

    public RemoteFileBrowserDialog(SshReloadService sshService, string initialPath = "/")
    {
        InitializeComponent();
        _sshService = sshService;
        _currentPath = initialPath;
        _localTempFolder = Path.Combine(Path.GetTempPath(), "Astonia3Editor");
        Directory.CreateDirectory(_localTempFolder);

        FileListBox.ItemsSource = Files;
        PathTextBox.Text = _currentPath;

        // Subscribe to error events to show in status
        _sshService.ErrorOccurred += (s, msg) => StatusText.Text = $"Error: {msg}";
        _sshService.StatusChanged += (s, msg) => StatusText.Text = msg;

        Loaded += (s, e) => LoadDirectory(_currentPath);
    }

    private void LoadDirectory(string path, bool addToHistory = true)
    {
        if (!_sshService.IsSftpConnected)
        {
            StatusText.Text = "SFTP not connected - reconnect via Server > Connection Settings";
            return;
        }

        // Check if path exists first
        if (!_sshService.RemotePathExists(path))
        {
            StatusText.Text = $"Path not found: {path}";
            return;
        }

        // Add current path to history before navigating (if we have a current path)
        if (addToHistory && !string.IsNullOrEmpty(_currentPath) && _currentPath != path)
        {
            _navigationHistory.Push(_currentPath);
        }

        StatusText.Text = $"Loading {path}...";
        Files.Clear();

        var files = _sshService.ListFiles(path);

        foreach (var file in files)
        {
            Files.Add(new FileListItem
            {
                Name = file.Name,
                FullPath = file.FullPath,
                IsDirectory = file.IsDirectory,
                Size = file.Size,
                Icon = file.IsDirectory ? "\U0001F4C1" : GetFileIcon(file.Name),
                SizeDisplay = file.IsDirectory ? "" : FormatSize(file.Size)
            });
        }

        _currentPath = path;
        PathTextBox.Text = path;
        StatusText.Text = files.Count == 0 ? $"Empty directory: {path}" : $"{Files.Count} items";
        UpdateBackButton();
    }

    private void UpdateBackButton()
    {
        BackButton.IsEnabled = _navigationHistory.Count > 0;
    }

    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        if (_navigationHistory.Count > 0)
        {
            var previousPath = _navigationHistory.Pop();
            LoadDirectory(previousPath, addToHistory: false);
        }
    }

    private string GetFileIcon(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLower();
        return ext switch
        {
            ".map" => "\U0001F5FA",  // Map icon
            ".chr" => "\U0001F464",  // Character icon
            ".itm" => "\U0001F4E6",  // Item/package icon
            _ => "\U0001F4C4"        // Document icon
        };
    }

    private string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024.0):F1} MB";
    }

    private void OnUpClick(object? sender, RoutedEventArgs e)
    {
        // Get parent directory, ensuring we use Unix-style forward slashes
        var parent = Path.GetDirectoryName(_currentPath.TrimEnd('/'));
        if (!string.IsNullOrEmpty(parent))
        {
            // Convert Windows backslashes to Unix forward slashes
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
            // Ensure Unix-style forward slashes
            path = path.Replace('\\', '/');
            LoadDirectory(path);
        }
    }

    private void OnFileDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (FileListBox.SelectedItem is FileListItem item)
        {
            if (item.IsDirectory)
            {
                LoadDirectory(item.FullPath);
            }
            else if (item.Name.EndsWith(".map", StringComparison.OrdinalIgnoreCase))
            {
                // Double-click on .map file - download and open
                DownloadAndClose(item);
            }
        }
    }

    private void OnFileSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        var item = FileListBox.SelectedItem as FileListItem;
        DownloadButton.IsEnabled = item != null && !item.IsDirectory;
    }

    private void OnDownloadClick(object? sender, RoutedEventArgs e)
    {
        if (FileListBox.SelectedItem is FileListItem item && !item.IsDirectory)
        {
            DownloadAndClose(item);
        }
    }

    private void DownloadAndClose(FileListItem item)
    {
        var localPath = Path.Combine(_localTempFolder, item.Name);
        StatusText.Text = $"Downloading {item.Name}...";

        if (_sshService.DownloadFile(item.FullPath, localPath))
        {
            DownloadedFilePath = localPath;
            RemoteFilePath = item.FullPath;
            StatusText.Text = "Downloaded successfully";
            Close(true);
        }
        else
        {
            StatusText.Text = "Download failed";
        }
    }

    private async void OnUploadClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = GetTopLevel(this);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select file to upload",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Map files") { Patterns = new[] { "*.map" } },
                new FilePickerFileType("All files") { Patterns = new[] { "*.*" } }
            }
        });

        if (files.Count > 0)
        {
            var localFile = files[0].Path.LocalPath;
            var remotePath = _currentPath.TrimEnd('/') + "/" + Path.GetFileName(localFile);

            StatusText.Text = $"Uploading {Path.GetFileName(localFile)}...";

            if (_sshService.UploadFile(localFile, remotePath))
            {
                StatusText.Text = "Uploaded successfully";
                LoadDirectory(_currentPath); // Refresh
            }
            else
            {
                StatusText.Text = "Upload failed";
            }
        }
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}

public class FileListItem
{
    public string Name { get; set; } = "";
    public string FullPath { get; set; } = "";
    public bool IsDirectory { get; set; }
    public long Size { get; set; }
    public string Icon { get; set; } = "";
    public string SizeDisplay { get; set; } = "";
}
