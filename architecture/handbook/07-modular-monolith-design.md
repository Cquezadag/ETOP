# Chapter 7 — Modular Monolith Design

## 7.1 Module Structure

ETOP is a modular monolith where each bounded context is a self-contained module with explicit public interfaces, private internals, and defined integration contracts.

```
ETOP.sln
├── src/
│   ├── ETOP.Core/                          # Domain layer (shared kernel)
│   │   ├── Domain/
│   │   │   ├── Shared/                     # Value objects, base classes
│   │   │   ├── Devices/                    # Device aggregate
│   │   │   ├── Alarms/                     # Alarm aggregate
│   │   │   ├── Commands/                   # Command aggregate
│   │   │   ├── Telemetry/                  # Telemetry aggregate
│   │   │   ├── Incidents/                  # Incident aggregate
│   │   │   ├── Automation/                 # Workflow aggregate
│   │   │   └── ...                         # Other domain objects
│   │   └── Events/                         # Domain event definitions
│   │
│   ├── ETOP.Modules.IAM/                   # IAM Module
│   │   ├── API/                            # Public interface (contracts)
│   │   ├── Application/                    # Use cases, command/query handlers
│   │   ├── Domain/                         # IAM-specific domain (if any)
│   │   ├── Infrastructure/                 # Persistence, external integrations
│   │   └── Module.cs                       # Module registration
│   │
│   ├── ETOP.Modules.Organizations/         # Organizations Module
│   ├── ETOP.Modules.Devices/               # Devices Module
│   ├── ETOP.Modules.Telemetry/             # Telemetry Module
│   ├── ETOP.Modules.Alarms/                # Alarms Module
│   ├── ETOP.Modules.Commands/              # Commands Module
│   ├── ETOP.Modules.Incidents/             # Incidents Module
│   ├── ETOP.Modules.Automation/            # Automation Module
│   ├── ETOP.Modules.Maps/                  # Maps Module
│   ├── ETOP.Modules.Notifications/         # Notifications Module
│   ├── ETOP.Modules.Reports/               # Reports Module
│   ├── ETOP.Modules.DigitalTwin/           # Digital Twin Module
│   ├── ETOP.Modules.Configuration/         # Configuration Module
│   ├── ETOP.Modules.Observability/         # Observability Module
│   ├── ETOP.Modules.AI/                    # AI Module
│   ├── ETOP.Modules.Plugins/               # Plugin Host Module
│   └── ETOP.Modules.Integrations/          # Integrations Module
│
├── src/
│   ├── ETOP.Infrastructure/                # Shared infrastructure implementations
│   │   ├── Persistence/                    # EF Core DbContext, repositories
│   │   ├── EventBus/                       # Internal event bus implementation
│   │   ├── Caching/                        # Redis cache implementation
│   │   ├── Messaging/                      # RabbitMQ implementation
│   │   └── FileStorage/                    # MinIO implementation
│   │
│   ├── ETOP.AdapterHost/                   # Device adapter host process
│   │   ├── Framework/                      # Adapter interfaces, registry
│   │   └── Adapters/                       # Loaded adapter implementations
│   │
│   ├── ETOP.WebApp/                        # React SPA (frontend)
│   │
│   └── ETOP.Api/                           # ASP.NET Core host (composition root)
│       ├── Program.cs                      # Entry point
│       ├── Modules/                        # Module registration
│       └── appsettings.json                # Configuration
│
└── tests/
    ├── ETOP.Core.Tests/
    ├── ETOP.Modules.*.Tests/
    ├── ETOP.IntegrationTests/
    └── ETOP.ArchitectureTests/
```

## 7.2 Module Contract

Every module exposes a **public API** (contract) that other modules consume. Internal details are never exposed.

### Module Interface Pattern

```csharp
// Public API — exposed to other modules
public interface IDeviceService
{
    Task<DeviceDto> GetByIdAsync(DeviceId id, CancellationToken ct);
    Task<IReadOnlyList<DeviceDto>> ListByTenantAsync(TenantId tenantId, CancellationToken ct);
    Task<DeviceId> RegisterAsync(RegisterDeviceCommand command, CancellationToken ct);
}

// Events published by this module
public interface IDeviceEventPublisher
{
    Task PublishDeviceRegisteredAsync(DeviceRegisteredEvent evt, CancellationToken ct);
    Task PublishDeviceStatusChangedAsync(DeviceStatusChangedEvent evt, CancellationToken ct);
}

// Events consumed by this module
public interface IAlarmEventHandler
{
    Task HandleAlarmRaisedAsync(AlarmRaisedEvent evt, CancellationToken ct);
}
```

### Module Registration Pattern

```csharp
// Module.cs — called during application startup
public static class DevicesModule
{
    public static IServiceCollection RegisterModule(this IServiceCollection services)
    {
        // Register public API
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<IDeviceEventPublisher, DeviceEventPublisher>();
        
        // Register event handlers
        services.AddScoped<IEventHandler<AlarmRaisedEvent>, DeviceAlarmEventHandler>();
        
        // Register infrastructure (repositories, etc.)
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        
        // Register module-specific services
        services.AddScoped<HealthScoringService>();
        
        return services;
    }
}
```

## 7.3 Dependency Rules

### Allowed Dependencies

```
┌─────────────────────────────────────────────────────────┐
│  ETOP.Core (Domain)                                      │
│  → No dependencies on any other project                  │
│  → Contains: entities, value objects, domain events,     │
│    domain services interfaces, repository interfaces     │
└─────────────────────────────────────────────────────────┘
          ▲                   ▲                   ▲
          │                   │                   │
┌─────────┴─────────┐ ┌──────┴──────┐ ┌─────────┴─────────┐
│ ETOP.Modules.*    │ │ ETOP.Modules│ │ ETOP.Modules      │
│ .API (Contracts)  │ │ *.Application│ │ *.Infrastructure │
│ → Depends on Core │ │ → Core + API│ │ → Core + API +    │
│                   │ │             │ │   Application     │
└───────────────────┘ └─────────────┘ └───────────────────┘
          ▲                   ▲                   ▲
          │                   │                   │
┌─────────┴───────────────────┴───────────────────┴───────┐
│  ETOP.Api (Composition Root)                             │
│  → References all modules                                │
│  → Calls Module.RegisterModule() for each                │
│  → No business logic here                                │
└─────────────────────────────────────────────────────────┘
```

### Forbidden Dependencies

| Pattern | Rule |
|---------|------|
| Module → Module (direct) | **FORBIDDEN** — use events or shared interfaces |
| Domain → Infrastructure | **FORBIDDEN** — domain is always at the center |
| Infrastructure → Application | **FORBIDDEN** — infrastructure is outermost |
| Module A → Module B API | **FORBIDDEN** — use shared contracts in ETOP.Core |

## 7.4 Inter-Module Communication

### Via Domain Events (Preferred)

```csharp
// Module A publishes
public class DeviceService : IDeviceService
{
    private readonly IEventBus _eventBus;
    
    public async Task<DeviceId> RegisterAsync(RegisterDeviceCommand cmd, CancellationToken ct)
    {
        // ... registration logic ...
        
        await _eventBus.PublishAsync(new DeviceRegisteredEvent
        {
            DeviceId = device.Id,
            TenantId = device.TenantId,
            DeviceTypeId = device.DeviceTypeId,
            Timestamp = Instant.UtcNow()
        }, ct);
        
        return device.Id;
    }
}

// Module B subscribes
public class TelemetryStreamHandler : IEventHandler<DeviceRegisteredEvent>
{
    public async Task HandleAsync(DeviceRegisteredEvent evt, CancellationToken ct)
    {
        // Create telemetry stream for newly registered device
        await _streamService.CreateStreamAsync(evt.DeviceId, ct);
    }
}
```

### Via Shared Contracts (When Events Are Not Appropriate)

```csharp
// In ETOP.Core — shared interface
public interface ITenantContext
{
    TenantId CurrentTenantId { get; }
    bool IsAuthenticated { get; }
}

// Implemented in IAM module, consumed by all modules
public class TenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    // ... implementation ...
}
```

## 7.5 Dependency Matrix

| Module | Core | IAM | Org | Devices | Telemetry | Alarms | Commands | Incidents | Automation | Maps | Notifications | Reports | DigitalTwin | Config | AI | Plugins |
|--------|------|-----|-----|---------|-----------|--------|----------|-----------|------------|------|--------------|---------|-------------|--------|----|---------|
| **Core** | — | | | | | | | | | | | | | | | |
| **IAM** | ✓ | — | | | | | | | | | | | | | | |
| **Organizations** | ✓ | ✓ | — | | | | | | | | | | | | | |
| **Devices** | ✓ | ✓ | ✓ | — | | | | | | | | | | | | |
| **Telemetry** | ✓ | ✓ | ✓ | ✓ | — | | | | | | | | | | | |
| **Alarms** | ✓ | ✓ | ✓ | ✓ | ✓ | — | | | | | | | | | | |
| **Commands** | ✓ | ✓ | ✓ | ✓ | | | — | | | | | | | | | |
| **Incidents** | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | | — | | | | | | | | |
| **Automation** | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | — | | | | | | | |
| **Maps** | ✓ | ✓ | ✓ | ✓ | ✓ | | | | | — | | | | | | |
| **Notifications** | ✓ | ✓ | ✓ | | ✓ | ✓ | ✓ | ✓ | ✓ | | — | | | | | |
| **Reports** | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | | ✓ | ✓ | ✓ | | — | | | | |
| **DigitalTwin** | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | | | — | | | |
| **Configuration** | ✓ | ✓ | | | | | | | | | | | | — | | |
| **AI** | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | | ✓ | ✓ | ✓ | — | |
| **Plugins** | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | — |

**Legend:** ✓ = Allowed dependency | Empty = No dependency | — = Self

## 7.6 Module Isolation Enforcement

### Architecture Tests (NetArchTest)

```csharp
// Enforced in CI/CD pipeline
public class ModuleIsolationTests
{
    [Fact]
    public void Domain_Should_Not_Depend_On_Infrastructure()
    {
        var result = Types.InAssembly(typeof(Device).Assembly)
            .ShouldNot()
            .HaveDependencyOn("ETOP.Infrastructure")
            .GetResult();
        
        Assert.True(result.IsSuccessful);
    }
    
    [Fact]
    public void Modules_Should_Not_Depend_On_Each_Other_Directly()
    {
        var moduleAssemblies = GetModuleAssemblies();
        
        foreach (var module in moduleAssemblies)
        {
            var otherModules = moduleAssemblies.Where(m => m != module);
            foreach (var other in otherModules)
            {
                var result = Types.InAssembly(module)
                    .ShouldNot()
                    .HaveDependencyOn(other.GetName().Name)
                    .GetResult();
                
                Assert.True(result.IsSuccessful,
                    $"Module {module.GetName().Name} directly depends on {other.GetName().Name}");
            }
        }
    }
}
```

## 7.7 Event-Driven Module Integration

```
┌──────────┐    publish     ┌──────────┐    consume     ┌──────────┐
│ Module A │───────────────►│Event Bus │───────────────►│ Module B │
│          │                │          │                │          │
│ Command  │                │ Routes   │                │ Handler  │
│ Handler  │                │ events   │                │          │
└──────────┘                └──────────┘                └──────────┘

Event Registry:
┌──────────────────────┬────────────────┬────────────────┐
│ Event Type           │ Producer       │ Consumer(s)    │
├──────────────────────┼────────────────┼────────────────┤
│ DeviceRegistered     │ Devices        │ Telemetry,     │
│                      │                │ Maps, DigiTwin │
├──────────────────────┼────────────────┼────────────────┤
│ AlarmRaised          │ Alarms         │ Incidents,     │
│                      │                │ Notification,  │
│                      │                │ Automation, AI │
├──────────────────────┼────────────────┼────────────────┤
│ CommandCompleted     │ Commands       │ Audit, DigiTwin│
├──────────────────────┼────────────────┼────────────────┤
│ WorkflowExecuted     │ Automation     │ Audit, Reports │
└──────────────────────┴────────────────┴────────────────┘
```

## 7.8 Database Schema Isolation

Each module owns its own schema within the shared PostgreSQL database:

```
Database: etop
├── Schema: iam
│   ├── users
│   ├── roles
│   ├── permissions
│   ├── sessions
│   └── api_keys
├── Schema: organizations
│   ├── organizations
│   ├── tenants
│   ├── sites
│   └── audit_logs
├── Schema: devices
│   ├── devices
│   ├── device_types
│   ├── device_groups
│   └── firmware_versions
├── Schema: telemetry
│   ├── telemetry_points (hypertable)
│   ├── telemetry_rollups
│   └── alert_rules
├── Schema: alarms
│   ├── alarms
│   ├── alarm_rules
│   └── escalation_policies
├── Schema: commands
│   ├── commands
│   ├── command_templates
│   └── command_policies
├── Schema: incidents
│   ├── incidents
│   └── incident_timeline
├── Schema: automation
│   ├── workflows
│   ├── workflow_executions
│   └── scheduled_tasks
├── Schema: notifications
│   ├── notification_templates
│   ├── notification_deliveries
│   └── notification_preferences
├── Schema: reports
│   ├── report_templates
│   ├── report_instances
│   └── report_schedules
├── Schema: digital_twin
│   ├── twin_models
│   ├── twin_states
│   └── twin_history
├── Schema: configuration
│   ├── feature_flags
│   ├── system_settings
│   └── tenant_settings
├── Schema: plugins
│   ├── plugins
│   ├── plugin_versions
│   └── plugin_permissions
└── Schema: ai
    ├── ai_providers
    ├── ai_sessions
    └── ai_analyses
```

### Cross-Schema Access Rules

1. **Module A cannot directly query Schema of Module B** — use module interfaces
2. **Read replicas** are shared for reporting (Reports module)
3. **TimescaleDB hypertables** in the `telemetry` schema have special retention policies
4. **Migrations** are per-schema, per-module, versioned independently
