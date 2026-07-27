using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Infrastructure.Services.Devices;

public class TelemetryIngestionService : ITelemetryIngestionService
{
    private readonly ITelemetryNormalizer _normalizer;

    public TelemetryIngestionService(ITelemetryNormalizer normalizer)
    {
        _normalizer = normalizer;
    }

    public Task<TelemetryNormalizationStatus> IngestAsync(Guid deviceId, TelemetryStream telemetry, CancellationToken cancellationToken = default)
    {
        var status = _normalizer.Normalize(telemetry);
        return Task.FromResult(status);
    }

    public async Task<IReadOnlyList<TelemetryNormalizationStatus>> IngestBatchAsync(Guid deviceId, IReadOnlyList<TelemetryStream> telemetryBatch, CancellationToken cancellationToken = default)
    {
        var statuses = new List<TelemetryNormalizationStatus>();

        foreach (var telemetry in telemetryBatch)
        {
            var status = await IngestAsync(deviceId, telemetry, cancellationToken);
            statuses.Add(status);
        }

        return statuses;
    }
}
