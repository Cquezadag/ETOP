using ETOP.Domain.NotificationPreferences.Entities;

namespace ETOP.Application.NotificationPreferences;

public interface INotificationPreferenceService
{
    Task<IReadOnlyList<NotificationPreference>> GetPreferencesAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<NotificationPreference?> GetPreferenceByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<NotificationPreference> CreatePreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default);
    Task UpdatePreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default);
    Task DeletePreferenceAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationPreference>> GetPreferencesForRuleAsync(Guid tenantId, string ruleId, CancellationToken cancellationToken = default);
}
