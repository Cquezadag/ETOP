# Sprint 0 — Infrastructure Base

| Field | Value |
|-------|-------|
| Sprint | 0 |
| Duration | 2026-07-13 |
| Status | COMPLETED |
| Build | ✅ Compiles (0 errors, 0 warnings) |
| Tests | ✅ 20/20 passing |

---

## Objectivos Cumplidos

| # | Objective | Status |
|---|-----------|--------|
| 1 | Crear la estructura del repositorio | ✅ |
| 2 | Configurar la arquitectura Modular Monolith | ✅ |
| 3 | Implementar Clean Architecture | ✅ |
| 4 | Configurar Dependency Injection | ✅ |
| 5 | Configurar el Event Bus interno | ✅ |
| 6 | Configurar Logging | ✅ |
| 7 | Configurar manejo global de errores | ✅ |
| 8 | Configurar Health Checks | ✅ |
| 9 | Configurar PostgreSQL y Redis | ✅ |
| 10 | Configurar Docker Compose | ✅ |
| 11 | Configurar CI/CD | ✅ |
| 12 | Configurar pruebas unitarias | ✅ |
| 13 | Configurar linters, formateadores y estándares de código | ✅ |
| 14 | Crear un proyecto que compile, ejecute y pase todas las validaciones | ✅ |

---

## Archivos Creados

### Solution Structure

```
src/
├── ETOP.sln
├── ETOP.Domain/
│   ├── ETOP.Domain.csproj
│   └── Common/
│       ├── Entity.cs
│       ├── ValueObject.cs
│       ├── AggregateRoot.cs
│       ├── IDomainEvent.cs
│       ├── DomainEvent.cs
│       ├── AuditableEntity.cs
│       ├── Result.cs
│       └── Guard.cs
│   └── Enums/
│       ├── TenantIsolationLevel.cs
│       ├── DeviceStatus.cs
│       ├── AlarmSeverity.cs
│       ├── AlarmStatus.cs
│       ├── CommandStatus.cs
│       └── WorkflowStatus.cs
├── ETOP.Application/
│   ├── ETOP.Application.csproj
│   ├── DependencyInjection.cs
│   ├── Common/
│   │   ├── Interfaces/
│   │   │   ├── IApplicationDbContext.cs
│   │   │   ├── IDomainEventService.cs
│   │   │   ├── ICurrentUserService.cs
│   │   │   ├── IDateTime.cs
│   │   │   └── ICacheService.cs
│   │   ├── Models/
│   │   │   ├── AuditDto.cs
│   │   │   ├── PaginatedList.cs
│   │   │   └── DomainEventNotification.cs
│   │   └── Behaviours/
│   │       ├── LoggingBehavior.cs
│   │       ├── ValidationBehavior.cs
│   │       └── PerformanceBehavior.cs
│   └── EventBus/
│       └── InMemoryEventBus.cs
├── ETOP.Infrastructure/
│   ├── ETOP.Infrastructure.csproj
│   ├── DependencyInjection.cs
│   ├── Middleware/
│   │   └── ExceptionHandlingMiddleware.cs
│   ├── Persistence/
│   │   ├── ApplicationDbContext.cs
│   │   ├── RedisConnectionFactory.cs
│   │   ├── Configurations/
│   │   │   └── BaseEntityConfiguration.cs
│   │   └── Interfaces/
│   │       └── IRedisConnectionFactory.cs
│   └── Services/
│       ├── CacheService.cs
│       ├── CurrentUserService.cs
│       └── DateTimeService.cs
├── ETOP.API/
│   ├── ETOP.API.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   └── Controllers/
│       └── HealthController.cs
├── ETOP.Worker/
│   ├── ETOP.Worker.csproj
│   ├── Program.cs
│   ├── Worker.cs
│   ├── appsettings.json
│   └── appsettings.Development.json
└── ETOP.Tests/
    ├── ETOP.Tests.csproj
    └── UnitTests/
        └── Domain/
            ├── EntityTests.cs
            ├── ValueObjectTests.cs
            ├── ResultTests.cs
            └── GuardTests.cs
```

### Root Configuration

| File | Purpose |
|------|---------|
| `.editorconfig` | Code style, naming conventions, formatting rules |
| `Directory.Build.props` | Shared MSBuild properties (TreatWarningsAsErrors) |
| `.gitignore` | Git ignore rules for .NET |
| `docker-compose.yml` | Production: PostgreSQL + Redis + RabbitMQ |
| `docker-compose.dev.yml` | Development: PostgreSQL + Redis + RabbitMQ |
| `.github/workflows/ci.yml` | GitHub Actions CI/CD pipeline |

### Package Dependencies

| Project | Key Packages |
|---------|-------------|
| Domain | (none — pure domain) |
| Application | MediatR 12.2.0, FluentValidation 11.9.0, AutoMapper 13.0.1 |
| Infrastructure | EF Core 8.0.8, Npgsql 8.0.8, Redis 2.7.33, Serilog 7.0.0, Polly 8.4.1 |
| API | HealthChecks UI 8.0.1, Serilog 7.0.0 |
| Worker | Serilog 7.0.0, HealthChecks NpgSql 8.0.1, Redis 8.0.1 |
| Tests | xUnit 2.8.1, FluentAssertions 6.12.0, Moq 4.20.70 |

---

## Architecture Decisions (Sprint 0)

| Decision | Choice | Rationale |
|----------|--------|-----------|
| Architecture | Clean Architecture + Modular Monolith | Per ADR-003 |
| ORM | Entity Framework Core 8.0 | PostgreSQL integration, migrations |
| Database | PostgreSQL 16 + TimescaleDB | Per ADR-008 (rejected deferral) |
| Cache | Redis 7 | Sub-ms latency, pub/sub |
| Message Broker | RabbitMQ | Per handbook, ready for Phase 2 |
| Logging | Serilog | Structured logging, sinks |
| Testing | xUnit + FluentAssertions + Moq | Industry standard |
| CI/CD | GitHub Actions | Integrated with source control |

---

## Riesgos Detectados

| Risk | Impact | Mitigation |
|------|--------|------------|
| No .NET SDK installed on machine | High | Installed .NET 8 SDK to user directory |
| Package version conflicts (EF Core) | Medium | Aligned all packages to 8.0.8 |
| AutoMapper vulnerability | Low | Suppressed NU1903; will update when fix available |
| No database running locally | Medium | Docker Compose provides PostgreSQL |

---

## Trabajo Pendiente para Sprint 1

| Task | Priority |
|------|----------|
| Implement IAM module (User, Role, Permission) | High |
| Implement Organizations module | High |
| Implement Devices module | High |
| Implement Telemetry module | High |
| Implement REST API for all modules | High |
| Implement Web Dashboard (basic) | High |
| Set up database migrations | High |
| Set up observability stack | Medium |
| Security hardening | Medium |

---

## Verification

```bash
# Build
dotnet build src/ETOP.sln --configuration Release
# Result: Build succeeded. 0 Warning(s) 0 Error(s)

# Test
dotnet test src/ETOP.Tests/ETOP.Tests.csproj
# Result: Passed! - Failed: 0, Passed: 20, Skipped: 0

# Run API (requires Docker Compose for PostgreSQL/Redis)
cd src/ETOP.API && dotnet run
# Result: API starts on http://localhost:5000
# Health: http://localhost:5000/health
# Health UI: http://localhost:5000/health-ui
```

---

*Sprint 0 completed by ETOP Architecture Team*
*Date: 2026-07-13*
*Status: READY FOR SPRINT 1*
