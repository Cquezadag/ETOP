using ETOP.Application.Incidents;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using ETOP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class DashboardQueryService : IDashboardQueryService
{
    private readonly ITelemetryRepository _telemetryRepository;
    private readonly IIncidentService _incidentService;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DashboardQueryService> _logger;

    public DashboardQueryService(
        ITelemetryRepository telemetryRepository,
        IIncidentService incidentService,
        ApplicationDbContext context,
        ILogger<DashboardQueryService> logger)
    {
        _telemetryRepository = telemetryRepository;
        _incidentService = incidentService;
        _context = context;
        _logger = logger;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var devices = await _context.Set<Device>()
            .Where(d => d.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var totalDevices = devices.Count;
        var onlineDevices = devices.Count(d => d.Status == DeviceStatus.Online);
        var offlineDevices = devices.Count(d => d.Status == DeviceStatus.Offline);
        var warningDevices = devices.Count(d => d.Status == DeviceStatus.Degraded);
        var maintenanceDevices = devices.Count(d => d.Status == DeviceStatus.Maintenance);
        var activeIncidents = await _incidentService.GetActiveIncidentCountAsync(tenantId, cancellationToken);

        var deviceIds = devices.Select(d => d.Id).ToList();
        var latestTelemetry = await _telemetryRepository.GetLatestBatchForDevicesAsync(deviceIds, cancellationToken);

        var recentIncidents = await _context.Set<Incident>()
            .Where(i => i.TenantId == tenantId)
            .OrderByDescending(i => i.CreatedAt)
            .Take(10)
            .Select(i => new RecentEventDto
            {
                Id = i.Id,
                EventType = "Incident",
                Message = i.Title,
                OccurredAt = i.CreatedAt,
                Severity = i.Severity
            })
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto
        {
            TotalDevices = totalDevices,
            OnlineDevices = onlineDevices,
            OfflineDevices = offlineDevices,
            ActiveIncidents = activeIncidents,
            LatestTelemetry = latestTelemetry.Select(t => new TelemetrySummaryDto
            {
                DeviceId = t.DeviceId,
                StreamName = t.StreamName,
                MetricName = t.MetricName,
                LatestValue = t.Value,
                MinValue = t.Value,
                MaxValue = t.Value,
                AverageValue = t.Value,
                LastUpdated = t.Timestamp,
                DataPointCount = 1
            }).ToList(),
            RecentEvents = recentIncidents
        };
    }

    public async Task<IReadOnlyList<TelemetrySummaryDto>> GetTelemetrySummaryAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        var telemetry = await _telemetryRepository.GetLatestBatchAsync(deviceId, cancellationToken);
        return telemetry.Select(t => new TelemetrySummaryDto
        {
            DeviceId = t.DeviceId,
            StreamName = t.StreamName,
            MetricName = t.MetricName,
            LatestValue = t.Value,
            MinValue = t.Value,
            MaxValue = t.Value,
            AverageValue = t.Value,
            LastUpdated = t.Timestamp,
            DataPointCount = 1
        }).ToList();
    }

    public async Task<IReadOnlyList<RecentEventDto>> GetRecentEventsAsync(Guid tenantId, int limit = 20, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Incident>()
            .Where(i => i.TenantId == tenantId)
            .OrderByDescending(i => i.CreatedAt)
            .Take(limit)
            .Select(i => new RecentEventDto
            {
                Id = i.Id,
                EventType = "Incident",
                Message = i.Title,
                OccurredAt = i.CreatedAt,
                Severity = i.Severity
            })
            .ToListAsync(cancellationToken);
    }
}
