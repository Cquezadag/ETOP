# ADR-001: Initial Architecture Decisions

| Field | Value |
|-------|-------|
| Status | Superseded (partially) by ADR-010, ADR-012, ADR-013, ADR-014, ADR-020 |
| Date | 2026-07-13 |
| Updated | 2026-07-13 |
| Deciders | Chief Architect, Architecture Review Board |
| Related RFCs | RFC-001, RFC-002, RFC-005, RFC-006, RFC-009 |

## Context

ETOP is a greenfield enterprise platform for telecom infrastructure management. The initial architecture must support multi-vendor device management, real-time telemetry, AI-powered diagnostics, workflow automation, plugin extensibility, multi-tenant SaaS, and enterprise security.

## Decision

### Original Decisions (from 2026-07-13)

1. **Modular Monolith** as the initial architecture style
2. **Clean Architecture / Hexagonal Architecture** for dependency direction
3. **Domain-Driven Design** for domain modeling
4. **Event-Driven Communication** between modules
5. **API-First Design** with REST, GraphQL, gRPC, WebSocket, MQTT, Webhooks, SSE
6. **Plugin and Adapter Frameworks** for extensibility

### Updated Decisions (post ARB Review)

| Original Decision | Updated Decision | Reason |
|-------------------|-----------------|--------|
| 7 API protocols from Phase 1 | REST + MQTT from Phase 1 | RFC-006: complexity reduction |
| 84 events from Phase 1 | ~42 events from Phase 1 | RFC-005: consolidation |
| Plugin sandbox via AssemblyLoadContext | Process-level isolation (Phase 3) | RFC-002: security |
| Kubernetes from Phase 1 | Docker Compose from Phase 1 | RFC-009: complexity reduction |
| 9 AI providers from Phase 1 | OpenAI + Ollama from Phase 1 | RFC-010: complexity reduction |

## Alternatives Considered

### Option A: Microservices from Day One
- **Pros:** Independent deployment, fault isolation
- **Cons:** Operational complexity, premature for current scale
- **Decision:** Rejected (see ADR-003)

### Option B: Traditional N-Tier Monolith
- **Pros:** Simplicity
- **Cons:** Tangled dependencies, poor testability
- **Decision:** Rejected — Modular Monolith is superior

### Option C: Serverless-First
- **Pros:** Auto-scaling
- **Cons:** Cold start latency, vendor lock-in
- **Decision:** Rejected — unsuitable for real-time telemetry

## Consequences

### Positive
- Fast development velocity in early phases
- Simple deployment and debugging
- Clear module boundaries enable future extraction
- Reduced complexity with phased protocol/provider delivery

### Negative
- Single process scaling limits (mitigated by future extraction)
- Module isolation must be enforced via architecture tests
- Phased delivery means some features unavailable in Phase 1

### Neutral
- Architecture tests required to prevent module coupling
- Event-driven patterns required for loose coupling
- Phased delivery requires clear communication to stakeholders

## Compliance

- Architecture tests (NetArchTest) enforce module boundaries
- Module registration pattern validates dependency injection
- Code reviews check adherence to Clean Architecture layers
- ADR required for any deviation from module isolation rules
- Updated decisions documented in ADR-010 through ADR-021

## Notes

This ADR is partially superseded by more specific ADRs. The core architecture decisions (Modular Monolith, Clean Architecture, DDD, Event-Driven) remain valid. The implementation decisions (protocols, providers, infrastructure) have been refined by subsequent ADRs.
