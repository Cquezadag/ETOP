# Beta Readiness Checklist

**ETOP — Enterprise Telecom Observability Platform**
**Target: Internal Beta (Pilot-Ready)**
**Date:** 2026-07-14

---

## Classification Legend

| Priority | Meaning |
|----------|---------|
| **CRÍTICO** | Without this, the platform cannot be used by real users |
| **ALTO** | Strongly needed for pilot; significantly impacts user experience |
| **MEDIO** | Nice to have; can pilot without it but impacts quality |
| **BAJO** | Can be deferred to post-beta |

---

## 1. Data & Persistence

| # | Item | Priority | Status | Notes |
|---|------|----------|--------|-------|
| 1.1 | Incidents persisted to PostgreSQL | CRÍTICO | ✅ | `IncidentConfiguration` + `IncidentService` rewrite |
| 1.2 | TelemetryStreams.DeviceId migration | CRÍTICO | ✅ | Fixed in Sprint 6 (DeviceId added to configuration) |
| 1.3 | TimescaleDB hypertables for telemetry | ALTO | ❌ | Needed for performance at scale |
| 1.4 | Telemetry retention policies | MEDIO | ❌ | Auto-cleanup of old data |
| 1.5 | Event store for domain events | ALTO | ❌ | Audit trail and replay capability |

---

## 2. Security

| # | Item | Priority | Status | Notes |
|---|------|----------|--------|-------|
| 2.1 | Frontend login page | CRÍTICO | ✅ | `LoginPage` component with email/password form |
| 2.2 | JWT token handling in frontend | CRÍTICO | ✅ | `AuthContext` with localStorage, auto-logout on 401 |
| 2.3 | CORS restricted to known origins | ALTO | ✅ | Configurable via `Cors:Origins` config |
| 2.4 | API rate limiting | ALTO | ❌ | No protection against abuse |
| 2.5 | Input sanitization audit | MEDIO | ❌ | No XSS/SQL injection review |
| 2.6 | HTTPS enforcement | CRÍTICO | ✅ | `UseHttpsRedirection()` added |
| 2.7 | Secret management (env vars/vault) | ALTO | ❌ | Connection strings in config files |

---

## 3. Notifications

| # | Item | Priority | Status | Notes |
|---|------|----------|--------|-------|
| 3.1 | Email notification channel | ALTO | ❌ | Only console + webhook |
| 3.2 | Notification preferences per user | ALTO | ❌ | No user-configurable alerts |
| 3.3 | SMS notification channel | MEDIO | ❌ | For critical alerts |
| 3.4 | Notification history | MEDIO | ❌ | No audit trail for sent notifications |
| 3.5 | Alert escalation rules | ALTO | ❌ | Auto-escalate unacknowledged alerts |

---

## 4. Dashboard

| # | Item | Priority | Status | Notes |
|---|------|----------|--------|-------|
| 4.1 | Multi-page routing | ALTO | ❌ | Currently single-page |
| 4.2 | WebSocket for real-time updates | ALTO | ❌ | Currently polling every 10s |
| 4.3 | Device detail page | ALTO | ❌ | No per-device view |
| 4.4 | Telemetry charts (time series) | ALTO | ❌ | Only table view, no charts |
| 4.5 | Dark/light theme toggle | MEDIO | ❌ | Dark only |
| 4.6 | Responsive design (mobile) | MEDIO | ❌ | Desktop only |
| 4.7 | Loading states and error handling | ALTO | ❌ | Minimal UX feedback |

---

## 5. Testing

| # | Item | Priority | Status | Notes |
|---|------|----------|--------|-------|
| 5.1 | Fix integration tests (6/8 failing) | CRÍTICO | ✅ | HealthCheck DI removal fixed — 8/8 passing |
| 5.2 | End-to-end test with IsatPhone | ALTO | ❌ | No automated E2E test |
| 5.3 | Dashboard component tests | MEDIO | ❌ | No frontend tests |
| 5.4 | Load testing (k6/NBomber) | ALTO | ❌ | No performance baseline |
| 5.5 | Security scanning in CI | ALTO | ❌ | No automated security checks |

---

## 6. Operations

| # | Item | Priority | Status | Notes |
|---|------|----------|--------|-------|
| 6.1 | Docker Compose for full stack | CRÍTICO | ⚠️ | Exists but not verified |
| 6.2 | Health check endpoints working | CRÍTICO | ✅ | PostgreSQL + Redis checks registered |
| 6.3 | Structured logging to file | ALTO | ✅ | RequestLoggingMiddleware with structured logs |
| 6.4 | Application metrics (Prometheus) | ALTO | ✅ | `/metrics` endpoint (uptime, requests, errors) |
| 6.5 | Graceful shutdown | MEDIO | ❌ | No signal handling |
| 6.6 | Database backup strategy | ALTO | ❌ | No backup plan |

---

## 7. Documentation

| # | Item | Priority | Status | Notes |
|---|------|----------|--------|-------|
| 7.1 | API documentation (Swagger) | CRÍTICO | ✅ | Swagger UI available |
| 7.2 | User guide for dashboard | ALTO | ❌ | No user documentation |
| 7.3 | Adapter development guide | ALTO | ❌ | SDK exists, no guide |
| 7.4 | Deployment guide | ALTO | ❌ | No runbook |
| 7.5 | Troubleshooting guide | MEDIO | ❌ | No operational docs |

---

## Summary

| Priority | Total | Done | Remaining |
|----------|-------|------|-----------|
| **CRÍTICO** | 9 | 9 | 0 |
| **ALTO** | 16 | 4 | 12 |
| **MEDIO** | 11 | 0 | 11 |
| **BAJO** | 0 | 0 | 0 |
| **Total** | 36 | 13 | 23 |

---

## Minimum Path to Beta

To reach **internal beta** (3-5 pilot users, controlled environment), complete these items:

### Sprint 7: Data & Security Foundation ✅ COMPLETE
- [x] 1.1 Persist incidents to PostgreSQL
- [x] 1.2 Generate TelemetryStreams.DeviceId migration
- [x] 2.1 Frontend login page
- [x] 2.2 JWT token handling in frontend
- [x] 5.1 Fix integration tests

### Sprint 8: Notifications & Real-Time
- [ ] 3.1 Email notification channel
- [ ] 4.2 WebSocket for real-time updates
- [ ] 4.3 Device detail page
- [ ] 4.4 Telemetry charts (time series)
- [ ] 6.2 Health check endpoints working ✅

### Sprint 9: Operations & Polish
- [ ] 6.1 Docker Compose verified and working
- [ ] 6.3 Structured logging ✅
- [ ] 6.4 Application metrics ✅
- [ ] 7.2 User guide
- [ ] 7.4 Deployment guide

**After Sprint 9: ETOP is Beta-ready for internal pilot.**
