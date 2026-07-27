# Engineering Handbook

**ETOP — Enterprise Telecom Observability Platform**
**Version:** 0.7.1
**Last Updated:** 2026-07-14

---

## 1. Product Vision

ETOP is an enterprise-grade platform for monitoring, managing, and operating satellite communication devices. It provides:

- **Device Management:** Register, configure, and monitor satellite devices
- **Telemetry Pipeline:** Ingest, process, and store device telemetry in real-time
- **Command Execution:** Send AT commands and track command history
- **Incident Management:** Automatic detection and tracking of operational incidents
- **Dashboard:** Real-time visualization of device status, signal quality, and incidents

**Target Users:** Network Operations Center (NOC) operators, DevOps engineers, satellite communication technicians

**Current Phase:** Internal Pilot (v0.7.1)

---

## 2. Architecture Overview

ETOP follows **Clean Architecture** with **Domain-Driven Design (DDD)**, **CQRS**, and **Event-Driven** patterns.

### High-Level Architecture

```
┌─────────────────────────────────────────────────────────┐
│                    Client Layer                          │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐     │
│  │   React     │  │   Mobile    │  │   CLI       │     │
│  │  Dashboard  │  │     App     │  │   Tools     │     │
│  └─────────────┘  └─────────────┘  └─────────────┘     │
└─────────────────────────────────────────────────────────┘
                          │
                          ▼
┌─────────────────────────────────────────────────────────┐
│                    API Layer                             │
│  ┌─────────────────────────────────────────────────┐   │
│  │              ASP.NET Core Web API                │   │
│  │  • Controllers  • Middleware  • Filters          │   │
│  └─────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────┘
                          │
                          ▼
┌─────────────────────────────────────────────────────────┐
│                Application Layer                         │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐     │
│  │   Commands  │  │   Queries   │  │   Events    │     │
│  │  (CQRS)     │  │  (CQRS)     │  │  (Domain)   │     │
│  └─────────────┘  └─────────────┘  └─────────────┘     │
└─────────────────────────────────────────────────────────┘
                          │
                          ▼
┌─────────────────────────────────────────────────────────┐
│                 Infrastructure Layer                     │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐     │
│  │ PostgreSQL  │  │    Redis    │  │  RabbitMQ   │     │
│  │ +TimescaleDB│  │   Cache     │  │   Events    │     │
│  └─────────────┘  └─────────────┘  └─────────────┘     │
└─────────────────────────────────────────────────────────┘
                          │
                          ▼
┌─────────────────────────────────────────────────────────┐
│                 Device Adapter Layer                     │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐     │
│  │  IsatPhone  │  │    Mock     │  │   Future    │     │
│  │   Adapter   │  │   Adapter   │  │  Adapters   │     │
│  └─────────────┘  └─────────────┘  └─────────────┘     │
└─────────────────────────────────────────────────────────┘
```

---

## 3. Bounded Contexts

ETOP is divided into bounded contexts following DDD principles:

| Bounded Context | Responsibility | Key Entities |
|-----------------|----------------|--------------|
| **Identity & Access** | Authentication, authorization, users | User, Role, Permission |
| **Organization** | Multi-tenant organization management | Organization, Tenant |
| **Device Management** | Device registration, configuration, status | Device, DeviceStatus |
| **Adapter Runtime** | Device adapter execution, lifecycle | Adapter, AdapterInstance |
| **Telemetry** | Signal quality, device metrics ingestion | TelemetryStream, SignalQuality |
| **Commands** | AT command execution and tracking | Command, CommandResult |
| **Incidents** | Incident detection and management | Incident, IncidentStatus |
| **Notifications** | Alert delivery (console, webhook) | Notification, NotificationChannel |

### Context Map

```
Identity & Access ──────┐
                        │
Organization ───────────┤
                        │
Device Management ──────┼────── Core Context
                        │
Adapter Runtime ────────┤
                        │
Telemetry ──────────────┤
                        │
Commands ───────────────┤
                        │
Incidents ──────────────┘
                        │
Notifications ──────────┘
```

---

## 4. Clean Architecture

### Layers

| Layer | Responsibility | Dependencies |
|-------|----------------|--------------|
| **Domain** | Business rules, entities, value objects | None |
| **Application** | Use cases, interfaces, DTOs | Domain |
| **Infrastructure** | External concerns, persistence, messaging | Application, Domain |
| **API** | HTTP endpoints, request/response | Application |
| **Worker** | Background services, scheduled tasks | Application, Infrastructure |

### Dependency Rule

Dependencies point inward only. Domain has no dependencies on outer layers.

```
Domain ← Application ← Infrastructure ← API/Worker
```

### Key Principles

- **Domain:** Pure business logic, no infrastructure references
- **Application:** Defines ports (interfaces), no implementation details
- **Infrastructure:** Implements ports, handles external concerns
- **API:** Thin controllers, delegates to Application layer

---

## 5. Domain-Driven Design (DDD)

### Strategic Patterns

| Pattern | Application in ETOP |
|---------|---------------------|
| **Bounded Contexts** | Each module is a bounded context |
| **Context Map** | Defines relationships between contexts |
| **Ubiquitous Language** | Consistent terminology across codebase |

### Tactical Patterns

| Pattern | Application in ETOP |
|---------|---------------------|
| **Entities** | Device, User, Organization, Incident |
| **Value Objects** | TelemetryValue, SignalQuality, RSSI |
| **Aggregates** | Device (root), Organization (root) |
| **Domain Events** | TelemetryReceived, CommandCompleted, IncidentCreated |
| **Repositories** | Interface in Application, implementation in Infrastructure |
| **Domain Services** | RuleEvaluator, TelemetryIngestionPipeline |

### Aggregate Design Rules

1. One aggregate per transaction
2. Reference other aggregates by ID only
3. Enforce invariants within aggregate boundary
4. Use domain events for cross-aggregate communication

---

## 6. Command Query Responsibility Segregation (CQRS)

### Commands (Write Side)

```
Controller → Command Handler → Domain → Repository → Database
```

| Component | Location |
|-----------|----------|
| Commands | `Application/Commands/` |
| Handlers | `Application/Commands/Handlers/` |
| Domain Logic | `Domain/Entities/` |
| Repository Interface | `Application/Ports/` |
| Repository Impl | `Infrastructure/Persistence/` |

### Queries (Read Side)

```
Controller → Query Handler → Read Model → Database
```

| Component | Location |
|-----------|----------|
| Queries | `Application/Queries/` |
| Handlers | `Application/Queries/Handlers/` |
| Read Models | `Application/ReadModels/` |
| Query Service | `Infrastructure/Services/` |

### When to Use CQRS

| Operation | Side | Example |
|-----------|------|---------|
| Create | Command | RegisterDevice |
| Update | Command | UpdateDeviceStatus |
| Delete | Command | RemoveDevice |
| Read | Query | GetDeviceById |
| List | Query | ListDevices |
| Aggregate | Query | GetDashboardSummary |

---

## 7. Event-Driven Architecture

### Domain Events

| Event | Trigger | Handler |
|-------|---------|---------|
| TelemetryReceived | Device sends telemetry | TelemetryReceivedHandler |
| TelemetryInvalid | Invalid telemetry data | TelemetryInvalidHandler |
| CommandCompleted | AT command succeeds | CommandCompletedHandler |
| CommandFailed | AT command fails | CommandFailedHandler |
| AdapterHealthChanged | Adapter status changes | AdapterHealthChangedHandler |

### Event Flow

```
Domain Event → Event Bus → Event Handler → Side Effect
```

### Event Storage

| Store | Purpose |
|-------|---------|
| PostgreSQL | Primary event store |
| Redis | Event caching |
| RabbitMQ | Event distribution (future) |

---

## 8. Plugin Architecture

### Device Adapter Framework

ETOP uses a plugin architecture for device adapters:

```
┌─────────────────────────────────────────┐
│           Adapter Runtime               │
│  ┌─────────────────────────────────┐   │
│  │         IDeviceAdapter          │   │
│  │  • Connect()                    │   │
│  │  • Disconnect()                 │   │
│  │  • SendCommand()                │   │
│  │  • GetTelemetry()               │   │
│  │  • GetHealth()                  │   │
│  └─────────────────────────────────┘   │
│                    │                     │
│    ┌───────────────┼───────────────┐   │
│    │               │               │   │
│    ▼               ▼               ▼   │
│ ┌─────────┐  ┌─────────┐  ┌─────────┐ │
│ │IsatPhone│  │  Mock   │  │ Future  │ │
│ │ Adapter │  │ Adapter │  │ Adapters│ │
│ └─────────┘  └─────────┘  └─────────┘ │
└─────────────────────────────────────────┘
```

### Adapter Contract

```csharp
public interface IDeviceAdapter
{
    Task ConnectAsync(DeviceConnection connection);
    Task DisconnectAsync();
    Task<CommandResult> SendCommandAsync(string command);
    Task<TelemetryStream> GetTelemetryAsync();
    Task<AdapterHealth> GetHealthAsync();
}
```

### Adapter SDK

| Component | Purpose |
|-----------|---------|
| `ETOP.AdapterSDK` | Base classes and interfaces |
| `ETOP.AdapterCertification` | Validation and certification |
| `ETOP.MockAdapter` | Testing reference implementation |
| `ETOP.IsatPhoneAdapter` | Production Beam IsatDock adapter |

---

## 9. Development Conventions

### Code Style

| Convention | Standard |
|------------|----------|
| Language | C# 12 |
| Framework | .NET 8 |
| Naming | PascalCase for public, _camelCase for private |
| Files | One class per file |
| Namespaces | Match folder structure |

### Project Structure

```
src/
├── ETOP.Domain/                    # Domain layer
│   ├── Entities/                   # Domain entities
│   ├── ValueObjects/               # Value objects
│   └── Events/                     # Domain events
├── ETOP.Application/               # Application layer
│   ├── Commands/                   # CQRS commands
│   ├── Queries/                    # CQRS queries
│   ├── Ports/                      # Interfaces (ports)
│   └── ReadModels/                 # Read models
├── ETOP.Infrastructure/            # Infrastructure layer
│   ├── Persistence/                # EF Core, configurations
│   ├── Services/                   # Service implementations
│   └── EventHandlers/              # Event handlers
├── ETOP.API/                       # API layer
│   ├── Controllers/                # HTTP controllers
│   └── Middleware/                 # Request pipeline
├── ETOP.Worker/                    # Background services
└── ETOP.Tests/                     # Tests
    ├── Unit/                       # Unit tests
    ├── Architecture/               # Architecture tests
    └── Integration/                # Integration tests
```

### Naming Conventions

| Element | Convention | Example |
|---------|-----------|---------|
| Class | PascalCase | `DeviceService` |
| Interface | I + PascalCase | `IDeviceService` |
| Method | PascalCase | `GetDeviceById()` |
| Property | PascalCase | `DeviceId` |
| Parameter | camelCase | `deviceId` |
| Private field | _camelCase | `_deviceRepository` |
| Constant | PascalCase | `MaxRetryCount` |
| Enum | PascalCase | `DeviceStatus.Online` |
| Namespace | PascalCase | `ETOP.Application.Devices` |
| File | Match class name | `DeviceService.cs` |

---

## 10. Testing Conventions

### Test Pyramid

```
        ╱╲
       ╱  ╲
      ╱ E2E╲
     ╱──────╲
    ╱Integration╲
   ╱──────────────╲
  ╱     Unit       ╲
 ╱──────────────────╲
```

### Test Categories

| Category | Framework | Count | Purpose |
|----------|-----------|-------|---------|
| Unit Tests | xUnit | 160 | Business logic validation |
| Architecture Tests | xUnit + TngTech.ArchUnitNET | 17 | Architecture compliance |
| Integration Tests | xUnit + WebApplicationFactory | 8 | API endpoint validation |

### Test Naming Convention

```csharp
[Fact]
public void MethodName_Scenario_ExpectedResult()
{
    // Arrange
    // Act
    // Assert
}
```

### Test Organization

```
ETOP.Tests/
├── Unit/
│   ├── Domain/
│   ├── Application/
│   └── Infrastructure/
├── Architecture/
│   ├── CleanArchitectureTests.cs
│   ├── NamingConventionTests.cs
│   └── DependencyTests.cs
└── Integration/
    ├── CustomWebApplicationFactory.cs
    └── HealthCheckTests.cs
```

### Running Tests

```bash
# All tests
dotnet test

# Unit tests only
dotnet test --filter Category=Unit

# Architecture tests only
dotnet test --filter Category=Architecture

# Integration tests only
dotnet test --filter Category=Integration

# With coverage
dotnet test /p:CollectCoverage=true
```

---

## 11. Documentation Conventions

### Documentation Structure

```
architecture/
├── handbook/           # Architecture Handbook
├── catalogs/           # Event catalog, API catalog
├── decisions/          # Architecture Decision Records (ADRs)
├── governance/         # Product Governance Framework
├── pilot/              # Pilot documentation
├── releases/           # Release documentation
└── training/           # Training materials
```

### Documentation Standards

| Document | Location | Format |
|----------|----------|--------|
| Architecture Handbook | `architecture/handbook/` | Markdown |
| ADRs | `architecture/decisions/` | Markdown template |
| Event Catalog | `architecture/catalogs/` | Markdown |
| API Docs | Auto-generated | OpenAPI/Swagger |
| Changelog | `CHANGELOG.md` | Keep-a-Changelog |
| README | `README.md` | Markdown |

### When to Document

| Situation | Required Documentation |
|-----------|----------------------|
| New component | Architecture Handbook section |
| New event | Event Catalog entry |
| Architecture decision | ADR |
| New endpoint | API documentation |
| Bug fix | CHANGELOG entry |
| New feature | CHANGELOG + Handbook |
| Process change | Governance document |

---

## 12. Quality Standards

### Code Quality

| Metric | Target |
|--------|--------|
| Test Coverage | > 80% |
| Architecture Tests | 100% passing |
| Code Review | Required for all PRs |
| Static Analysis | No warnings |
| Security Scan | No vulnerabilities |

### Documentation Quality

| Metric | Target |
|--------|--------|
| Completeness | All components documented |
| Accuracy | Matches implementation |
| Timeliness | Updated with changes |
| Clarity | Understandable by new team member |

---

## 13. Tools and Technologies

### Development Stack

| Category | Technology | Version |
|----------|-----------|---------|
| Language | C# | 12 |
| Framework | .NET | 8.0 |
| Database | PostgreSQL | 16 |
| Time Series | TimescaleDB | Latest |
| Cache | Redis | 7 |
| Message Broker | RabbitMQ | 3.x |
| Frontend | React | 18 |
| TypeScript | TypeScript | 5.x |
| Build Tool | Vite | 5.x |
| State Management | TanStack Query | 5.x |
| Charts | Recharts | 2.x |

### Development Tools

| Tool | Purpose |
|------|---------|
| Visual Studio / Rider | IDE |
| VS Code | Frontend development |
| Docker Desktop | Containerization |
| pgAdmin | Database management |
| Postman | API testing |
| Git | Version control |

---

## 14. Security Standards

### Authentication

| Aspect | Standard |
|--------|----------|
| Protocol | JWT Bearer |
| Token Storage | localStorage (client) |
| Key Management | Environment variable |
| Expiry | Configurable |
| Validation | Signature + expiry check |

### Authorization

| Aspect | Standard |
|--------|----------|
| Model | Role-based + Tenant isolation |
| Endpoints | `[Authorize]` attribute |
| Data | Tenant-scoped queries |

### Secrets Management

| Secret | Storage |
|--------|---------|
| JWT Key | Environment variable |
| Database Password | Environment variable |
| API Keys | Environment variable |
| Connection Strings | Environment variable |

**Never commit secrets to source control.**

---

## 15. Performance Standards

### Targets

| Metric | Target |
|--------|--------|
| API Response Time | < 200ms (p95) |
| Telemetry Ingestion Latency | < 5 seconds |
| Incident Detection Time | < 30 seconds |
| Dashboard Load Time | < 2 seconds |
| API Uptime | > 99.9% |

### Monitoring

| Tool | Purpose |
|------|---------|
| `/health` | Health check |
| `/metrics` | Prometheus metrics |
| Structured Logging | Request tracing |
| X-Request-Id | Request correlation |

---

**Document Control**

| Version | Date | Author | Changes |
|---------|------|--------|---------|
| 1.0 | 2026-07-14 | ETOP Team | Initial version |
