using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Services;

public class NullDeviceAdapter : IDeviceAdapter
{
    public string AdapterId => "null-adapter";
    public string DisplayName => "Null Adapter";
    public string Version => "1.0.0";
    public string Manufacturer => "ETOP";
    public AdapterCapabilities Capabilities => new();
    public IReadOnlyList<string> SupportedDeviceTypes => Array.Empty<string>();

    public Task<AdapterHealth> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(AdapterHealth.Unhealthy("Null adapter"));
    }

    public Task<IConnection> ConnectAsync(AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Null adapter does not support connections");
    }

    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
