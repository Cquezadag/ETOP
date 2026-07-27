using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Ports;

public interface IHealthMonitor
{
    Task StartMonitoringAsync(string adapterId, TimeSpan interval, CancellationToken cancellationToken = default);
    Task StopMonitoringAsync(string adapterId, CancellationToken cancellationToken = default);
    Task StopAllMonitoringAsync(CancellationToken cancellationToken = default);
    Task<HealthCheckResult> CheckHealthAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HealthCheckResult>> GetHealthHistoryAsync(string adapterId, int count = 10, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetMonitoredAdaptersAsync(CancellationToken cancellationToken = default);
}

public record HealthCheckResult
{
    public string AdapterId { get; init; } = string.Empty;
    public HealthStatus Status { get; init; }
    public string? Message { get; init; }
    public TimeSpan ResponseTime { get; init; }
    public DateTime CheckedAt { get; init; }
    public Exception? Exception { get; init; }
}
