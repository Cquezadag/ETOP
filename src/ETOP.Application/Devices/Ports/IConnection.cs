using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Ports;

public interface IConnection : IDisposable
{
    string ConnectionId { get; }
    ConnectionType Type { get; }
    bool IsConnected { get; }
    string Endpoint { get; }
    DateTime ConnectedAt { get; }
    DateTime? LastActivityAt { get; }

    Task<ConnectionTestResult> TestConnectionAsync(CancellationToken cancellationToken = default);
    Task SendAsync(byte[] data, CancellationToken cancellationToken = default);
    Task<byte[]> ReceiveAsync(CancellationToken cancellationToken = default);
    Task<byte[]> SendAndReceiveAsync(byte[] data, TimeSpan? timeout = null, CancellationToken cancellationToken = default);
}

public record ConnectionTestResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public TimeSpan? Latency { get; init; }
}
