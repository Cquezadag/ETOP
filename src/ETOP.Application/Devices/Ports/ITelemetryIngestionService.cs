using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Ports;

public interface ITelemetryIngestionService
{
    Task<TelemetryNormalizationStatus> IngestAsync(Guid deviceId, TelemetryStream telemetry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetryNormalizationStatus>> IngestBatchAsync(Guid deviceId, IReadOnlyList<TelemetryStream> telemetryBatch, CancellationToken cancellationToken = default);
}
