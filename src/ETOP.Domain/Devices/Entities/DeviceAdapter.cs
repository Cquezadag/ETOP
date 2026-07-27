using ETOP.Domain.Common;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.Events;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Domain.Devices.Entities;

public class DeviceAdapter : AggregateRoot
{
    public string AdapterId { get; } = string.Empty;
    public string DisplayName { get; } = string.Empty;
    public string Version { get; } = string.Empty;
    public string Manufacturer { get; } = string.Empty;
    public AdapterStatus Status { get; private set; } = AdapterStatus.Discovered;
    public IReadOnlyList<string> SupportedDeviceTypes { get; } = Array.Empty<string>();
    public AdapterCapabilities Capabilities { get; } = new();
    public AdapterConfiguration? Configuration { get; private set; }
    public AdapterHealth Health { get; private set; } = AdapterHealth.Unhealthy("Not initialized");
    public DateTime? LastHealthCheckAt { get; private set; }

    private DeviceAdapter() { }

    public DeviceAdapter(
        string adapterId,
        string displayName,
        string version,
        string manufacturer,
        IReadOnlyList<string>? supportedDeviceTypes = null,
        AdapterCapabilities? capabilities = null)
    {
        AdapterId = adapterId;
        DisplayName = displayName;
        Version = version;
        Manufacturer = manufacturer;
        SupportedDeviceTypes = supportedDeviceTypes ?? Array.Empty<string>();
        Capabilities = capabilities ?? new AdapterCapabilities();

        AddDomainEvent(new AdapterDiscoveredEvent(adapterId, displayName, manufacturer, supportedDeviceTypes ?? Array.Empty<string>()));
    }

    public void Register(AdapterConfiguration configuration)
    {
        Configuration = configuration;
        Status = AdapterStatus.Registered;

        AddDomainEvent(new AdapterRegisteredEvent(AdapterId));
    }

    public void Initialize()
    {
        Status = AdapterStatus.Initializing;
    }

    public void Connect(AdapterHealth health)
    {
        Status = AdapterStatus.Connected;
        Health = health;
        LastHealthCheckAt = DateTime.UtcNow;

        AddDomainEvent(new AdapterConnectedEvent(AdapterId));
    }

    public void Activate()
    {
        Status = AdapterStatus.Active;
    }

    public void UpdateHealth(AdapterHealth health)
    {
        var oldStatus = Health.Status;
        Health = health;
        LastHealthCheckAt = DateTime.UtcNow;

        Status = health.Status switch
        {
            HealthStatus.Healthy => AdapterStatus.Active,
            HealthStatus.Degraded => AdapterStatus.Degraded,
            HealthStatus.Unhealthy => AdapterStatus.Error,
            _ => Status
        };

        if (oldStatus != health.Status)
        {
            AddDomainEvent(new AdapterHealthChangedEvent(AdapterId, oldStatus, health.Status, health.Message));
        }
    }

    public void Disable()
    {
        Status = AdapterStatus.Disabled;
    }

    public void Disconnect()
    {
        Status = AdapterStatus.Disconnected;
        Health = AdapterHealth.Unhealthy("Disconnected");

        AddDomainEvent(new AdapterDisconnectedEvent(AdapterId));
    }

    public void UpdateConfiguration(AdapterConfiguration configuration)
    {
        Configuration = configuration;
    }
}
