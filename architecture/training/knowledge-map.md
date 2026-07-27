# Knowledge Map

**ETOP — Enterprise Telecom Observability Platform**

---

## Purpose

This map relates all existing documentation and explains when to consult each one.

---

## Documentation Categories

```
architecture/
├── handbook/           # What we built and why
├── catalogs/           # What exists in the system
├── decisions/          # Why we made specific choices
├── governance/         # How we make decisions
├── pilot/              # Pilot operations
├── releases/           # Release documentation
└── training/           # Learning materials
```

---

## Quick Reference

| I need to... | Consult |
|--------------|---------|
| Understand the product | `training/engineering-handbook.md` Section 1 |
| Understand the architecture | `training/engineering-handbook.md` Sections 2-8 |
| Set up my environment | `training/developer-onboarding-guide.md` |
| Make a contribution | `training/contribution-guide.md` |
| Understand a design decision | `decisions/ADR-*.md` |
| Find an event | `catalogs/event-catalog-devices.md` |
| Evaluate a change | `governance/change-evaluation-framework.md` |
| Make a governance decision | `governance/product-governance-handbook.md` |
| Understand release process | `governance/release-governance-guide.md` |
| Troubleshoot an issue | `pilot/guides/troubleshooting-guide.md` |
| Operate the platform | `pilot/guides/operator-quick-start.md` |
| Track an incident | `pilot/production-incidents.md` |
| Record a decision | `governance/product-decision-log.md` |
| Plan training | `training/team-training-plan.md` |

---

## Complete Document Map

### Architecture Handbook

| Document | Location | When to Consult |
|----------|----------|-----------------|
| Engineering Handbook | `training/engineering-handbook.md` | Onboarding, architecture questions |
| Architecture Overview | `handbook/00-overview.md` | Understanding system design |
| Domain Model | `handbook/01-domain-model.md` | Understanding entities and relationships |
| Clean Architecture | `handbook/02-clean-architecture.md` | Understanding layer boundaries |
| DDD Patterns | `handbook/03-ddd-patterns.md` | Understanding bounded contexts |
| CQRS | `handbook/04-cQRS.md` | Understanding command/query separation |
| Event-Driven | `handbook/05-event-driven.md` | Understanding event flow |
| Telemetry Pipeline | `handbook/14-observability.md` | Understanding telemetry processing |

### Catalogs

| Document | Location | When to Consult |
|----------|----------|-----------------|
| Event Catalog | `catalogs/event-catalog-devices.md` | Understanding domain events |
| API Catalog | `catalogs/api-catalog.md` | Understanding API endpoints |

### Architecture Decision Records

| Document | Location | When to Consult |
|----------|----------|-----------------|
| ADR Index | `decisions/README.md` | Finding specific ADRs |
| All ADRs | `decisions/ADR-*.md` | Understanding why choices were made |

### Governance

| Document | Location | When to Consult |
|----------|----------|-----------------|
| Governance Handbook | `governance/product-governance-handbook.md` | Understanding governance rules |
| Change Evaluation | `governance/change-evaluation-framework.md` | Evaluating any change |
| Decision Matrix | `governance/decision-matrix.md` | Determining approve/reject |
| Change Classification | `governance/change-classification.md` | Classifying changes |
| Decision Log | `governance/product-decision-log.md` | Reviewing past decisions |
| Release Governance | `governance/release-governance-guide.md` | Understanding release process |

### Pilot

| Document | Location | When to Consult |
|----------|----------|-----------------|
| Pilot Overview | `pilot/pilot-overview.md` | Understanding pilot scope |
| Operator Quick Start | `pilot/guides/operator-quick-start.md` | Operating the platform |
| Troubleshooting | `pilot/guides/troubleshooting-guide.md` | Resolving issues |
| Daily Checklist | `pilot/checklists/daily-checklist.md` | Daily operations |
| Weekly Review | `pilot/checklists/weekly-review-checklist.md` | Weekly assessment |
| Known Issues | `pilot/known-issues.md` | Checking existing issues |
| Product Insights | `pilot/product-insights.md` | Recording observations |
| Evaluation Framework | `pilot/evaluation-framework.md` | Evaluating pilot observations |
| Metrics Framework | `pilot/metrics-framework.md` | Understanding what to measure |

### Releases

| Document | Location | When to Consult |
|----------|----------|-----------------|
| Changelog | `CHANGELOG.md` | Understanding version history |
| Product Validation | `releases/product-validation-report-v1.md` | Understanding MVP status |
| Beta Readiness | `releases/beta-readiness-checklist.md` | Understanding Beta status |
| Security Validation | `releases/security-validation-report-v0.7.1.md` | Understanding security posture |
| Deployment Guide | `releases/deployment-guide.md` | Deploying the platform |
| Operations Runbook | `releases/operations-runbook.md` | Operating in production |

### Training

| Document | Location | When to Consult |
|----------|----------|-----------------|
| Engineering Handbook | `training/engineering-handbook.md` | Comprehensive reference |
| Developer Onboarding | `training/developer-onboarding-guide.md` | Setting up environment |
| Contribution Guide | `training/contribution-guide.md` | Making contributions |
| Team Training Plan | `training/team-training-plan.md` | Training new members |
| Knowledge Map | `training/knowledge-map.md` | This document |

---

## Consultation Flow

### I'm New to the Project

```
README.md → CHANGELOG.md → engineering-handbook.md → developer-onboarding-guide.md
```

### I Need to Make a Change

```
1. evaluation-framework.md — Is this change justified?
2. decision-matrix.md — Should this be approved?
3. change-classification.md — What type of change?
4. contribution-guide.md — How to implement?
5. product-decision-log.md — Record the decision
```

### I Need to Understand a Design Decision

```
1. engineering-handbook.md — General understanding
2. decisions/ADR-*.md — Specific decision record
3. handbook/*.md — Detailed architecture section
```

### I Need to Troubleshoot

```
1. pilot/guides/troubleshooting-guide.md — Common issues
2. pilot/known-issues.md — Existing known issues
3. pilot/production-incidents.md — Past incidents
```

### I Need to Operate

```
1. pilot/guides/operator-quick-start.md — Quick start
2. pilot/checklists/daily-checklist.md — Daily tasks
3. releases/operations-runbook.md — Operations
4. releases/deployment-guide.md — Deployment
```

---

## Document Relationships

```
                    ┌─────────────────────┐
                    │ Engineering Handbook │
                    └─────────────────────┘
                             │
        ┌────────────────────┼────────────────────┐
        │                    │                    │
        ▼                    ▼                    ▼
┌───────────────┐  ┌─────────────────┐  ┌───────────────┐
│  Onboarding   │  │  Contribution   │  │   Training    │
│    Guide      │  │     Guide       │  │     Plan      │
└───────────────┘  └─────────────────┘  └───────────────┘
                             │
                             ▼
                    ┌─────────────────────┐
                    │  Governance Frame   │
                    └─────────────────────┘
                             │
        ┌────────────────────┼────────────────────┐
        │                    │                    │
        ▼                    ▼                    ▼
┌───────────────┐  ┌─────────────────┐  ┌───────────────┐
│   Change      │  │    Decision     │  │    Release    │
│  Evaluation   │  │     Matrix      │  │   Governance  │
└───────────────┘  └─────────────────┘  └───────────────┘
```

---

## Maintenance

### Who Updates What

| Document | Owner | When to Update |
|----------|-------|----------------|
| Engineering Handbook | Architecture Owner | Architecture changes |
| Onboarding Guide | Team Lead | Process changes |
| Contribution Guide | Team Lead | Process changes |
| Governance Framework | Product Owner | Governance changes |
| Pilot Docs | Pilot Lead | Pilot updates |
| Release Docs | DevOps Lead | Release updates |

### Update Frequency

| Category | Frequency |
|----------|-----------|
| Architecture Handbook | On architecture changes |
| Governance Framework | Monthly review |
| Pilot Docs | During pilot |
| Training Materials | Quarterly |

---

**Last Updated:** 2026-07-14
**Maintained by:** ETOP Team
