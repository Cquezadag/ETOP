# Product Decision Log

**ETOP — Product Governance v1.0**

---

## Purpose

Record every significant product decision with evidence, rationale, and outcome.

---

## Log Format

| Field | Description |
|-------|-------------|
| **ID** | Sequential identifier (PD-001, PD-002, ...) |
| **Date** | Decision date |
| **Evidence** | What evidence justified this decision |
| **Description** | What was decided |
| **Justification** | Why this decision was made |
| **Impact** | What this decision affects |
| **Responsible** | Who made the decision |
| **Decision** | APPROVE / APPROVE WITH OBSERVATIONS / REJECT |
| **Version Target** | Which version will include this |
| **Status** | Pending / Implemented / Superseded |

---

## Decision Log

### Pilot Phase (v0.7.x)

| ID | Date | Evidence | Description | Justification | Impact | Responsible | Decision | Version | Status |
|----|------|----------|-------------|---------------|--------|-------------|----------|---------|--------|
| PD-001 | 2026-07-14 | Architecture review v1.0 | Architecture Freeze v1.0 approved | Architecture score 4.2/5, all components sound | All future development | Architecture Owner | APPROVE | 1.0 | Active |
| PD-002 | 2026-07-14 | Pilot readiness review | Go/No-Go: GO with observations | All blockers resolved via v0.7.1 hotfix | Pilot launch | Product Owner | APPROVE | 0.7.1 | Active |
| PD-003 | 2026-07-14 | Security validation | JWT key validation added | Prevents startup with empty key | API security | Quality Gate Keeper | APPROVE | 0.7.1 | Active |
| PD-004 | 2026-07-14 | Security validation | [Authorize] added to all endpoints | Protects telemetry and dashboard data | API security | Quality Gate Keeper | APPROVE | 0.7.1 | Active |
| PD-005 | 2026-07-14 | Operational need | Pilot documentation created | Operators need guides and checklists | Pilot support | Product Owner | APPROVE | 0.7.1 | Active |
| PD-006 | 2026-07-14 | Governance need | Product Governance Framework v1.0 | Formal process for pilot decisions | All decisions | Product Owner | APPROVE | 1.0 | Active |

---

## Template for New Entries

```markdown
### PD-[Number]: [Title]

| Field | Value |
|-------|-------|
| **Date** | |
| **Evidence** | |
| **Description** | |
| **Justification** | |
| **Impact** | |
| **Responsible** | |
| **Decision** | |
| **Version Target** | |
| **Status** | |
```

---

## Decision Categories

| Category | Examples |
|----------|----------|
| **Architecture** | Component design, pattern selection, technology choice |
| **Product** | Feature inclusion, scope, priority |
| **Process** | Workflow, governance, quality standards |
| **Security** | Authentication, authorization, data protection |
| **Operations** | Deployment, monitoring, support |
| **Release** | Versioning, release strategy, quality gates |

---

## Review Process

| Event | Action |
|-------|--------|
| Weekly during pilot | Review new decisions |
| End of pilot | Full audit of decisions |
| Before Beta | Validate all decisions still valid |
| Before GA | Final review and lock |

---

## Superseded Decisions

*None yet.*

---

## Decision Summary

| Category | Total | Approved | With Observations | Rejected |
|----------|-------|----------|-------------------|----------|
| Architecture | | | | |
| Product | | | | |
| Process | | | | |
| Security | | | | |
| Operations | | | | |
| Release | | | | |
| **Total** | | | | |
