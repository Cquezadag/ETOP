using ETOP.Domain.Common;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Domain.Devices.Events;

public class TelemetryReceivedEvent : DomainEvent
{
    public override string EventType => "TelemetryReceived";
    public Guid DeviceId { get; }
    public string StreamName { get; }
    public string MetricName { get; }
    public double Value { get; }
    public string Unit { get; }
    public DateTime Timestamp { get; }
    public TelemetryNormalizationStatus ValidationStatus { get; }

    public TelemetryReceivedEvent(
        Guid deviceId, string streamName, string metricName, double value, string unit,
        DateTime timestamp, TelemetryNormalizationStatus validationStatus)
    {
        DeviceId = deviceId;
        StreamName = streamName;
        MetricName = metricName;
        Value = value;
        Unit = unit;
        Timestamp = timestamp;
        ValidationStatus = validationStatus;
    }
}

public class TelemetryStoredEvent : DomainEvent
{
    public override string EventType => "TelemetryStored";
    public Guid DeviceId { get; }
    public string StreamName { get; }
    public string MetricName { get; }
    public double Value { get; }
    public string Unit { get; }
    public DateTime Timestamp { get; }

    public TelemetryStoredEvent(Guid deviceId, string streamName, string metricName, double value, string unit, DateTime timestamp)
    {
        DeviceId = deviceId;
        StreamName = streamName;
        MetricName = metricName;
        Value = value;
        Unit = unit;
        Timestamp = timestamp;
    }
}

public class TelemetryInvalidEvent : DomainEvent
{
    public override string EventType => "TelemetryInvalid";
    public Guid DeviceId { get; }
    public string StreamName { get; }
    public string Reason { get; }

    public TelemetryInvalidEvent(Guid deviceId, string streamName, string reason)
    {
        DeviceId = deviceId;
        StreamName = streamName;
        Reason = reason;
    }
}
