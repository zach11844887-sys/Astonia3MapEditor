using Renci.SshNet;
using Renci.SshNet.Sftp;

namespace Astonia3.Editor.Core.Services.Server;

/// <summary>
/// Service for reloading maps on the Astonia 3 server via SSH.
/// Uses the SIGUSR1 + trigger file approach.
/// Also provides SFTP for file transfer.
/// </summary>
public class SshReloadService : IDisposable
{
    private SshClient? _sshClient;
    private SftpClient? _sftpClient;
    private bool _disposed;

    public bool IsConnected => _sshClient?.IsConnected ?? false;
    public string? Host { get; private set; }
    public string? Username { get; private set; }

    public event EventHandler<string>? StatusChanged;
    public event EventHandler<string>? ErrorOccurred;

    /// <summary>Connect to the server via SSH using password authentication</summary>
    public bool Connect(string host, int port, string username, string password)
    {
        try
        {
            Disconnect();

            Host = host;
            Username = username;

            _sshClient = new SshClient(host, port, username, password);
            _sshClient.ConnectionInfo.Timeout = TimeSpan.FromSeconds(10);
            _sshClient.Connect();

            if (_sshClient.IsConnected)
            {
                // Also connect SFTP
                try
                {
                    _sftpClient = new SftpClient(host, port, username, password);
                    _sftpClient.Connect();
                }
                catch (Exception ex)
                {
                    StatusChanged?.Invoke(this, $"Connected (SFTP failed: {ex.Message})");
                    return true;
                }

                StatusChanged?.Invoke(this, $"Connected to {username}@{host}");
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"SSH connection failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Connect to the server via SSH using key file authentication</summary>
    public bool ConnectWithKey(string host, int port, string username, string keyFilePath, string? passphrase = null)
    {
        try
        {
            Disconnect();

            Host = host;
            Username = username;

            PrivateKeyFile keyFile;
            if (string.IsNullOrEmpty(passphrase))
                keyFile = new PrivateKeyFile(keyFilePath);
            else
                keyFile = new PrivateKeyFile(keyFilePath, passphrase);

            _sshClient = new SshClient(host, port, username, keyFile);
            _sshClient.ConnectionInfo.Timeout = TimeSpan.FromSeconds(10);
            _sshClient.Connect();

            if (_sshClient.IsConnected)
            {
                StatusChanged?.Invoke(this, $"Connected to {username}@{host} (key auth)");
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"SSH connection failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Disconnect from the server</summary>
    public void Disconnect()
    {
        if (_sftpClient != null)
        {
            if (_sftpClient.IsConnected)
                _sftpClient.Disconnect();
            _sftpClient.Dispose();
            _sftpClient = null;
        }

        if (_sshClient != null)
        {
            if (_sshClient.IsConnected)
            {
                _sshClient.Disconnect();
                StatusChanged?.Invoke(this, "Disconnected");
            }
            _sshClient.Dispose();
            _sshClient = null;
        }
    }

    /// <summary>
    /// Reload a map on the server using SIGUSR1 + trigger file.
    /// </summary>
    /// <param name="serverMapPath">Full path to the map file on the server (e.g., /home/astonia/server/zones/1/above1.map)</param>
    /// <param name="areaId">The area ID to reload (used to target the correct server process)</param>
    public bool ReloadMap(string serverMapPath, int areaId)
    {
        if (!IsConnected || _sshClient == null)
        {
            ErrorOccurred?.Invoke(this, "Not connected to server");
            return false;
        }

        try
        {
            // Step 1: Write the trigger file
            var triggerFile = $"/tmp/astonia_reload_{areaId}.txt";
            var writeCommand = $"echo '{serverMapPath}' > {triggerFile}";

            StatusChanged?.Invoke(this, $"Writing trigger file for area {areaId}...");
            var writeResult = _sshClient.RunCommand(writeCommand);

            if (writeResult.ExitStatus != 0)
            {
                ErrorOccurred?.Invoke(this, $"Failed to write trigger file: {writeResult.Error}");
                return false;
            }

            // Step 2: Send SIGUSR1 to the server process
            var signalCommand = $"pkill -SIGUSR1 -f \"./server -a {areaId} \"";

            StatusChanged?.Invoke(this, $"Sending reload signal to area {areaId}...");
            var signalResult = _sshClient.RunCommand(signalCommand);

            // pkill returns 0 if a process was signaled, 1 if no process matched
            if (signalResult.ExitStatus == 0)
            {
                StatusChanged?.Invoke(this, $"Map reload triggered for area {areaId}");
                return true;
            }
            else if (signalResult.ExitStatus == 1)
            {
                ErrorOccurred?.Invoke(this, $"No server process found for area {areaId}");
                return false;
            }
            else
            {
                ErrorOccurred?.Invoke(this, $"Signal failed: {signalResult.Error}");
                return false;
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Reload failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Test the SSH connection by running a simple command</summary>
    public bool TestConnection()
    {
        if (!IsConnected || _sshClient == null)
            return false;

        try
        {
            var result = _sshClient.RunCommand("echo 'ping'");
            return result.ExitStatus == 0 && result.Result.Trim() == "ping";
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Run a custom command on the server</summary>
    public (bool success, string output, string error) RunCommand(string command)
    {
        if (!IsConnected || _sshClient == null)
            return (false, "", "Not connected");

        try
        {
            var result = _sshClient.RunCommand(command);
            return (result.ExitStatus == 0, result.Result, result.Error);
        }
        catch (Exception ex)
        {
            return (false, "", ex.Message);
        }
    }

    #region SFTP Operations

    /// <summary>Check if SFTP is available</summary>
    public bool IsSftpConnected => _sftpClient?.IsConnected ?? false;

    /// <summary>List files in a directory on the server</summary>
    public List<SftpFileInfo> ListFiles(string path)
    {
        var result = new List<SftpFileInfo>();

        if (_sftpClient == null || !_sftpClient.IsConnected)
        {
            ErrorOccurred?.Invoke(this, "SFTP not connected");
            return result;
        }

        try
        {
            var files = _sftpClient.ListDirectory(path);
            foreach (var file in files)
            {
                if (file.Name == "." || file.Name == "..") continue;

                result.Add(new SftpFileInfo
                {
                    Name = file.Name,
                    FullPath = file.FullName,
                    IsDirectory = file.IsDirectory,
                    Size = file.Length,
                    LastModified = file.LastWriteTime
                });
            }

            return result.OrderByDescending(f => f.IsDirectory).ThenBy(f => f.Name).ToList();
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Failed to list directory: {ex.Message}");
            return result;
        }
    }

    /// <summary>Download a file from the server</summary>
    public bool DownloadFile(string remotePath, string localPath)
    {
        if (_sftpClient == null || !_sftpClient.IsConnected)
        {
            ErrorOccurred?.Invoke(this, "SFTP not connected");
            return false;
        }

        try
        {
            using var fileStream = File.Create(localPath);
            _sftpClient.DownloadFile(remotePath, fileStream);
            StatusChanged?.Invoke(this, $"Downloaded: {Path.GetFileName(remotePath)}");
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Download failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Upload a file to the server</summary>
    public bool UploadFile(string localPath, string remotePath)
    {
        if (_sftpClient == null || !_sftpClient.IsConnected)
        {
            ErrorOccurred?.Invoke(this, "SFTP not connected");
            return false;
        }

        try
        {
            using var fileStream = File.OpenRead(localPath);
            _sftpClient.UploadFile(fileStream, remotePath, true);
            StatusChanged?.Invoke(this, $"Uploaded: {Path.GetFileName(localPath)}");
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Upload failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Check if a remote path exists</summary>
    public bool RemotePathExists(string path)
    {
        if (_sftpClient == null || !_sftpClient.IsConnected)
            return false;

        try
        {
            return _sftpClient.Exists(path);
        }
        catch
        {
            return false;
        }
    }

    #endregion

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Disconnect();
    }
}

/// <summary>Simple SFTP file info class</summary>
public class SftpFileInfo
{
    public string Name { get; set; } = "";
    public string FullPath { get; set; } = "";
    public bool IsDirectory { get; set; }
    public long Size { get; set; }
    public DateTime LastModified { get; set; }
}
