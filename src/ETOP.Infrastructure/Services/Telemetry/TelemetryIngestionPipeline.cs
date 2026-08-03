using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class TelemetryIngestionPipeline : ITelemetryIngestionService
{
    private readonly ITelemetryRepository _repository;
    private readonly ITelemetryNormalizer _normalizer;
    private readonly ILogger<TelemetryIngestionPipeline> _logger;
    private readonly IApplicationDbContext _context;

    public TelemetryIngestionPipeline(
        ITelemetryRepository repository,
        ITelemetryNormalizer normalizer,
        ILogger<TelemetryIngestionPipeline> logger,
        IApplicationDbContext context)
    {
        _repository = repository;
        _normalizer = normalizer;
        _logger = logger;
        _context = context;
    }

    public async Task<TelemetryNormalizationStatus> IngestAsync(Guid deviceId, TelemetryStream telemetry, CancellationToken cancellationToken = default)
    {
        var status = _normalizer.Normalize(telemetry);

        if (status != TelemetryNormalizationStatus.Valid)
        {
            _logger.LogWarning("Telemetry validation failed for device {DeviceId}: {Status}",
                deviceId, status);
            return status;
        }

        await _repository.SaveAsync(telemetry, cancellationToken);

        var device = await _context.Set<Device>().FirstOrDefaultAsync(d => d.Id == deviceId, cancellationToken);
        if (device != null)
        {
            device.MarkTelemetryReceived();
            await _context.SaveChangesAsync(cancellationToken);
        }

        _logger.LogDebug("Ingested telemetry for device {DeviceId}: {Stream}.{Metric}={Value}",
            deviceId, telemetry.StreamName, telemetry.MetricName, telemetry.Value);

        return TelemetryNormalizationStatus.Valid;
    }

    public async Task<IReadOnlyList<TelemetryNormalizationStatus>> IngestBatchAsync(Guid deviceId, IReadOnlyList<TelemetryStream> telemetryBatch, CancellationToken cancellationToken = default)
    {
        var statuses = new List<TelemetryNormalizationStatus>();
        var validTelemetry = new List<TelemetryStream>();

        foreach (var telemetry in telemetryBatch)
        {
            var status = _normalizer.Normalize(telemetry);
            statuses.Add(status);

            if (status == TelemetryNormalizationStatus.Valid)
            {
                validTelemetry.Add(telemetry);
            }
        }

        if (validTelemetry.Count > 0)
        {
            await _repository.SaveBatchAsync(validTelemetry, cancellationToken);
            _logger.LogInformation("Batch ingested {Count} telemetry points for device {DeviceId}",
                validTelemetry.Count, deviceId);
        }

        return statuses;
    }
}
