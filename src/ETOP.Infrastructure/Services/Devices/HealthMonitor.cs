using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class HealthMonitor : IHealthMonitor
{
    private readonly ConcurrentDictionary<string, HealthMonitorState> _monitoredAdapters = new();
    private readonly IAdapterHealthChecker _healthChecker;
    private readonly IAdapterDiagnostics _diagnostics;
    private readonly ILogger<HealthMonitor> _logger;

    public HealthMonitor(
        IAdapterHealthChecker healthChecker,
        IAdapterDiagnostics diagnostics,
        ILogger<HealthMonitor> logger)
    {
        _healthChecker = healthChecker;
        _diagnostics = diagnostics;
        _logger = logger;
    }

    public Task StartMonitoringAsync(string adapterId, TimeSpan interval, CancellationToken cancellationToken = default)
    {
        if (_monitoredAdapters.ContainsKey(adapterId))
        {
            _logger.LogWarning("Adapter {AdapterId} is already being monitored", adapterId);
            return Task.CompletedTask;
        }

        var state = new HealthMonitorState
        {
            AdapterId = adapterId,
            Interval = interval,
            IsMonitoring = true,
            History = new List<HealthCheckResult>()
        };

        _monitoredAdapters.TryAdd(adapterId, state);

        _ = Task.Run(async () => await MonitorLoopAsync(state, cancellationToken), cancellationToken);

        _logger.LogInformation("Started monitoring adapter {AdapterId} with interval {Interval}",
            adapterId, interval);

        return Task.CompletedTask;
    }

    public Task StopMonitoringAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (_monitoredAdapters.TryGetValue(adapterId, out var state))
        {
            state.IsMonitoring = false;
            _monitoredAdapters.TryRemove(adapterId, out _);
            _logger.LogInformation("Stopped monitoring adapter {AdapterId}", adapterId);
        }
        return Task.CompletedTask;
    }

    public Task StopAllMonitoringAsync(CancellationToken cancellationToken = default)
    {
        foreach (var state in _monitoredAdapters.Values)
        {
            state.IsMonitoring = false;
        }
        _monitoredAdapters.Clear();
        _logger.LogInformation("Stopped all adapter monitoring");
        return Task.CompletedTask;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var health = await _healthChecker.CheckHealthAsync(adapterId, cancellationToken);
            stopwatch.Stop();

            var result = new HealthCheckResult
            {
                AdapterId = adapterId,
                Status = health.Status,
                Message = health.Message,
                ResponseTime = stopwatch.Elapsed,
                CheckedAt = DateTime.UtcNow
            };

            _diagnostics.LogHealthCheck(adapterId, health.Status == HealthStatus.Healthy, stopwatch.Elapsed);

            if (_monitoredAdapters.TryGetValue(adapterId, out var state))
            {
                lock (state.HistoryLock)
                {
                    state.History.Add(result);
                    if (state.History.Count > 10)
                    {
                        state.History.RemoveAt(0);
                    }
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            var result = new HealthCheckResult
            {
                AdapterId = adapterId,
                Status = HealthStatus.Unhealthy,
                Message = ex.Message,
                ResponseTime = stopwatch.Elapsed,
                CheckedAt = DateTime.UtcNow,
                Exception = ex
            };

            _diagnostics.LogHealthCheck(adapterId, false, stopwatch.Elapsed);

            return result;
        }
    }

    public Task<IReadOnlyList<HealthCheckResult>> GetHealthHistoryAsync(string adapterId, int count = 10, CancellationToken cancellationToken = default)
    {
        if (_monitoredAdapters.TryGetValue(adapterId, out var state))
        {
            lock (state.HistoryLock)
            {
                var history = state.History
                    .OrderByDescending(h => h.CheckedAt)
                    .Take(count)
                    .ToList();
                return Task.FromResult<IReadOnlyList<HealthCheckResult>>(history);
            }
        }

        return Task.FromResult<IReadOnlyList<HealthCheckResult>>(Array.Empty<HealthCheckResult>());
    }

    public Task<IReadOnlyList<string>> GetMonitoredAdaptersAsync(CancellationToken cancellationToken = default)
    {
        var adapters = _monitoredAdapters.Keys.ToList();
        return Task.FromResult<IReadOnlyList<string>>(adapters);
    }

    private async Task MonitorLoopAsync(HealthMonitorState state, CancellationToken cancellationToken)
    {
        while (state.IsMonitoring && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                await CheckHealthAsync(state.AdapterId, cancellationToken);
                await Task.Delay(state.Interval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error monitoring adapter {AdapterId}", state.AdapterId);
                await Task.Delay(state.Interval, cancellationToken);
            }
        }
    }

    private class HealthMonitorState
    {
        public string AdapterId { get; init; } = string.Empty;
        public TimeSpan Interval { get; init; }
        public bool IsMonitoring { get; set; }
        public List<HealthCheckResult> History { get; init; } = new();
        public object HistoryLock { get; } = new();
    }
}
