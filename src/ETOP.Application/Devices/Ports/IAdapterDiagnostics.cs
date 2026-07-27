namespace ETOP.Application.Devices.Ports;

public interface IAdapterDiagnostics
{
    void LogAdapterStarted(string adapterId, string displayName, TimeSpan startupTime);
    void LogAdapterStopped(string adapterId, string reason);
    void LogAdapterError(string adapterId, string error, Exception? exception = null);
    void LogAdapterReconnected(string adapterId, int reconnectCount);
    void LogCommandDispatched(string adapterId, Guid commandId, string commandType);
    void LogCommandCompleted(string adapterId, Guid commandId, TimeSpan duration, bool success);
    void LogConnectionCreated(string adapterId, string connectionId, string endpoint);
    void LogConnectionClosed(string adapterId, string connectionId, string reason);
    void LogHealthCheck(string adapterId, bool isHealthy, TimeSpan responseTime);
    void LogTelemetryReceived(string adapterId, int pointCount);
    void LogLatencySample(string adapterId, double latencyMs);
    void LogHeartbeat(string adapterId);
    AdapterDiagnosticsMetrics GetMetrics(string adapterId);
    void ResetMetrics(string adapterId);
}

public record AdapterDiagnosticsMetrics
{
    public string AdapterId { get; init; } = string.Empty;
    public int CommandsDispatched { get; init; }
    public int CommandsSucceeded { get; init; }
    public int CommandsFailed { get; init; }
    public double AverageCommandDurationMs { get; init; }
    public int ConnectionsCreated { get; init; }
    public int ConnectionsClosed { get; init; }
    public int HealthCheckCount { get; init; }
    public int HealthCheckFailures { get; init; }
    public int TelemetryPointsReceived { get; init; }
    public int ReconnectCount { get; init; }
    public double AverageLatencyMs { get; init; }
    public double TelemetryRate { get; init; }
    public double CommandRate { get; init; }
    public DateTime? LastActivityAt { get; init; }
    public DateTime? LastHeartbeatAt { get; init; }
    public DateTime? LastTelemetryAt { get; init; }
    public DateTime? LastCommandAt { get; init; }
    public TimeSpan Uptime { get; init; }
}
