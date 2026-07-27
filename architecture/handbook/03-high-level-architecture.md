# Chapter 3 — High-Level Architecture

> **v2.0 Change**: Deployment architecture updated to Docker Compose for Phase 1-2 (ADR-014). Technology stack updated: Elasticsearch deferred to Phase 2 (ADR-007), TimescaleDB confirmed for Phase 1 (ADR-008 rejected). Phased protocol delivery: REST + MQTT for Phase 1 (ADR-013).

## 3.1 Architecture Style

ETOP begins as a **Modular Monolith** with clear domain boundaries, internal event bus, and port/adapter architecture. This is a deliberate choice (see ADR-003) to:

- Maximize developer productivity in early phases
- Minimize operational complexity
- Enable future extraction into microservices when scale demands it

The architecture follows **Clean Architecture** (hexagonal) principles with strict layering and dependency direction.

## 3.2 Layer Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                     PRESENTATION LAYER                       │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌────────────┐  │
│  │ REST API │  │ GraphQL  │  │ WebSocket│  │ gRPC       │  │
│  └──────────┘  └──────────┘  └──────────┘  └────────────┘  │
├─────────────────────────────────────────────────────────────┤
│                   APPLICATION LAYER                          │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌────────────┐  │
│  │ Use Cases│  │ Commands │  │ Queries  │  │ Event Handlers│ │
│  └──────────┘  └──────────┘  └──────────┘  └────────────┘  │
├─────────────────────────────────────────────────────────────┤
│                     DOMAIN LAYER                             │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌────────────┐  │
│  │Entities  │  │ Value Obj│  │ Aggregates│  │ Domain Events│ │
│  └──────────┘  └──────────┘  └──────────┘  └────────────┘  │
├─────────────────────────────────────────────────────────────┤
│                  INFRASTRUCTURE LAYER                        │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌────────────┐  │
│  │ Database │  │ Message  │  │ External │  │ File System │  │
│  │ Adapter  │  │ Broker   │  │ Services │  │ Adapter    │  │
│  └──────────┘  └──────────┘  └──────────┘  └────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

## 3.3 Responsibility Matrix

| Layer | Responsibility | Never Contains |
|-------|---------------|----------------|
| **Domain** | Business rules, entities, value objects, domain events | Infrastructure, UI, framework code |
| **Application** | Use case orchestration, command/query handling, event publishing | Business rules (delegates to domain) |
| **Infrastructure** | Persistence, messaging, external API clients, file I/O | Business logic |
| **Presentation** | HTTP handling, serialization, validation, authentication | Business logic (delegates to application) |

## 3.4 Data Flow — Device Telemetry Ingestion

```
Device (IsatPhone)
       │
       ▼
┌──────────────┐
│  MQTT Broker │  ← Adapter-specific protocol handling
└──────┬───────┘
       │
       ▼
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│   Adapter    │────▶│   Event Bus  │────▶│  Telemetry   │
│  (IsatPhone) │     │  (Internal)  │     │   Handler    │
└──────────────┘     └──────────────┘     └──────┬───────┘
                                                  │
                           ┌──────────────────────┼──────────────┐
                           ▼                      ▼              ▼
                    ┌──────────────┐     ┌──────────────┐ ┌──────────┐
                    │  TimescaleDB │     │   Redis      │ │  Alert   │
                    │  (TimeSeries)│     │  (Real-time) │ │  Engine  │
                    └──────────────┘     └──────────────┘ └──────────┘
```

## 3.5 Data Flow — Alarm Correlation

```
Multiple Device Adapters
       │
       ▼
┌──────────────┐
│  Event Bus   │  ← Alarm events from all adapters
└──────┬───────┘
       │
       ▼
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│   Alarm      │────▶│ Correlation  │────▶│  Incident    │
│  Evaluator   │     │   Engine     │     │  Generator   │
└──────────────┘     └──────────────┘     └──────┬───────┘
                                                  │
                           ┌──────────────────────┼──────────────┐
                           ▼                      ▼              ▼
                    ┌──────────────┐     ┌──────────────┐ ┌──────────┐
                    │ Notification │     │   Dashboard  │ │Workflow  │
                    │   Service    │     │   (WebSocket)│ │ Trigger  │
                    └──────────────┘     └──────────────┘ └──────────┘
```

## 3.6 Event Flow — Command Execution

```
User (Dashboard/API)
       │
       ▼
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│   Command    │────▶│   Domain     │────▶│   Event Bus  │
│   Handler    │     │   Service    │     │              │
└──────────────┘     └──────────────┘     └──────┬───────┘
                                                  │
               ┌──────────────────────────────────┤
               ▼                                  ▼
        ┌──────────────┐                 ┌──────────────┐
        │   Adapter    │                 │   Audit      │
        │   Dispatcher │                 │   Logger     │
        └──────┬───────┘                 └──────────────┘
               │
               ▼
        ┌──────────────┐
        │  Target      │
        │  Device      │
        └──────────────┘
```

## 3.7 Module Boundary Rules

1. **No circular dependencies** between modules
2. **Dependencies point inward**: Domain ← Application ← Infrastructure ← Presentation
3. **Cross-module communication** via events or explicit module interfaces
4. **No shared mutable state** between modules
5. **Each module owns its database schema** (schema-per-module or table-prefix)
6. **Module interfaces are versioned** like public APIs

## 3.8 Deployment Architecture

> **v2.0 Change**: Phase 1-2 uses Docker Compose (ADR-014). Kubernetes deferred to Phase 3+.

### Phase 1-2: Docker Compose (Development / Staging / Initial Production)

```yaml
# docker-compose.prod.yml
services:
  api:
    image: etop/api:${VERSION}
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health/live"]
      interval: 30s
      timeout: 10s
      retries: 3
    restart: always
    deploy:
      resources:
        limits:
          cpus: '1.0'
          memory: 512M
      replicas: 2

  worker:
    image: etop/worker:${VERSION}
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8081/health/live"]
      interval: 30s
      timeout: 10s
      retries: 3
    restart: always

  adapter-host:
    image: etop/adapter-host:${VERSION}
    restart: always

  webapp:
    image: etop/webapp:${VERSION}
    restart: always

  postgres:
    image: timescale/timescaledb:latest-pg16
    volumes:
      - postgres_data:/var/lib/postgresql/data
    restart: always

  redis:
    image: redis:7-alpine
    restart: always

  rabbitmq:
    image: rabbitmq:3-management-alpine
    restart: always
```

### Phase 3+: Kubernetes (Production at Scale)

Migration criteria (see ADR-014):
- Tenants > 100
- Concurrent users > 500
- Deployment frequency > 1/day
- Availability requirement > 99.9%
- Team size > 8 engineers

### Helm Charts (Drafted in Phase 1)

```
helm/
├── etop/
│   ├── Chart.yaml
│   ├── values.yaml
│   ├── templates/
│   │   ├── api-deployment.yaml
│   │   ├── api-service.yaml
│   │   ├── worker-deployment.yaml
│   │   ├── ingress.yaml
│   │   ├── configmap.yaml
│   │   └── secret.yaml
│   └── templates/_helpers.tpl
```

## 3.9 Technology Stack Summary

> **v2.0 Change**: Elasticsearch deferred to Phase 2 (ADR-007). Docker Compose replaces Kubernetes for Phase 1-2 (ADR-014). REST + MQTT only for Phase 1 (ADR-013).

| Layer | Technology | Phase | Rationale |
|-------|-----------|-------|-----------|
| **Backend** | .NET 8 (C#) | 1+ | Performance, enterprise maturity, strong typing, LINQ, async/await |
| **Frontend** | React 18 + TypeScript | 1+ | Component ecosystem, TypeScript safety, large talent pool |
| **Database** | PostgreSQL 16 | 1+ | ACID, JSON support, extensibility, proven at scale |
| **Time Series** | TimescaleDB | 1+ | PostgreSQL extension; no new operational burden; 10:1 compression |
| **Cache** | Redis 7 | 1+ | Sub-ms latency, pub/sub, streams, geospatial |
| **Message Broker** | RabbitMQ | 1+ | Mature, AMQP standard, plugin ecosystem |
| **Search** | PostgreSQL FTS (pg_trgm) | 1 | Phase 1: Full-text search via PostgreSQL. Phase 2: Elasticsearch |
| **Object Storage** | MinIO | 1+ | S3-compatible, on-premise capable |
| **Container Runtime** | Docker | 1+ | OCI standard |
| **Orchestration** | Docker Compose | 1-2 | Simple; 8 hours setup; $500-1000/month |
| **Orchestration** | Kubernetes | 3+ | Industry standard, auto-scaling, self-healing |
| **IaC** | Terraform + Helm | 1+ | Multi-cloud + K8s deployment |
| **Observability** | OpenTelemetry + Grafana stack | 1+ | Vendor-neutral, industry standard |
| **CI/CD** | GitHub Actions | 1+ | Integrated with source control |

## 3.10 Module Decomposition

```
ETOP Platform
├── Core Modules (always present)
│   ├── IAM (Identity & Access Management)
│   ├── Organizations (Multi-tenant management)
│   ├── Devices (Device registry & lifecycle)
│   ├── Telemetry (Ingestion, storage, queries)
│   ├── Alarms (Rule engine, correlation, escalation)
│   ├── Commands (Remote command execution)
│   ├── Automation (Workflow engine, scheduling)
│   ├── Maps (Geospatial visualization)
│   ├── Notifications (Email, SMS, Push, Webhook)
│   ├── Reports (Generation, scheduling, export)
│   ├── DigitalTwin (State modeling, simulation)
│   ├── Configuration (Platform config, feature flags)
│   └── Observability (Internal metrics, traces, logs)
│
├── Framework Modules (platform infrastructure)
│   ├── EventBus (Internal event routing)
│   ├── PluginHost (Plugin lifecycle & sandbox)
│   ├── AdapterHost (Device adapter lifecycle)
│   └── AI (Multi-provider AI abstraction)
│
└── Extension Points
    ├── Device Adapters (IsatPhone, Iridium, etc.)
    ├── Plugins (Community & commercial)
    ├── Workflow Activities (Custom automation steps)
    └── AI Providers (OpenAI, Gemini, etc.)
```
