# Architecture Review Board — RFC Decisions

| Field | Value |
|-------|-------|
| Document | ARB RFC Decisions |
| Date | 2026-07-13 |
| Status | DECISIONS ISSUED |
| Total RFCs Reviewed | 15 |

---

## Decision Key

| Decision | Meaning |
|----------|---------|
| **Accepted** | RFC approved as-is. Proceed to implementation. |
| **Accepted with Modifications** | RFC approved with specific changes. Changes must be incorporated before implementation. |
| **Rejected** | RFC rejected. Rationale provided. May be revisited with new evidence. |
| **Deferred** | RFC concept valid but timing wrong. Revisit in specified phase. |

---

## RFC-001: Phase 1 Scope Reduction to MVP

**Decision: ACCEPTED**

### Justification

The ARB unanimously agrees that the current Phase 1 scope is unsustainable for a 3-5 person team. The analysis shows:

- 16+ deliverables × 2-3 sprints each = 32-48 sprint-equivalents
- Available capacity: 12 sprints (6 months) × 3-5 engineers = 36-60 sprint-equivalents
- After infrastructure setup, testing, and documentation: ~20-30 sprint-equivalents of feature work available
- The current scope requires ~40+ sprint-equivalents of feature work

The math does not work. Without scope reduction, Phase 1 will either:
1. Be delivered late with significant technical debt
2. Be delivered on time with compromised quality
3. Not be delivered at all

The MVP scope (IAM + Organizations + Devices + Telemetry + REST API + Dashboard + CI/CD) provides sufficient value to demonstrate the platform's capabilities while remaining achievable.

### Modifications Required

None. The RFC is well-structured.

### Impact on Architecture

- **No architectural changes required.** The modular monolith design accommodates phased module delivery.
- Modules not delivered in Phase 1 (Alarms, Commands, IsatPhone Adapter) have clean interfaces defined in the handbook that can be implemented in Phase 2.
- The dependency matrix remains valid; omitted modules simply have no implementation.

### Follow-up Actions

1. Update Chapter 26 (Technical Roadmap) with revised Phase 1 scope
2. Create detailed sprint plan for MVP deliverables
3. Communicate revised timeline to stakeholders

---

## RFC-002: Plugin Sandbox Redesign

**Decision: ACCEPTED WITH MODIFICATIONS**

### Justification

The security concern is valid and non-negotiable. AssemblyLoadContext provides zero process-level isolation. A malicious plugin can:
- Access entire process memory via reflection
- Resolve any registered service via IServiceProvider
- Consume unlimited CPU/memory
- Make arbitrary network calls

However, implementing full process-level isolation in Phase 1 is premature. The plugin framework itself is a Phase 3 deliverable.

### Modifications

1. **Defer full process-level sandbox to Phase 3** (when plugins are actually implemented)
2. **In Phase 1:** Define the IPC contract (protobuf) and the `IPluginPermission` interface, but do not implement the sandbox
3. **In Phase 3:** Implement process-level isolation as the default sandbox
4. **Remove `IServiceProvider Services` from `IPluginContext`** — plugins should access platform services through explicit, permission-checked interfaces only
5. **Add resource quotas to the plugin manifest specification** (CPU, memory, network) even if not enforced in Phase 1

### Updated Plugin Context Interface

```csharp
public interface IPluginContext
{
    PluginConfiguration Configuration { get; }
    IEventBus EventBus { get; }
    ILoggerFactory LoggerFactory { get; }
    IHttpClientFactory HttpClientFactory { get; }
    IFileStorage FileStorage { get; }
    ICache Cache { get; }
    ITemplateEngine Templates { get; }
    // REMOVED: IServiceProvider Services { get; }
    // ADDED: Explicit service access with permission checks
    IDeviceService Devices { get; }
    IAlarmService Alarms { get; }
    ITelemetryService Telemetry { get; }
}
```

### Impact on Architecture

- **Plugin framework specification updated** to remove IServiceProvider exposure
- **Phase 3 implementation** requires process-level isolation (gRPC IPC)
- **IPC contract** must be defined in Phase 1 (protobuf schemas)
- **No impact on other modules** — plugins are a Phase 3 concern

### Follow-up Actions

1. Update Chapter 9 (Plugin Framework) with revised interface
2. Define IPC contract in Phase 1
3. Create ADR-010: Plugin Sandbox Isolation Strategy

---

## RFC-003: Disaster Recovery Plan

**Decision: ACCEPTED**

### Justification

Operating without a DR plan for a platform targeting 99.99% availability is unacceptable. The cost (64 hours) is trivial compared to the risk. This must be completed before any production deployment.

### Modifications Required

1. **Phase 1 RTO:** Change from < 4 hours to < 2 hours. For a SaaS platform, 4 hours is excessive for initial customers.
2. **Phase 1 RPO:** Change from < 1 hour to < 30 minutes. With WAL archiving, PostgreSQL supports near-zero RPO.
3. **Add:** Quarterly DR drill requirement to Quality Gates (Chapter 25)
4. **Add:** DR plan as a Phase 1 deliverable (not deferred)

### Updated DR Targets

| Metric | Phase 1 | Phase 3 | Phase 5 |
|--------|---------|---------|---------|
| RTO | < 2 hours | < 1 hour | < 15 minutes |
| RPO | < 30 minutes | < 15 minutes | < 5 minutes |
| DR drill | Quarterly | Monthly | Monthly |
| Failover | Manual | Semi-auto | Automatic |

### Impact on Architecture

- **Backup strategy** is already defined; this adds procedures and runbooks
- **Health checks** already exist; this adds DR-specific health checks
- **DNS management** must be documented for failover
- **Runbooks** are operational documents, not architectural changes

### Follow-up Actions

1. Create DR runbooks (database recovery, application recovery, DNS failover)
2. Add DR plan to Phase 1 deliverables
3. Schedule first DR drill for 30 days after production launch

---

## RFC-004: Tenant Isolation Level Migration

**Decision: ACCEPTED WITH MODIFICATIONS**

### Justification

Multi-tenant migration capability is essential for the SaaS business model. Customers will outgrow Level 1 (Shared) isolation. Without a migration path, the platform loses enterprise customers.

However, the full migration implementation is complex and should be deferred to Phase 2, after the core platform is stable.

### Modifications

1. **Phase 1:** Define the migration API contract and database migration scripts. Do not implement automated migration.
2. **Phase 2:** Implement semi-automated migration with operator intervention
3. **Phase 3:** Implement fully automated migration with zero-downtime (dual-write pattern)
4. **Add:** `TenantIsolationLevelChanged` event to the event catalog
5. **Add:** Migration testing to the QA pipeline

### Migration Capability by Phase

| Phase | Capability | Downtime |
|-------|-----------|----------|
| Phase 1 | None (all tenants Level 1) | N/A |
| Phase 2 | Manual migration with scripts | 1-4 hours |
| Phase 3 | Semi-automated migration | < 1 hour |
| Phase 4 | Zero-downtime migration | < 1 minute |

### Impact on Architecture

- **No architectural changes** — the three isolation levels are already designed
- **New event:** `TenantIsolationLevelChanged` added to event catalog
- **New API:** `POST /api/v1/admin/tenants/{id}/migrate` (Phase 2)
- **Database:** Migration scripts maintained separately

### Follow-up Actions

1. Add `TenantIsolationLevelChanged` event to Chapter 10
2. Define migration API contract
3. Create database migration scripts
4. Schedule migration implementation for Phase 2

---

## RFC-005: Event Catalog Consolidation

**Decision: ACCEPTED**

### Justification

84 events before writing code is excessive. The analysis correctly identifies that ~36 events are CRUD genéricos without real consumers. Consolidating to ~48 events reduces maintenance by 43% without losing functionality.

The key insight is correct: events like `OrganizationUpdated`, `DeviceUpdated`, and `AlarmRuleCreated` are operational noise, not domain events. Domain events should represent significant state changes, not database mutations.

### Modifications Required

1. **Keep `DeviceUpdated`** — it IS consumed by DigitalTwin and has semantic value (configuration changes)
2. **Keep `WorkflowActivated`/`WorkflowDeactivated`** — these represent intentional state transitions, not CRUD
3. **Add `TenantIsolationLevelChanged`** from RFC-004

### Revised Event Count

After adjustments: **~42 events** (down from 84, 50% reduction)

### Impact on Architecture

- **Event catalog** is simplified significantly
- **Event bus load** reduced by ~50%
- **Consumer implementation** simplified
- **Testing** simplified
- **No breaking changes** — events are added, not removed from the contract

### Follow-up Actions

1. Update Chapter 10 (Event Bus) with consolidated catalog
2. Update Chapter 5 (Bounded Contexts) with revised events
3. Update Chapter 4 (Domain Model) with revised events
4. Verify consistency across all chapters

---

## RFC-006: API Protocol Reduction for Phase 1

**Decision: ACCEPTED**

### Justification

This RFC is correct in its analysis. 7 protocols × ~3 sprints each = 21 sprints just for APIs, which exceeds the entire Phase 1 capacity. REST + MQTT covers 90% of Phase 1 use cases.

REST handles all application-level communication (web, mobile, integrations). MQTT handles all device communication (the core use case of the platform). Everything else is additive.

### Modifications Required

1. **Document polling intervals** for REST: dashboard (5s), device list (30s), telemetry (5s)
2. **Define WebSocket contract** in Phase 1 for Phase 2 implementation (SignalR hub definition)
3. **Keep MQTT** as non-negotiable — it IS the device communication protocol

### Protocol Roadmap (Confirmed)

| Phase | Protocols | Justification |
|-------|-----------|---------------|
| Phase 1 | REST + MQTT | Core functionality |
| Phase 2 | + WebSocket | Real-time dashboards |
| Phase 3 | + Webhooks | Outbound integrations |
| Phase 4 | + GraphQL | Mobile optimization |
| Phase 5 | + gRPC + SSE | Service-to-service |

### Impact on Architecture

- **API chapter** (Chapter 11) must be restructured to reflect phased protocol delivery
- **GraphQL, gRPC, SSE sections** move to "Future Phases" appendix
- **WebSocket contract** defined but not implemented until Phase 2
- **No architectural changes** — the abstraction supports all protocols

### Follow-up Actions

1. Update Chapter 11 with phased protocol delivery
2. Define WebSocket SignalR hub contract in Phase 1
3. Move GraphQL/gRPC/SSE to future phases section

---

## RFC-007: Elasticsearch Deferral to Phase 2

**Decision: ACCEPTED**

### Justification

Elasticsearch is a significant operational burden (3-node cluster, 6 vCPU, 12GB RAM) for functionality that PostgreSQL FTS handles adequately in Phase 1. The deferral is low-risk because:

1. PostgreSQL `tsvector` + `pg_trgm` supports full-text search
2. The search abstraction (`ISearchService`) allows transparent migration
3. Phase 1 search needs are simple (device name, serial number, alarm message)
4. Elasticsearch becomes necessary in Phase 2 when log analytics and complex aggregations are needed

### Modifications Required

1. **Define `ISearchService` interface** in Phase 1 (abstraction layer)
2. **Implement PostgreSQL FTS** as the Phase 1 implementation
3. **Create Elasticsearch migration plan** in Phase 2 (data migration, index mapping)
4. **Add `pg_trgm` extension** to PostgreSQL setup

### Search Implementation by Phase

| Phase | Implementation | Use Cases |
|-------|---------------|-----------|
| Phase 1 | PostgreSQL FTS | Device/alarm search |
| Phase 2 | + Elasticsearch | Log analytics, complex aggregation |
| Phase 3 | Elasticsearch primary | Full-text search, audit search |

### Impact on Architecture

- **No architectural changes** — the search abstraction supports both implementations
- **Database setup** adds `pg_trgm` extension
- **Search interface** defined in Phase 1, implemented with PostgreSQL
- **Elasticsearch** added as a Phase 2 infrastructure component

### Follow-up Actions

1. Add `ISearchService` interface to Chapter 13
2. Document PostgreSQL FTS setup
3. Create Elasticsearch migration plan for Phase 2
4. Remove Elasticsearch from Phase 1 infrastructure requirements

---

## RFC-008: TimescaleDB Deferral to Phase 2

**Decision: REJECTED**

### Justification

The RFC itself acknowledges that TimescaleDB is justified for Phase 1. The volume analysis shows:

- 1,000 devices × 5-second intervals × 10 metrics = 173M points/day
- Raw storage: ~17 GB/day, ~510 GB/month
- Without TimescaleDB compression: 510 GB/month
- With TimescaleDB compression (10:1): ~51 GB/month

TimescaleDB is a PostgreSQL extension (not a separate database), is free (Community edition), and provides:
- Automatic partitioning (hypertables)
- Automatic compression (10:1 ratio)
- Continuous aggregates (rollups)
- Automatic retention policies

The alternative (manual partitioning in PostgreSQL) is more complex and error-prone than using TimescaleDB.

### Rationale for Rejection

1. **Cost:** TimescaleDB Community is free; no additional infrastructure cost
2. **Complexity:** Minimal — it's a PostgreSQL extension, not a separate service
3. **Volume justification:** 173M points/day requires partitioning from day one
4. **Alternative complexity:** Manual partitioning is harder to maintain
5. **Migration risk:** Migrating to TimescaleDB later is harder than starting with it

### Impact on Architecture

- **No changes** — TimescaleDB remains in the Phase 1 technology stack
- **Chapter 13** (Persistence) remains as written
- **Chapter 3** (High-Level Architecture) remains as written

### Follow-up Actions

- None. The original decision stands.

---

## RFC-009: Kubernetes Deferral to Phase 2

**Decision: ACCEPTED WITH MODIFICATIONS**

### Justification

Kubernetes is premature for Phase 1. A 3-5 person team building a modular monolith does not need the operational complexity of Kubernetes. Docker Compose is sufficient for:
- Development environments
- Staging environments
- Initial production deployment (< 100 tenants)

Kubernetes becomes valuable in Phase 2 when:
- Auto-scaling is needed
- Zero-downtime deployments are required
- Multi-replica deployments are needed
- Service mesh is required

### Modifications

1. **Add clear migration criteria** — define when to migrate from Docker Compose to Kubernetes
2. **Docker Compose must support** health checks, restart policies, and resource limits
3. **Helm charts** should be drafted in Phase 1 (even if not used) for Phase 2 migration
4. **Docker images** must be built for all components from day one

### Migration Criteria to Kubernetes

| Criterion | Threshold | Action |
|-----------|-----------|--------|
| Tenants | > 100 | Evaluate K8s migration |
| Concurrent users | > 500 | Evaluate K8s migration |
| Deployment frequency | > 1/day | Evaluate K8s migration |
| Availability requirement | > 99.9% | Require K8s |
| Team size | > 8 engineers | Require K8s |

### Docker Compose Requirements for Phase 1

```yaml
# Must support:
services:
  api:
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health/live"]
      interval: 30s
      timeout: 10s
      retries: 3
    restart: always
    deploy:
      resources:
        limits:
          cpus: '1.0'
          memory: 512M
```

### Impact on Architecture

- **Deployment architecture** (Chapter 3) updated to show Docker Compose for Phase 1
- **Helm charts** are a Phase 1 artifact (drafted, not deployed)
- **Docker images** are built from Phase 1
- **Kubernetes migration** is a Phase 2 activity

### Follow-up Actions

1. Update Chapter 3 with Docker Compose deployment diagram
2. Create Docker Compose files for development, staging, production
3. Draft Helm charts in Phase 1 (for Phase 2 use)
4. Document migration criteria

---

## RFC-010: AI Provider Reduction for Phase 1

**Decision: ACCEPTED**

### Justification

9 AI providers from Phase 1 is excessive. The analysis correctly identifies that:
- Each provider requires implementation, testing, and maintenance
- OpenAI covers the primary use case (cloud AI)
- Ollama covers development, testing, and data-sensitive scenarios
- Other providers can be added incrementally

OpenAI + Ollama provides:
- **Cloud AI:** GPT-4o for production analytics
- **Local AI:** Llama 3 for development and sensitive data
- **Fallback:** Ollama as fallback when OpenAI is rate-limited

### Modifications Required

1. **Define provider interface clearly** — `IAiProvider` must support all 9 providers without changes
2. **Add Gemini as Phase 2 addition** — it's the second most important provider (Google ecosystem)
3. **Add cost tracking from Phase 1** — even with 2 providers, cost tracking is essential

### Provider Roadmap

| Phase | Providers | Justification |
|-------|-----------|---------------|
| Phase 1 | OpenAI + Ollama | Cloud + Local |
| Phase 2 | + Gemini | Google ecosystem |
| Phase 3 | + Claude | Premium alternative |
| Phase 4 | + Azure OpenAI | Enterprise |
| Phase 5 | + Bedrock, Vertex AI, DeepSeek, Mistral | Complete |

### Impact on Architecture

- **AI module** (Chapter 15) updated to show phased provider delivery
- **IAiProvider interface** remains unchanged (supports all providers)
- **Configuration** simplified for Phase 1
- **No architectural changes** — the abstraction layer is provider-agnostic

### Follow-up Actions

1. Update Chapter 15 with phased provider delivery
2. Implement `OpenAiProvider` and `OllamaProvider`
3. Define cost tracking from Phase 1
4. Add Gemini implementation to Phase 2 backlog

---

## RFC-011: Redis Cache Invalidation Strategy

**Decision: ACCEPTED**

### Justification

The current 60-second TTL for device cache means users see stale data for up to a minute after changes. For a real-time observability platform, this is unacceptable. Event-driven invalidation is the correct pattern.

The implementation is straightforward:
1. Subscribe to existing domain events (DeviceStatusChanged, DeviceUpdated, etc.)
2. Invalidate corresponding cache keys
3. Use thundering herd prevention (single-flight pattern)

### Modifications Required

1. **Define invalidation events explicitly** — list which events trigger which cache invalidations
2. **Add cache warming** — after invalidation, pre-warm the cache with fresh data
3. **Add monitoring** — cache hit ratio, invalidation count, stale data incidents

### Invalidation Matrix

| Event | Cache Keys Invalidated |
|-------|----------------------|
| `DeviceStatusChanged` | `device:{id}`, `device:{id}:state` |
| `DeviceUpdated` | `device:{id}`, `device:{id}:config`, `devices:{tenantId}:*` |
| `DeviceLocationUpdated` | `device:{id}:location` |
| `DeviceHealthUpdated` | `device:{id}:health` |
| `AlarmRaised` | `device:{id}:alarms`, `alarms:{tenantId}:active` |
| `AlarmResolved` | `device:{id}:alarms`, `alarms:{tenantId}:active` |

### Impact on Architecture

- **Cache strategy** is now explicitly defined
- **Event handlers** added for cache invalidation
- **No architectural changes** — this is an implementation detail

### Follow-up Actions

1. Implement cache invalidation handlers
2. Add thundering herd prevention
3. Add cache monitoring
4. Document invalidation matrix

---

## RFC-012: Event Store Partitioning Strategy

**Decision: ACCEPTED**

### Justification

Without partitioning, the event_store table will be unmanageable within weeks. At 10,000 events/second:
- 864M rows/day
- ~432 GB/day raw
- Queries across billions of rows are unusable

pg_partman provides automatic monthly partitioning with minimal configuration. This is a "do it right the first time" decision — retrofitting partitioning later is significantly harder.

### Modifications Required

1. **Use TimescaleDB for partitioning** instead of pg_partman — TimescaleDB is already in the stack and provides better time-series optimization
2. **Add compression** — compress partitions older than 7 days
3. **Add retention** — drop raw events older than 24 months (keep aggregates)
4. **Add archive** — archive to MinIO before dropping

### Partitioning Strategy

```sql
-- TimescaleDB hypertable (automatic partitioning)
SELECT create_hypertable('event_store', 'created_at',
    chunk_time_interval => INTERVAL '1 day');

-- Compression (7 days)
ALTER TABLE event_store SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'tenant_id',
    timescaledb.compress_orderby = 'created_at DESC'
);
SELECT add_compression_policy('event_store', INTERVAL '7 days');

-- Retention (24 months)
SELECT add_retention_policy('event_store', INTERVAL '24 months');
```

### Impact on Architecture

- **Event store** is partitioned from day one
- **Queries** are optimized for time-range and tenant
- **Storage** is managed automatically
- **No architectural changes** — this is a database configuration

### Follow-up Actions

1. Configure TimescaleDB hypertable for event_store
2. Set up compression policy
3. Set up retention policy
4. Test with production-like volume

---

## RFC-013: AI Cost Hard Limits

**Decision: ACCEPTED**

### Justification

Without hard limits, a single misconfigured prompt or malicious user could generate thousands of dollars in AI API costs. The defaults are conservative ($10/day) and configurable per tenant. This is a non-negotiable security and financial control.

### Modifications Required

1. **Change default daily limit** from $10 to $5 (more conservative for Phase 1)
2. **Add hard limit on tokens per request** — 100,000 tokens max (prevent runaway prompts)
3. **Add fail-closed behavior** — if Redis is unavailable, deny AI requests (don't allow unlimited access)
4. **Add cost dashboard** — administrators must see real-time cost tracking

### Default Limits (Updated)

| Limit | Default | Max Configurable |
|-------|---------|-----------------|
| Daily cost | $5 | $1,000 |
| Monthly cost | $100 | $10,000 |
| Requests/hour | 500 | 10,000 |
| Tokens/request | 100,000 | 100,000 (hard) |
| Daily tokens | 200,000 | 5,000,000 |

### Impact on Architecture

- **AI module** adds cost limiter middleware
- **Redis** tracks cost counters
- **API** returns 429 when limits exceeded
- **Dashboard** shows real-time cost tracking
- **No architectural changes** — this is a cross-cutting concern

### Follow-up Actions

1. Implement cost limiter
2. Implement cost tracking
3. Implement cost dashboard
4. Configure default limits

---

## RFC-014: Workflow State Persistence Strategy

**Decision: ACCEPTED**

### Justification

Workflows that run for hours or days cannot rely on Redis (volatile). If the server restarts, workflow state is lost. PostgreSQL provides durability; Redis provides fast reads for active workflows.

The dual-store approach is correct:
- **PostgreSQL:** Source of truth for all workflow state
- **Redis:** Cache for active workflow state (performance optimization)

### Modifications Required

1. **Define recovery procedure explicitly** — what happens when a workflow is interrupted
2. **Add workflow timeout** — max execution time (24 hours default)
3. **Add workflow heartbeat** — detect stuck workflows

### Recovery Scenarios

| Scenario | Recovery |
|----------|----------|
| Server restart | Resume from last saved state in PostgreSQL |
| Step failure | Retry per retry policy; mark as failed after max retries |
| Workflow timeout | Mark as failed; notify operator |
| Stuck workflow (> 30min no progress) | Auto-cancel; notify operator |

### Impact on Architecture

- **Workflow engine** persists state to PostgreSQL
- **Redis** caches active workflow state
- **Recovery service** runs on startup to resume interrupted workflows
- **No architectural changes** — this is an implementation detail

### Follow-up Actions

1. Create database schema for workflow state
2. Implement state persistence
3. Implement recovery service
4. Implement workflow timeout

---

## RFC-015: Multi-Protocol API Complexity Reduction

**Decision: ACCEPTED (MERGED with RFC-006)**

### Justification

This RFC is substantially similar to RFC-006 (API Protocol Reduction for Phase 1). Both recommend REST + MQTT for Phase 1. The ARB merges these RFCs into a single decision.

RFC-015 provides additional detail on the complexity analysis (22 sprints for 7 protocols) which supports the decision in RFC-006.

### Decision

Merged with RFC-006. See RFC-006 for the full decision.

### Impact on Architecture

Same as RFC-006.

### Follow-up Actions

Same as RFC-006.

---

# Summary of Decisions

| RFC | Title | Decision | Impact |
|-----|-------|----------|--------|
| RFC-001 | Phase 1 Scope Reduction | **Accepted** | Phase 1 scope reduced to MVP |
| RFC-002 | Plugin Sandbox Redesign | **Accepted with Modifications** | Remove IServiceProvider; defer sandbox to Phase 3 |
| RFC-003 | Disaster Recovery Plan | **Accepted** | DR plan required before production |
| RFC-004 | Tenant Isolation Migration | **Accepted with Modifications** | Migration scripts in Phase 1; automation in Phase 3 |
| RFC-005 | Event Catalog Consolidation | **Accepted** | Events reduced from 84 to ~42 |
| RFC-006 | API Protocol Reduction | **Accepted** | REST + MQTT for Phase 1 |
| RFC-007 | Elasticsearch Deferral | **Accepted** | PostgreSQL FTS for Phase 1 |
| RFC-008 | TimescaleDB Deferral | **Rejected** | TimescaleDB remains in Phase 1 |
| RFC-009 | Kubernetes Deferral | **Accepted with Modifications** | Docker Compose for Phase 1; Helm charts drafted |
| RFC-010 | AI Provider Reduction | **Accepted** | OpenAI + Ollama for Phase 1 |
| RFC-011 | Cache Invalidation Strategy | **Accepted** | Event-driven invalidation |
| RFC-012 | Event Store Partitioning | **Accepted** | TimescaleDB hypertable from day one |
| RFC-013 | AI Cost Hard Limits | **Accepted** | Hard limits with $5/day default |
| RFC-014 | Workflow State Persistence | **Accepted** | PostgreSQL + Redis cache |
| RFC-015 | API Complexity Reduction | **Accepted (Merged)** | Merged with RFC-006 |

## Decision Statistics

| Decision | Count |
|----------|-------|
| Accepted | 10 |
| Accepted with Modifications | 4 |
| Rejected | 1 |
| Deferred | 0 |
| Merged | 1 |

## Architecture Impact Summary

### Chapter Updates Required

| Chapter | Changes Required |
|---------|-----------------|
| Ch. 3 High-Level Architecture | Docker Compose deployment diagram |
| Ch. 4 Domain Model | Revised event catalog |
| Ch. 5 Bounded Contexts | Revised events, add TenantIsolationLevelChanged |
| Ch. 9 Plugin Framework | Remove IServiceProvider; update interface |
| Ch. 10 Event Bus | Consolidated event catalog (~42 events) |
| Ch. 11 API Strategy | Phased protocol delivery |
| Ch. 13 Persistence | ISearchService abstraction; pg_trgm setup |
| Ch. 15 AI Framework | Phased provider delivery; cost hard limits |
| Ch. 26 Technical Roadmap | Revised Phase 1 scope |

### New ADRs Required

| ADR | Title |
|-----|-------|
| ADR-010 | Plugin Sandbox Isolation Strategy |
| ADR-011 | Multi-Tenant Isolation Level Migration Strategy |
| ADR-012 | Event Catalog Design Principles |
| ADR-013 | API Protocol Strategy by Phase |
| ADR-014 | Container Orchestration Strategy by Phase |
| ADR-015 | AI Provider Strategy by Phase |
| ADR-016 | Cache Invalidation Strategy |
| ADR-017 | Event Store Partitioning Strategy |
| ADR-018 | AI Cost Control Strategy |
| ADR-019 | Workflow State Persistence Strategy |

## Next Steps

1. **Update Architecture Handbook** with all accepted RFC changes
2. **Create ADRs** for all accepted RFCs
3. **Schedule ARB review** of updated handbook
4. **Authorize Phase 1 development** upon handbook approval

---

*Decisions issued by the Architecture Review Board*
*Date: 2026-07-13*
*Status: FINAL*
