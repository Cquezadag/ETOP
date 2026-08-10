using ETOP.Domain.Common;
using ETOP.Domain.Enums;
using ETOP.Domain.Devices.Events;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Domain.Devices.Entities;

public class Device : AggregateRoot
{
    public Guid TenantId { get; private set; }
    public string DeviceName { get; private set; } = string.Empty;
    public string SerialNumber { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public string FirmwareVersion { get; private set; } = string.Empty;
    public string Manufacturer { get; private set; } = string.Empty;
    public DeviceStatus Status { get; private set; }
    public string DeviceTypeId { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string LocationName { get; private set; } = string.Empty;
    public string? AdapterId { get; private set; }
    public DeviceCapabilities Capabilities { get; } = new();
    public DeviceConfiguration? Configuration { get; private set; }
    public GeoLocation? Location { get; private set; }
    public DateTime? LastSeenAt { get; private set; }
    public DateTime? LastCommandAt { get; private set; }
    public DateTime? LastTelemetryAt { get; private set; }

    // Device identity fields (auto-detected via AT commands)
    public string? PhoneImei { get; private set; }
    public string? PhoneImsi { get; private set; }
    public string? NetworkOperator { get; private set; }
    public string? DeviceModel { get; private set; }
    public string? DeviceManufacturer { get; private set; }

    private readonly List<string> _connectedAdapters = new();
    public IReadOnlyList<string> ConnectedAdapters => _connectedAdapters.AsReadOnly();

    private Device() { }

    public Device(
        Guid tenantId,
        string deviceName,
        string serialNumber,
        string model,
        string firmwareVersion,
        string manufacturer,
        DeviceStatus status,
        string deviceTypeId,
        DeviceCapabilities? capabilities = null,
        string description = "",
        string location = "")
    {
        TenantId = tenantId;
        DeviceName = deviceName;
        SerialNumber = serialNumber;
        Model = model;
        FirmwareVersion = firmwareVersion;
        Manufacturer = manufacturer;
        Status = status;
        DeviceTypeId = deviceTypeId;
        Capabilities = capabilities ?? new DeviceCapabilities();
        Description = description;
        LocationName = location;

        AddDomainEvent(new DeviceCreatedEvent(Id, deviceName, serialNumber, model, status));
    }

    public void Connect(string adapterId)
    {
        if (!_connectedAdapters.Contains(adapterId))
            _connectedAdapters.Add(adapterId);
        AdapterId = adapterId;
        Status = DeviceStatus.Online;
        LastSeenAt = DateTime.UtcNow;

        AddDomainEvent(new DeviceConnectedEvent(Id, adapterId));
    }

    public void Disconnect(string adapterId)
    {
        _connectedAdapters.Remove(adapterId);
        if (_connectedAdapters.Count == 0)
        {
            Status = DeviceStatus.Offline;
            AdapterId = null;
        }

        AddDomainEvent(new DeviceDisconnectedEvent(Id, adapterId));
    }

    public void UpdateLocation(GeoLocation location)
    {
        Location = location;
        LastSeenAt = DateTime.UtcNow;

        AddDomainEvent(new DeviceLocationUpdatedEvent(Id, location.Latitude, location.Longitude));
    }

    public void UpdateConfiguration(DeviceConfiguration configuration)
    {
        Configuration = configuration;
        LastSeenAt = DateTime.UtcNow;
    }

    public void MarkSeen()
    {
        LastSeenAt = DateTime.UtcNow;
    }

    public void MarkCommandSent()
    {
        LastCommandAt = DateTime.UtcNow;
        LastSeenAt = DateTime.UtcNow;
    }

    public void MarkTelemetryReceived()
    {
        LastTelemetryAt = DateTime.UtcNow;
        LastSeenAt = DateTime.UtcNow;

        if (Status != DeviceStatus.Online)
        {
            SetStatus(DeviceStatus.Online);
        }
    }

    public void SetStatus(DeviceStatus status)
    {
        var oldStatus = Status;
        Status = status;

        AddDomainEvent(new DeviceStatusChangedEvent(Id, oldStatus, status));
    }

    public void UpdateFirmware(string version)
    {
        var oldVersion = FirmwareVersion;
        FirmwareVersion = version;
        LastSeenAt = DateTime.UtcNow;

        AddDomainEvent(new DeviceFirmwareUpdatedEvent(Id, oldVersion, version));
    }

    public void Disable()
    {
        var oldStatus = Status;
        Status = DeviceStatus.Decommissioned;
        AdapterId = null;
        _connectedAdapters.Clear();

        AddDomainEvent(new DeviceStatusChangedEvent(Id, oldStatus, DeviceStatus.Decommissioned));
    }

    public void UpdateInfo(string deviceName, string description, string locationName)
    {
        DeviceName = deviceName;
        Description = description;
        LocationName = locationName;
    }

    public bool UpdateDeviceIdentity(string? imei, string? imsi, string? operator_, string? model, string? manufacturer)
    {
        var changed = false;
        if (PhoneImei != imei) { PhoneImei = imei; changed = true; }
        if (PhoneImsi != imsi) { PhoneImsi = imsi; changed = true; }
        if (NetworkOperator != operator_) { NetworkOperator = operator_; changed = true; }
        if (DeviceModel != model) { DeviceModel = model; changed = true; }
        if (DeviceManufacturer != manufacturer) { DeviceManufacturer = manufacturer; changed = true; }
        return changed;
    }

    public void UpdateDetails(string model, string manufacturer, string serialNumber, string deviceTypeId)
    {
        Model = model;
        Manufacturer = manufacturer;
        SerialNumber = serialNumber;
        DeviceTypeId = deviceTypeId;
    }

    public void AssignToTenant(Guid newTenantId)
    {
        TenantId = newTenantId;
    }
}
