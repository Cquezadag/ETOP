# ADR-011: Multi-Tenant Isolation Level Migration Strategy

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-004 |

## Context

ETOP supports three tenant isolation levels:

| Level | Description | Isolation |
|-------|-------------|-----------|
| Level 1: Shared | All tenants share DB, Redis, app instances | Row-level (RLS) |
| Level 2: Schema-Bound | Separate schemas in shared database | Schema-level |
| Level 3: Dedicated | Dedicated DB, Redis, app instances | Instance-level |

Customers may need to upgrade isolation levels for compliance (GDPR, SOC2), performance, or security requirements. Without a migration path, tenants are permanently locked into their initial level.

## Decision

### Migration Capability by Phase

| Phase | Capability | Downtime | Automation |
|-------|-----------|----------|-----------|
| Phase 1 | None (all tenants Level 1) | N/A | N/A |
| Phase 2 | Manual migration with scripts | 1-4 hours | Scripts only |
| Phase 3 | Semi-automated migration | < 1 hour | Operator-triggered |
| Phase 4 | Zero-downtime migration | < 1 minute | Fully automated |

### Level 1 → Level 2 Migration (Phase 2)

1. Backup tenant data
2. Create dedicated schema: `CREATE SCHEMA tenant_{id}`
3. Migrate tables: `ALTER TABLE ... SET SCHEMA tenant_{id}`
4. Update tenant context to use dedicated schema
5. Verify data integrity
6. Cleanup shared schema data

### Level 2 → Level 3 Migration (Phase 3)

1. Backup tenant data
2. Provision dedicated PostgreSQL instance
3. Export schema and data (`pg_dump`)
4. Import to dedicated instance (`pg_restore`)
5. Migrate Redis data
6. Migrate MinIO data
7. Update connection strings (Kubernetes ConfigMap)
8. Update DNS if custom domain
9. Verify data integrity
10. Cleanup shared instance

### Event

```csharp
public record TenantIsolationLevelChangedEvent
{
    public Guid TenantId { get; init; }
    public IsolationLevel FromLevel { get; init; }
    public IsolationLevel ToLevel { get; init; }
    public Guid MigrationId { get; init; }
    public Instant StartedAt { get; init; }
    public Instant? CompletedAt { get; init; }
    public MigrationStatus Status { get; init; }
}
```

## Alternatives Considered

### Option A: No Migration (Original)
- **Description:** Tenants locked into initial level
- **Pros:** No implementation required
- **Cons:** Loss of enterprise customers; no compliance upgrade path
- **Decision:** Rejected

### Option B: Manual Migration ✅
- **Description:** Scripts + operator intervention
- **Pros:** Simple; controlled; low risk
- **Cons:** Requires downtime; manual process
- **Decision:** Accepted for Phase 2

### Option C: Automated Migration with Dual-Write
- **Description:** Write to both old and new location during migration
- **Pros:** Near-zero downtime
- **Cons:** Complex; consistency challenges
- **Decision:** Accepted for Phase 4

### Option D: Logical Replication Migration
- **Description:** PostgreSQL logical replication for live migration
- **Pros:** Zero downtime; data consistency
- **Cons:** Complex setup; requires PostgreSQL 10+
- **Decision:** Accepted for Phase 4 (alternative to dual-write)

## Consequences

### Positive
- Enterprise customers can upgrade isolation levels
- Compliance requirements (GDPR, SOC2) can be met
- Revenue opportunity from isolation level pricing tiers
- Migration scripts are reusable and testable

### Negative
- Migration requires downtime in Phase 2-3
- Complex data migration for Level 2 → Level 3
- Testing migration with production data required

### Neutral
- Migration events are audited
- Rollback procedures defined for each migration type
- DR plan includes migration failure scenarios

## Compliance

- Migration scripts tested with production-like data
- Data integrity verified post-migration
- Migration events logged for audit
- Rollback procedure tested before each migration
- Operator training required for manual migrations
