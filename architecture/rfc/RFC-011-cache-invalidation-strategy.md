# RFC-011: Redis Cache Invalidation Strategy

| Field | Value |
|-------|-------|
| RFC ID | RFC-011 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-23 |

---

## Problema

Redis caching con TTLs está definido pero no hay estrategia de invalidación cuando los datos cambian. Los usuarios ven datos stale durante el TTL completo (hasta 60s para dispositivos).

## Contexto

### Cache Actual

| Pattern | TTL | Invalidation |
|---------|-----|-------------|
| Device cache | 60s | Ninguna (expire by TTL) |
| Session store | 24h | Manual logout |
| Rate limiting | 60s | Sliding window |
| Feature flags | 5m | Manual refresh |
| Geospatial index | Updated on telemetry | Manual |

### Problema Específico

Cuando un dispositivo se actualiza (nombre, status, configuración), el cache Redis mantiene los datos stale por 60 segundos. Durante ese tiempo:
- Dashboard muestra datos desactualizados
- API retorna datos stale
- Otros módulos pueden tomar decisiones basadas en datos incorrectos

## Motivación

1. **Consistencia** — Los usuarios esperan ver datos actualizados
2. **Experiencia de usuario** — Datos stale causan confusión
3. **Decisiones operacionales** — Alarmas y comandos deben basarse en datos actuales

## Alternativas Evaluadas

### Opción A: TTL only (actual)
- **Descripción:** Esperar a que el TTL expire
- **Pros:** Simple; sin complejidad adicional
- **Contras:** 60s de datos stale

### Opción B: Event-driven invalidation ✅ Recomendada
- **Descripción:** Cuando un dato cambia, publicar evento que invalida el cache
- **Pros:** Cache se invalida inmediatamente
- **Contras:** Complejidad adicional; potential thundering herd

### Opción C: Write-through cache
- **Descripción:** Actualizar cache y DB simultáneamente
- **Pros:** Cache siempre actualizado
- **Contras:** Overhead en cada write; complejidad

### Opción D: Cache-aside with short TTL
- **Descripción:** TTL muy corto (5-10s) en lugar de invalidación
- **Pros:** Simple; stale window reducido
- **Contras:** Más requests a DB

## Opción B — Implementación

### Event-Driven Cache Invalidation

```
┌──────────┐     ┌──────────┐     ┌──────────┐
│ Module A │     │Event Bus │     │  Redis   │
│ (Write)  │────►│          │────►│ Cache    │
└──────────┘     └──────────┘     └──────────┘
     │                                    │
     │ 1. Write to DB                     │
     │ 2. Publish event                   │
     │                                    │
     └────────────────────────────────────┘
              3. Event handler
                 invalidates cache
```

### Implementation

```csharp
// Cache invalidation handler
public class DeviceCacheInvalidationHandler : 
    IEventHandler<DeviceStatusChangedEvent>,
    IEventHandler<DeviceUpdatedEvent>,
    IEventHandler<DeviceLocationUpdatedEvent>
{
    private readonly IRedisCache _cache;
    
    public async Task HandleAsync(DeviceStatusChangedEvent evt, CancellationToken ct)
    {
        await _cache.RemoveAsync($"device:{evt.DeviceId}");
        await _cache.RemoveAsync($"device:{evt.DeviceId}:state");
    }
    
    public async Task HandleAsync(DeviceUpdatedEvent evt, CancellationToken ct)
    {
        await _cache.RemoveAsync($"device:{evt.DeviceId}");
        await _cache.RemoveAsync($"device:{evt.DeviceId}:config");
        // Invalidate list caches for the tenant
        await _cache.RemoveByPatternAsync($"devices:{evt.TenantId}:*");
    }
    
    public async Task HandleAsync(DeviceLocationUpdatedEvent evt, CancellationToken ct)
    {
        await _cache.RemoveAsync($"device:{evt.DeviceId}:location");
    }
}
```

### Thundering Herd Prevention

Cuando el cache se invalida, múltiples requests pueden intentar leer el mismo dato simultáneamente, causando múltiples queries a la DB.

```csharp
// Cache-aside with lock
public async Task<DeviceDto?> GetDeviceAsync(DeviceId id, CancellationToken ct)
{
    var cached = await _cache.GetAsync<DeviceDto>($"device:{id}");
    if (cached != null) return cached;
    
    // Lock to prevent thundering herd
    var lockKey = $"lock:device:{id}";
    using var _ = await _cache.AcquireLockAsync(lockKey, TimeSpan.FromSeconds(5));
    
    // Double-check after acquiring lock
    cached = await _cache.GetAsync<DeviceDto>($"device:{id}");
    if (cached != null) return cached;
    
    // Load from DB
    var device = await _repository.GetByIdAsync(id, ct);
    if (device == null) return null;
    
    var dto = device.ToDto();
    await _cache.SetAsync($"device:{id}", dto, TimeSpan.FromSeconds(60));
    
    return dto;
}
```

## Pro y Contras

### Event-Driven Invalidation — Pros
- Cache se invalida inmediatamente cuando los datos cambian
- Consistencia eventual (sub-second)
- Los eventos ya existen (DeviceStatusChanged, etc.)
- Sin overhead en writes (la invalidación es async)

### Event-Driven Invalidation — Contras
- Complejidad adicional (event handlers por módulo)
- Potential thundering herd (mitigado con lock)
- Network latency entre event y invalidación (~1-5ms)
- Posible evento perdido (DLQ como fallback)

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Evento perdido = cache stale | Baja | Bajo | TTL como fallback; DLQ monitoring |
| Thundering herd | Media | Medio | Lock pattern; single-flight |
| Complejidad adicional | Media | Bajo | Implementación simple; testing |

## Impacto

| Área | Impacto |
|------|---------|
| Consistencia | De 60s stale a < 1s |
| Complejidad | +10% en event handlers |
| Performance | ~1-5ms overhead por invalidación |
| Experiencia de usuario | Significativamente mejorada |

## Costos

| Concepto | Costo Estimado |
|----------|---------------|
| Cache invalidation handlers | 16-24 horas |
| Thundering herd prevention | 8-12 horas |
| Testing | 8 horas |
| **Total** | **32-44 horas** |

## Compatibilidad

- **Backward compatible:** Sí — la interfaz de cache no cambia
- **Event catalog:** Los eventos existentes se reutilizan
- **Redis:** Sin cambios en la configuración de Redis

## Plan de Migración

### Semana 1: Core Implementation
1. Implementar `CacheInvalidationHandler` base
2. Implementar thundering herd prevention
3. Unit tests

### Semana 2: Module Integration
1. Integrar con Devices module
2. Integrar con Alarms module
3. Integrar con Commands module
4. Integration tests

### Semana 3: Hardening
1. Load testing
2. Monitoring de cache hit ratio
3. Documentation

## Recomendación

**Implementar Opción B: Event-driven cache invalidation.**

La inversión es baja (32-44 horas) y el impacto en consistencia es significativo. La invalidación event-driven es el patrón estándar para caches distribuidos.

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR pendiente:** ADR-016 — Cache Invalidation Strategy
