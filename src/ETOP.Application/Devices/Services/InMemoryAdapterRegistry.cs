using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Services;

public class InMemoryAdapterRegistry : IAdapterRegistry
{
    private readonly ConcurrentDictionary<string, DeviceAdapter> _adapters = new();

    public Task<DeviceAdapter> RegisterAdapterAsync(DeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        adapter.Register(configuration);
        _adapters.TryAdd(adapter.AdapterId, adapter);
        return Task.FromResult(adapter);
    }

    public Task<DeviceAdapter?> GetAdapterAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        _adapters.TryGetValue(adapterId, out var adapter);
        return Task.FromResult(adapter);
    }

    public Task<IReadOnlyList<DeviceAdapter>> GetAllAdaptersAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<DeviceAdapter>>(_adapters.Values.ToList());
    }

    public Task<IReadOnlyList<DeviceAdapter>> GetAdaptersByStatusAsync(AdapterStatus status, CancellationToken cancellationToken = default)
    {
        var adapters = _adapters.Values.Where(a => a.Status == status).ToList();
        return Task.FromResult<IReadOnlyList<DeviceAdapter>>(adapters);
    }

    public Task<IReadOnlyList<DeviceAdapter>> GetAdaptersByManufacturerAsync(string manufacturer, CancellationToken cancellationToken = default)
    {
        var adapters = _adapters.Values
            .Where(a => string.Equals(a.Manufacturer, manufacturer, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult<IReadOnlyList<DeviceAdapter>>(adapters);
    }

    public Task<IReadOnlyList<DeviceAdapter>> GetAdaptersByDeviceTypeAsync(string deviceType, CancellationToken cancellationToken = default)
    {
        var adapters = _adapters.Values
            .Where(a => a.SupportedDeviceTypes.Any(dt => string.Equals(dt, deviceType, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        return Task.FromResult<IReadOnlyList<DeviceAdapter>>(adapters);
    }

    public Task<DeviceAdapter?> FindAdapterForDeviceAsync(string manufacturer, string model, string deviceType, CancellationToken cancellationToken = default)
    {
        var adapter = _adapters.Values.FirstOrDefault(a =>
            string.Equals(a.Manufacturer, manufacturer, StringComparison.OrdinalIgnoreCase) &&
            a.SupportedDeviceTypes.Any(dt => string.Equals(dt, deviceType, StringComparison.OrdinalIgnoreCase)));

        adapter ??= _adapters.Values.FirstOrDefault(a =>
            a.SupportedDeviceTypes.Any(dt => string.Equals(dt, deviceType, StringComparison.OrdinalIgnoreCase)));

        return Task.FromResult(adapter);
    }

    public Task UpdateAdapterStatusAsync(string adapterId, AdapterStatus status, CancellationToken cancellationToken = default)
    {
        if (_adapters.TryGetValue(adapterId, out var adapter))
        {
            adapter.UpdateHealth(AdapterHealth.Healthy());
        }
        return Task.CompletedTask;
    }

    public Task UpdateAdapterHealthAsync(string adapterId, AdapterHealth health, CancellationToken cancellationToken = default)
    {
        if (_adapters.TryGetValue(adapterId, out var adapter))
        {
            adapter.UpdateHealth(health);
        }
        return Task.CompletedTask;
    }

    public Task RemoveAdapterAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        _adapters.TryRemove(adapterId, out _);
        return Task.CompletedTask;
    }

    public Task<bool> AdapterExistsAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_adapters.ContainsKey(adapterId));
    }
}
