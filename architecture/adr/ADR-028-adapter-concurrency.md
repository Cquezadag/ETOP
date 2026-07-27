# ADR-028: Adapter Concurrency Model

**Date:** 2026-07-13
**Status:** Accepted
**Deciders:** Architecture Team
**Relates to:** ADR-023 (Device Adapter Framework), ADR-027 (Command Pipeline)

---

## Context

ETOP must handle hundreds of devices simultaneously. Each device may be receiving telemetry, executing commands, and responding to health checks at the same time. The concurrency model must prevent deadlocks, avoid race conditions, and scale horizontally.

## Decision

We implement a **Per-Device Concurrency with Backpressure** model:

### Concurrency Strategy by Concern

| Concern | Strategy | Rationale |
|---------|----------|-----------|
| **Adapter Instances** | One per adapter type, shared across tenants | Reduces resource consumption |
| **Device Connections** | Connection pool per adapter instance | Handles hundreds of devices |
| **Command Execution** | `SemaphoreSlim` per device | Prevents command stacking on slow devices |
| **Telemetry Ingestion** | `Channel<T>` bounded capacity | Backpressure without blocking adapters |
| **Health Checks** | `PeriodicTimer` background service | Non-blocking, independent of commands |
| **Event Publishing** | `Channel<T>` → background publisher | Decouples adapters from event bus |

### Per-Device Command Serialization

```csharp
// Conceptual implementation
private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _deviceLocks = new();

public async Task<CommandResult> DispatchAsync(DeviceCommand command, CancellationToken ct)
{
    var semaphore = _deviceLocks.GetOrAdd(command.DeviceId, _ => new SemaphoreSlim(1, 1));
    await semaphore.WaitAsync(ct);
    try
    {
        return await ExecuteOnAdapter(command, ct);
    }
    finally
    {
        semaphore.Release();
    }
}
```

### Telemetry Backpressure

```
Adapter → Channel<TelemetryEvent> (bounded: 10,000)
                    │
                    ▼
            Consumer reads in batches
            Writes to TimescaleDB
                    │
            If channel full:
            - Adapter blocks on WriteAsync
            - Natural backpressure
            - No data loss, no OOM
```

### Resource Limits

| Resource | Limit | Action on Exceed |
|----------|-------|-----------------|
| Concurrent adapter instances | 20 | Reject new registrations |
| Connections per adapter | 500 | Reject new device connections |
| Commands per device per minute | 60 | Rate limit, return 429 |
| Telemetry buffer size | 10,000 events | Apply backpressure |
| Health check concurrent | 10 | Queue health checks |

## Consequences

### Positive
- Per-device serialization prevents command stacking
- Channel-based backpressure prevents OOM
- Connection pooling optimizes resource usage
- Resource limits prevent single adapter from monopolizing resources

### Negative
- Per-device locks add contention under high load
- Channel bounds require tuning per deployment
- Rate limiting may delay legitimate commands

### Risks
- Deadlock from nested semaphore acquisition (mitigated by strict lock ordering)
- Channel starvation under extreme load (mitigated by configurable bounds + monitoring)

---

## References

- Device Adapter Framework Design v1.0: `architecture/designs/device-adapter-framework-v1.md`, Section 10
