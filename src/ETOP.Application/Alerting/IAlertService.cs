using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;

namespace ETOP.Application.Alerting;

public interface IAlertService
{
    Task<IReadOnlyList<Incident>> GetActiveAlertsAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Incident>> GetAlertsByDeviceAsync(Guid tenantId, Guid deviceId, CancellationToken cancellationToken = default);
    Task<Incident?> GetAlertAsync(Guid tenantId, Guid alertId, CancellationToken cancellationToken = default);
    Task<AlertStatsDto> GetAlertStatsAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task AcknowledgeAlertAsync(Guid tenantId, Guid alertId, CancellationToken cancellationToken = default);
    Task ResolveAlertAsync(Guid tenantId, Guid alertId, string? resolution = null, CancellationToken cancellationToken = default);
}

public class AlertStatsDto
{
    public int TotalActive { get; init; }
    public int CriticalCount { get; init; }
    public int HighCount { get; init; }
    public int MediumCount { get; init; }
    public int LowCount { get; init; }
    public int AcknowledgedCount { get; init; }
    public int OpenCount { get; init; }
}
