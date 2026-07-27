# Go / No-Go Decision — Internal Pilot

**ETOP — Enterprise Telecom Observability Platform**
**Version:** 0.7.0
**Date:** 2026-07-14
**Decision Authority:** Product Owner

---

## Decision

# GO WITH OBSERVATIONS

---

## Justification

### Why GO

ETOP has demonstrated the core value proposition across 7 sprints:

1. **Architecture is validated** — Clean Architecture, DDD, CQRS, Event-Driven patterns working correctly
2. **End-to-end pipeline works** — Device → Telemetry → Rule → Incident → Dashboard
3. **First real adapter validated** — IsatPhone adapter connects, sends commands, receives telemetry
4. **Security foundation exists** — JWT auth, RBAC, HTTPS, CSP headers
5. **All tests passing** — 160 unit + 8 integration + architecture tests
6. **Dashboard functional** — Real-time device status, signal quality, incidents
7. **Incidents persist** — PostgreSQL-backed, survive restarts

The platform can support an internal pilot with 3-5 users connecting real IsatDock hardware.

### Why WITH OBSERVATIONS

Two items must be fixed before pilot launch (estimated 2-4 hours):

| # | Item | Risk | Effort |
|---|------|------|--------|
| 1 | Set `Jwt__Key` environment variable | App crashes without it | 5 min |
| 2 | Add `[Authorize]` to Telemetry/Dashboard controllers | Unauthenticated access | 30 min |

### Why NOT NO GO

The gaps identified are **operational**, not **architectural**:
- No missing features for pilot scope
- No broken core functionality
- No security vulnerabilities that can't be mitigated with configuration
- No data integrity issues

These are configuration and minor code changes, not architectural rework.

---

## Pre-Pilot Checklist

Before launching the pilot, complete these items:

| # | Item | Owner | Status |
|---|------|-------|--------|
| 1 | Set `Jwt__Key` env var (min 32 chars) | DevOps | ⬜ |
| 2 | Add `[Authorize]` to TelemetryController | Developer | ⬜ |
| 3 | Add `[Authorize]` to DashboardController | Developer | ⬜ |
| 4 | Set `Cors__Origins` to dashboard URL | DevOps | ⬜ |
| 5 | Verify PostgreSQL health check passes | DevOps | ⬜ |
| 6 | Verify Redis health check passes | DevOps | ⬜ |
| 7 | Register pilot users | Admin | ⬜ |
| 8 | Connect IsatDock hardware | Pilot Team | ⬜ |
| 9 | Verify telemetry flows end-to-end | Pilot Team | ⬜ |
| 10 | Run for 24 hours stability test | Pilot Team | ⬜ |

---

## Pilot Scope

### IN

| Capability | Description |
|-----------|-------------|
| IsatPhone signal monitoring | Connect IsatDock 2, view RSSI in dashboard |
| Telemetry ingestion | AT+CSQ → Telemetry Stream → Dashboard |
| Rule-based alerting | Low RSSI triggers incident |
| Incident tracking | View active incidents in dashboard |
| User authentication | Login/logout with JWT |

### OUT (Future Sprints)

| Capability | Rationale |
|-----------|-----------|
| Email notifications | Console alerts sufficient for pilot |
| WebSocket real-time | Polling acceptable for internal use |
| Multi-tenant dashboard | Single organization pilot |
| Additional adapters | Validate core before expanding |
| AI/ML features | No data volume yet |

---

## Success Criteria

| Criterion | Target | Measurement |
|-----------|--------|-------------|
| API uptime | > 99% | `/metrics` endpoint |
| Telemetry latency | < 5 sec | Device → Dashboard |
| Incident detection | < 30 sec | Rule trigger → Incident creation |
| Zero data loss | 100% | All ingested telemetry persisted |
| User satisfaction | > 3/5 | Pilot feedback survey |

---

## Risk Assessment

| Risk | Likelihood | Impact | Mitigation | Acceptable |
|------|-----------|--------|------------|------------|
| JWT key not set | Certain | Critical | Set before launch | ❌ Must fix |
| Unauthenticated endpoints | Certain | High | Add [Authorize] | ❌ Must fix |
| Serial port permissions | Medium | High | Run with appropriate user | ✅ Acceptable |
| PostgreSQL downtime | Low | High | Docker health checks | ✅ Acceptable |
| Redis downtime | Low | Low | Cache warms automatically | ✅ Acceptable |
| Hardware incompatibility | Low | Medium | Test with known firmware | ✅ Acceptable |

---

## Timeline

| Phase | Duration | Activities |
|-------|----------|------------|
| Pre-pilot | 1 day | Fix blockers, configure environment |
| Pilot Week 1 | 5 days | Connect hardware, daily health checks |
| Pilot Week 2 | 5 days | Extended stability testing |
| Pilot Review | 1 day | Collect feedback, Go/No-Go for Beta |

---

## Recommendation

**Fix the two blockers (JWT key + authorization), then launch the pilot.**

The platform is ready. The architecture is sound. The pipeline works. The first adapter is validated. It's time to put it in front of real users and let their feedback guide the next phase.
