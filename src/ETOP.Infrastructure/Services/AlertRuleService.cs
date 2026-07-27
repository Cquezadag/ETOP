using ETOP.Application.AlertRules;
using ETOP.Domain.AlertRules.Entities;
using ETOP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services;

public class AlertRuleService : IAlertRuleService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AlertRuleService> _logger;

    private const string CacheKeyPrefix = "alert_rules_";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public AlertRuleService(
        ApplicationDbContext context,
        IMemoryCache cache,
        ILogger<AlertRuleService> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AlertRule>> GetRulesAsync(
        Guid? tenantId = null, bool includeDefaults = true, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{CacheKeyPrefix}all_{tenantId}_{includeDefaults}";

        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<AlertRule>? cached))
            return cached!;

        var query = _context.Set<AlertRule>().AsQueryable();

        if (tenantId.HasValue && includeDefaults)
        {
            query = query.Where(r => r.IsDefault || r.TenantId == tenantId);
        }
        else if (tenantId.HasValue)
        {
            query = query.Where(r => r.TenantId == tenantId && !r.IsDefault);
        }
        else
        {
            query = query.Where(r => r.IsDefault);
        }

        var rules = await query
            .Where(r => r.IsActive)
            .OrderBy(r => r.RuleId)
            .ToListAsync(cancellationToken);

        _cache.Set(cacheKey, rules, CacheDuration);
        return rules;
    }

    public async Task<AlertRule?> GetRuleByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Set<AlertRule>()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<AlertRule?> GetEffectiveRuleAsync(
        Guid? tenantId, string ruleId, CancellationToken cancellationToken = default)
    {
        if (tenantId.HasValue)
        {
            var tenantOverride = await _context.Set<AlertRule>()
                .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.RuleId == ruleId && !r.IsDefault && r.IsActive, cancellationToken);

            if (tenantOverride != null)
                return tenantOverride;
        }

        return await _context.Set<AlertRule>()
            .FirstOrDefaultAsync(r => r.IsDefault && r.RuleId == ruleId && r.IsActive, cancellationToken);
    }

    public async Task<AlertRule> CreateRuleAsync(AlertRule rule, CancellationToken cancellationToken = default)
    {
        _context.Set<AlertRule>().Add(rule);
        await _context.SaveChangesAsync(cancellationToken);

        InvalidateCache(rule.TenantId);

        _logger.LogInformation("Created alert rule {RuleId} for tenant {TenantId}",
            rule.RuleId, rule.TenantId?.ToString() ?? "Default");

        return rule;
    }

    public async Task UpdateRuleAsync(AlertRule rule, CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);

        InvalidateCache(rule.TenantId);

        _logger.LogInformation("Updated alert rule {RuleId} for tenant {TenantId}",
            rule.RuleId, rule.TenantId?.ToString() ?? "Default");
    }

    public async Task DeleteRuleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await _context.Set<AlertRule>()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (rule != null)
        {
            _context.Set<AlertRule>().Remove(rule);
            await _context.SaveChangesAsync(cancellationToken);

            InvalidateCache(rule.TenantId);

            _logger.LogInformation("Deleted alert rule {RuleId} for tenant {TenantId}",
                rule.RuleId, rule.TenantId?.ToString() ?? "Default");
        }
    }

    public async Task<IReadOnlyList<AlertRule>> GetDefaultRulesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Set<AlertRule>()
            .Where(r => r.IsDefault && r.IsActive)
            .OrderBy(r => r.RuleId)
            .ToListAsync(cancellationToken);
    }

    private void InvalidateCache(Guid? tenantId)
    {
        _cache.Remove($"{CacheKeyPrefix}all_{tenantId}_True");
        _cache.Remove($"{CacheKeyPrefix}all_{tenantId}_False");
        _cache.Remove($"{CacheKeyPrefix}all__True");
    }
}
