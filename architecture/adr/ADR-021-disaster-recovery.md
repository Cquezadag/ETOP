# ADR-021: Disaster Recovery Plan

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-003 |

## Context

Operating without a DR plan for a platform targeting 99.99% availability is unacceptable. Data loss or extended downtime could result in loss of customer trust, SLA violations, and regulatory non-compliance. The cost of implementing DR (64 hours) is trivial compared to the risk.

## Decision

### DR Targets by Phase

| Metric | Phase 1 | Phase 3 | Phase 5 |
|--------|---------|---------|---------|
| RTO | < 2 hours | < 1 hour | < 15 minutes |
| RPO | < 30 minutes | < 15 minutes | < 5 minutes |
| DR drill | Quarterly | Monthly | Monthly |
| Failover | Manual | Semi-auto | Automatic |

### Backup Strategy

| Component | Method | Frequency | Retention |
|-----------|--------|-----------|-----------|
| PostgreSQL | WAL archiving + pg_dump | Continuous (WAL) / Daily (dump) | 30 days |
| TimescaleDB | Same as PostgreSQL | Same | Same |
| Redis | RDB snapshots | Every 15 minutes | 7 days |
| MinIO/S3 | Versioning + cross-region | Continuous | 90 days |
| Configuration | Git + encrypted secrets | On change | Indefinite |

### Recovery Procedures

#### Database Recovery

```bash
# 1. Stop application
docker-compose stop api worker

# 2. Restore PostgreSQL from backup
pg_restore -d etop_backup -c -F d /backups/etop_latest.dump

# 3. Apply WAL replay (for point-in-time recovery)
pg_wal_replay /backups/wal/ 2026-07-13T10:00:00Z

# 4. Verify data integrity
psql -d etop -c "SELECT COUNT(*) FROM devices;"

# 5. Restart application
docker-compose up -d
```

#### Application Recovery

```bash
# 1. Pull latest image
docker-compose pull api worker

# 2. Start with health checks
docker-compose up -d --wait

# 3. Verify health
curl http://localhost:8080/health/live

# 4. Run workflow recovery
curl -X POST http://localhost:8080/api/v1/admin/recover-workflows
```

#### DNS Failover

```bash
# 1. Update DNS to point to DR region
# (Manual step — depends on DNS provider)

# 2. Verify DNS propagation
dig etop.example.com

# 3. Verify application health in DR region
curl https://dr.etop.example.com/health/live
```

### DR Drill Schedule

| Drill | Frequency | Scope | Duration |
|-------|-----------|-------|----------|
| Tabletop exercise | Quarterly | Full team; scenario walkthrough | 2 hours |
| Backup restoration | Quarterly | Database + configuration | 4 hours |
| Full failover | Semi-annually | Complete DR activation | 8 hours |

### DR Runbooks

| Runbook | Purpose | Owner |
|---------|---------|-------|
| DB-RECOVERY-001 | PostgreSQL restoration | SRE Lead |
| DB-RECOVERY-002 | TimescaleDB restoration | SRE Lead |
| CACHE-RECOVERY-001 | Redis restoration | SRE Lead |
| APP-RECOVERY-001 | Application restoration | Tech Lead |
| DNS-FAILOVER-001 | DNS failover procedure | SRE Lead |
| WORKFLOW-RECOVERY-001 | Workflow state recovery | Tech Lead |

### Health Checks for DR

```csharp
public class DrHealthCheck : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken ct = default)
    {
        var checks = new Dictionary<string, HealthCheckResult>();
        
        // Database connectivity
        checks["database"] = await CheckDatabaseAsync(ct);
        
        // TimescaleDB extension
        checks["timescaledb"] = await CheckTimescaleDBAsync(ct);
        
        // Redis connectivity
        checks["redis"] = await CheckRedisAsync(ct);
        
        // MinIO connectivity
        checks["storage"] = await CheckMinIOAsync(ct);
        
        // Workflow recovery status
        checks["workflows"] = await CheckWorkflowRecoveryAsync(ct);
        
        var status = checks.Values.All(h => h.Status == HealthStatus.Healthy)
            ? HealthStatus.Healthy
            : HealthStatus.Unhealthy;
        
        return new HealthCheckResult(status, 
            data: checks.ToDictionary(
                k => k.Key, 
                v => (object)v.Value.Description));
    }
}
```

## Alternatives Considered

### Option A: No DR Plan
- **Pros:** No implementation cost
- **Cons:** Unacceptable risk; SLA violations; data loss
- **Decision:** Rejected

### Option B: Basic Backup Only
- **Pros:** Low cost; simple
- **Cons:** No defined recovery procedures; RTO/RPO undefined
- **Decision:** Rejected

### Option C: Full DR Plan ✅
- **Pros:** Defined RTO/RPO; documented procedures; regular drills
- **Cons:** 64 hours implementation; ongoing maintenance
- **Decision:** Accepted

## Consequences

### Positive
- Defined RTO/RPO targets for all phases
- Documented recovery procedures
- Regular DR drills ensure readiness
- Health checks provide DR visibility
- Customer trust maintained through reliability

### Negative
- 64 hours implementation cost
- Ongoing maintenance of runbooks
- Quarterly DR drills require team coordination
- DR infrastructure adds cost

### Neutral
- DR plan is a Phase 1 deliverable (required before production)
- DR procedures documented in runbooks
- DR health checks integrated into monitoring

## Compliance

- DR plan must be completed before production deployment
- Backup verification must be automated
- DR drills must be scheduled and executed
- Runbooks must be maintained and versioned
- DR health checks must be part of monitoring
