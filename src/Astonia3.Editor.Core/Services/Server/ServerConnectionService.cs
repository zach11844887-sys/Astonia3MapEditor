using System.Net.Sockets;
using System.Text;

namespace Astonia3.Editor.Core.Services.Server;

/// <summary>
/// Service for connecting to and communicating with the Astonia 3 server.
/// Supports sending commands for map reloading and other server operations.
/// </summary>
public class ServerConnectionService : IDisposable
{
    private TcpClient? _client;
    private NetworkStream? _stream;
    private bool _disposed;

    /// <summary>Current connection state</summary>
    public bool IsConnected => _client?.Connected ?? false;

    /// <summary>Server host</summary>
    public string? Host { get; private set; }

    /// <summary>Server port</summary>
    public int Port { get; private set; }

    /// <summary>Event fired when connection state changes</summary>
    public event EventHandler<ConnectionStateChangedEventArgs>? ConnectionStateChanged;

    /// <summary>Event fired when a response is received from the server</summary>
    public event EventHandler<ServerResponseEventArgs>? ResponseReceived;

    /// <summary>Event fired when an error occurs</summary>
    public event EventHandler<ServerErrorEventArgs>? ErrorOccurred;

    /// <summary>Connect to the Astonia 3 server</summary>
    public async Task<bool> ConnectAsync(string host, int port, int timeoutMs = 5000)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(ServerConnectionService));

        try
        {
            Disconnect();

            Host = host;
            Port = port;

            _client = new TcpClient();

            using var cts = new CancellationTokenSource(timeoutMs);
            await _client.ConnectAsync(host, port, cts.Token);

            _stream = _client.GetStream();
            ConnectionStateChanged?.Invoke(this, new ConnectionStateChangedEventArgs(true, host, port));
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, new ServerErrorEventArgs("Connection failed", ex));
            Disconnect();
            return false;
        }
    }

    /// <summary>Disconnect from the server</summary>
    public void Disconnect()
    {
        var wasConnected = IsConnected;

        _stream?.Close();
        _stream = null;

        _client?.Close();
        _client = null;

        if (wasConnected)
        {
            ConnectionStateChanged?.Invoke(this, new ConnectionStateChangedEventArgs(false, Host, Port));
        }
    }

    /// <summary>Send a command to the server</summary>
    public async Task<bool> SendCommandAsync(string command)
    {
        if (!IsConnected || _stream == null)
        {
            ErrorOccurred?.Invoke(this, new ServerErrorEventArgs("Not connected to server", null));
            return false;
        }

        try
        {
            var data = Encoding.UTF8.GetBytes(command + "\n");
            await _stream.WriteAsync(data);
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, new ServerErrorEventArgs("Failed to send command", ex));
            return false;
        }
    }

    /// <summary>Send a map reload command</summary>
    public async Task<bool> SendReloadMapAsync(string mapFilePath)
    {
        // Protocol: RELOAD <filepath>
        var command = $"RELOAD {mapFilePath}";
        if (!await SendCommandAsync(command))
            return false;

        // Wait for response
        var response = await ReadResponseAsync(5000);
        return response?.StartsWith("OK") == true;
    }

    /// <summary>Send a ping command to test connection</summary>
    public async Task<bool> SendPingAsync()
    {
        if (!await SendCommandAsync("PING"))
            return false;

        var response = await ReadResponseAsync(2000);
        return response?.Trim() == "PONG";
    }

    /// <summary>Get server status</summary>
    public async Task<string?> GetStatusAsync()
    {
        if (!await SendCommandAsync("STATUS"))
            return null;

        return await ReadResponseAsync(2000);
    }

    /// <summary>Read response from server</summary>
    public async Task<string?> ReadResponseAsync(int timeoutMs = 5000)
    {
        if (!IsConnected || _stream == null) return null;

        try
        {
            var buffer = new byte[4096];
            using var cts = new CancellationTokenSource(timeoutMs);

            _stream.ReadTimeout = timeoutMs;
            var bytesRead = await _stream.ReadAsync(buffer, cts.Token);

            if (bytesRead > 0)
            {
                var response = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                ResponseReceived?.Invoke(this, new ServerResponseEventArgs(response));
                return response;
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, new ServerErrorEventArgs("Failed to read response", ex));
        }

        return null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Disconnect();
    }
}

public class ConnectionStateChangedEventArgs : EventArgs
{
    public bool IsConnected { get; }
    public string? Host { get; }
    public int Port { get; }

    public ConnectionStateChangedEventArgs(bool isConnected, string? host, int port)
    {
        IsConnected = isConnected;
        Host = host;
        Port = port;
    }
}

public class ServerResponseEventArgs : EventArgs
{
    public string Response { get; }
    public DateTime Timestamp { get; }

    public ServerResponseEventArgs(string response)
    {
        Response = response;
        Timestamp = DateTime.Now;
    }
}

public class ServerErrorEventArgs : EventArgs
{
    public string Message { get; }
    public Exception? Exception { get; }
    public DateTime Timestamp { get; }

    public ServerErrorEventArgs(string message, Exception? exception)
    {
        Message = message;
        Exception = exception;
        Timestamp = DateTime.Now;
    }
}
