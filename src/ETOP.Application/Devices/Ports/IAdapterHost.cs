using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface IAdapterHost
{
    Task<AdapterHostResult> StartAdapterAsync(string adapterId, AdapterConfiguration configuration, CancellationToken cancellationToken = default);
    Task StopAdapterAsync(string adapterId, CancellationToken cancellationToken = default);
    Task StopAllAdaptersAsync(CancellationToken cancellationToken = default);
    Task<IDeviceAdapter?> GetAdapterInstanceAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdapterHostInfo>> GetAllAdapterInfoAsync(CancellationToken cancellationToken = default);
    Task<bool> IsAdapterRunningAsync(string adapterId, CancellationToken cancellationToken = default);
    Task RegisterAdapterInstanceAsync(string adapterId, IDeviceAdapter adapterInstance, CancellationToken cancellationToken = default);
    Task<AdapterHostResult> ReconnectAdapterAsync(string adapterId, CancellationToken cancellationToken = default);
    Task EnableAutoReconnectAsync(string adapterId, TimeSpan? interval = null, int maxRetries = 5, CancellationToken cancellationToken = default);
    Task DisableAutoReconnectAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<AdapterHostMetrics> GetMetricsAsync(string adapterId, CancellationToken cancellationToken = default);
}

public record AdapterHostResult
{
    public bool Success { get; init; }
    public string AdapterId { get; init; } = string.Empty;
    public string? ErrorMessage { get; init; }
    public TimeSpan StartupTime { get; init; }
}

public record AdapterHostInfo
{
    public string AdapterId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public bool IsRunning { get; init; }
    public DateTime StartedAt { get; init; }
    public TimeSpan Uptime { get; init; }
}

public record AdapterHostMetrics
{
    public string AdapterId { get; init; } = string.Empty;
    public TimeSpan Uptime { get; init; }
    public int ReconnectCount { get; init; }
    public double AverageLatencyMs { get; init; }
    public double TelemetryRate { get; init; }
    public double CommandRate { get; init; }
    public DateTime? LastHeartbeatAt { get; init; }
    public DateTime? LastTelemetryAt { get; init; }
    public DateTime? LastCommandAt { get; init; }
}
