# Sprint 6 — End-to-End Observability Pipeline

**Product Backlog Item:** ETOP-S6-001
**Sprint Goal:** Implement the first complete end-to-end observability pipeline for ETOP.
**Duration:** 1 Sprint (1-2 weeks)
**Status:** Planning — Pending Approval

---

## Sprint Goal

Implementar el primer flujo completo de observabilidad de extremo a extremo para ETOP utilizando el adaptador Beam IsatDock 2 + IsatPhone 2. Validar la plataforma como un sistema de observabilidad operativo.

**No incluye:** nuevos adaptadores, nuevos fabricantes, IA avanzada, automatizaciones complejas.

---

## Scope

### IN (End-to-End Observability)
| Component | Description |
|-----------|-------------|
| Telemetry Pipeline | Complete ingestion, normalization, persistence |
| Event Bus | Domain event handlers for telemetry |
| Rules Engine | Basic rules (low RSSI, device disconnected) |
| Incident Generation | Automatic incidents from rules |
| Notifications | At least one channel (email/webhook) |
| Dashboard | Basic device status, signal, events visualization |

### OUT (Future Sprints)
- New adapters (Cisco, Mikrotik, AudioCodes)
- Advanced AI/ML
- Complex workflows
- Advanced reports

---

## Epics & Features

### Epic 1: Telemetry Pipeline
**Goal:** Complete the telemetry ingestion, normalization, and persistence pipeline.

| Feature | ID | Description |
|---------|-----|-------------|
| F1.1 Telemetry Persistence | S6-F1.1 | Store telemetry in database |
| F1.2 Schema Validation | S6-F1.2 | Validate against DeviceType definitions |
| F1.3 Duplicate Detection | S6-F1.3 | Implement IsDuplicate in pipeline |
| F1.4 Batch Optimization | S6-F1.4 | Bulk insert for batch ingestion |
| F1.5 Telemetry Query API | S6-F1.5 | API to query stored telemetry |

### Epic 2: Event-Driven Architecture
**Goal:** Implement domain event handlers for telemetry processing.

| Feature | ID | Description |
|---------|-----|-------------|
| F2.1 TelemetryEventHandlers | S6-F2.1 | Handle TelemetryReceived/Stored/Invalid |
| F2.2 DeviceStatusEventHandler | S6-F2.2 | Update device on telemetry |
| F2.3 EventEnvelope | S6-F2.3 | Add TenantId, CorrelationId to events |

### Epic 3: Rules Engine
**Goal:** Implement basic rules for telemetry monitoring.

| Feature | ID | Description |
|---------|-----|-------------|
| F3.1 Rule Definitions | S6-F3.1 | Define rules (low RSSI, disconnect) |
| F3.2 Rule Evaluator | S6-F3.2 | Evaluate rules against telemetry |
| F3.3 Incident Generator | S6-F3.3 | Create incidents from rule violations |

### Epic 4: Notifications
**Goal:** Send notifications for incidents and alerts.

| Feature | ID | Description |
|---------|-----|-------------|
| F4.1 Notification Service | S6-F4.1 | Abstract notification channel |
| F4.2 Email Channel | S6-F4.2 | Email notifications |
| F4.3 Webhook Channel | S6-F4.3 | Webhook notifications |

### Epic 5: Dashboard
**Goal:** Basic web dashboard for device monitoring.

| Feature | ID | Description |
|---------|-----|-------------|
| F5.1 Dashboard Backend | S6-F5.1 | API endpoints for dashboard |
| F5.2 Dashboard Frontend | S6-F5.2 | React dashboard UI |
| F5.3 Device Status View | S6-F5.3 | Device list and detail |
| F5.4 Telemetry Charts | S6-F5.4 | Signal quality visualization |
| F5.5 Events Timeline | S6-F5.5 | Recent events display |

### Epic 6: Worker Services
**Goal:** Background services for telemetry collection.

| Feature | ID | Description |
|---------|-----|-------------|
| F6.1 TelemetryCollector | S6-F6.1 | Background telemetry polling |
| F6.2 HealthMonitorService | S6-F6.2 | Background health checks |

---

## User Stories

### Epic 1: Telemetry Pipeline

#### US-1.1: Telemetry Persistence
**As a** platform operator
**I want** telemetry data persisted to the database
**So that** I can query historical data

**Acceptance Criteria:**
- [ ] `TelemetryStream` has `DeviceId` property
- [ ] `ITelemetryRepository` interface defined
- [ ] `TelemetryRepository` implementation with EF Core
- [ ] `IngestAsync` saves to database
- [ ] `IngestBatchAsync` uses bulk insert
- [ ] Domain events raised on ingestion

**Effort:** L (8 story points)

---

#### US-1.2: Schema Validation
**As a** platform operator
**I want** telemetry validated against device type schema
**So that** invalid data is rejected

**Acceptance Criteria:**
- [ ] `ValidateSchema` cross-references `DeviceType.TelemetryStreams`
- [ ] Returns `InvalidSchema` for unknown streams/metrics
- [ ] Configurable validation strictness

**Effort:** M (5 story points)

---

#### US-1.3: Telemetry Query API
**As a** developer
**I want** an API to query stored telemetry
**So that** I can build dashboards and reports

**Acceptance Criteria:**
- [ ] `GET /api/telemetry?deviceId=&stream=&from=&to=`
- [ ] `GET /api/telemetry/streams?deviceId=`
- [ ] Returns paginated results
- [ ] Supports time range filtering

**Effort:** M (5 story points)

---

### Epic 2: Event-Driven Architecture

#### US-2.1: Telemetry Event Handlers
**As a** platform operator
**I want** domain events processed when telemetry arrives
**So that** downstream systems are notified

**Acceptance Criteria:**
- [ ] `TelemetryReceivedEventHandler` updates device
- [ ] `TelemetryStoredEventHandler` logs persistence
- [ ] `TelemetryInvalidEventHandler` alerts on invalid data
- [ ] All handlers are idempotent

**Effort:** M (5 story points)

---

#### US-2.2: EventEnvelope
**As a** developer
**I want** events with TenantId and CorrelationId
**So that** I can trace events across contexts

**Acceptance Criteria:**
- [ ] `DomainEvent` base class has `TenantId`
- [ ] `DomainEvent` base class has `CorrelationId`
- [ ] Events carry aggregate metadata

**Effort:** S (3 story points)

---

### Epic 3: Rules Engine

#### US-3.1: Rule Definitions
**As a** platform operator
**I want** rules defined for telemetry monitoring
**So that** anomalies are detected

**Acceptance Criteria:**
- [ ] `Rule` entity with condition and action
- [ ] Built-in rules: LowRSSI, DeviceDisconnected, OutOfRange
- [ ] Rules stored in configuration
- [ ] Rules per device type

**Effort:** M (5 story points)

---

#### US-3.2: Rule Evaluator
**As a** platform operator
**I want** rules evaluated against incoming telemetry
**So that** violations trigger actions

**Acceptance Criteria:**
- [ ] `IRuleEvaluator` interface
- [ ] `RuleEvaluator` implementation
- [ ] Evaluates rules on each telemetry point
- [ ] Returns violations with severity

**Effort:** M (5 story points)

---

#### US-3.3: Incident Generator
**As a** platform operator
**I want** incidents created from rule violations
**So that** operators are alerted

**Acceptance Criteria:**
- [ ] `Incident` entity created on violation
- [ ] `IIncidentService` interface
- [ ] `IncidentService` implementation
- [ ] Incidents have severity, status, timestamps

**Effort:** M (5 story points)

---

### Epic 4: Notifications

#### US-4.1: Notification Service
**As a** platform operator
**I want** a notification service for alerts
**So that** I can notify operators

**Acceptance Criteria:**
- [ ] `INotificationService` interface
- [ ] `NotificationService` implementation
- [ ] Supports multiple channels
- [ ] Template-based messages

**Effort:** M (5 story points)

---

#### US-4.2: Email Channel
**As a** platform operator
**I want** email notifications for incidents
**So that** operators receive alerts

**Acceptance Criteria:**
- [ ] `IEmailChannel` interface
- [ ] `EmailChannel` implementation (SMTP)
- [ ] Configurable SMTP settings
- [ ] HTML email templates

**Effort:** M (5 story points)

---

#### US-4.3: Webhook Channel
**As a** platform operator
**I want** webhook notifications for incidents
**So that** external systems receive alerts

**Acceptance Criteria:**
- [ ] `IWebhookChannel` interface
- [ ] `WebhookChannel` implementation
- [ ] Configurable URL and headers
- [ ] Retry on failure

**Effort:** M (5 story points)

---

### Epic 5: Dashboard

#### US-5.1: Dashboard Backend
**As a** frontend developer
**I want** API endpoints for the dashboard
**So that** I can build the UI

**Acceptance Criteria:**
- [ ] `GET /api/dashboard/summary` (device count, status)
- [ ] `GET /api/dashboard/alerts` (recent incidents)
- [ ] `GET /api/dashboard/telemetry/summary` (latest values)
- [ ] All endpoints authenticated

**Effort:** M (5 story points)

---

#### US-5.2: Dashboard Frontend
**As a** platform operator
**I want** a web dashboard to monitor devices
**So that** I can visualize device status

**Acceptance Criteria:**
- [ ] React application with routing
- [ ] Login page
- [ ] Dashboard home page
- [ ] Device list page
- [ ] Device detail page

**Effort:** L (8 story points)

---

#### US-5.3: Telemetry Charts
**As a** platform operator
**I want** charts showing signal quality
**So that** I can monitor device health

**Acceptance Criteria:**
- [ ] Line chart for RSSI over time
- [ ] Gauge for current signal level
- [ ] Time range selector
- [ ] Auto-refresh

**Effort:** M (5 story points)

---

### Epic 6: Worker Services

#### US-6.1: Telemetry Collector
**As a** platform operator
**I want** background telemetry collection
**So that** telemetry is continuously collected

**Acceptance Criteria:**
- [ ] `TelemetryCollectorService` hosted service
- [ ] Polls adapters at configurable interval
- [ ] Stores collected telemetry
- [ ] Error handling and logging

**Effort:** M (5 story points)

---

#### US-6.2: Health Monitor Service
**As a** platform operator
**I want** background health monitoring
**So that** adapter health is continuously checked

**Acceptance Criteria:**
- [ ] `HealthMonitorService` hosted service
- [ ] Checks adapter health at configurable interval
- [ ] Updates adapter health status
- [ ] Creates incidents on health degradation

**Effort:** M (5 story points)

---

## Effort Summary

### By Epic
| Epic | Story Points | Tasks |
|------|-------------|-------|
| Epic 1: Telemetry Pipeline | 18 | 14 |
| Epic 2: Event-Driven Architecture | 8 | 6 |
| Epic 3: Rules Engine | 15 | 12 |
| Epic 4: Notifications | 15 | 12 |
| Epic 5: Dashboard | 18 | 15 |
| Epic 6: Worker Services | 10 | 8 |
| **Total** | **84** | **67** |

---

## Risks

| Risk | Probability | Impact | Mitigation |
|------|-------------|--------|------------|
| Dashboard complexity | Medium | High | Use existing component library |
| Telemetry at scale | Medium | Medium | Start with small scale, optimize later |
| Email delivery | Low | Medium | Use established SMTP library |
| Event ordering | Low | High | Use sequence numbers |

---

## Dependencies

### Internal Dependencies
| Dependency | Status | Notes |
|------------|--------|-------|
| Domain Layer | ✅ Complete | TelemetryStream entity exists |
| Application Layer | ✅ Complete | Ports defined |
| Infrastructure Layer | ✅ Complete | Basic implementations exist |
| API Layer | ✅ Complete | Base controllers exist |
| IsatPhone Adapter | ✅ Complete | Telemetry streams defined |

### External Dependencies
| Dependency | Version | Notes |
|------------|---------|-------|
| PostgreSQL | 16 | For telemetry storage |
| TimescaleDB | 2.x | For time-series optimization |
| Redis | 7 | For caching |
| React | 18 | For dashboard frontend |

---

## Definition of Done

- [ ] All unit tests pass
- [ ] Architecture tests pass
- [ ] No build warnings
- [ ] Code review completed
- [ ] Documentation updated
- [ ] Integration tests pass (or pre-existing failures documented)
- [ ] Design Conformance Review completed
- [ ] Performance benchmarks meet targets
- [ ] Security review passed

---

## Sprint Backlog Approval

| Item | Status |
|------|--------|
| Sprint Goal | ✅ Defined |
| Scope | ✅ Defined |
| User Stories | ✅ 12 stories |
| Tasks | ✅ 67 tasks |
| Effort Estimate | ✅ 84 story points |
| Risks | ✅ 4 identified |
| Dependencies | ✅ All internal deps met |
| **Approval Required** | ⏳ Pending Product Owner |

---

**Next Step:** Await explicit approval from Product Owner before beginning implementation.
