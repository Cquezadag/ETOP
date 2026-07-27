using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Ports;

public interface IConnectionManager
{
    Task<ConnectionManagerResult> CreateConnectionAsync(string adapterId, ConnectionType type, string endpoint, CancellationToken cancellationToken = default);
    Task CloseConnectionAsync(string connectionId, CancellationToken cancellationToken = default);
    Task CloseAllConnectionsAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<IConnection?> GetConnectionAsync(string connectionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConnectionInfo>> GetConnectionsByAdapterAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<ConnectionStatistics> GetStatisticsAsync(string adapterId, CancellationToken cancellationToken = default);
}

public record ConnectionManagerResult
{
    public bool Success { get; init; }
    public string ConnectionId { get; init; } = string.Empty;
    public string AdapterId { get; init; } = string.Empty;
    public string? ErrorMessage { get; init; }
}

public record ConnectionInfo
{
    public string ConnectionId { get; init; } = string.Empty;
    public string AdapterId { get; init; } = string.Empty;
    public ConnectionType Type { get; init; }
    public string Endpoint { get; init; } = string.Empty;
    public bool IsConnected { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? LastActivityAt { get; init; }
}

public record ConnectionStatistics
{
    public int ActiveConnections { get; init; }
    public int IdleConnections { get; init; }
    public int TotalConnectionsCreated { get; init; }
    public int FailedConnectionAttempts { get; init; }
    public TimeSpan AverageConnectionDuration { get; init; }
}
