using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class AdapterHost : IAdapterHost
{
    private readonly ConcurrentDictionary<string, AdapterInstance> _adapterInstances = new();
    private readonly ConcurrentDictionary<string, AutoReconnectConfig> _reconnectConfigs = new();
    private readonly ConcurrentDictionary<string, AdapterRuntimeMetrics> _metrics = new();
    private readonly IAdapterRegistry _registry;
    private readonly IAdapterLoader _adapterLoader;
    private readonly ILifecycleManager _lifecycleManager;
    private readonly IAdapterDiagnostics _diagnostics;
    private readonly ILogger<AdapterHost> _logger;

    public AdapterHost(
        IAdapterRegistry registry,
        IAdapterLoader adapterLoader,
        ILifecycleManager lifecycleManager,
        IAdapterDiagnostics diagnostics,
        ILogger<AdapterHost> logger)
    {
        _registry = registry;
        _adapterLoader = adapterLoader;
        _lifecycleManager = lifecycleManager;
        _diagnostics = diagnostics;
        _logger = logger;
    }

    public async Task<AdapterHostResult> StartAdapterAsync(string adapterId, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var existingAdapter = await _registry.GetAdapterAsync(adapterId, cancellationToken);
            if (existingAdapter == null)
            {
                return new AdapterHostResult
                {
                    Success = false,
                    AdapterId = adapterId,
                    ErrorMessage = $"Adapter {adapterId} not found in registry"
                };
            }

            if (_adapterInstances.TryGetValue(adapterId, out var existing) && existing.IsRunning)
            {
                return new AdapterHostResult
                {
                    Success = false,
                    AdapterId = adapterId,
                    ErrorMessage = $"Adapter {adapterId} is already running"
                };
            }

            await _lifecycleManager.TransitionAsync(adapterId, AdapterStatus.Initializing, cancellationToken);

            var adapter = existingAdapter;
            adapter.UpdateConfiguration(configuration);
            await _registry.UpdateAdapterStatusAsync(adapterId, AdapterStatus.Initializing, cancellationToken);

            IDeviceAdapter? adapterInstance = null;
            var loadedIds = _adapterLoader.GetLoadedAdapterIds();
            if (loadedIds.Contains(adapterId))
            {
                adapterInstance = await GetAdapterFromLoaderAsync(adapterId, cancellationToken);
            }

            var instance = new AdapterInstance
            {
                AdapterId = adapterId,
                Adapter = adapterInstance,
                StartedAt = DateTime.UtcNow,
                IsRunning = true
            };

            _adapterInstances.AddOrUpdate(adapterId, instance, (_, _) => instance);

            var metrics = new AdapterRuntimeMetrics
            {
                AdapterId = adapterId,
                StartedAt = DateTime.UtcNow
            };
            _metrics.AddOrUpdate(adapterId, metrics, (_, _) => metrics);

            await _lifecycleManager.TransitionAsync(adapterId, AdapterStatus.Connected, cancellationToken);
            await _registry.UpdateAdapterStatusAsync(adapterId, AdapterStatus.Connected, cancellationToken);

            stopwatch.Stop();
            _diagnostics.LogAdapterStarted(adapterId, adapter.DisplayName, stopwatch.Elapsed);

            _logger.LogInformation("Started adapter {AdapterId} in {Elapsed}ms",
                adapterId, stopwatch.ElapsedMilliseconds);

            return new AdapterHostResult
            {
                Success = true,
                AdapterId = adapterId,
                StartupTime = stopwatch.Elapsed
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _diagnostics.LogAdapterError(adapterId, ex.Message, ex);
            _logger.LogError(ex, "Failed to start adapter {AdapterId}", adapterId);

            await _lifecycleManager.TransitionAsync(adapterId, AdapterStatus.Error, cancellationToken);

            if (_reconnectConfigs.TryGetValue(adapterId, out var reconnectConfig) && reconnectConfig.Enabled)
            {
                _ = ScheduleReconnectAsync(adapterId, reconnectConfig, cancellationToken);
            }

            return new AdapterHostResult
            {
                Success = false,
                AdapterId = adapterId,
                ErrorMessage = ex.Message,
                StartupTime = stopwatch.Elapsed
            };
        }
    }

    private async Task<IDeviceAdapter?> GetAdapterFromLoaderAsync(string adapterId, CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        return null;
    }

    public async Task StopAdapterAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_adapterInstances.TryGetValue(adapterId, out var instance))
            {
                instance.IsRunning = false;
            }

            await _lifecycleManager.TransitionAsync(adapterId, AdapterStatus.Disconnected, cancellationToken);
            await _registry.UpdateAdapterStatusAsync(adapterId, AdapterStatus.Disconnected, cancellationToken);

            _diagnostics.LogAdapterStopped(adapterId, "Manual stop");
            _logger.LogInformation("Stopped adapter {AdapterId}", adapterId);
        }
        catch (Exception ex)
        {
            _diagnostics.LogAdapterError(adapterId, ex.Message, ex);
            _logger.LogError(ex, "Failed to stop adapter {AdapterId}", adapterId);
        }
    }

    public async Task StopAllAdaptersAsync(CancellationToken cancellationToken = default)
    {
        foreach (var adapterId in _adapterInstances.Keys.ToList())
        {
            await StopAdapterAsync(adapterId, cancellationToken);
        }
    }

    public Task<IDeviceAdapter?> GetAdapterInstanceAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (_adapterInstances.TryGetValue(adapterId, out var instance) && instance.IsRunning)
        {
            return Task.FromResult<IDeviceAdapter?>(instance.Adapter);
        }
        return Task.FromResult<IDeviceAdapter?>(null);
    }

    public Task<IReadOnlyList<AdapterHostInfo>> GetAllAdapterInfoAsync(CancellationToken cancellationToken = default)
    {
        var infos = _adapterInstances.Values.Select(i => new AdapterHostInfo
        {
            AdapterId = i.AdapterId,
            IsRunning = i.IsRunning,
            StartedAt = i.StartedAt,
            Uptime = DateTime.UtcNow - i.StartedAt
        }).ToList();

        return Task.FromResult<IReadOnlyList<AdapterHostInfo>>(infos);
    }

    public Task<bool> IsAdapterRunningAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        var isRunning = _adapterInstances.TryGetValue(adapterId, out var instance) && instance.IsRunning;
        return Task.FromResult(isRunning);
    }

    public Task RegisterAdapterInstanceAsync(string adapterId, IDeviceAdapter adapterInstance, CancellationToken cancellationToken = default)
    {
        var instance = new AdapterInstance
        {
            AdapterId = adapterId,
            Adapter = adapterInstance,
            StartedAt = DateTime.UtcNow,
            IsRunning = true
        };

        _adapterInstances.AddOrUpdate(adapterId, instance, (_, _) => instance);
        _logger.LogInformation("Registered adapter instance {AdapterId}", adapterId);
        return Task.CompletedTask;
    }

    public async Task<AdapterHostResult> ReconnectAdapterAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (_reconnectConfigs.TryGetValue(adapterId, out var config))
        {
            return await StartAdapterAsync(adapterId, config.Configuration, cancellationToken);
        }

        return new AdapterHostResult
        {
            Success = false,
            AdapterId = adapterId,
            ErrorMessage = "No reconnect configuration found"
        };
    }

    public Task EnableAutoReconnectAsync(string adapterId, TimeSpan? interval = null, int maxRetries = 5, CancellationToken cancellationToken = default)
    {
        var config = new AutoReconnectConfig
        {
            AdapterId = adapterId,
            Enabled = true,
            Interval = interval ?? TimeSpan.FromSeconds(30),
            MaxRetries = maxRetries,
            CurrentRetry = 0
        };

        _reconnectConfigs.AddOrUpdate(adapterId, config, (_, _) => config);
        _logger.LogInformation("Enabled auto-reconnect for {AdapterId} (interval: {Interval}, maxRetries: {MaxRetries})",
            adapterId, config.Interval, config.MaxRetries);
        return Task.CompletedTask;
    }

    public Task DisableAutoReconnectAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (_reconnectConfigs.TryGetValue(adapterId, out var config))
        {
            config.Enabled = false;
            _reconnectConfigs.TryUpdate(adapterId, config, config);
        }

        _logger.LogInformation("Disabled auto-reconnect for {AdapterId}", adapterId);
        return Task.CompletedTask;
    }

    public Task<AdapterHostMetrics> GetMetricsAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (_metrics.TryGetValue(adapterId, out var m))
        {
            var uptime = DateTime.UtcNow - m.StartedAt;
            var telemetryRate = uptime.TotalSeconds > 0 ? m.TelemetryPointCount / uptime.TotalSeconds : 0;
            var commandRate = uptime.TotalSeconds > 0 ? (double)m.CommandCount / uptime.TotalSeconds : 0;

            return Task.FromResult(new AdapterHostMetrics
            {
                AdapterId = adapterId,
                Uptime = uptime,
                ReconnectCount = m.ReconnectCount,
                AverageLatencyMs = m.LatencySamples.Count > 0 ? m.LatencySamples.Average() : 0,
                TelemetryRate = telemetryRate,
                CommandRate = commandRate,
                LastHeartbeatAt = m.LastHeartbeatAt,
                LastTelemetryAt = m.LastTelemetryAt,
                LastCommandAt = m.LastCommandAt
            });
        }

        return Task.FromResult(new AdapterHostMetrics { AdapterId = adapterId });
    }

    private async Task ScheduleReconnectAsync(string adapterId, AutoReconnectConfig config, CancellationToken cancellationToken)
    {
        while (config.CurrentRetry < config.MaxRetries && config.Enabled)
        {
            config.CurrentRetry++;
            _logger.LogInformation("Auto-reconnect attempt {Retry}/{MaxRetries} for {AdapterId} in {Interval}",
                config.CurrentRetry, config.MaxRetries, adapterId, config.Interval);

            await Task.Delay(config.Interval, cancellationToken);

            var result = await StartAdapterAsync(adapterId, config.Configuration, cancellationToken);
            if (result.Success)
            {
                if (_metrics.TryGetValue(adapterId, out var metrics))
                {
                    metrics.ReconnectCount++;
                }
                _logger.LogInformation("Auto-reconnect succeeded for {AdapterId}", adapterId);
                return;
            }
        }

        _logger.LogWarning("Auto-reconnect exhausted for {AdapterId} after {MaxRetries} attempts",
            adapterId, config.MaxRetries);
    }

    private class AdapterInstance
    {
        public string AdapterId { get; init; } = string.Empty;
        public IDeviceAdapter? Adapter { get; init; }
        public DateTime StartedAt { get; init; }
        public bool IsRunning { get; set; }
    }

    private class AutoReconnectConfig
    {
        public string AdapterId { get; init; } = string.Empty;
        public bool Enabled { get; set; }
        public TimeSpan Interval { get; init; }
        public int MaxRetries { get; init; }
        public int CurrentRetry { get; set; }
        public AdapterConfiguration Configuration { get; set; } = new("unknown", Guid.Empty, "unknown");
    }

    private class AdapterRuntimeMetrics
    {
        public string AdapterId { get; init; } = string.Empty;
        public DateTime StartedAt { get; init; }
        public int ReconnectCount { get; set; }
        public List<double> LatencySamples { get; } = new();
        public int TelemetryPointCount { get; set; }
        public int CommandCount { get; set; }
        public DateTime? LastHeartbeatAt { get; set; }
        public DateTime? LastTelemetryAt { get; set; }
        public DateTime? LastCommandAt { get; set; }
    }
}
