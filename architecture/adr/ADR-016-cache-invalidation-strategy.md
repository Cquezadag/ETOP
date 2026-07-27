# ADR-016: Cache Invalidation Strategy

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-011 |

## Context

The initial cache design uses a 60-second TTL for device data. This means users see stale data for up to a minute after changes. For a real-time observability platform where operators make decisions based on current device state, stale data is unacceptable.

## Decision

### Event-Driven Cache Invalidation

Cache invalidation is triggered by domain events, not TTL expiration. The event bus already publishes the necessary events; cache invalidation subscribes to them.

### Invalidation Matrix

| Event | Cache Keys Invalidated | Pattern |
|-------|----------------------|---------|
| `DeviceStatusChanged` | `device:{id}`, `device:{id}:state` | Direct |
| `DeviceUpdated` | `device:{id}`, `device:{id}:config`, `devices:{tenantId}:*` | Direct + Prefix |
| `DeviceLocationUpdated` | `device:{id}:location` | Direct |
| `DeviceHealthUpdated` | `device:{id}:health` | Direct |
| `AlarmRaised` | `device:{id}:alarms`, `alarms:{tenantId}:active` | Direct + Prefix |
| `AlarmResolved` | `device:{id}:alarms`, `alarms:{tenantId}:active` | Direct + Prefix |
| `TenantIsolationLevelChanged` | `tenant:{id}:*` | Prefix |

### Invalidation Flow

```
Domain Event Published
    │
    ▼
CacheInvalidationHandler
    │
    ├──► Invalidate direct keys
    │
    ├──► Invalidate prefix keys (pattern: tenant:{id}:*)
    │
    └──► Cache warming (optional)
            │
            ▼
        Pre-load fresh data into cache
```

### Thundering Herd Prevention

Use single-flight pattern to prevent multiple invalidations for the same key:

```csharp
public class CacheInvalidator
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
    
    public async Task InvalidateAsync(string key, Func<Task<object>> loader)
    {
        var semaphore = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync();
        try
        {
            await _cache.RemoveAsync(key);
            var freshData = await loader();
            await _cache.SetAsync(key, freshData, TimeSpan.FromMinutes(5));
        }
        finally
        {
            semaphore.Release();
        }
    }
}
```

### Cache Warming

After invalidation, optionally pre-warm the cache with fresh data:

```csharp
public class CacheWarmer
{
    public async Task WarmDeviceCacheAsync(Guid deviceId)
    {
        var device = await _deviceRepository.GetByIdAsync(deviceId);
        if (device != null)
        {
            await _cache.SetAsync($"device:{deviceId}", device, TimeSpan.FromMinutes(5));
        }
    }
}
```

## Alternatives Considered

### Option A: TTL-Only Expiration
- **Pros:** Simple; no event subscription needed
- **Cons:** Stale data for up to TTL duration; unacceptable for real-time
- **Decision:** Rejected

### Option B: Event-Driven Invalidation ✅
- **Pros:** Fresh data within seconds; no stale data
- **Cons:** More complex; requires event subscription
- **Decision:** Accepted

### Option C: Write-Through Cache
- **Pros:** Always consistent; no invalidation needed
- **Cons:** Write latency; cache failure blocks writes
- **Decision:** Rejected — too coupled

## Consequences

### Positive
- Data freshness within seconds of changes
- No stale data for user-facing operations
- Event bus already exists; no new infrastructure
- Thundering herd prevention built-in

### Negative
- More complex than TTL-only
- Cache invalidation handlers must be maintained
- Event bus failure affects cache freshness (degraded, not broken)

### Neutral
- Cache monitoring added (hit ratio, invalidation count)
- Invalidation matrix documented

## Compliance

- All device/alarm cache keys must have invalidation handlers
- Cache invalidation must not block event processing
- Invalidation failures logged but not propagated
- Cache hit ratio monitored (target: > 80%)
