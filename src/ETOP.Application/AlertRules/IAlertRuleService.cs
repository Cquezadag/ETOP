using ETOP.Domain.AlertRules.Entities;

namespace ETOP.Application.AlertRules;

public interface IAlertRuleService
{
    Task<IReadOnlyList<AlertRule>> GetRulesAsync(Guid? tenantId = null, bool includeDefaults = true, CancellationToken cancellationToken = default);
    Task<AlertRule?> GetRuleByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AlertRule?> GetEffectiveRuleAsync(Guid? tenantId, string ruleId, CancellationToken cancellationToken = default);
    Task<AlertRule> CreateRuleAsync(AlertRule rule, CancellationToken cancellationToken = default);
    Task UpdateRuleAsync(AlertRule rule, CancellationToken cancellationToken = default);
    Task DeleteRuleAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AlertRule>> GetDefaultRulesAsync(CancellationToken cancellationToken = default);
}
