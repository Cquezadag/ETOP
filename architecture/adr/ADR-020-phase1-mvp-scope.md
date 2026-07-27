# ADR-020: Phase 1 MVP Scope

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-001 |

## Context

The original Phase 1 scope included 16+ deliverables requiring ~40+ sprint-equivalents. With 3-5 engineers over 6 months (36-60 sprint-equivalents), and accounting for infrastructure, testing, and documentation, only 20-30 sprint-equivalents of feature work are available. The math does not work without scope reduction.

## Decision

### MVP Scope (Phase 1)

| Deliverable | Scope | Sprints |
|-------------|-------|---------|
| IAM | Authentication, authorization, tenant management | 3 |
| Organizations | Organization CRUD, user assignment | 1 |
| Devices | Device registration, status, management | 3 |
| Telemetry | Telemetry ingestion, storage, basic query | 3 |
| REST API | Core CRUD endpoints | 2 |
| Dashboard | Basic observability dashboard | 3 |
| CI/CD | Build, test, deploy pipeline | 2 |
| **Total** | | **17 sprints** |

### Deferred to Phase 2

| Deliverable | Reason |
|-------------|--------|
| Alarms | Dependent on telemetry pipeline stability |
| Commands | Dependent on device communication reliability |
| IsatPhone Adapter | First adapter; build after core is stable |
| Workflows | Complex; requires stable alarm/command foundation |
| Analytics | Dependent on sufficient telemetry data |
| Multi-protocol API | REST + MQTT sufficient for Phase 1 |

### Deferred to Phase 3

| Deliverable | Reason |
|-------------|--------|
| Plugin Framework | Security model requires maturity |
| Advanced AI | Provider expansion after core AI is proven |
| Advanced Analytics | Requires sufficient data volume |

## Alternatives Considered

### Option A: Full Scope (Original)
- **Pros:** Complete platform from day 1
- **Cons:** 40+ sprints required; unsustainable for team size
- **Decision:** Rejected

### Option B: MVP Scope ✅
- **Pros:** Achievable (17 sprints); sufficient value; manageable complexity
- **Cons:** Deferred features; phased delivery
- **Decision:** Accepted

### Option C: Minimal Viable Product
- **Pros:** Fastest delivery (10 sprints)
- **Cons:** Insufficient value; no real observability capability
- **Decision:** Rejected — too minimal

## Consequences

### Positive
- Achievable scope for 3-5 person team
- Sufficient value to demonstrate platform capabilities
- Clear phased delivery roadmap
- Reduced risk of late delivery or technical debt
- Core platform stable before adding complexity

### Negative
- Alarms, commands, and workflows deferred to Phase 2
- No IsatPhone adapter until Phase 2
- Limited analytics capabilities in Phase 1
- Stakeholder expectations must be managed

### Neutral
- Modular monolith design accommodates phased module delivery
- Clean interfaces defined for deferred modules
- Dependency matrix remains valid (omitted modules have no implementation)

## Compliance

- Phase 1 scope must not exceed 17 sprints
- Deferred features must have clean interface definitions
- Each MVP deliverable must be independently testable
- Sprint plan must be created before development starts
- Scope changes require ARB approval
