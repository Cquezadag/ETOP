using ETOP.Domain.Common;
using ETOP.Domain.Enums;

namespace ETOP.Domain.Devices.Events;

public class DeviceCreatedEvent : DomainEvent
{
    public override string EventType => "DeviceCreated";
    public Guid DeviceId { get; }
    public string DeviceName { get; }
    public string SerialNumber { get; }
    public string Model { get; }
    public DeviceStatus Status { get; }

    public DeviceCreatedEvent(Guid deviceId, string deviceName, string serialNumber, string model, DeviceStatus status)
    {
        DeviceId = deviceId;
        DeviceName = deviceName;
        SerialNumber = serialNumber;
        Model = model;
        Status = status;
    }
}

public class DeviceConnectedEvent : DomainEvent
{
    public override string EventType => "DeviceConnected";
    public Guid DeviceId { get; }
    public string AdapterId { get; }

    public DeviceConnectedEvent(Guid deviceId, string adapterId)
    {
        DeviceId = deviceId;
        AdapterId = adapterId;
    }
}

public class DeviceDisconnectedEvent : DomainEvent
{
    public override string EventType => "DeviceDisconnected";
    public Guid DeviceId { get; }
    public string AdapterId { get; }

    public DeviceDisconnectedEvent(Guid deviceId, string adapterId)
    {
        DeviceId = deviceId;
        AdapterId = adapterId;
    }
}

public class DeviceStatusChangedEvent : DomainEvent
{
    public override string EventType => "DeviceStatusChanged";
    public Guid DeviceId { get; }
    public DeviceStatus OldStatus { get; }
    public DeviceStatus NewStatus { get; }

    public DeviceStatusChangedEvent(Guid deviceId, DeviceStatus oldStatus, DeviceStatus newStatus)
    {
        DeviceId = deviceId;
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }
}

public class DeviceLocationUpdatedEvent : DomainEvent
{
    public override string EventType => "DeviceLocationUpdated";
    public Guid DeviceId { get; }
    public double Latitude { get; }
    public double Longitude { get; }

    public DeviceLocationUpdatedEvent(Guid deviceId, double latitude, double longitude)
    {
        DeviceId = deviceId;
        Latitude = latitude;
        Longitude = longitude;
    }
}

public class DeviceFirmwareUpdatedEvent : DomainEvent
{
    public override string EventType => "DeviceFirmwareUpdated";
    public Guid DeviceId { get; }
    public string OldVersion { get; }
    public string NewVersion { get; }

    public DeviceFirmwareUpdatedEvent(Guid deviceId, string oldVersion, string newVersion)
    {
        DeviceId = deviceId;
        OldVersion = oldVersion;
        NewVersion = newVersion;
    }
}
