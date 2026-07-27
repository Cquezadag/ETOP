using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterSDK.Base;

public abstract class AdapterBase : IDeviceAdapter
{
    public abstract string AdapterId { get; }
    public abstract string DisplayName { get; }
    public abstract string Version { get; }
    public abstract string Manufacturer { get; }
    public abstract AdapterCapabilities Capabilities { get; }
    public abstract IReadOnlyList<string> SupportedDeviceTypes { get; }

    protected AdapterConfiguration? Configuration { get; private set; }
    protected bool IsConnected { get; private set; }

    public virtual async Task<AdapterHealth> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConnected)
        {
            return AdapterHealth.Unhealthy("Not connected");
        }

        try
        {
            await OnHealthCheckAsync(cancellationToken);
            return AdapterHealth.Healthy();
        }
        catch (Exception ex)
        {
            return AdapterHealth.Unhealthy(ex.Message);
        }
    }

    public virtual async Task<IConnection> ConnectAsync(AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        Configuration = configuration;
        IsConnected = true;

        await OnConnectAsync(configuration, cancellationToken);

        return await CreateConnectionAsync(configuration, cancellationToken);
    }

    public virtual async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await OnDisconnectAsync(cancellationToken);
        IsConnected = false;
        Configuration = null;
    }

    protected abstract Task OnConnectAsync(AdapterConfiguration configuration, CancellationToken cancellationToken);
    protected abstract Task OnDisconnectAsync(CancellationToken cancellationToken);
    protected abstract Task OnHealthCheckAsync(CancellationToken cancellationToken);
    protected abstract Task<IConnection> CreateConnectionAsync(AdapterConfiguration configuration, CancellationToken cancellationToken);
}
