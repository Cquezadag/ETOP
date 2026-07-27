# Roadmap Recommendation — Sprint 7–9

**ETOP — Enterprise Telecom Observability Platform**
**Date:** 2026-07-14
**Basis:** Product Validation Report v1.0, MVP Readiness Assessment, Beta Readiness Checklist

---

## Strategic Principle

> Make the thin slice excellent before making it wide.

ETOP has proven the architecture works. The next three sprints should focus on making the existing pipeline **reliable, secure, and usable** — not on adding new capabilities.

---

## Sprint 7: Data Persistence & Security

**Goal:** Make the platform safe for real users.

**Business Value:** Without persistent incidents and frontend auth, no user can trust or safely use the platform.

**Risk Reduced:** Data loss on restart, unauthorized access.

| Story | Priority | Effort | Description |
|-------|----------|--------|-------------|
| US-7.1 | CRÍTICO | 3 days | Persist incidents to PostgreSQL |
| US-7.2 | CRÍTICO | 1 day | Generate TelemetryStreams.DeviceId migration |
| US-7.3 | CRÍTICO | 3 days | Frontend login page with JWT |
| US-7.4 | CRÍTICO | 2 days | JWT token handling (storage, refresh, guards) |
| US-7.5 | ALTO | 2 days | Fix integration tests (HealthCheck DI) |
| US-7.6 | ALTO | 1 day | HTTPS enforcement (TLS termination) |

**Capacity:** ~12 days (1 sprint with 1 developer)

**Definition of Done:**
- Incidents survive API restart
- Dashboard requires login
- All 160+ tests passing
- No CRÍTICO items remaining

---

## Sprint 8: Real-Time & Notifications

**Goal:** Make the platform feel alive and actionable.

**Business Value:** Users receive alerts when problems occur, not when they refresh the page.

**Risk Reduced:** Missed alerts, stale dashboard data.

| Story | Priority | Effort | Description |
|-------|----------|--------|-------------|
| US-8.1 | ALTO | 3 days | Email notification channel |
| US-8.2 | ALTO | 3 days | WebSocket (SignalR) for real-time dashboard |
| US-8.3 | ALTO | 2 days | Device detail page |
| US-8.4 | ALTO | 2 days | Telemetry time-series charts (Recharts) |
| US-8.5 | ALTO | 1 day | Notification preferences per user |
| US-8.6 | ALTO | 1 day | Alert escalation rules |

**Capacity:** ~12 days

**Definition of Done:**
- Dashboard updates in real-time without refresh
- Email alerts sent when rules trigger
- Users can view per-device telemetry history
- All ALTO items resolved

---

## Sprint 9: Operations & Beta Preparation

**Goal:** Make the platform deployable and maintainable.

**Business Value:** Operations team can deploy, monitor, and troubleshoot the platform.

**Risk Reduced:** Deployment failures, invisible errors, performance issues.

| Story | Priority | Effort | Description |
|-------|----------|--------|-------------|
| US-9.1 | ALTO | 2 days | Docker Compose verified (PostgreSQL + Redis + API + Dashboard) |
| US-9.2 | ALTO | 2 days | Structured logging (Serilog → file or Loki) |
| US-9.3 | ALTO | 2 days | Application metrics (Prometheus endpoint) |
| US-9.4 | ALTO | 2 days | Load testing baseline (k6 or NBomber) |
| US-9.5 | ALTO | 1 day | User guide for dashboard |
| US-9.6 | ALTO | 1 day | Deployment guide / runbook |

**Capacity:** ~10 days

**Definition of Done:**
- `docker-compose up` starts full stack
- Logs are structured and queryable
- Metrics endpoint available
- Performance baseline documented
- User can deploy and use the platform from documentation alone

---

## Post-Beta Roadmap (Sprint 10+)

After Sprint 9, ETOP is Beta-ready. The following sprints should be prioritized based on **user feedback from the pilot**, not assumptions.

### Recommended Next Priorities (Based on Value)

| Priority | Feature | Rationale |
|----------|---------|-----------|
| 1 | TCP/REST connection implementations | Enable more device types |
| 2 | Command templates and approval workflow | Operational safety |
| 3 | WebSocket for adapter connections | Real-time device communication |
| 4 | Telemetry retention and archiving | Data management at scale |
| 5 | Multi-tenant dashboard scoping | Onboard multiple organizations |

### NOT Recommended Yet

| Feature | Why Not |
|---------|---------|
| AI/ML | No data volume yet to train models |
| Workflow automation | Incident management not mature enough |
| Plugin marketplace | Only 2 adapters exist |
| Maps/geospatial | No GPS-enabled devices in pilot |
| Digital twin | Basic telemetry first |

---

## Sprint Velocity Assumption

Based on 6 sprints of history:

| Metric | Value |
|--------|-------|
| Average sprint velocity | ~12 story days |
| Stories per sprint | 5-7 |
| Architecture compliance | Maintained |
| Test count growth | +8-10 per sprint |

---

## Risk Summary

| Risk | Likelihood | Impact | Mitigation |
|------|-----------|--------|------------|
| Incident persistence breaks existing tests | Medium | High | Run tests after each migration step |
| Frontend auth adds complexity | Medium | Medium | Use simple JWT, no MFA yet |
| WebSocket introduces race conditions | Low | Medium | Use SignalR with automatic reconnection |
| Integration test fix reveals deeper issues | Medium | High | Fix incrementally, don't rewrite |
| Docker Compose environment differences | Low | Low | Test on clean machine |

---

## Final Recommendation

**Execute Sprints 7-9 as planned. After Sprint 9, conduct a Pilot Readiness Review with the Product Owner before onboarding any pilot users.**

The goal is not to build everything — it's to build the right things in the right order. A reliable, secure, real-time pipeline with one adapter is more valuable than an unreliable platform with ten adapters.
