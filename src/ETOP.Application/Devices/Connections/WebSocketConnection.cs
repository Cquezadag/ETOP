using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Connections;

public class WebSocketConnection : IConnection
{
    public string ConnectionId { get; } = Guid.NewGuid().ToString();
    public ConnectionType Type => ConnectionType.WebSocket;
    public bool IsConnected { get; private set; }
    public string Endpoint { get; } = string.Empty;
    public DateTime ConnectedAt { get; }
    public DateTime? LastActivityAt { get; private set; }

    public WebSocketConnection(string endpoint)
    {
        Endpoint = endpoint;
    }

    public Task<ConnectionTestResult> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new ConnectionTestResult { Success = IsConnected, Latency = TimeSpan.Zero });
    }

    public Task SendAsync(byte[] data, CancellationToken cancellationToken = default)
    {
        LastActivityAt = DateTime.UtcNow;
        return Task.CompletedTask;
    }

    public Task<byte[]> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        LastActivityAt = DateTime.UtcNow;
        return Task.FromResult(Array.Empty<byte>());
    }

    public Task<byte[]> SendAndReceiveAsync(byte[] data, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        LastActivityAt = DateTime.UtcNow;
        return Task.FromResult(Array.Empty<byte>());
    }

    public void Dispose()
    {
        IsConnected = false;
    }
}
