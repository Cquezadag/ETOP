# Internal Pilot Readiness Report

**ETOP — Enterprise Telecom Observability Platform**
**Version:** 0.7.0
**Date:** 2026-07-14
**Status:** Pilot Readiness Assessment

---

## 1. Executive Summary

ETOP has been built over 7 sprints with a strong architecture and a functional end-to-end pipeline. This report evaluates whether the platform can support an internal pilot with 3-5 users connecting real IsatDock hardware.

**Verdict: GO WITH OBSERVATIONS**

The platform is technically functional but has deployment and security gaps that must be addressed before pilot launch. None are architectural — they are operational and configuration issues that can be resolved in 1-2 days of focused work.

---

## 2. Deployment Assessment

### 2.1 Installation from Scratch

| Step | Status | Notes |
|------|--------|-------|
| Prerequisites documented | ❌ | No README or deployment guide exists |
| Docker Compose for infrastructure | ✅ | PostgreSQL + Redis + RabbitMQ defined |
| Application Dockerfile | ❌ | **BLOCKER** — No Dockerfile for API or Worker |
| Database migrations | ✅ | Auto-migrate on startup (`context.Database.Migrate()`) |
| Seed data | ✅ | Roles, permissions, organization, device types seeded automatically |
| Frontend build | ✅ | `npm install && npm run build` produces static assets |

**Gap:** The API and Worker have no Dockerfile. For pilot, deployment must be bare-metal (`dotnet publish`) or a Dockerfile must be created.

### 2.2 Required Environment Variables

| Variable | Purpose | Default | Required |
|----------|---------|---------|----------|
| `Jwt__Key` | JWT signing key (min 32 chars) | **EMPTY** | **YES — BLOCKER** |
| `Jwt__Issuer` | Token issuer | `ETOP` | Recommended |
| `Jwt__Audience` | Token audience | `ETOP` | Recommended |
| `ConnectionStrings__DefaultConnection` | PostgreSQL | `Host=localhost;...` | Recommended |
| `ConnectionStrings__Redis` | Redis | `localhost:6379` | Recommended |
| `Cors__Origins` | Allowed frontend origins | `["http://localhost:3000"]` | Recommended |
| `ASPNETCORE_ENVIRONMENT` | Environment name | `Production` | Optional |

### 2.3 External Dependencies

| Dependency | Required | Docker Compose | Health Check |
|------------|----------|----------------|--------------|
| PostgreSQL 16 + TimescaleDB | YES | ✅ `etop-postgres` | ✅ `pg_isready` |
| Redis 7 | YES | ✅ `etop-redis` | ✅ `redis-cli ping` |
| RabbitMQ 3 | NO | ✅ `etop-rabbitmq` | ✅ `rabbitmqctl status` |
| Node.js 18+ | For frontend build | N/A | N/A |
| .NET 8 SDK | For build | N/A | N/A |

**Note:** RabbitMQ is defined in Docker Compose but the application never connects to it. It is not required for the pilot.

### 2.4 Database Migrations

| Migration | Tables | Schemas |
|-----------|--------|---------|
| `AddDevicesModule` | 10 tables | `iam`, `org`, `devices` |
| `AddIncidents` | 1 table | `ops` |
| **Total** | **12 tables** | **4 schemas** |

Auto-migration runs on startup. No manual migration step required.

---

## 3. Operation Assessment

### 3.1 Startup Procedure

```bash
# 1. Start infrastructure
docker-compose -f docker-compose.yml up -d

# 2. Build and run API
cd src/ETOP.API
dotnet run --environment Production

# 3. Build and run Dashboard
cd client
npm install
npm run dev

# 4. Register first user
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@etop.local","password":"Admin123!","displayName":"Admin"}'
```

### 3.2 Shutdown Procedure

```bash
# 1. Stop API (Ctrl+C)
# 2. Stop Dashboard (Ctrl+C)
# 3. Stop infrastructure
docker-compose -f docker-compose.yml down
# Optional: docker-compose -f docker-compose.yml down -v  (removes data)
```

### 3.3 Backup Strategy

| Component | Backup Method | Frequency |
|-----------|--------------|-----------|
| PostgreSQL | `pg_dump etop > backup.sql` | Daily |
| Redis | RDB snapshot (automatic) | On restart |
| Configuration | Version control | Always |

**Gap:** No automated backup script exists.

### 3.4 Recovery Strategy

| Scenario | Recovery |
|----------|----------|
| Database corruption | Restore from `pg_dump` backup |
| API crash | Restart API process (auto-migration handles schema) |
| Redis data loss | Cache warms automatically, no persistent state |
| Container failure | `docker-compose restart` |

### 3.5 Version Updates

```bash
# 1. Pull new code
git pull

# 2. Build
dotnet build src/ETOP.sln

# 3. Run tests
dotnet test src/ETOP.Tests

# 4. Restart API
dotnet run --project src/ETOP.API --environment Production
```

Auto-migration handles schema updates on startup.

---

## 4. Security Assessment

### 4.1 HTTPS

| Aspect | Status |
|--------|--------|
| HTTPS redirection middleware | ✅ Enabled (non-Testing) |
| TLS certificate | ❌ **Not configured** — requires reverse proxy |
| Security headers | ✅ CSP, X-Frame-Options, X-XSS-Protection |

**Recommendation:** For pilot, use nginx as reverse proxy with self-signed cert or Let's Encrypt.

### 4.2 Credential Management

| Credential | Current State | Recommendation |
|-----------|---------------|----------------|
| Database password | Hardcoded `postgres` in appsettings + docker-compose | Externalize to env vars |
| JWT key | **EMPTY** — app crashes without it | **Set via `Jwt__Key` env var** |
| Redis password | None (no auth) | Acceptable for internal pilot |
| RabbitMQ | Default `guest/guest` | Acceptable (not used by app) |

### 4.3 Roles and Permissions

| Role | Permissions | Use Case |
|------|-------------|----------|
| **Admin** | All 33 permissions | Platform administrator |
| **Operator** | device:*, alarm:*, telemetry:*, workflow:*, org:read, tenant:read, user:read | NOC operator |
| **Viewer** | All `*:read` permissions | Read-only dashboard viewer |

### 4.4 Security Findings

| Finding | Severity | Status |
|---------|----------|--------|
| `TelemetryController` has no `[Authorize]` | HIGH | ⚠️ Must fix before pilot |
| `DashboardController` has no `[Authorize]` | HIGH | ⚠️ Must fix before pilot |
| CORS defaults to localhost | MEDIUM | Set `Cors__Origins` env var |

---

## 5. Observability Assessment

### 5.1 Logs

| Aspect | Status |
|--------|--------|
| Structured logging | ✅ Serilog with RequestLoggingMiddleware |
| Log level | Information (configurable) |
| Request tracing | ✅ X-Request-Id on every response |
| Log persistence | ❌ Console only — no file/central store |

### 5.2 Metrics

| Endpoint | Data |
|----------|------|
| `GET /metrics` | Uptime, total requests, total errors, error rate, version |

### 5.3 Health Checks

| Endpoint | Checks |
|----------|--------|
| `GET /health` | PostgreSQL + Redis (JSON) |
| `GET /health-ui` | Visual dashboard |
| `GET /api/health` | Simple status |

### 5.4 Readiness / Liveness

| Probe | Endpoint | Status |
|-------|----------|--------|
| Readiness | `GET /health` | ✅ Works |
| Liveness | `GET /api/health` | ✅ Works |

### 5.5 Available Alerts

| Alert | Trigger |
|-------|---------|
| PostgreSQL down | Health check fails |
| Redis down | Health check fails |
| Low RSSI | Rule `LOW_RSSI` triggers |
| Critical RSSI | Rule `CRITICAL_RSSI` triggers |
| High CPU | Rule `HIGH_CPU` triggers |
| High Memory | Rule `HIGH_MEMORY` triggers |

**Gap:** No alerting channel (email/SMS). Only console logging.

---

## 6. Pilot Definition

### 6.1 Objectives

1. Validate the end-to-end telemetry pipeline with real hardware
2. Verify that the IsatPhone adapter works reliably in production conditions
3. Confirm that incident detection and dashboard display function correctly
4. Identify operational gaps that only appear with real usage
5. Gather user feedback on dashboard usability and alert relevance

### 6.2 Test Scenarios

| # | Scenario | Duration | Success Criteria |
|---|----------|----------|------------------|
| 1 | Connect IsatDock 2, verify AT handshake | 15 min | Adapter status = Connected |
| 2 | Send AT+CSQ, verify telemetry displayed | 5 min | RSSI value appears in dashboard |
| 3 | Run for 24 hours, verify stability | 24 hr | No crashes, data flowing |
| 4 | Trigger low RSSI rule, verify incident | 30 min | Incident created and visible |
| 5 | Dashboard shows signal quality over time | 15 min | Historical data visible |
| 6 | Register user, login, logout | 10 min | Auth flow works end-to-end |
| 7 | Simulate adapter disconnect/reconnect | 15 min | Status updates correctly |

### 6.3 Acceptance Criteria

| Criterion | Target |
|-----------|--------|
| API uptime | > 99% during pilot |
| Telemetry latency | < 5 seconds from device to dashboard |
| Incident detection | < 30 seconds from rule trigger |
| Zero data loss | All ingested telemetry persisted |
| Zero crashes | No unhandled exceptions |
| Auth working | Login/logout cycle succeeds |

### 6.4 Risks

| Risk | Likelihood | Impact | Mitigation |
|------|-----------|--------|------------|
| Serial port permissions | Medium | High | Run API with appropriate user permissions |
| IsatDock firmware incompatibility | Low | High | Test with known firmware version |
| PostgreSQL disk full | Low | Medium | Monitor disk, set retention policy |
| JWT key not set | Certain | Critical | **Must set before startup** |
| CORS blocking frontend | Medium | Medium | Set `Cors__Origins` correctly |

### 6.5 Go / No-Go Criteria

| Criteria | Required | Status |
|----------|----------|--------|
| JWT key configured | YES | ❌ Not yet |
| Auth on Telemetry/Dashboard endpoints | YES | ❌ Not yet |
| PostgreSQL running and accessible | YES | ⚠️ Via Docker Compose |
| IsatDock hardware available | YES | ⚠️ Depends on pilot team |
| Dashboard accessible | YES | ⚠️ Requires `Cors__Origins` |

---

## 7. Recommendation

### GO WITH OBSERVATIONS

**Justification:**

ETOP is architecturally sound and functionally complete for the pilot scope. The end-to-end pipeline works, the first real adapter is validated, the dashboard displays data, and incidents are persisted.

However, **two items must be fixed before pilot launch:**

1. **JWT key must be configured** — the app crashes without it
2. **Authorization must be added to Telemetry and Dashboard endpoints** — currently unauthenticated

These are 2-4 hours of work. Once fixed, the platform is ready for internal pilot.

**Observations (non-blocking but important):**

- No Dockerfile for the API — deployment is bare-metal only
- No email notifications — alerts only via console logging
- No persistent log storage — logs go to console only
- RabbitMQ is unused — can be removed from docker-compose for pilot

**Recommendation:** Fix the two blockers, then proceed with pilot.
