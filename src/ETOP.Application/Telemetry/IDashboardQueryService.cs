using ETOP.Domain.Devices.Entities;

namespace ETOP.Application.Telemetry;

public interface IDashboardQueryService
{
    Task<DashboardSummaryDto> GetSummaryAsync(Guid? tenantId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetrySummaryDto>> GetTelemetrySummaryAsync(Guid deviceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RecentEventDto>> GetRecentEventsAsync(Guid? tenantId, int limit = 20, CancellationToken cancellationToken = default);
}
