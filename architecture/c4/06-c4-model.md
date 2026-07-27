# Chapter 6 — C4 Model

## 6.1 System Context Diagram (Level 1)

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           ETOP PLATFORM                                       │
│                     (Enterprise Telecom Observability,                        │
│                      Automation & Intelligence Platform)                      │
│                                                                             │
│  Provides: Device Management, Telemetry, Alarms, Automation, AI, Maps       │
└───────────────────────────────────┬─────────────────────────────────────────┘
                                    │
            ┌───────────────────────┼───────────────────────┐
            │                       │                       │
            ▼                       ▼                       ▼
┌───────────────────┐  ┌───────────────────┐  ┌───────────────────┐
│  NOC Engineers    │  │  Field Engineers   │  │  Executives       │
│  (Web Dashboard)  │  │  (Mobile App)      │  │  (Reports/KPIs)   │
└───────────────────┘  └───────────────────┘  └───────────────────┘

            │                       │                       │
            ▼                       ▼                       ▼
┌───────────────────┐  ┌───────────────────┐  ┌───────────────────┐
│  Telecom Devices  │  │  External NMS/OSS │  │  LLM Providers    │
│  (IsatPhone,      │  │  (SNMP, NETCONF,  │  │  (OpenAI, Gemini, │
│   Iridium, VSAT,  │  │   REST APIs)      │  │   Claude, etc.)   │
│   LTE, 5G, etc.)  │  │                   │  │                   │
└───────────────────┘  └───────────────────┘  └───────────────────┘

            │
            ▼
┌───────────────────┐
│  Notification     │
│  Providers        │
│  (Email, SMS,     │
│   Push, Slack)    │
└───────────────────┘
```

## 6.2 Container Diagram (Level 2)

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│                              ETOP PLATFORM                                       │
│                                                                                 │
│  ┌─────────────────────────────────────────────────────────────────────────────┐ │
│  │                         API Gateway / Load Balancer                          │ │
│  │                    (nginx / Traefik / Kubernetes Ingress)                    │ │
│  └──────────────────────────────────┬──────────────────────────────────────────┘ │
│                                     │                                           │
│         ┌───────────────────────────┼───────────────────────────┐               │
│         │                           │                           │               │
│         ▼                           ▼                           ▼               │
│  ┌─────────────┐            ┌─────────────┐            ┌─────────────┐         │
│  │  Web App    │            │  API Server │            │  Worker     │         │
│  │  (React SPA)│            │  (.NET 8)   │            │  Process    │         │
│  │  Port: 3000 │            │  Port: 8080 │            │  (Background│         │
│  └─────────────┘            └──────┬──────┘            │   Jobs)     │         │
│                                    │                    └──────┬──────┘         │
│                                    │                           │               │
│         ┌──────────────────────────┼───────────────────────────┘               │
│         │                          │                                           │
│         ▼                          ▼                                           │
│  ┌─────────────┐           ┌─────────────┐                                    │
│  │  MQTT       │           │  Adapter    │                                    │
│  │  Broker     │           │  Host       │                                    │
│  │  (Mosquitto)│           │  (.NET 8)   │                                    │
│  └─────────────┘           └──────┬──────┘                                    │
│                                   │                                            │
│                    ┌──────────────┼──────────────┐                             │
│                    │              │              │                             │
│                    ▼              ▼              ▼                             │
│             ┌──────────┐  ┌──────────┐  ┌──────────┐                          │
│             │ IsatPhone│  │ Iridium  │  │ Future   │                          │
│             │ Adapter  │  │ Adapter  │  │ Adapters │                          │
│             └──────────┘  └──────────┘  └──────────┘                          │
│                                                                                 │
│  ┌─────────────────────────────────────────────────────────────────────────────┐ │
│  │                         Shared Infrastructure                                │ │
│  │                                                                             │ │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐    │ │
│  │  │PostgreSQL│  │TimescaleDB│  │  Redis   │  │RabbitMQ  │  │ MinIO    │    │ │
│  │  │  (IAM,   │  │(Telemetry│  │ (Cache,  │  │(Events,  │  │ (Files,  │    │ │
│  │  │  Config) │  │  Series) │  │  PubSub) │  │  Queues) │  │  FW)     │    │ │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘  └──────────┘    │ │
│  └─────────────────────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────────────────────┘
```

### Container Responsibilities

| Container | Technology | Responsibility |
|-----------|-----------|----------------|
| **Web App** | React 18, TypeScript, Vite | User interface, dashboards, maps, workflows |
| **API Server** | .NET 8, ASP.NET Core | REST/GraphQL/gRPC API, business logic |
| **Worker Process** | .NET 8, Background Services | Telemetry processing, alarm evaluation, rollups |
| **Adapter Host** | .NET 8, Plugin System | Device adapter lifecycle, protocol translation |
| **MQTT Broker** | Mosquitto / RabbitMQ MQTT | Device communication (MQTT protocol) |
| **PostgreSQL** | PostgreSQL 16 | Relational data (IAM, config, devices, alarms) |
| **TimescaleDB** | TimescaleDB (PG extension) | Time-series telemetry data |
| **Redis** | Redis 7 | Caching, real-time pub/sub, session store |
| **RabbitMQ** | RabbitMQ 3.13 | Event bus, async messaging, command queues |
| **MinIO** | MinIO | Object storage (firmware, reports, attachments) |

## 6.3 Component Diagram (Level 3) — API Server

```
┌───────────────────────────────────────────────────────────────────────┐
│                          API SERVER                                    │
│                          (.NET 8)                                      │
│                                                                       │
│  ┌───────────────────────────────────────────────────────────────────┐ │
│  │                     Presentation Layer                             │ │
│  │                                                                   │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐            │ │
│  │  │REST      │ │GraphQL   │ │WebSocket │ │gRPC      │            │ │
│  │  │Controllers│ │Schema    │ │Handler   │ │Services  │            │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘            │ │
│  │                                                                   │ │
│  │  ┌──────────────────────────────────────────────────────────┐    │ │
│  │  │  Middleware Pipeline                                       │    │ │
│  │  │  • Authentication (JWT/OAuth2)                            │    │ │
│  │  │  • Authorization (RBAC/ABAC)                              │    │ │
│  │  │  • Rate Limiting                                          │    │ │
│  │  │  • Request Validation                                     │    │ │
│  │  │  • Correlation ID Injection                               │    │ │
│  │  │  • Error Handling                                         │    │ │
│  │  │  • Audit Logging                                          │    │ │
│  │  └──────────────────────────────────────────────────────────┘    │ │
│  └───────────────────────────────────────────────────────────────────┘ │
│                                                                       │
│  ┌───────────────────────────────────────────────────────────────────┐ │
│  │                     Application Layer                              │ │
│  │                                                                   │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐            │ │
│  │  │Command   │ │Query     │ │Event     │ │Domain    │            │ │
│  │  │Handlers  │ │Handlers  │ │Handlers  │ │Services  │            │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘            │ │
│  │                                                                   │ │
│  │  ┌──────────────────────────────────────────────────────────┐    │ │
│  │  │  Cross-Cutting Concerns                                   │    │ │
│  │  │  • Caching (Redis)                                        │    │ │
│  │  │  • Validation (FluentValidation)                          │    │ │
│  │  │  • Mapping (AutoMapper / Mapster)                         │    │ │
│  │  │  • Unit of Work                                           │    │ │
│  │  └──────────────────────────────────────────────────────────┘    │ │
│  └───────────────────────────────────────────────────────────────────┘ │
│                                                                       │
│  ┌───────────────────────────────────────────────────────────────────┐ │
│  │                      Domain Layer                                  │ │
│  │                                                                   │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐            │ │
│  │  │Entities  │ │Value     │ │Domain    │ │Domain    │            │ │
│  │  │          │ │Objects   │ │Events    │ │Services  │            │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘            │ │
│  └───────────────────────────────────────────────────────────────────┘ │
│                                                                       │
│  ┌───────────────────────────────────────────────────────────────────┐ │
│  │                   Infrastructure Layer                             │ │
│  │                                                                   │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐            │ │
│  │  │PostgreSQL│ │Redis     │ │RabbitMQ  │ │MinIO     │            │ │
│  │  │Repository│ │Cache     │ │EventBus  │ │FileStore │            │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘            │ │
│  │                                                                   │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐            │ │
│  │  │OpenTel   │ │Email     │ │HTTP      │ │LDAP      │            │ │
│  │  │Exporter  │ │Provider  │ │Client    │ │Client    │            │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘            │ │
│  └───────────────────────────────────────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────────┘
```

## 6.4 Component Diagram (Level 3) — Adapter Host

> Updated for Sprint 3 — Device Adapter Framework v1.0

```
┌───────────────────────────────────────────────────────────────────────────────┐
│                              ADAPTER HOST                                      │
│                              (.NET 8)                                          │
│                                                                               │
│  ┌─────────────────────────────────────────────────────────────────────────┐  │
│  │                        Adapter Framework                                │  │
│  │                                                                         │  │
│  │  ┌─────────────────────────────────────────────────────────────────┐   │  │
│  │  │  Core Interfaces (Ports)                                         │   │  │
│  │  │                                                                  │   │  │
│  │  │  IDeviceAdapter                                                  │   │  │
│  │  │  ├── InitializeAsync(config, ct) → AdapterInitResult            │   │  │
│  │  │  ├── ConnectAsync(ct) → AdapterHealth                            │   │  │
│  │  │  ├── DisconnectAsync(ct) → Task                                  │   │  │
│  │  │  ├── ExecuteCommandAsync(cmd, ct) → CommandResult                │   │  │
│  │  │  ├── SubscribeTelemetryAsync(ct) → IAsyncEnumerable<TelemEvent> │   │  │
│  │  │  ├── GetHealth() → AdapterHealth                                 │   │  │
│  │  │  └── GetCapabilities() → AdapterCapabilities                     │   │  │
│  │  │                                                                  │   │  │
│  │  │  IAdapterRegistry                                                │   │  │
│  │  │  ├── RegisterAsync / UnregisterAsync                             │   │  │
│  │  │  ├── GetByIdAsync / GetByDeviceTypeAsync                         │   │  │
│  │  │  ├── ListAsync / ListHealthyAsync                                │   │  │
│  │  │  └── EnableAsync / DisableAsync / RestartAsync                   │   │  │
│  │  │                                                                  │   │  │
│  │  │  ICommandDispatcher                                              │   │  │
│  │  │  ├── DispatchAsync(cmd, ct) → CommandResult                      │   │  │
│  │  │  ├── DispatchBatchAsync(cmds, ct) → List<CommandResult>          │   │  │
│  │  │  └── CancelAsync / GetStatusAsync / GetHistoryAsync              │   │  │
│  │  │                                                                  │   │  │
│  │  │  ITelemetryIngestionService                                      │   │  │
│  │  │  ├── IngestAsync(point, ct) / IngestBatchAsync(points, ct)      │   │  │
│  │  │  ├── ValidateAsync(point) / NormalizeAsync(raw)                  │   │  │
│  │  │  └── GetLatestAsync(deviceId, metric)                            │   │  │
│  │  │                                                                  │   │  │
│  │  │  IConnection                                                     │   │  │
│  │  │  ├── ConnectAsync / DisconnectAsync                              │   │  │
│  │  │  ├── SendAsync / ReceiveAsync / SendReceiveAsync                 │   │  │
│  │  │  └── OnDataReceived / OnConnectionLost events                    │   │  │
│  │  └─────────────────────────────────────────────────────────────────┘   │  │
│  │                                                                         │  │
│  │  ┌──────────────┐ ┌──────────────┐ ┌──────────────┐ ┌──────────────┐  │  │
│  │  │   Adapter    │ │   Command    │ │  Telemetry   │ │   Adapter    │  │  │
│  │  │   Registry   │ │  Dispatcher  │ │  Ingestion   │ │   Lifecycle  │  │  │
│  │  │              │ │              │ │   Service    │ │   Service    │  │  │
│  │  │ • Register   │ │ • Validate   │ │ • Normalize  │ │ • State Mgmt │  │  │
│  │  │ • Route      │ │ • Authorize  │ │ • Validate   │ │ • Health Mon │  │  │
│  │  │ • Health     │ │ • Execute    │ │ • Store      │ │ • Recovery   │  │  │
│  │  │ • Config     │ │ • Retry      │ │ • Enrich     │ │ • Hot-swap   │  │  │
│  │  └──────────────┘ └──────────────┘ └──────────────┘ └──────────────┘  │  │
│  │                                                                         │  │
│  │  ┌──────────────┐ ┌──────────────┐ ┌──────────────┐ ┌──────────────┐  │  │
│  │  │  Capability  │ │  Connection  │ │   Circuit    │ │   Adapter    │  │  │
│  │  │  Discovery   │ │    Pool      │ │   Breaker    │ │  Test Harness│  │  │
│  │  │              │ │              │ │              │ │              │  │  │
│  │  │ • Declare    │ │ • TCP        │ │ • Failure    │ │ • Contract   │  │  │
│  │  │ • Match      │ │ • UDP        │ │   Threshold  │ │ • Simulation │  │  │
│  │  │ • Runtime    │ │ • MQTT       │ │ • Recovery   │ │ • Performance│  │  │
│  │  │   Changes    │ │ • SSH        │ │ • Half-Open  │ │ • Baseline   │  │  │
│  │  └──────────────┘ └──────────────┘ └──────────────┘ └──────────────┘  │  │
│  └─────────────────────────────────────────────────────────────────────────┘  │
│                                                                               │
│  ┌─────────────────────────────────────────────────────────────────────────┐  │
│  │                      Loaded Adapters (Runtime)                           │  │
│  │                                                                         │  │
│  │  ┌──────────────────┐  ┌──────────────────┐  ┌──────────────────┐     │  │
│  │  │  IsatPhone       │  │  IsatDock        │  │  Iridium         │     │  │
│  │  │  Adapter         │  │  Adapter         │  │  Adapter         │     │  │
│  │  │                  │  │                  │  │                  │     │  │
│  │  │  MQTT Connection │  │  MQTT Connection │  │  TCP Connection  │     │  │
│  │  │  AT Commands     │  │  SIP Protocol    │  │  ISU Protocol    │     │  │
│  │  │  Telemetry Parser│  │  Voice Handler   │  │  SBD Handler    │     │  │
│  │  │  Command Transl. │  │  Recording       │  │  Data Parser    │     │  │
│  │  └──────────────────┘  └──────────────────┘  └──────────────────┘     │  │
│  │                                                                         │  │
│  │  ┌──────────────────┐  ┌──────────────────┐  ┌──────────────────┐     │  │
│  │  │  AudioCodes      │  │  Cisco           │  │  Mikrotik        │     │  │
│  │  │  Adapter         │  │  Adapter         │  │  Adapter         │     │  │
│  │  │                  │  │                  │  │                  │     │  │
│  │  │  REST + SIP      │  │  NETCONF + SNMP  │  │  REST + SNMP    │     │  │
│  │  └──────────────────┘  └──────────────────┘  └──────────────────┘     │  │
│  └─────────────────────────────────────────────────────────────────────────┘  │
│                                                                               │
│  ┌─────────────────────────────────────────────────────────────────────────┐  │
│  │                    Connection Types                                      │  │
│  │                                                                         │  │
│  │  ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐     │  │
│  │  │ TCP  │ │ UDP  │ │ MQTT │ │ SSH  │ │ REST │ │Serial│ │SIP   │     │  │
│  │  └──────┘ └──────┘ └──────┘ └──────┘ └──────┘ └──────┘ └──────┘     │  │
│  └─────────────────────────────────────────────────────────────────────────┘  │
└───────────────────────────────────────────────────────────────────────────────┘
```

### Adapter Host Responsibilities

| Component | Responsibility |
|-----------|---------------|
| **Adapter Registry** | Manages adapter lifecycle, routing, health monitoring |
| **Command Dispatcher** | Validates, authorizes, dispatches commands with retry |
| **Telemetry Ingestion** | Normalizes, validates, stores, and routes telemetry |
| **Adapter Lifecycle Service** | Background service managing state machine |
| **Capability Discovery** | Runtime capability matching and validation |
| **Connection Pool** | Manages device connections with pooling |
| **Circuit Breaker** | Prevents cascade failures from broken adapters |
| **Adapter Test Harness** | Contract tests for adapter certification |

## 6.5 Dynamic Diagram — Device Telemetry Flow

```
┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐
│  Device  │    │  MQTT    │    │ Adapter  │    │Event Bus │    │ Telemetry│
│(IsatPhone)   │  Broker  │    │  Host    │    │          │    │ Handler  │
└────┬─────┘    └────┬─────┘    └────┬─────┘    └────┬─────┘    └────┬─────┘
     │               │               │               │               │
     │  1. Publish   │               │               │               │
     │  telemetry    │               │               │               │
     │──────────────►│               │               │               │
     │               │  2. Forward   │               │               │
     │               │  MQTT message │               │               │
     │               │──────────────►│               │               │
     │               │               │               │               │
     │               │               │ 3. Parse &    │               │
     │               │               │ normalize     │               │
     │               │               │──────────┐    │               │
     │               │               │◄─────────┘    │               │
     │               │               │               │               │
     │               │               │ 4. Publish    │               │
     │               │               │ TelemetryIngested event       │
     │               │               │──────────────►│               │
     │               │               │               │               │
     │               │               │               │ 5. Route to   │
     │               │               │               │ handler       │
     │               │               │               │──────────────►│
     │               │               │               │               │
     │               │               │               │               │ 6. Validate
     │               │               │               │               │ & store
     │               │               │               │               │──────────┐
     │               │               │               │               │◄─────────┘
     │               │               │               │               │
     │               │               │               │               │ 7. Emit
     │               │               │               │               │ metrics
     │               │               │               │               │──────────┐
     │               │               │               │               │◄─────────┘
     │               │               │               │               │
```

## 6.6 Dynamic Diagram — Command Execution

```
┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐
│   User   │    │   API    │    │ Command  │    │ Adapter  │    │  Device  │
│(Dashboard)   │  Server  │    │ Service  │    │  Host    │    │(IsatPhone)    │
└────┬─────┘    └────┬─────┘    └────┬─────┘    └────┬─────┘    └────┬─────┘
     │               │               │               │               │
     │  1. POST      │               │               │               │
     │  /commands    │               │               │               │
     │──────────────►│               │               │               │
     │               │               │               │               │
     │               │ 2. Validate   │               │               │
     │               │ & authorize   │               │               │
     │               │──────────┐    │               │               │
     │               │◄─────────┘    │               │               │
     │               │               │               │               │
     │               │ 3. Create     │               │               │
     │               │ Command       │               │               │
     │               │──────────────►│               │               │
     │               │               │               │               │
     │               │               │ 4. Dispatch   │               │
     │               │               │ to adapter    │               │
     │               │               │──────────────►│               │
     │               │               │               │               │
     │               │               │               │ 5. Translate  │
     │               │               │               │ & send to     │
     │               │               │               │ device        │
     │               │               │               │──────────────►│
     │               │               │               │               │
     │               │               │               │ 6. Response   │
     │               │               │               │◄──────────────│
     │               │               │               │               │
     │               │               │ 7. Command    │               │
     │               │               │ Completed     │               │
     │               │               │◄──────────────│               │
     │               │               │               │               │
     │               │ 8. Return     │               │               │
     │               │ result        │               │               │
     │◄──────────────│               │               │               │
     │               │               │               │               │
```

## 6.7 Dynamic Diagram — Alarm Correlation

```
┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐
│ Adapter  │    │ Event    │    │ Alarm    │    │Correlation   │ Incident │
│ Host     │    │ Bus      │    │ Evaluator│    │ Engine   │    │ Service  │
└────┬─────┘    └────┬─────┘    └────┬─────┘    └────┬─────┘    └────┬─────┘
     │               │               │               │               │
     │ 1. Telemetry  │               │               │               │
     │ with anomaly  │               │               │               │
     │──────────────►│               │               │               │
     │               │               │               │               │
     │               │ 2. Route      │               │               │
     │               │ TelemetryIngested             │               │
     │               │──────────────►│               │               │
     │               │               │               │               │
     │               │               │ 3. Evaluate   │               │
     │               │               │ alarm rules   │               │
     │               │               │──────────┐    │               │
     │               │               │◄─────────┘    │               │
     │               │               │               │               │
     │               │               │ 4. AlarmRaised│               │
     │               │               │──────────────►│               │
     │               │               │               │               │
     │               │               │               │ 5. Check      │
     │               │               │               │ correlation   │
     │               │               │               │ rules         │
     │               │               │               │──────────┐    │
     │               │               │               │◄─────────┘    │
     │               │               │               │               │
     │               │               │               │ 6. If ≥3      │
     │               │               │               │ alarms in 5min│
     │               │               │               │ → create      │
     │               │               │               │ incident      │
     │               │               │               │──────────────►│
     │               │               │               │               │
     │               │               │               │               │ 7. Create
     │               │               │               │               │ incident
     │               │               │               │               │──────────┐
     │               │               │               │               │◄─────────┘
```
