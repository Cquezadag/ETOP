# MVP Readiness Assessment

**ETOP — Enterprise Telecom Observability Platform**
**Date:** 2026-07-14
**Version:** 0.6.0

---

## 1. MVP Definition

An MVP (Minimum Viable Product) is the smallest version of the product that can deliver core value to early adopters and generate feedback for iteration.

**ETOP's MVP promise:** Connect a satellite phone, receive its telemetry, detect problems automatically, and see everything in a dashboard.

---

## 2. Scenarios That Can Be Demonstrated Today

### Scenario A: IsatPhone Signal Monitoring (Primary Demo)

**Preconditions:** IsatDock 2 connected to host, API running, dashboard running.

| Step | What Happens | Value Delivered |
|------|-------------|-----------------|
| 1 | User plugs in IsatDock 2 | Hardware detected |
| 2 | System loads IsatPhone adapter | Adapter framework works |
| 3 | Adapter connects via serial port | Real hardware communication |
| 4 | AT+CSQ command sent | Device responds with signal data |
| 5 | Telemetry persisted to database | Data is durable |
| 6 | Low RSSI rule triggers | Automated problem detection |
| 7 | Incident created | Alerting works |
| 8 | Dashboard shows signal + incident | User can see everything |

**Maturity: Demonstrable.** All steps implemented. Can be shown to stakeholders.

### Scenario B: Mock Device Fleet Monitoring

**Preconditions:** MockAdapter loaded, API running.

| Step | What Happens | Value Delivered |
|------|-------------|-----------------|
| 1 | Multiple mock devices registered | Device management works |
| 2 | Telemetry streams active | Data flows continuously |
| 3 | Dashboard shows device summary | Fleet overview available |
| 4 | CPU rule triggers on high usage | Rules engine works |

**Maturity: Demonstrable.** Useful for showing the platform without physical hardware.

### Scenario C: Multi-Tenant Organization Management

**Preconditions:** API running.

| Step | What Happens | Value Delivered |
|------|-------------|-----------------|
| 1 | Admin creates organization | Tenant management works |
| 2 | Users assigned to organization | RBAC foundation exists |
| 3 | Devices scoped to tenant | Data isolation concept proven |

**Maturity: Partially Demonstrable.** Backend works, but no tenant-scoped dashboard.

---

## 3. What Is Fit for a Pilot

A pilot means: give the platform to a small group of real users (3-5) with real devices, collect feedback, iterate.

### Fit for Pilot ✅

| Capability | Why It Fits |
|-----------|-------------|
| Device registration | Simple, works, API-first |
| Command execution | Send commands, get responses — core value |
| Telemetry ingestion | Data flows end-to-end |
| Signal quality monitoring | Real-time RSSI visualization |
| Rule-based alerting | Automated problem detection |
| Dashboard overview | Users can see device status |
| Adapter framework | Can add new adapters without changing core |

### NOT Fit for Pilot ❌

| Capability | Why It Doesn't Fit | Impact |
|-----------|-------------------|--------|
| No incident persistence | Incidents lost on restart | Users lose alert history |
| No frontend auth | Dashboard accessible to anyone | Security risk |
| No email notifications | Only console/webhook alerts | Users won't see alerts |
| No WebSocket | Dashboard feels stale | Poor UX |
| No multi-tenant dashboard | Hardcoded tenant | Can't onboard multiple organizations |
| No real device fleet data | Only 1 adapter working | Limited demo value |
| No error recovery | Adapters don't auto-reconnect | Operational fragility |

---

## 4. Components That Are Technical (Need Evolution)

| Component | Current State | Needs |
|-----------|--------------|-------|
| **Incident Service** | In-memory `ConcurrentDictionary` | PostgreSQL persistence, history, resolution workflow |
| **Notification Service** | Console + Webhook | Email, SMS, push, escalation |
| **Rule Engine** | 4 hardcoded rules | Custom rules UI, thresholds per device, duration-based |
| **Dashboard** | Single page, polling | Multiple pages, WebSocket, responsive, dark/light |
| **Connection Pool** | Basic pooling | Health-aware pooling, failover, connection limits |
| **Event Bus** | In-process MediatR | RabbitMQ for durability and scale |
| **Command Pipeline** | Fire-and-forget | Approval workflow, templates, scheduling |
| **Telemetry Storage** | PostgreSQL (relational) | TimescaleDB hypertables, retention policies |
| **Health Monitoring** | Basic polling | Configurable intervals, alerting thresholds |
| **Adapter Framework** | Working | Runtime plugin loading, hot-reload |

---

## 5. Readiness Score

| Dimension | Score (1-5) | Notes |
|-----------|-------------|-------|
| **Core Functionality** | 4 | End-to-end pipeline works |
| **User Experience** | 2 | Minimal dashboard, no auth |
| **Data Durability** | 3 | PostgreSQL works, incidents in-memory |
| **Operational Readiness** | 2 | No monitoring, no alerting, no logs |
| **Security** | 2 | JWT exists, frontend unprotected |
| **Test Coverage** | 3 | Unit + architecture tests, integration gaps |
| **Documentation** | 4 | Architecture docs comprehensive |
| **Extensibility** | 5 | Adapter framework validated |

**Overall MVP Readiness: 3.1 / 5**

**Interpretation:** ETOP is a **Technical MVP** — the architecture works, the pipeline works, the first adapter works. It is **not** a **User-Facing MVP** — users cannot safely or reliably use it yet.

---

## 6. Recommendation

### Immediate Next Steps (Before Pilot)

1. **Persist incidents to PostgreSQL** (1 sprint) — Critical for user trust
2. **Add frontend authentication** (1 sprint) — Critical for security
3. **Add email notifications** (0.5 sprint) — Critical for operational value
4. **Fix integration tests** (0.5 sprint) — Critical for CI/CD confidence
5. **Add WebSocket to dashboard** (1 sprint) — Important for UX

**Total effort: ~4 sprints to reach User-Facing MVP.**

### What NOT to Do

- Do NOT add more adapters until the core platform is pilot-ready
- Do NOT add AI/ML until the observability pipeline is proven
- Do NOT add workflow automation until incident management is solid
- Do NOT add advanced features until basic features are reliable

**The principle: Make the thin slice excellent before making it wide.**
