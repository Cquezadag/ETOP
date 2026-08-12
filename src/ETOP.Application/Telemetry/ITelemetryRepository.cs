using ETOP.Domain.Devices.Entities;

namespace ETOP.Application.Telemetry;

public interface ITelemetryRepository
{
    Task<TelemetryStream> SaveAsync(TelemetryStream telemetry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetryStream>> SaveBatchAsync(IReadOnlyList<TelemetryStream> telemetryBatch, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetryStream>> GetByDeviceIdAsync(Guid deviceId, DateTime? from = null, DateTime? to = null, int limit = 100, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetryStream>> GetByStreamAsync(Guid deviceId, string streamName, DateTime? from = null, DateTime? to = null, int limit = 100, CancellationToken cancellationToken = default);
    Task<TelemetryStream?> GetLatestAsync(Guid deviceId, string streamName, string metricName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetryStream>> GetLatestBatchAsync(Guid deviceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetryStream>> GetLatestBatchForDevicesAsync(IReadOnlyList<Guid> deviceIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetryStream>> GetRecentAsync(DateTime from, DateTime to, int limit, CancellationToken cancellationToken = default);
    Task<int> GetCountAsync(Guid deviceId, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
}
