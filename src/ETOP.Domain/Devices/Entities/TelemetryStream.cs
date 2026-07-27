using ETOP.Domain.Common;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Domain.Devices.Entities;

public class TelemetryStream : AuditableEntity
{
    public Guid DeviceId { get; }
    public string StreamName { get; } = string.Empty;
    public string MetricName { get; } = string.Empty;
    public string Unit { get; } = string.Empty;
    public double? MinValue { get; }
    public double? MaxValue { get; }
    public DateTime Timestamp { get; }
    public double Value { get; }
    public TelemetryNormalizationStatus ValidationStatus { get; private set; } = TelemetryNormalizationStatus.Valid;
    public string? ValidationErrors { get; private set; }

    private TelemetryStream() { }

    public TelemetryStream(
        Guid deviceId,
        string streamName,
        string metricName,
        double value,
        string unit = "",
        DateTime timestamp = default,
        double? minValue = null,
        double? maxValue = null)
    {
        DeviceId = deviceId;
        StreamName = streamName;
        MetricName = metricName;
        Value = value;
        Unit = unit;
        Timestamp = timestamp == default ? DateTime.UtcNow : timestamp;
        MinValue = minValue;
        MaxValue = maxValue;

        Validate();
    }

    private void Validate()
    {
        if (MinValue.HasValue && Value < MinValue.Value)
        {
            ValidationStatus = TelemetryNormalizationStatus.OutOfRange;
            ValidationErrors = $"Value {Value} is below minimum {MinValue.Value}";
        }
        else if (MaxValue.HasValue && Value > MaxValue.Value)
        {
            ValidationStatus = TelemetryNormalizationStatus.OutOfRange;
            ValidationErrors = $"Value {Value} is above maximum {MaxValue.Value}";
        }
    }

    public void MarkInvalid(string reason)
    {
        ValidationStatus = TelemetryNormalizationStatus.InvalidSchema;
        ValidationErrors = reason;
    }

    public void MarkDuplicate()
    {
        ValidationStatus = TelemetryNormalizationStatus.Duplicate;
        ValidationErrors = "Duplicate telemetry point";
    }

    public void MarkExpired()
    {
        ValidationStatus = TelemetryNormalizationStatus.Expired;
        ValidationErrors = "Telemetry data expired";
    }
}
