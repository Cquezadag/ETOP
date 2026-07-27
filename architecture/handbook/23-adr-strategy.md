# Chapter 23 — ADR Strategy

## 23.1 Purpose

Architecture Decision Records (ADRs) capture significant architectural decisions along with their context, consequences, and rationale. They are **immutable once accepted** — if a decision is reversed, a new ADR is created referencing the old one.

## 23.2 When to Write an ADR

| Trigger | Required? |
|---------|-----------|
| New technology adoption | Yes |
| Architecture pattern change | Yes |
| API contract design | Yes |
| Security model change | Yes |
| Database schema strategy | Yes |
| New bounded context | Yes |
| Significant refactoring | Yes |
| Dependency changes | Yes |
| Reversing a previous ADR | Yes |
| Minor code pattern preference | No |

## 23.3 ADR Template

```markdown
# ADR-{NUMBER}: {TITLE}

| Field | Value |
|-------|-------|
| Status | {Proposed | Accepted | Deprecated | Superseded by ADR-XXX} |
| Date | {YYYY-MM-DD} |
| Deciders | {List of people involved} |
| Technical Story | {Link to issue/ticket} |

## Context

{Describe the forces at play, including technological, political,
social, and local. Describe the problem and the context in which
it exists.}

## Decision

{Describe the decision that was made and its rationale.}

## Alternatives Considered

### Option A: {Name}
- **Description**: {Brief description}
- **Pros**: {List advantages}
- **Cons**: {List disadvantages}

### Option B: {Name}
- **Description**: {Brief description}
- **Pros**: {List advantages}
- **Cons**: {List disadvantages}

## Consequences

### Positive
- {Positive consequence 1}
- {Positive consequence 2}

### Negative
- {Negative consequence 1}
- {Negative consequence 2}

### Neutral
- {Neutral consequence 1}

## Compliance

{How will this decision be enforced? Code reviews? Architecture
tests? Automated checks?}

## Notes

{Additional context, references, or follow-up items.}
```

## 23.4 ADR Index

| ADR | Title | Status | Date |
|-----|-------|--------|------|
| ADR-001 | Initial Architecture Decisions | Accepted | 2026-07-13 |
| ADR-002 | Technology Stack Selection | Accepted | 2026-07-13 |
| ADR-003 | Modular Monolith over Microservices | Accepted | 2026-07-13 |
| ADR-004 | PostgreSQL as Primary Database | Proposed | — |
| ADR-005 | Event-Driven Communication | Proposed | — |
| ADR-006 | API-First Design | Proposed | — |
| ADR-007 | Multi-Tenant Isolation Strategy | Proposed | — |
| ADR-008 | AI Provider Abstraction | Proposed | — |
| ADR-009 | Disaster Recovery Plan | Accepted | 2026-07-13 |
| ADR-010 | Plugin Sandbox Isolation Strategy | Accepted | 2026-07-13 |
| ADR-011 | Tenant Isolation Level Migration | Accepted | 2026-07-13 |
| ADR-012 | Event Catalog Design Principles | Accepted | 2026-07-13 |
| ADR-013 | API Protocol Strategy by Phase | Accepted | 2026-07-13 |
| ADR-014 | Container Orchestration Strategy by Phase | Accepted | 2026-07-13 |
| ADR-015 | AI Provider Strategy by Phase | Accepted | 2026-07-13 |
| ADR-016 | Cache Invalidation Strategy | Accepted | 2026-07-13 |
| ADR-017 | Event Store Partitioning Strategy | Accepted | 2026-07-13 |
| ADR-018 | AI Cost Control Strategy | Accepted | 2026-07-13 |
| ADR-019 | Workflow State Persistence Strategy | Accepted | 2026-07-13 |
| ADR-020 | Phase 1 MVP Scope | Accepted | 2026-07-13 |
| ADR-021 | Disaster Recovery Plan | Accepted | 2026-07-13 |

## 23.5 ADR Lifecycle

```
┌──────────┐     ┌──────────┐     ┌──────────┐
│ PROPOSED │────►│ ACCEPTED │────►│ IMPLEMENTED │
└──────────┘     └──────────┘     └──────────┘
                      │
                      ├──► DEPRECATED (when no longer relevant)
                      │
                      └──► SUPERSEDED (by new ADR)
```

## 23.6 ADR Storage

ADRs are stored in the repository at:

```
architecture-handbook/adr/
├── ADR-001-initial-architecture-decisions.md
├── ADR-002-technology-stack-selection.md
├── ADR-003-modular-monolith-over-microservices.md
├── ADR-010-plugin-sandbox-isolation.md
├── ADR-011-tenant-isolation-migration.md
├── ADR-012-event-catalog-design.md
├── ADR-013-api-protocol-strategy.md
├── ADR-014-container-orchestration.md
├── ADR-015-ai-provider-strategy.md
├── ADR-016-cache-invalidation-strategy.md
├── ADR-017-event-store-partitioning.md
├── ADR-018-ai-cost-control.md
├── ADR-019-workflow-state-persistence.md
├── ADR-020-phase1-mvp-scope.md
└── ADR-021-disaster-recovery.md
```

### Naming Convention

```
ADR-{NUMBER}-{kebab-case-title}.md
```

### Numbering

- Sequential, starting from 001
- Never reuse numbers
- Gaps are acceptable (e.g., 001, 002, 005)

## 23.7 Review Process

1. **Author** creates ADR with status "Proposed"
2. **Review period** — minimum 3 business days
3. **Architecture Review Board** reviews and provides feedback
4. **Author** incorporates feedback
5. **ARB** approves and sets status to "Accepted"
6. ADR is **immutable** — corrections require new ADR

## 23.8 Architecture Review Board

| Role | Responsibility |
|------|---------------|
| Chief Architect | Final decision authority |
| Tech Lead (Backend) | Technical feasibility review |
| Tech Lead (Frontend) | UI/UX impact review |
| Security Architect | Security impact review |
| SRE Lead | Operational impact review |
| Product Owner | Business alignment review |

### Meeting Schedule

| Meeting | Frequency | Purpose |
|---------|-----------|---------|
| ADR Review | Weekly (Tuesday) | Review proposed ADRs |
| Architecture Review | Bi-weekly | Review architectural health |
| Tech Radar | Monthly | Evaluate technology trends |
| Retrospective | Quarterly | Review ADR effectiveness |
