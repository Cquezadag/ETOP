using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface IAdapterRegistry
{
    Task<DeviceAdapter> RegisterAdapterAsync(DeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default);
    Task<DeviceAdapter?> GetAdapterAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceAdapter>> GetAllAdaptersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceAdapter>> GetAdaptersByStatusAsync(AdapterStatus status, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceAdapter>> GetAdaptersByManufacturerAsync(string manufacturer, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceAdapter>> GetAdaptersByDeviceTypeAsync(string deviceType, CancellationToken cancellationToken = default);
    Task<DeviceAdapter?> FindAdapterForDeviceAsync(string manufacturer, string model, string deviceType, CancellationToken cancellationToken = default);
    Task UpdateAdapterStatusAsync(string adapterId, AdapterStatus status, CancellationToken cancellationToken = default);
    Task UpdateAdapterHealthAsync(string adapterId, AdapterHealth health, CancellationToken cancellationToken = default);
    Task RemoveAdapterAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<bool> AdapterExistsAsync(string adapterId, CancellationToken cancellationToken = default);
}
