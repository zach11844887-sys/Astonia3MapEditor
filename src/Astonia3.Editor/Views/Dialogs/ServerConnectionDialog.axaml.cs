using Avalonia.Controls;
using Avalonia.Interactivity;
using Astonia3.Editor.ViewModels;

namespace Astonia3.Editor.Views.Dialogs;

public partial class ServerConnectionDialog : Window
{
    private readonly ServerViewModel _serverViewModel;

    public ServerConnectionDialog()
    {
        InitializeComponent();
        _serverViewModel = new ServerViewModel();
        LoadSettings();
    }

    public ServerConnectionDialog(ServerViewModel serverViewModel)
    {
        InitializeComponent();
        _serverViewModel = serverViewModel;
        LoadSettings();

        // Subscribe to status changes
        _serverViewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(ServerViewModel.StatusMessage))
            {
                StatusText.Text = _serverViewModel.StatusMessage;
            }
            else if (e.PropertyName == nameof(ServerViewModel.IsConnected))
            {
                UpdateButtonStates();
            }
        };

        UpdateButtonStates();
    }

    private void LoadSettings()
    {
        HostTextBox.Text = _serverViewModel.ServerHost;
        PortTextBox.Text = _serverViewModel.SshPort.ToString();
        UsernameTextBox.Text = _serverViewModel.SshUsername;
        PasswordTextBox.Text = _serverViewModel.SshPassword;
        ServerPathTextBox.Text = _serverViewModel.ServerBasePath;
        AreaIdTextBox.Text = _serverViewModel.AreaId.ToString();
        StatusText.Text = _serverViewModel.StatusMessage;
    }

    private void ApplySettingsToViewModel()
    {
        _serverViewModel.ServerHost = HostTextBox.Text ?? "";

        if (int.TryParse(PortTextBox.Text, out var port))
            _serverViewModel.SshPort = port;

        _serverViewModel.SshUsername = UsernameTextBox.Text ?? "";
        _serverViewModel.SshPassword = PasswordTextBox.Text ?? "";
        _serverViewModel.ServerBasePath = ServerPathTextBox.Text ?? "";

        if (int.TryParse(AreaIdTextBox.Text, out var areaId))
            _serverViewModel.AreaId = areaId;
    }

    private void SaveSettingsToDisk()
    {
        ApplySettingsToViewModel();
        _serverViewModel.SaveSettings();
        StatusText.Text = "Settings saved";
    }

    private void UpdateButtonStates()
    {
        ConnectButton.IsEnabled = !_serverViewModel.IsConnected;
        DisconnectButton.IsEnabled = _serverViewModel.IsConnected;

        if (_serverViewModel.IsConnected)
        {
            StatusText.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromRgb(0x89, 0xD1, 0x85)); // Green
        }
        else
        {
            StatusText.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromRgb(0x96, 0x96, 0x96)); // Gray
        }
    }

    private void OnConnectClick(object? sender, RoutedEventArgs e)
    {
        ApplySettingsToViewModel();
        _serverViewModel.ConnectCommand.Execute(null);
        // SaveSettings is called automatically on successful connection
    }

    private void OnDisconnectClick(object? sender, RoutedEventArgs e)
    {
        _serverViewModel.DisconnectCommand.Execute(null);
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        SaveSettingsToDisk();
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        ApplySettingsToViewModel();
        Close();
    }
}
