using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Infrastructure.Services.Devices;

public class TelemetryNormalizer : ITelemetryNormalizer
{
    public TelemetryNormalizationStatus Normalize(TelemetryStream telemetry)
    {
        if (!ValidateSchema(telemetry))
            return TelemetryNormalizationStatus.InvalidSchema;

        if (!ValidateRange(telemetry))
            return TelemetryNormalizationStatus.OutOfRange;

        return TelemetryNormalizationStatus.Valid;
    }

    public bool ValidateSchema(TelemetryStream telemetry)
    {
        if (string.IsNullOrWhiteSpace(telemetry.StreamName))
            return false;
        if (string.IsNullOrWhiteSpace(telemetry.MetricName))
            return false;
        return true;
    }

    public bool ValidateRange(TelemetryStream telemetry)
    {
        if (telemetry.MinValue.HasValue && telemetry.Value < telemetry.MinValue.Value)
            return false;
        if (telemetry.MaxValue.HasValue && telemetry.Value > telemetry.MaxValue.Value)
            return false;
        return true;
    }

    public bool IsDuplicate(TelemetryStream telemetry, IReadOnlyList<TelemetryStream> recentTelemetry)
    {
        return recentTelemetry.Any(t =>
            t.StreamName == telemetry.StreamName &&
            t.MetricName == telemetry.MetricName &&
            t.Value == telemetry.Value &&
            t.Timestamp == telemetry.Timestamp);
    }
}
