using ETOP.Application.NotificationPreferences;
using ETOP.Domain.NotificationPreferences.Entities;
using ETOP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services;

public class NotificationPreferenceService : INotificationPreferenceService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<NotificationPreferenceService> _logger;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public NotificationPreferenceService(
        ApplicationDbContext context,
        IMemoryCache cache,
        ILogger<NotificationPreferenceService> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyList<NotificationPreference>> GetPreferencesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"notif_prefs_{tenantId}";
        if (_cache.TryGetValue<IReadOnlyList<NotificationPreference>>(cacheKey, out var cached) && cached is not null)
            return cached;

        var result = await _context.Set<NotificationPreference>()
            .Where(n => n.TenantId == tenantId)
            .OrderBy(n => n.Channel)
            .ToListAsync(cancellationToken);

        _cache.Set(cacheKey, result, CacheTtl);
        return result;
    }

    public async Task<NotificationPreference?> GetPreferenceByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Set<NotificationPreference>()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async Task<NotificationPreference> CreatePreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default)
    {
        _context.Set<NotificationPreference>().Add(preference);
        await _context.SaveChangesAsync(cancellationToken);

        InvalidateCache(preference.TenantId);

        _logger.LogInformation("Created notification preference {Id} for tenant {TenantId} via {Channel}",
            preference.Id, preference.TenantId, preference.Channel);

        return preference;
    }

    public async Task UpdatePreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);

        InvalidateCache(preference.TenantId);

        _logger.LogInformation("Updated notification preference {Id} for tenant {TenantId}",
            preference.Id, preference.TenantId);
    }

    public async Task DeletePreferenceAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var preference = await _context.Set<NotificationPreference>()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (preference != null)
        {
            _context.Set<NotificationPreference>().Remove(preference);
            await _context.SaveChangesAsync(cancellationToken);

            InvalidateCache(preference.TenantId);

            _logger.LogInformation("Deleted notification preference {Id} for tenant {TenantId}",
                preference.Id, preference.TenantId);
        }
    }

    public async Task<IReadOnlyList<NotificationPreference>> GetPreferencesForRuleAsync(
        Guid tenantId, string ruleId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"notif_prefs_rule_{tenantId}_{ruleId}";
        if (_cache.TryGetValue<IReadOnlyList<NotificationPreference>>(cacheKey, out var cached) && cached is not null)
            return cached;

        var result = await _context.Set<NotificationPreference>()
            .Where(n => n.TenantId == tenantId &&
                       (n.RuleId == null || n.RuleId == ruleId) &&
                       n.IsEnabled)
            .ToListAsync(cancellationToken);

        _cache.Set(cacheKey, result, CacheTtl);
        return result;
    }

    private void InvalidateCache(Guid tenantId)
    {
        _cache.Remove($"notif_prefs_{tenantId}");
        _cache.Remove($"notif_prefs_rule_{tenantId}_");
    }
}
