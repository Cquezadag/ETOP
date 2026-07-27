using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class ConnectionManager : IConnectionManager
{
    private readonly ConcurrentDictionary<string, ManagedConnection> _connections = new();
    private readonly IConnectionFactory _connectionFactory;
    private readonly IAdapterDiagnostics _diagnostics;
    private readonly ILogger<ConnectionManager> _logger;

    public ConnectionManager(
        IConnectionFactory connectionFactory,
        IAdapterDiagnostics diagnostics,
        ILogger<ConnectionManager> logger)
    {
        _connectionFactory = connectionFactory;
        _diagnostics = diagnostics;
        _logger = logger;
    }

    public async Task<ConnectionManagerResult> CreateConnectionAsync(string adapterId, ConnectionType type, string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var connection = _connectionFactory.CreateConnection(type, endpoint);

            var managed = new ManagedConnection
            {
                ConnectionId = connection.ConnectionId,
                AdapterId = adapterId,
                Connection = connection,
                Type = type,
                Endpoint = endpoint,
                CreatedAt = DateTime.UtcNow,
                IsConnected = true
            };

            _connections.TryAdd(connection.ConnectionId, managed);
            _diagnostics.LogConnectionCreated(adapterId, connection.ConnectionId, endpoint);

            _logger.LogInformation("Created connection {ConnectionId} for adapter {AdapterId} to {Endpoint}",
                connection.ConnectionId, adapterId, endpoint);

            return await Task.FromResult(new ConnectionManagerResult
            {
                Success = true,
                ConnectionId = connection.ConnectionId,
                AdapterId = adapterId
            });
        }
        catch (Exception ex)
        {
            _diagnostics.LogAdapterError(adapterId, ex.Message, ex);
            _logger.LogError(ex, "Failed to create connection for adapter {AdapterId}", adapterId);

            return new ConnectionManagerResult
            {
                Success = false,
                AdapterId = adapterId,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task CloseConnectionAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        if (_connections.TryRemove(connectionId, out var managed))
        {
            managed.Connection.Dispose();
            _diagnostics.LogConnectionClosed(managed.AdapterId, connectionId, "Manual close");
            _logger.LogInformation("Closed connection {ConnectionId}", connectionId);
        }
        await Task.CompletedTask;
    }

    public async Task CloseAllConnectionsAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        var connectionsToClose = _connections.Values
            .Where(c => c.AdapterId == adapterId)
            .ToList();

        foreach (var managed in connectionsToClose)
        {
            await CloseConnectionAsync(managed.ConnectionId, cancellationToken);
        }
    }

    public Task<IConnection?> GetConnectionAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        if (_connections.TryGetValue(connectionId, out var managed) && managed.IsConnected)
        {
            return Task.FromResult<IConnection?>(managed.Connection);
        }
        return Task.FromResult<IConnection?>(null);
    }

    public Task<IReadOnlyList<ConnectionInfo>> GetConnectionsByAdapterAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        var infos = _connections.Values
            .Where(c => c.AdapterId == adapterId)
            .Select(c => new ConnectionInfo
            {
                ConnectionId = c.ConnectionId,
                AdapterId = c.AdapterId,
                Type = c.Type,
                Endpoint = c.Endpoint,
                IsConnected = c.IsConnected,
                CreatedAt = c.CreatedAt,
                LastActivityAt = c.Connection.LastActivityAt
            })
            .ToList();

        return Task.FromResult<IReadOnlyList<ConnectionInfo>>(infos);
    }

    public Task<ConnectionStatistics> GetStatisticsAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        var adapterConnections = _connections.Values.Where(c => c.AdapterId == adapterId).ToList();

        var stats = new ConnectionStatistics
        {
            ActiveConnections = adapterConnections.Count(c => c.IsConnected),
            IdleConnections = adapterConnections.Count(c => c.IsConnected && !c.IsInUse),
            TotalConnectionsCreated = adapterConnections.Count,
            FailedConnectionAttempts = 0,
            AverageConnectionDuration = adapterConnections.Any()
                ? TimeSpan.FromTicks((long)adapterConnections.Average(c => (DateTime.UtcNow - c.CreatedAt).Ticks))
                : TimeSpan.Zero
        };

        return Task.FromResult(stats);
    }

    private class ManagedConnection
    {
        public string ConnectionId { get; init; } = string.Empty;
        public string AdapterId { get; init; } = string.Empty;
        public IConnection Connection { get; init; } = null!;
        public ConnectionType Type { get; init; }
        public string Endpoint { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
        public bool IsConnected { get; set; }
        public bool IsInUse { get; set; }
    }
}
