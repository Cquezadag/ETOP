using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Connections;

public class ConnectionPool : IConnectionPool
{
    private readonly ConcurrentDictionary<string, PooledConnection> _connections = new();
    private readonly IConnectionFactory _connectionFactory;

    public ConnectionPool(IConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public Task<IConnection> AcquireAsync(string adapterId, ConnectionType type, string endpoint, CancellationToken cancellationToken = default)
    {
        var existing = _connections.Values
            .FirstOrDefault(c => c.AdapterId == adapterId && c.Connection.IsConnected && !c.IsInUse);

        if (existing != null)
        {
            existing.IsInUse = true;
            return Task.FromResult<IConnection>(existing.Connection);
        }

        var connection = _connectionFactory.CreateConnection(type, endpoint);
        var pooled = new PooledConnection
        {
            Connection = connection,
            AdapterId = adapterId,
            IsInUse = true
        };

        _connections.TryAdd(connection.ConnectionId, pooled);
        return Task.FromResult<IConnection>(connection);
    }

    public Task ReleaseAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        if (_connections.TryGetValue(connectionId, out var pooled))
        {
            pooled.IsInUse = false;
        }
        return Task.CompletedTask;
    }

    public Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_connections.Values.Count(c => c.IsInUse));
    }

    public Task<int> GetIdleCountAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_connections.Values.Count(c => !c.IsInUse));
    }

    public Task CleanupStaleConnectionsAsync(TimeSpan maxIdleTime, CancellationToken cancellationToken = default)
    {
        var staleKeys = _connections.Values
            .Where(c => !c.IsInUse && c.Connection.LastActivityAt.HasValue &&
                        DateTime.UtcNow - c.Connection.LastActivityAt.Value > maxIdleTime)
            .Select(c => c.Connection.ConnectionId)
            .ToList();

        foreach (var key in staleKeys)
        {
            if (_connections.TryRemove(key, out var pooled))
            {
                pooled.Connection.Dispose();
            }
        }

        return Task.CompletedTask;
    }

    private class PooledConnection
    {
        public IConnection Connection { get; init; } = null!;
        public string AdapterId { get; init; } = string.Empty;
        public bool IsInUse { get; set; }
    }
}
