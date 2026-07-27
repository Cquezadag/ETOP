# ADR-019: Workflow State Persistence Strategy

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-014 |

## Context

Workflows can run for hours or days (e.g., bulk firmware updates, multi-step provisioning). If workflow state is stored only in Redis and the server restarts, all running workflows are lost. Operators would need to manually track which workflows were interrupted and restart them.

## Decision

### Dual-Store Persistence

- **PostgreSQL:** Source of truth for all workflow state (durable)
- **Redis:** Cache for active workflow state (performance optimization)

### Workflow State Schema

```sql
CREATE TABLE workflow_instances (
    id UUID PRIMARY KEY,
    workflow_type VARCHAR(100) NOT NULL,
    tenant_id UUID NOT NULL,
    status VARCHAR(20) NOT NULL, -- Running, Completed, Failed, Cancelled
    current_step VARCHAR(100) NOT NULL,
    input JSONB NOT NULL,
    output JSONB,
    state JSONB NOT NULL DEFAULT '{}',
    error_message TEXT,
    started_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    completed_at TIMESTAMPTZ,
    timeout_at TIMESTAMPTZ,
    heartbeat_at TIMESTAMPTZ
);

CREATE INDEX idx_workflow_tenant_status 
    ON workflow_instances (tenant_id, status);
CREATE INDEX idx_workflow_timeout 
    ON workflow_instances (timeout_at) 
    WHERE status = 'Running';
```

### Recovery Scenarios

| Scenario | Recovery Action | Recovery Time |
|----------|----------------|---------------|
| Server restart | Resume from PostgreSQL state | < 5 seconds |
| Step failure | Retry per retry policy | Immediate |
| Workflow timeout (> 24h) | Mark as failed; notify operator | Automatic |
| Stuck workflow (> 30min no heartbeat) | Auto-cancel; notify operator | Automatic |

### Recovery Flow

```
Application Start
    │
    ▼
WorkflowRecoveryService
    │
    ├──► Load all workflows with status = 'Running'
    │
    ├──► For each workflow:
    │       ├── Check timeout_at > NOW() → Mark as Failed
    │       ├── Check heartbeat_at < NOW() - 30min → Mark as Cancelled
    │       └── Otherwise → Resume from current_step
    │
    └──► Log recovery results
```

### Heartbeat Mechanism

```csharp
public class WorkflowHeartbeat
{
    private readonly Timer _heartbeatTimer;
    
    public void StartHeartbeat(Guid workflowId, TimeSpan interval)
    {
        _heartbeatTimer = new Timer(
            async _ => await UpdateHeartbeatAsync(workflowId),
            null,
            interval,
            interval);
    }
    
    private async Task UpdateHeartbeatAsync(Guid workflowId)
    {
        await _dbContext.WorkflowInstances
            .Where(w => w.Id == workflowId)
            .ExecuteUpdateAsync(s => s.SetProperty(
                w => w.HeartbeatAt, 
                DateTimeOffset.UtcNow));
    }
}
```

### State Persistence to Redis

Active workflow state is cached in Redis for fast reads:

```csharp
public class WorkflowStateCache
{
    private readonly IDistributedCache _cache;
    
    public async Task<WorkflowState> GetStateAsync(Guid workflowId)
    {
        var cached = await _cache.GetStringAsync($"workflow:{workflowId}");
        if (cached != null)
            return JsonSerializer.Deserialize<WorkflowState>(cached);
        
        // Fallback to PostgreSQL
        var dbState = await LoadFromDatabaseAsync(workflowId);
        await CacheStateAsync(workflowId, dbState);
        return dbState;
    }
    
    public async Task SaveStateAsync(Guid workflowId, WorkflowState state)
    {
        // Save to PostgreSQL (source of truth)
        await SaveToDatabaseAsync(workflowId, state);
        
        // Update Redis cache
        await CacheStateAsync(workflowId, state);
    }
}
```

## Alternatives Considered

### Option A: Redis Only
- **Pros:** Simple; fast reads/writes
- **Cons:** Volatile; workflow state lost on server restart
- **Decision:** Rejected

### Option B: PostgreSQL Only
- **Pros:** Durable; no additional infrastructure
- **Cons:** Slower reads for active workflows; no caching
- **Decision:** Rejected — performance matters for active workflows

### Option C: Dual-Store (PostgreSQL + Redis) ✅
- **Pros:** Durable + fast; best of both
- **Cons:** Slightly more complex; two stores to manage
- **Decision:** Accepted

## Consequences

### Positive
- Workflow state survives server restarts
- Active workflows have fast Redis reads
- Automatic recovery on application start
- Timeout and heartbeat mechanisms prevent stuck workflows
- Full audit trail in PostgreSQL

### Negative
- Two stores to manage (PostgreSQL + Redis)
- Slight complexity in state synchronization
- Redis cache must be invalidated on state changes

### Neutral
- Workflow monitoring via PostgreSQL queries
- Recovery logs provide operational visibility

## Compliance

- All workflows must persist state to PostgreSQL
- Active workflows must cache state in Redis
- Heartbeat interval must be configurable (default: 30 seconds)
- Workflow timeout must be configurable (default: 24 hours)
- Recovery service must run on application start
