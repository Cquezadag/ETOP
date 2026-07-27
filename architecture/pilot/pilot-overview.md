# Internal Pilot — ETOP v0.7.1

**Start Date:** 2026-07-14
**Duration:** 2 weeks
**Environment:** Internal (DevOps team)
**Hardware:** Beam IsatDock 2 + IsatPhone 2

---

## Pilot Objectives

1. Validate end-to-end telemetry pipeline with real hardware
2. Verify IsatPhone adapter stability over extended operation
3. Confirm incident detection and dashboard display function correctly
4. Identify operational gaps that only appear with real usage
5. Gather user feedback on dashboard usability and alert relevance

---

## Pilot Scope

### IN

| Capability | Validation Method |
|-----------|-------------------|
| IsatPhone signal monitoring | Connect IsatDock 2, view RSSI in dashboard |
| Telemetry ingestion | AT+CSQ → Telemetry Stream → Dashboard |
| Rule-based alerting | Low RSSI triggers incident |
| Incident tracking | View active incidents in dashboard |
| User authentication | Login/logout with JWT |
| Dashboard stability | 24-hour continuous operation |

### OUT

| Capability | Rationale |
|-----------|-----------|
| Email notifications | Console alerts sufficient for pilot |
| WebSocket real-time | Polling acceptable for internal use |
| Multi-tenant dashboard | Single organization pilot |
| Additional adapters | Validate core before expanding |
| AI/ML features | No data volume yet |

---

## Pilot Team

| Role | Responsibility |
|------|---------------|
| Pilot Lead | Overall coordination, Go/No-Go decision |
| DevOps | Environment setup, monitoring, incident response |
| Developer | Bug fixes, technical support |
| Operator | Daily dashboard usage, feedback collection |

---

## Pilot Schedule

| Week | Focus | Activities |
|------|-------|------------|
| Week 1 | Stability | Connect hardware, daily health checks, initial feedback |
| Week 2 | Extended operation | 24-hour runs, edge cases, final feedback |
| Post-Pilot | Review | Pilot report, lessons learned, Beta readiness |

---

## Success Criteria

| Criterion | Target | Measurement |
|-----------|--------|-------------|
| API uptime | > 99% | `/metrics` endpoint |
| Telemetry latency | < 5 sec | Device → Dashboard |
| Incident detection | < 30 sec | Rule trigger → Incident |
| Zero data loss | 100% | All ingested telemetry persisted |
| Zero crashes | 0 | No unhandled exceptions |
| User satisfaction | > 3/5 | Pilot feedback survey |

---

## Configuration Required

```bash
# Minimum environment variables
export Jwt__Key=YourSuperSecretKeyAtLeast32CharactersLong!
export Cors__Origins=http://localhost:3000
```

---

## Documentation

| Document | Purpose |
|----------|---------|
| `pilot-feedback.md` | User feedback collection |
| `known-issues.md` | Known issues during pilot |
| `enhancement-requests.md` | Feature requests from pilot |
| `production-incidents.md` | Incident log |
| `lessons-learned.md` | Post-pilot analysis |
