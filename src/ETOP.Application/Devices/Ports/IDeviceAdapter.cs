using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface IDeviceAdapter
{
    string AdapterId { get; }
    string DisplayName { get; }
    string Version { get; }
    string Manufacturer { get; }
    AdapterCapabilities Capabilities { get; }
    IReadOnlyList<string> SupportedDeviceTypes { get; }

    Task<AdapterHealth> CheckHealthAsync(CancellationToken cancellationToken = default);
    Task<IConnection> ConnectAsync(AdapterConfiguration configuration, CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
}
