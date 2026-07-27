# RFC-014: Workflow State Persistence Strategy

| Field | Value |
|-------|-------|
| RFC ID | RFC-014 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-33 |

---

## Problema

El workflow engine menciona "State Store (Redis/DB)" pero no especifica qué estado va a cada uno. Workflows de larga ejecución (horas/días) necesitan persistencia duradera, no Redis volátil.

## Contexto

### Tipos de Estado de Workflow

| Tipo de Estado | Volatilidad | Duración | Ejemplo |
|---------------|------------|---------|---------|
| Definición del workflow | Permanente | Indefinida | DSL, pasos, configuración |
| Instancia de ejecución | Semi-volátil | Minutos-horas | Workflow ejecutándose |
| Estado de paso | Semi-volátil | Segundos-minutos | Paso completado/fallido |
| Variables de workflow | Volátil | Segundos | Datos temporales |
| Historial de ejecución | Permanente | Indefinida | Log de pasos ejecutados |
| Output del workflow | Permanente | Indefinida | Resultado final |

### Problema

Si el estado de un workflow en ejecución está en Redis y el servidor se reinicia:
- El workflow se pierde
- Los pasos completados se pierden
- Las variables se pierden
- El usuario debe re-ejecutar el workflow

## Motivación

1. **Durabilidad** — Workflows deben sobrevivir restarts del servidor
2. **Consistencia** — El estado debe ser consistente con la DB
3. **Auditoría** — El historial debe ser persistente
4. **Debugging** — El estado debe ser consultable después de la ejecución

## Alternativas Evaluadas

### Opción A: Redis para todo (actual implícito)
- **Descripción:** Todo el estado en Redis
- **Pros:** Rápido; simple
- **Contras:** Volátil; pérdida de datos en restart

### Opción B: PostgreSQL para estado persistente ✅ Recomendada
- **Descripción:** PostgreSQL para estado permanente; Redis para caché de estado activo
- **Pros:** Durabilidad; consistencia; backup automático
- **Contras:** Más lento que Redis para reads

### Opción C: Event sourcing completo
- **Descripción:** Todo el estado derivado de eventos
- **Pros:** Audit trail completo; time travel
- **Contras:** Complejidad extrema

## Opción B — Implementación

### Database Schema

```sql
-- Workflow instances (persistent)
CREATE TABLE automation.workflow_instances (
    id              UUID PRIMARY KEY,
    workflow_id     UUID NOT NULL REFERENCES automation.workflows(id),
    tenant_id       UUID NOT NULL,
    status          VARCHAR(50) NOT NULL,
    input           JSONB,
    output          JSONB,
    started_at      TIMESTAMPTZ NOT NULL,
    completed_at    TIMESTAMPTZ,
    failed_at       TIMESTAMPTZ,
    error           TEXT,
    retry_count     INT DEFAULT 0,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Step executions (persistent)
CREATE TABLE automation.step_executions (
    id              UUID PRIMARY KEY,
    instance_id     UUID NOT NULL REFERENCES automation.workflow_instances(id),
    step_id         VARCHAR(100) NOT NULL,
    step_name       VARCHAR(255),
    status          VARCHAR(50) NOT NULL,
    input           JSONB,
    output          JSONB,
    started_at      TIMESTAMPTZ NOT NULL,
    completed_at    TIMESTAMPTZ,
    failed_at       TIMESTAMPTZ,
    error           TEXT,
    retry_count     INT DEFAULT 0,
    duration_ms     INT
);

-- Workflow variables (semi-persistent)
CREATE TABLE automation.workflow_variables (
    instance_id     UUID NOT NULL REFERENCES automation.workflow_instances(id),
    variable_name   VARCHAR(255) NOT NULL,
    variable_type   VARCHAR(50),
    value           JSONB,
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (instance_id, variable_name)
);
```

### Redis Cache (Active Workflows)

```csharp
// Cache for active workflow state (fast reads)
public class WorkflowStateCache
{
    private readonly IRedisCache _cache;
    
    // Cache key: workflow:instance:{id}:state
    // TTL: 1 hour (refreshed on each step execution)
    
    public async Task<WorkflowInstanceState?> GetStateAsync(Guid instanceId)
    {
        return await _cache.GetAsync<WorkflowInstanceState>(
            $"workflow:instance:{instanceId}:state");
    }
    
    public async Task SetStateAsync(Guid instanceId, WorkflowInstanceState state)
    {
        await _cache.SetAsync(
            $"workflow:instance:{instanceId}:state",
            state,
            TimeSpan.FromHours(1));
    }
}
```

### Execution Flow

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│  Workflow    │     │  PostgreSQL  │     │    Redis     │
│  Executor    │────►│  (Persistent)│────►│  (Cache)     │
└──────────────┘     └──────────────┘     └──────────────┘
       │                    │                    │
       │ 1. Load state      │                    │
       │◄───────────────────│                    │
       │                    │                    │
       │ 2. Execute step    │                    │
       │───────────────────►│                    │
       │ 3. Save state      │                    │
       │                    │                    │
       │ 4. Update cache    │                    │
       │────────────────────────────────────────►│
       │                    │                    │
       │ 5. Next step (from cache)              │
       │◄────────────────────────────────────────│
```

### Recovery after Restart

```csharp
public class WorkflowRecoveryService
{
    public async Task RecoverIncompleteWorkflowsAsync(CancellationToken ct)
    {
        // Find workflows that were running when server crashed
        var incomplete = await _dbContext.WorkflowInstances
            .Where(w => w.Status == "running")
            .ToListAsync(ct);
        
        foreach (var instance in incomplete)
        {
            // Check if workflow is still valid
            if (await IsWorkflowValidAsync(instance.WorkflowId))
            {
                // Re-queue for execution
                await _eventBus.PublishAsync(new WorkflowResumedEvent
                {
                    InstanceId = instance.Id
                }, ct);
            }
            else
            {
                // Mark as failed (workflow definition changed)
                instance.Status = "failed";
                instance.Error = "Workflow definition changed during execution";
                await _dbContext.SaveChangesAsync(ct);
            }
        }
    }
}
```

## Pro y Contras

### PostgreSQL + Redis Cache — Pros
- Durabilidad garantizada (PostgreSQL)
- Reads rápidos para workflows activos (Redis)
- Recovery automático después de restart
- Audit trail completo
- Backup automático (PostgreSQL)

### PostgreSQL + Redis Cache — Contras
- Complejidad de dos stores
- Consistency eventual entre PostgreSQL y Redis
- Más lento que Redis puro para reads

### Mitigación

| Limitación | Mitigación |
|-----------|-----------|
| Consistency eventual | PostgreSQL como source of truth; Redis como caché |
| Más lento | Redis cache para workflows activos; PostgreSQL para historical |
| Complejidad | Abstracción clara; testing completo |

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Redis failure = pérdida de cache | Media | Bajo | Recovery desde PostgreSQL |
| PostgreSQL failure = no workflows | Baja | Crítico | HA PostgreSQL (primary-replica) |
| Inconsistencia PostgreSQL-Redis | Media | Bajo | TTL corto; refresh on write |

## Impacto

| Área | Impacto |
|------|---------|
| Durabilidad | Crítico — worklows no se pierden |
| Performance | Redis cache mantiene reads rápidos |
| Recovery | Automático después de restart |
| Complejidad | +15% (dos stores) |

## Costos

| Concepto | Costo Estimado |
|----------|---------------|
| Database schema | 8 horas |
| State cache implementation | 16 horas |
| Recovery service | 12 horas |
| Testing | 12 horas |
| **Total** | **48 horas** |

## Compatibilidad

- **Backward compatible:** Sí — la interfaz del workflow engine no cambia
- **State store:** Se especifica claramente qué va a cada store
- **Recovery:** Nuevo feature, sin breaking changes

## Plan de Migración

No hay migración — se especifica desde el inicio.

### Phase 1
1. Crear database schema para workflow state
2. Implementar state cache
3. Implementar recovery service
4. Testing

### Phase 2
1. Agregar monitoring de workflow state
2. Agregar métricas de recovery
3. Optimizar queries

## Recomendación

**Implementar Opción B: PostgreSQL para estado persistente; Redis para caché de workflows activos.**

Esta combinación ofrece durabilidad (PostgreSQL) y performance (Redis). La inversión es moderada (48 horas) pero previene pérdida de workflows, que es un riesgo crítico.

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR pendiente:** ADR-019 — Workflow State Persistence Strategy
