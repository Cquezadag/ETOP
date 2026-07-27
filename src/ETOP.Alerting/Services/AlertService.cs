using ETOP.Application.Alerting;
using ETOP.Application.Common.Interfaces;
using ETOP.Application.Incidents;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.Alerting.Services;

public class AlertService : IAlertService
{
    private readonly IApplicationDbContext _context;
    private readonly ILogger<AlertService> _logger;

    public AlertService(IApplicationDbContext context, ILogger<AlertService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Incident>> GetActiveAlertsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Incident>()
            .Where(i => i.TenantId == tenantId &&
                        i.Status != IncidentStatus.Resolved &&
                        i.Status != IncidentStatus.Closed)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Incident>> GetAlertsByDeviceAsync(Guid tenantId, Guid deviceId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Incident>()
            .Where(i => i.TenantId == tenantId && i.DeviceId == deviceId)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Incident?> GetAlertAsync(Guid tenantId, Guid alertId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Incident>()
            .FirstOrDefaultAsync(i => i.Id == alertId && i.TenantId == tenantId, cancellationToken);
    }

    public async Task<AlertStatsDto> GetAlertStatsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var active = await _context.Set<Incident>()
            .Where(i => i.TenantId == tenantId &&
                        i.Status != IncidentStatus.Resolved &&
                        i.Status != IncidentStatus.Closed)
            .ToListAsync(cancellationToken);

        return new AlertStatsDto
        {
            TotalActive = active.Count,
            CriticalCount = active.Count(i => i.Severity == "Critical"),
            HighCount = active.Count(i => i.Severity == "High"),
            MediumCount = active.Count(i => i.Severity == "Medium"),
            LowCount = active.Count(i => i.Severity == "Low"),
            AcknowledgedCount = active.Count(i => i.Status == IncidentStatus.Acknowledged || i.Status == IncidentStatus.Investigating),
            OpenCount = active.Count(i => i.Status == IncidentStatus.Open)
        };
    }

    public async Task AcknowledgeAlertAsync(Guid tenantId, Guid alertId, CancellationToken cancellationToken = default)
    {
        var incident = await _context.Set<Incident>()
            .FirstOrDefaultAsync(i => i.Id == alertId && i.TenantId == tenantId, cancellationToken);

        if (incident == null)
        {
            _logger.LogWarning("Alert {AlertId} not found for tenant {TenantId}", alertId, tenantId);
            return;
        }

        incident.Acknowledge();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Alert {AlertId} acknowledged for tenant {TenantId}", alertId, tenantId);
    }

    public async Task ResolveAlertAsync(Guid tenantId, Guid alertId, string? resolution = null, CancellationToken cancellationToken = default)
    {
        var incident = await _context.Set<Incident>()
            .FirstOrDefaultAsync(i => i.Id == alertId && i.TenantId == tenantId, cancellationToken);

        if (incident == null)
        {
            _logger.LogWarning("Alert {AlertId} not found for tenant {TenantId}", alertId, tenantId);
            return;
        }

        incident.Resolve(resolution);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Alert {AlertId} resolved for tenant {TenantId}", alertId, tenantId);
    }
}
