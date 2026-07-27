# Chapter 26 — Technical Roadmap

> **v2.0 Change**: Phase 1 scope reduced to MVP per ADR-020. Original 16+ deliverables reduced to 7 (17 sprints). Alarms, Commands, IsatPhone Adapter, Workflows, Analytics deferred to Phase 2. Kubernetes deferred to Phase 3+ (ADR-014). Elasticsearch deferred to Phase 2 (ADR-007). AI providers: OpenAI + Ollama only for Phase 1 (ADR-015). DR plan required before production (ADR-021).

## 26.1 Phase Overview

```
Phase 1          Phase 2          Phase 3          Phase 4          Phase 5
Foundation       Observability    Automation       Intelligence     Scale
(Months 1-6)     (Months 7-12)   (Months 13-18)  (Months 19-24)  (Months 25-36)
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│ Core     │────►│ Multi    │────►│ Workflow │────►│ AI       │────►│ Global   │
│ Platform │     │ Adapter  │     │ Engine   │     │ Framework│     │ Scale    │
└──────────┘     └──────────┘     └──────────┘     └──────────┘     └──────────┘
```

## 26.2 Phase 1 — MVP Foundation (Months 1–6)

> **v2.0 Change**: Scope reduced from 16+ deliverables to 7 core deliverables (ADR-020). Target: 17 sprints for 3-5 engineers.

### Objective
Build the core platform with IAM, device management, telemetry, and basic dashboards.

### Deliverables

| Deliverable | Description | Sprints | Dependencies |
|-------------|-------------|---------|--------------|
| IAM Module | User management, RBAC, authentication | 3 | None |
| Organizations Module | Multi-tenant foundation | 1 | IAM |
| Devices Module | Device registry, types, groups | 3 | IAM, Organizations |
| Telemetry Module | Ingestion, storage, basic queries | 3 | Devices |
| REST API | Core CRUD endpoints for all modules | 2 | All modules |
| Web Dashboard | Basic UI for device management | 3 | All modules |
| CI/CD Pipeline | Automated build, test, deploy | 2 | None |
| DR Plan | Disaster recovery procedures and runbooks | (included) | None |
| Observability | Basic metrics and logging | (included) | None |
| **Total** | | **17 sprints** | |

### Deferred to Phase 2

| Deliverable | Reason |
|-------------|--------|
| Alarms Module | Dependent on telemetry pipeline stability |
| Commands Module | Dependent on device communication reliability |
| IsatPhone Adapter | First adapter; build after core is stable |
| Workflows | Complex; requires stable alarm/command foundation |
| Analytics | Dependent on sufficient telemetry data |
| Multi-protocol API | REST + MQTT sufficient for Phase 1 |
| Elasticsearch | PostgreSQL FTS sufficient for Phase 1 (ADR-007) |

### Tasks

| Task | Sprint | Owner |
|------|--------|-------|
| Set up project repository | 1 | DevOps |
| Configure CI/CD pipeline | 1 | DevOps |
| Implement Core domain layer | 1-2 | Backend |
| Implement IAM module | 2-3 | Backend |
| Implement Organizations module | 3 | Backend |
| Implement Devices module | 3-4 | Backend |
| Implement Telemetry module | 4-5 | Backend |
| Build Web Dashboard (basic) | 4-10 | Frontend |
| Implement REST API | 3-8 | Backend |
| Set up observability stack | 6-8 | SRE |
| Security hardening | 8-10 | Security |
| Performance testing | 9-10 | QA |
| Documentation | 10 | Tech Writers |

### Acceptance Criteria

- [ ] User can register and authenticate
- [ ] User can create organization and tenant
- [ ] User can register devices
- [ ] Device telemetry is ingested and stored (TimescaleDB)
- [ ] Dashboard shows device status
- [ ] All APIs documented with OpenAPI
- [ ] CI/CD pipeline deploys to staging
- [ ] Basic monitoring is operational
- [ ] Security scan passes
- [ ] DR plan documented and tested
- [ ] Load test passes (1000 concurrent users)

## 26.3 Phase 2 — Observability (Months 7–12)

### Objective
Add multi-adapter support, event-driven architecture, alarm correlation, and geospatial visualization.

### Deliverables

| Deliverable | Description | Dependencies |
|-------------|-------------|--------------|
| Event Bus | Internal + RabbitMQ event bus | Core |
| Iridium Adapter | Second satellite adapter | Adapter Framework |
| Thuraya Adapter | Third satellite adapter | Adapter Framework |
| VSAT Adapter | VSAT adapter | Adapter Framework |
| Alarm Correlation | Rule-based alarm grouping | Alarms, Events |
| Alarm Escalation | Auto-escalation policies | Alarms |
| Maps Module | Geospatial visualization | Devices, Telemetry |
| Digital Twin (Basic) | Device state modeling | Devices, Telemetry |
| Enhanced Dashboard | Advanced visualizations | All modules |
| WebSocket API | Real-time updates | All modules |
| Multi-tenant Isolation | Row-level security | IAM, Organizations |

### Criterios de Aceptación

- [ ] Event bus processes 10,000 events/sec
- [ ] At least 3 adapters operational
- [ ] Alarm correlation groups related alarms
- [ ] Devices visible on interactive map
- [ ] Real-time dashboard updates via WebSocket
- [ ] Digital twin reflects current device state
- [ ] Multi-tenant data isolation verified
- [ ] 99.9% uptime maintained
- [ ] Performance baseline established

## 26.4 Phase 3 — Automation (Months 13–18)

### Objective
Add visual workflow automation, plugin framework, and advanced command capabilities.

### Deliverables

| Deliverable | Description | Dependencies |
|-------------|-------------|--------------|
| Workflow Engine | Visual workflow designer and executor | Events, Commands |
| Plugin Framework v1 | Plugin installation and lifecycle | Core |
| Plugin Marketplace | Plugin discovery and management | Plugin Framework |
| Command Templates | Reusable command definitions | Commands |
| Command Approval | Dangerous command approval workflow | Commands, IAM |
| Automated Diagnostics | Workflow-triggered diagnostics | Workflows, AI |
| Scheduled Reports | Report generation and delivery | Reports, Automation |
| Webhook System | Outbound webhook integration | Events |
| Advanced Notifications | Multi-channel notifications | Events |

### Criterios de Aceptación

- [ ] User can create workflows visually
- [ ] Workflows execute on triggers
- [ ] Plugins can be installed from marketplace
- [ ] Plugins run in sandbox
- [ ] Command approval workflow functional
- [ ] Reports generated on schedule
- [ ] Webhooks deliver reliably
- [ ] Notifications delivered via email, SMS, push

## 26.5 Phase 4 — Intelligence (Months 19–24)

### Objective
Add AI-powered diagnostics, predictive maintenance, and natural language interaction.

### Deliverables

| Deliverable | Description | Dependencies |
|-------------|-------------|--------------|
| AI Framework | Multi-provider AI abstraction | Core |
| Anomaly Detection | Telemetry-based anomaly detection | AI, Telemetry |
| Predictive Maintenance | Device failure prediction | AI, Digital Twin |
| Root Cause Analysis | AI-powered alarm analysis | AI, Alarms |
| Natural Language Query | NL-to-API translation | AI, API |
| Custom AI Models | Tenant-specific model training | AI |
| AI Cost Management | Usage tracking and optimization | AI |
| Advanced Digital Twin | Simulation and impact analysis | Digital Twin, AI |

### Criterios de Aceptación

- [ ] AI anomaly detection operational
- [ ] Predictive maintenance provides 7-day forecast
- [ ] Root cause analysis suggests probable causes
- [ ] Natural language queries return correct results
- [ ] AI costs tracked per tenant
- [ ] Multiple AI providers supported
- [ ] AI fallback strategy functional

## 26.6 Phase 5 — Scale (Months 25–36)

### Objective
Global deployment, edge computing, advanced analytics, and enterprise certifications.

### Deliverables

| Deliverable | Description | Dependencies |
|-------------|-------------|--------------|
| Microservice Extraction | Extract high-load modules | All modules |
| Edge Deployment | Edge computing for remote sites | Kubernetes |
| ClickHouse Analytics | Advanced OLAP analytics | Telemetry |
| Global CDN | Content delivery for dashboard | Infrastructure |
| Enterprise Compliance | SOC2, ISO 27001, GDPR | Security |
| Advanced Reporting | Custom report builder | Reports |
| Mobile App | Native mobile application | API |
| SDK | Third-party integration SDK | API |

### Criterios de Aceptación

- [ ] Platform handles 500,000 devices
- [ ] Global deployment across 3 regions
- [ ] Edge nodes operational in remote sites
- [ ] SOC2 Type II certification obtained
- [ ] ISO 27001 certification obtained
- [ ] GDPR compliance verified
- [ ] Mobile app published
- [ ] SDK published to package managers

## 26.7 Phase Dependencies

```
Phase 1 (Foundation)
├── Must complete: All deliverables
├── Exit criteria: Core platform operational
│
Phase 2 (Observability)
├── Depends on: Phase 1 complete
├── Must complete: Event bus, multi-adapter, maps
├── Exit criteria: 3+ adapters, alarm correlation
│
Phase 3 (Automation)
├── Depends on: Phase 2 complete
├── Must complete: Workflow engine, plugin framework
├── Exit criteria: Visual workflows, plugin marketplace
│
Phase 4 (Intelligence)
├── Depends on: Phase 3 complete
├── Must complete: AI framework, predictive analytics
├── Exit criteria: AI diagnostics, anomaly detection
│
Phase 5 (Scale)
├── Depends on: Phase 4 complete
├── Must complete: Microservices, edge, compliance
├── Exit criteria: 500K devices, enterprise certifications
```

## 26.8 Risk Register

| Risk | Impact | Probability | Mitigation |
|------|--------|-------------|------------|
| Adapter development complexity | High | Medium | Start with simplest adapter; iterate |
| Multi-tenant data isolation bugs | Critical | Low | Extensive testing; architecture tests |
| AI provider API changes | Medium | High | Abstraction layer; fallback providers |
| Performance at scale | High | Medium | Load testing each phase; performance budgets |
| Security vulnerabilities | Critical | Low | Security scanning; pen testing; bug bounty |
| Plugin framework complexity | Medium | Medium | Start simple; iterate based on feedback |
| Team hiring delays | High | Medium | Cross-training; documentation; pair programming |
| Scope creep | High | High | Strict phase boundaries; ADR process |

## 26.9 Success Criteria (Year 1)

| Metric | Target |
|--------|--------|
| Platform uptime | 99.9% |
| Devices managed | 10,000 |
| Adapter types | 3 |
| Plugin ecosystem | 5 |
| API response time (p99) | < 200ms |
| MTTR reduction | 40% |
| Tenant onboarding time | 1 day |
| Team velocity | 80% of planned story points |
