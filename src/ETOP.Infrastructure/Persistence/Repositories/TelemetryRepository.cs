using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Infrastructure.Persistence.Repositories;

public class TelemetryRepository : ITelemetryRepository
{
    private readonly ApplicationDbContext _context;

    public TelemetryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TelemetryStream> SaveAsync(TelemetryStream telemetry, CancellationToken cancellationToken = default)
    {
        _context.Set<TelemetryStream>().Add(telemetry);
        await _context.SaveChangesAsync(cancellationToken);
        return telemetry;
    }

    public async Task<IReadOnlyList<TelemetryStream>> SaveBatchAsync(IReadOnlyList<TelemetryStream> telemetryBatch, CancellationToken cancellationToken = default)
    {
        _context.Set<TelemetryStream>().AddRange(telemetryBatch);
        await _context.SaveChangesAsync(cancellationToken);
        return telemetryBatch;
    }

    public async Task<IReadOnlyList<TelemetryStream>> GetByDeviceIdAsync(Guid deviceId, DateTime? from = null, DateTime? to = null, int limit = 100, CancellationToken cancellationToken = default)
    {
        var query = _context.Set<TelemetryStream>()
            .Where(t => t.DeviceId == deviceId);

        if (from.HasValue)
            query = query.Where(t => t.Timestamp >= from.Value);

        if (to.HasValue)
            query = query.Where(t => t.Timestamp <= to.Value);

        return await query
            .OrderByDescending(t => t.Timestamp)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TelemetryStream>> GetByStreamAsync(Guid deviceId, string streamName, DateTime? from = null, DateTime? to = null, int limit = 100, CancellationToken cancellationToken = default)
    {
        var query = _context.Set<TelemetryStream>()
            .Where(t => t.DeviceId == deviceId && t.StreamName == streamName);

        if (from.HasValue)
            query = query.Where(t => t.Timestamp >= from.Value);

        if (to.HasValue)
            query = query.Where(t => t.Timestamp <= to.Value);

        return await query
            .OrderByDescending(t => t.Timestamp)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<TelemetryStream?> GetLatestAsync(Guid deviceId, string streamName, string metricName, CancellationToken cancellationToken = default)
    {
        return await _context.Set<TelemetryStream>()
            .Where(t => t.DeviceId == deviceId && t.StreamName == streamName && t.MetricName == metricName)
            .OrderByDescending(t => t.Timestamp)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TelemetryStream>> GetLatestBatchAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<TelemetryStream>()
            .Where(t => t.DeviceId == deviceId)
            .GroupBy(t => new { t.StreamName, t.MetricName })
            .Select(g => g.OrderByDescending(t => t.Timestamp).First())
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TelemetryStream>> GetLatestBatchForDevicesAsync(IReadOnlyList<Guid> deviceIds, CancellationToken cancellationToken = default)
    {
        if (deviceIds.Count == 0)
            return new List<TelemetryStream>();

        return await _context.Set<TelemetryStream>()
            .Where(t => deviceIds.Contains(t.DeviceId))
            .GroupBy(t => new { t.DeviceId, t.StreamName, t.MetricName })
            .Select(g => g.OrderByDescending(t => t.Timestamp).First())
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TelemetryStream>> GetRecentAsync(DateTime from, DateTime to, int limit, CancellationToken cancellationToken = default)
    {
        return await _context.Set<TelemetryStream>()
            .Where(t => t.Timestamp >= from && t.Timestamp <= to)
            .OrderByDescending(t => t.Timestamp)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetCountAsync(Guid deviceId, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Set<TelemetryStream>()
            .Where(t => t.DeviceId == deviceId);

        if (from.HasValue)
            query = query.Where(t => t.Timestamp >= from.Value);

        if (to.HasValue)
            query = query.Where(t => t.Timestamp <= to.Value);

        return await query.CountAsync(cancellationToken);
    }
}
