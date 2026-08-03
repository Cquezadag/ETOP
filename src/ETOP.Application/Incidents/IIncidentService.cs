using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;

namespace ETOP.Application.Incidents;

public interface IIncidentService
{
    Task<Incident> CreateIncidentAsync(Incident incident, CancellationToken cancellationToken = default);
    Task<Incident?> GetIncidentAsync(Guid incidentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Incident>> GetIncidentsByDeviceAsync(Guid deviceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Incident>> GetActiveIncidentsAsync(Guid? tenantId, CancellationToken cancellationToken = default);
    Task UpdateIncidentStatusAsync(Guid incidentId, IncidentStatus status, CancellationToken cancellationToken = default);
    Task<int> GetActiveIncidentCountAsync(Guid? tenantId, CancellationToken cancellationToken = default);
}
