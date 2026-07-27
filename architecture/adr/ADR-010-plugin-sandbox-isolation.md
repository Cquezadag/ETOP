# ADR-010: Plugin Sandbox Isolation Strategy

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-002 |

## Context

The Plugin Framework enables extending ETOP with new modules, adapters, workflows, UI components, and AI providers without recompiling the core platform. Plugins execute within the ETOP process and must be isolated to prevent:

- Security vulnerabilities from malicious plugins
- Resource exhaustion from defective plugins
- Data access beyond declared permissions
- Stability impact from plugin crashes

The original design used `AssemblyLoadContext` with `isCollectible: true`, which provides assembly-level isolation but NOT process-level isolation.

## Decision

### Phase 1 (No Implementation)

Define the plugin interface and IPC contract but do not implement the sandbox. The plugin framework is a Phase 3 deliverable; implementing the sandbox in Phase 1 is premature.

### Phase 3 (Implementation)

Implement **process-level isolation** using separate OS processes per plugin, with gRPC IPC for communication.

### Interface Changes

**Removed from IPluginContext:**
```csharp
// REMOVED — allows plugins to resolve any service
IServiceProvider Services { get; }
```

**Added to IPluginContext:**
```csharp
// Explicit, permission-checked service access
IDeviceService Devices { get; }
IAlarmService Alarms { get; }
ITelemetryService Telemetry { get; }
INotificationService Notifications { get; }
IAiService Ai { get; }
```

### IPC Contract (Phase 1 Definition)

```protobuf
syntax = "proto3";
package etop.plugin.v1;

service PluginHost {
    rpc Initialize(InitializeRequest) returns (InitializeResponse);
    rpc Execute(ExecuteRequest) returns (ExecuteResponse);
    rpc GetHealth(HealthRequest) returns (HealthResponse);
    rpc Shutdown(ShutdownRequest) returns (ShutdownResponse);
}

message InitializeRequest {
    string plugin_id = 1;
    map<string, string> config = 2;
    repeated string permissions = 3;
}

message ExecuteRequest {
    string action = 1;
    bytes payload = 2;
    map<string, string> context = 3;
}

message ExecuteResponse {
    bool success = 1;
    bytes result = 2;
    string error = 3;
}
```

## Alternatives Considered

### Option A: AssemblyLoadContext (Original)
- **Description:** Plugin isolation via collectible assembly contexts
- **Pros:** Simple; no IPC overhead; in-process
- **Cons:** No process isolation; memory accessible via reflection; IServiceProvider exposes all services
- **Decision:** Rejected — insufficient for security

### Option B: Process-Level Isolation ✅
- **Description:** Each plugin runs in its own OS process; communication via gRPC
- **Pros:** Real isolation; resource limits; crash isolation; permission verification at IPC boundary
- **Cons:** IPC overhead (~1-5ms); more complex; resource overhead per process
- **Decision:** Accepted

### Option C: WASM Sandbox
- **Description:** Plugins compiled to WebAssembly; executed in WASM runtime
- **Pros:** Strong isolation; portable; sandbox native
- **Cons:** Limited language support; immature ecosystem; performance overhead
- **Decision:** Deferred — revisit when WASM .NET matures

### Option D: gVisor/Kata Containers
- **Description:** Micro-VM per plugin
- **Pros:** VM-level isolation
- **Cons:** 50-100MB per plugin; high overhead; complex
- **Decision:** Rejected — overkill for plugin isolation

## Consequences

### Positive
- Real process-level isolation prevents security vulnerabilities
- Resource limits (CPU, memory) prevent denial of service
- Crash isolation — plugin crash does not affect host
- Permission verification at IPC boundary

### Negative
- IPC overhead of ~1-5ms per plugin call
- More complex debugging across processes
- Resource overhead (~20-50MB base per plugin)
- Process management (start, stop, restart, health check)

### Neutral
- Plugin API (`IPlugin`) remains unchanged
- Plugins recompiled but not rewritten
- IPC contract defined in Phase 1 for Phase 3 implementation

## Compliance

- Plugins run in isolated processes (Phase 3)
- Resource quotas enforced per plugin
- Permissions verified at IPC boundary
- Plugin health checks run periodically
- Failed plugins restarted automatically
