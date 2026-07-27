using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class AdapterDiagnostics : IAdapterDiagnostics
{
    private readonly ConcurrentDictionary<string, AdapterDiagnosticsMetrics> _metrics = new();
    private readonly ConcurrentDictionary<string, List<double>> _latencySamples = new();
    private readonly ILogger<AdapterDiagnostics> _logger;

    public AdapterDiagnostics(ILogger<AdapterDiagnostics> logger)
    {
        _logger = logger;
    }

    public void LogAdapterStarted(string adapterId, string displayName, TimeSpan startupTime)
    {
        _logger.LogInformation("[Adapter Started] {AdapterId} ({DisplayName}) started in {StartupTime}ms",
            adapterId, displayName, startupTime.TotalMilliseconds);
        UpdateMetrics(adapterId, m => m with
        {
            LastActivityAt = DateTime.UtcNow,
            Uptime = TimeSpan.Zero
        });
    }

    public void LogAdapterStopped(string adapterId, string reason)
    {
        _logger.LogInformation("[Adapter Stopped] {AdapterId} stopped: {Reason}", adapterId, reason);
    }

    public void LogAdapterError(string adapterId, string error, Exception? exception = null)
    {
        _logger.LogError(exception, "[Adapter Error] {AdapterId}: {Error}", adapterId, error);
        UpdateMetrics(adapterId, m => m with
        {
            CommandsFailed = m.CommandsFailed + 1,
            LastActivityAt = DateTime.UtcNow
        });
    }

    public void LogAdapterReconnected(string adapterId, int reconnectCount)
    {
        _logger.LogInformation("[Adapter Reconnected] {AdapterId} (attempt #{ReconnectCount})",
            adapterId, reconnectCount);
        UpdateMetrics(adapterId, m => m with
        {
            ReconnectCount = reconnectCount,
            LastActivityAt = DateTime.UtcNow
        });
    }

    public void LogCommandDispatched(string adapterId, Guid commandId, string commandType)
    {
        _logger.LogDebug("[Command Dispatched] {AdapterId}: {CommandId} ({CommandType})",
            adapterId, commandId, commandType);
        UpdateMetrics(adapterId, m => m with
        {
            CommandsDispatched = m.CommandsDispatched + 1,
            LastActivityAt = DateTime.UtcNow,
            LastCommandAt = DateTime.UtcNow
        });
    }

    public void LogCommandCompleted(string adapterId, Guid commandId, TimeSpan duration, bool success)
    {
        if (success)
        {
            _logger.LogDebug("[Command Completed] {AdapterId}: {CommandId} in {Duration}ms",
                adapterId, commandId, duration.TotalMilliseconds);
            UpdateMetrics(adapterId, m => m with
            {
                CommandsSucceeded = m.CommandsSucceeded + 1,
                AverageCommandDurationMs = CalculateAverageDuration(m.AverageCommandDurationMs, m.CommandsSucceeded, duration.TotalMilliseconds),
                LastActivityAt = DateTime.UtcNow,
                LastCommandAt = DateTime.UtcNow
            });
        }
        else
        {
            _logger.LogWarning("[Command Failed] {AdapterId}: {CommandId} in {Duration}ms",
                adapterId, commandId, duration.TotalMilliseconds);
            UpdateMetrics(adapterId, m => m with
            {
                CommandsFailed = m.CommandsFailed + 1,
                LastActivityAt = DateTime.UtcNow,
                LastCommandAt = DateTime.UtcNow
            });
        }
    }

    public void LogConnectionCreated(string adapterId, string connectionId, string endpoint)
    {
        _logger.LogDebug("[Connection Created] {AdapterId}: {ConnectionId} to {Endpoint}",
            adapterId, connectionId, endpoint);
        UpdateMetrics(adapterId, m => m with
        {
            ConnectionsCreated = m.ConnectionsCreated + 1,
            LastActivityAt = DateTime.UtcNow
        });
    }

    public void LogConnectionClosed(string adapterId, string connectionId, string reason)
    {
        _logger.LogDebug("[Connection Closed] {AdapterId}: {ConnectionId} ({Reason})",
            adapterId, connectionId, reason);
        UpdateMetrics(adapterId, m => m with
        {
            ConnectionsClosed = m.ConnectionsClosed + 1,
            LastActivityAt = DateTime.UtcNow
        });
    }

    public void LogHealthCheck(string adapterId, bool isHealthy, TimeSpan responseTime)
    {
        _logger.LogDebug("[Health Check] {AdapterId}: {Status} in {ResponseTime}ms",
            adapterId, isHealthy ? "Healthy" : "Unhealthy", responseTime.TotalMilliseconds);
        UpdateMetrics(adapterId, m => m with
        {
            HealthCheckCount = m.HealthCheckCount + 1,
            HealthCheckFailures = isHealthy ? m.HealthCheckFailures : m.HealthCheckFailures + 1,
            LastActivityAt = DateTime.UtcNow,
            LastHeartbeatAt = DateTime.UtcNow
        });
    }

    public void LogTelemetryReceived(string adapterId, int pointCount)
    {
        _logger.LogDebug("[Telemetry Received] {AdapterId}: {PointCount} points",
            adapterId, pointCount);
        UpdateMetrics(adapterId, m => m with
        {
            TelemetryPointsReceived = m.TelemetryPointsReceived + pointCount,
            LastActivityAt = DateTime.UtcNow,
            LastTelemetryAt = DateTime.UtcNow
        });
    }

    public void LogLatencySample(string adapterId, double latencyMs)
    {
        var samples = _latencySamples.GetOrAdd(adapterId, _ => new List<double>());
        lock (samples)
        {
            samples.Add(latencyMs);
            if (samples.Count > 100)
                samples.RemoveAt(0);
        }

        var avgLatency = GetAverageLatency(adapterId);
        UpdateMetrics(adapterId, m => m with
        {
            AverageLatencyMs = avgLatency
        });
    }

    public void LogHeartbeat(string adapterId)
    {
        _logger.LogDebug("[Heartbeat] {AdapterId}", adapterId);
        UpdateMetrics(adapterId, m => m with
        {
            LastHeartbeatAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow
        });
    }

    public AdapterDiagnosticsMetrics GetMetrics(string adapterId)
    {
        return _metrics.GetOrAdd(adapterId, _ => new AdapterDiagnosticsMetrics
        {
            AdapterId = adapterId
        });
    }

    public void ResetMetrics(string adapterId)
    {
        _metrics.TryRemove(adapterId, out _);
        _latencySamples.TryRemove(adapterId, out _);
    }

    private void UpdateMetrics(string adapterId, Func<AdapterDiagnosticsMetrics, AdapterDiagnosticsMetrics> update)
    {
        _metrics.AddOrUpdate(adapterId,
            _ => update(new AdapterDiagnosticsMetrics { AdapterId = adapterId }),
            (_, existing) => update(existing));
    }

    private double CalculateAverageDuration(double currentAverage, int completedCount, double newDuration)
    {
        if (completedCount == 0) return newDuration;
        return ((currentAverage * completedCount) + newDuration) / (completedCount + 1);
    }

    private double GetAverageLatency(string adapterId)
    {
        if (_latencySamples.TryGetValue(adapterId, out var samples))
        {
            lock (samples)
            {
                return samples.Count > 0 ? samples.Average() : 0;
            }
        }
        return 0;
    }
}
