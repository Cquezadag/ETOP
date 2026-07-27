using ETOP.Domain.Common;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Domain.Devices.Events;

public class AdapterDiscoveredEvent : DomainEvent
{
    public override string EventType => "AdapterDiscovered";
    public string AdapterId { get; }
    public string DisplayName { get; }
    public string Manufacturer { get; }
    public IReadOnlyList<string> SupportedDeviceTypes { get; }

    public AdapterDiscoveredEvent(string adapterId, string displayName, string manufacturer, IReadOnlyList<string> supportedDeviceTypes)
    {
        AdapterId = adapterId;
        DisplayName = displayName;
        Manufacturer = manufacturer;
        SupportedDeviceTypes = supportedDeviceTypes;
    }
}

public class AdapterRegisteredEvent : DomainEvent
{
    public override string EventType => "AdapterRegistered";
    public string AdapterId { get; }

    public AdapterRegisteredEvent(string adapterId)
    {
        AdapterId = adapterId;
    }
}

public class AdapterConnectedEvent : DomainEvent
{
    public override string EventType => "AdapterConnected";
    public string AdapterId { get; }

    public AdapterConnectedEvent(string adapterId)
    {
        AdapterId = adapterId;
    }
}

public class AdapterDisconnectedEvent : DomainEvent
{
    public override string EventType => "AdapterDisconnected";
    public string AdapterId { get; }

    public AdapterDisconnectedEvent(string adapterId)
    {
        AdapterId = adapterId;
    }
}

public class AdapterHealthChangedEvent : DomainEvent
{
    public override string EventType => "AdapterHealthChanged";
    public string AdapterId { get; }
    public HealthStatus OldStatus { get; }
    public HealthStatus NewStatus { get; }
    public string Message { get; }

    public AdapterHealthChangedEvent(string adapterId, HealthStatus oldStatus, HealthStatus newStatus, string message)
    {
        AdapterId = adapterId;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        Message = message;
    }
}

public class AdapterErrorEvent : DomainEvent
{
    public override string EventType => "AdapterError";
    public string AdapterId { get; }
    public AdapterErrorSeverity Severity { get; }
    public string Error { get; }
    public string? ErrorCode { get; }

    public AdapterErrorEvent(string adapterId, AdapterErrorSeverity severity, string error, string? errorCode = null)
    {
        AdapterId = adapterId;
        Severity = severity;
        Error = error;
        ErrorCode = errorCode;
    }
}
