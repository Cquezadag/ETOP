using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Infrastructure.Services.Devices;

public class AdapterHealthChecker : IAdapterHealthChecker
{
    private readonly IAdapterRegistry _adapterRegistry;

    public AdapterHealthChecker(IAdapterRegistry adapterRegistry)
    {
        _adapterRegistry = adapterRegistry;
    }

    public async Task<AdapterHealth> CheckHealthAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        var adapter = await _adapterRegistry.GetAdapterAsync(adapterId, cancellationToken);

        if (adapter == null)
            return AdapterHealth.Unhealthy($"Adapter {adapterId} not found");

        if (adapter.Status == AdapterStatus.Disabled)
            return AdapterHealth.Unhealthy("Adapter is disabled");

        if (adapter.Status == AdapterStatus.Error)
            return AdapterHealth.Unhealthy("Adapter is in error state");

        if (adapter.Status == AdapterStatus.Connected || adapter.Status == AdapterStatus.Active)
            return AdapterHealth.Healthy();

        return AdapterHealth.Degraded($"Adapter is in {adapter.Status} state");
    }

    public Task StartMonitoringAsync(string adapterId, TimeSpan interval, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task StopMonitoringAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
