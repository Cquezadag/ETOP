using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Ports;

public interface ITelemetryNormalizer
{
    TelemetryNormalizationStatus Normalize(TelemetryStream telemetry);
    bool ValidateSchema(TelemetryStream telemetry);
    bool ValidateRange(TelemetryStream telemetry);
    bool IsDuplicate(TelemetryStream telemetry, IReadOnlyList<TelemetryStream> recentTelemetry);
}
