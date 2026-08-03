using ETOP.Application.Incidents;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using ETOP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class IncidentService : IIncidentService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<IncidentService> _logger;

    public IncidentService(ApplicationDbContext context, ILogger<IncidentService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Incident> CreateIncidentAsync(Incident incident, CancellationToken cancellationToken = default)
    {
        _context.Set<Incident>().Add(incident);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created incident {IncidentId} for device {DeviceId}: {Title}",
            incident.Id, incident.DeviceId, incident.Title);
        return incident;
    }

    public async Task<Incident?> GetIncidentAsync(Guid incidentId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Incident>()
            .FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
    }

    public async Task<IReadOnlyList<Incident>> GetIncidentsByDeviceAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Incident>()
            .Where(i => i.DeviceId == deviceId)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Incident>> GetActiveIncidentsAsync(Guid? tenantId, CancellationToken cancellationToken = default)
    {
        var query = _context.Set<Incident>()
            .Where(i => i.Status != IncidentStatus.Resolved && i.Status != IncidentStatus.Closed);

        if (tenantId.HasValue)
        {
            query = query.Where(i => i.TenantId == tenantId.Value);
        }

        return await query
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateIncidentStatusAsync(Guid incidentId, IncidentStatus status, CancellationToken cancellationToken = default)
    {
        var incident = await _context.Set<Incident>()
            .FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);

        if (incident != null)
        {
            switch (status)
            {
                case IncidentStatus.Acknowledged:
                    incident.Acknowledge();
                    break;
                case IncidentStatus.Investigating:
                    incident.StartInvestigation();
                    break;
                case IncidentStatus.Resolved:
                    incident.Resolve();
                    break;
                case IncidentStatus.Closed:
                    incident.Close();
                    break;
            }

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Updated incident {IncidentId} to status {Status}",
                incidentId, status);
        }
    }

    public async Task<int> GetActiveIncidentCountAsync(Guid? tenantId, CancellationToken cancellationToken = default)
    {
        var query = _context.Set<Incident>()
            .Where(i => i.Status != IncidentStatus.Resolved && i.Status != IncidentStatus.Closed);

        if (tenantId.HasValue)
        {
            query = query.Where(i => i.TenantId == tenantId.Value);
        }

        return await query.CountAsync(cancellationToken);
    }
}
