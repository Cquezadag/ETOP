# Chapter 8 — Device Adapter Framework

## 8.1 Design Goals

The Device Adapter Framework enables integrating new device types **without modifying the ETOP core**. An adapter is a self-contained module that:

1. Translates between ETOP's domain model and the device's native protocol
2. Publishes telemetry events
3. Handles command execution
4. Reports its own health
5. Can be installed, updated, and removed independently

## 8.2 Adapter Interface

```csharp
/// <summary>
/// Core interface every device adapter must implement.
/// </summary>
public interface IDeviceAdapter : IAsyncDisposable
{
    /// <summary>Unique adapter identifier (e.g., "isatphone", "iridium").</summary>
    string AdapterId { get; }
    
    /// <summary>SemVer version of this adapter.</summary>
    string Version { get; }
    
    /// <summary>Human-readable adapter name.</summary>
    string DisplayName { get; }
    
    /// <summary>Supported device types.</summary>
    IReadOnlyList<DeviceTypeDefinition> SupportedDeviceTypes { get; }
    
    /// <summary>Initialize the adapter with configuration.</summary>
    Task<AdapterInitResult> InitializeAsync(AdapterConfiguration config, CancellationToken ct);
    
    /// <summary>Connect to the device or protocol endpoint.</summary>
    Task<AdapterHealth> ConnectAsync(CancellationToken ct);
    
    /// <summary>Disconnect gracefully.</summary>
    Task DisconnectAsync(CancellationToken ct);
    
    /// <summary>Send a command to a device.</summary>
    Task<CommandResult> ExecuteCommandAsync(DeviceCommand command, CancellationToken ct);
    
    /// <summary>Subscribe to telemetry from all devices managed by this adapter.</summary>
    IAsyncEnumerable<TelemetryEvent> SubscribeTelemetryAsync(CancellationToken ct);
    
    /// <summary>Get current adapter health status.</summary>
    AdapterHealth GetHealth();
    
    /// <summary>Get adapter capabilities.</summary>
    AdapterCapabilities GetCapabilities();
}
```

## 8.3 Supporting Types

```csharp
public record DeviceTypeDefinition
{
    public string DeviceTypeId { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    public IReadOnlyList<CapabilityDefinition> Capabilities { get; init; }
    public IReadOnlyList<CommandDefinition> SupportedCommands { get; init; }
    public IReadOnlyList<TelemetryDefinition> TelemetryStreams { get; init; }
}

public record AdapterConfiguration
{
    public string AdapterId { get; init; }
    public TenantId TenantId { get; init; }
    public Dictionary<string, string> Settings { get; init; }
    public string ProtocolEndpoint { get; init; }
    public AuthenticationConfig Authentication { get; init; }
    public RetryPolicy RetryPolicy { get; init; }
    public TimeSpan TelemetryInterval { get; init; }
}

public record AdapterHealth
{
    public HealthStatus Status { get; init; }  // Healthy, Degraded, Unhealthy
    public string Message { get; init; }
    public Instant LastCheckAt { get; init; }
    public TimeSpan Uptime { get; init; }
    public int ActiveDevices { get; init; }
    public int FailedDevices { get; init; }
    public Dictionary<string, string> Details { get; init; }
}

public record AdapterCapabilities
{
    public bool SupportsRealTimeTelemetry { get; init; }
    public bool SupportsCommandExecution { get; init; }
    public bool SupportsFirmwareUpdate { get; init; }
    public bool SupportsRemoteConfiguration { get; init; }
    public bool SupportsDeviceDiscovery { get; init; }
    public bool SupportsBulkOperations { get; init; }
    public IReadOnlyList<string> Protocols { get; init; }
}

public record CommandResult
{
    public bool Success { get; init; }
    public string Output { get; init; }
    public string Error { get; init; }
    public TimeSpan Duration { get; init; }
    public Dictionary<string, object> Metadata { get; init; }
}
```

## 8.4 Adapter Lifecycle

```
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│ DISCOVER │────►│ REGISTER │────►│INITIALIZE│────►│ CONNECT  │
└──────────┘     └──────────┘     └──────────┘     └────┬─────┘
                                                         │
                                                         ▼
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│DISPOSE   │◄────│DISCONNECT│◄────│ DISABLE  │◄────│ ACTIVE   │
└──────────┘     └──────────┘     └──────────┘     └──────────┘
                                          ▲
                                          │
                                     ┌──────────┐
                                     │ UPDATE   │
                                     └──────────┘
```

### Lifecycle Events

| Event | Description | Adapter Action |
|-------|-------------|---------------|
| `AdapterDiscovered` | Adapter found in registry | No action |
| `AdapterRegistered` | Adapter added to platform | Load adapter assembly |
| `AdapterInitialized` | Configuration applied | Parse config, prepare resources |
| `AdapterConnected` | Connection established | Start telemetry subscription |
| `AdapterActive` | Processing telemetry & commands | Normal operation |
| `AdapterDisabled` | Operator disables adapter | Stop telemetry, release connections |
| `AdapterDisconnected` | Connection lost or removed | Cleanup, report status |
| `AdapterUpdated` | New version installed | Hot-swap or restart |
| `AdapterDisposed` | Adapter removed | Full cleanup |

## 8.5 Adapter Registry

```csharp
public interface IAdapterRegistry
{
    /// <summary>Register a new adapter type.</summary>
    Task RegisterAdapterAsync(AdapterRegistration registration, CancellationToken ct);
    
    /// <summary>Get adapter instance for a device type.</summary>
    Task<IDeviceAdapter> GetAdapterAsync(string deviceTypeId, CancellationToken ct);
    
    /// <summary>List all registered adapters.</summary>
    IReadOnlyList<AdapterRegistration> ListAdapters();
    
    /// <summary>Get adapter health for all instances.</summary>
    IReadOnlyList<AdapterHealth> GetAdapterHealths();
    
    /// <summary>Update adapter configuration.</summary>
    Task UpdateConfigurationAsync(string adapterId, AdapterConfiguration config, CancellationToken ct);
    
    /// <summary>Remove adapter.</summary>
    Task UnregisterAdapterAsync(string adapterId, CancellationToken ct);
}

public record AdapterRegistration
{
    public string AdapterId { get; init; }
    public string Version { get; init; }
    public string AssemblyPath { get; init; }
    public string FactoryType { get; init; }
    public AdapterStatus Status { get; init; }
    public Instant RegisteredAt { get; init; }
    public IReadOnlyList<DeviceTypeDefinition> SupportedDeviceTypes { get; init; }
}
```

## 8.6 IsatPhone Adapter (Reference Implementation)

### Protocol Overview

IsatPhone devices communicate via MQTT with AT-command-style payloads.

```
MQTT Topics:
├── etop/{adapterId}/{deviceId}/telemetry    # Device → Platform
├── etop/{adapterId}/{deviceId}/command       # Platform → Device
├── etop/{adapterId}/{deviceId}/response      # Device → Platform
├── etop/{adapterId}/{deviceId}/status        # Device → Platform
└── etop/{adapterId}/{deviceId}/config        # Bidirectional
```

### Telemetry Payload Example

```json
{
  "deviceId": "ISAT-001",
  "timestamp": "2026-07-13T10:30:00Z",
  "metrics": {
    "signalStrength": -85,
    "batteryLevel": 78,
    "temperature": 32.5,
    "latitude": -33.8688,
    "longitude": 151.2093,
    "altitude": 58,
    "networkStatus": "registered",
    "lastCallDuration": 120,
    "dataUsage": 1048576
  },
  "events": ["low_battery_warning"],
  "firmwareVersion": "2.1.4"
}
```

### Command Payload Example

```json
{
  "commandId": "CMD-2026-001",
  "commandType": "reboot",
  "parameters": {},
  "timeout": 30,
  "retryPolicy": {
    "maxRetries": 3,
    "retryInterval": 5
  }
}
```

## 8.7 Adapter Discovery

Adapters are discovered through:

1. **Convention-based scanning** — assemblies matching `ETOP.Adapter.*.dll` in the adapter directory
2. **Plugin marketplace** — adapters published as plugins
3. **Manual registration** — API call to register a custom adapter
4. **Manifest file** — `adapter.json` in adapter package

### Adapter Manifest

```json
{
  "adapterId": "isatphone",
  "name": "Inmarsat IsatPhone Adapter",
  "version": "1.0.0",
  "description": "Adapter for Inmarsat IsatPhone Pro and IsatPhone 2",
  "author": "ETOP Team",
  "license": "MIT",
  "entryPoint": "ETOP.Adapter.IsatPhone.dll",
  "factoryType": "ETOP.Adapter.IsatPhone.IsatPhoneAdapterFactory",
  "supportedDeviceTypes": [
    {
      "deviceTypeId": "isatphone-pro",
      "name": "IsatPhone Pro",
      "capabilities": ["telemetry", "commands", "firmware-update"]
    },
    {
      "deviceTypeId": "isatphone-2",
      "name": "IsatPhone 2",
      "capabilities": ["telemetry", "commands", "firmware-update", "sos"]
    }
  ],
  "protocols": ["mqtt"],
  "requirements": {
    "minPlatformVersion": "1.0.0",
    "permissions": ["device:read", "device:write", "telemetry:write"]
  }
}
```

## 8.8 Adapter Testing

Each adapter must provide:

| Test Type | Description | Coverage Target |
|-----------|-------------|-----------------|
| **Unit Tests** | Protocol parsing, command translation | 90%+ |
| **Integration Tests** | MQTT broker, telemetry pipeline | 80%+ |
| **Contract Tests** | Validates against IDeviceAdapter interface | 100% |
| **Simulation Tests** | Mock device responses | All commands |
| **Performance Tests** | Throughput, latency, memory | Baseline + 50% |

### Adapter Test Harness

```csharp
public abstract class AdapterTestHarness
{
    protected abstract IDeviceAdapter CreateAdapter();
    protected abstract MockDeviceSimulator CreateSimulator();
    
    [Fact]
    public async Task Should_Connect_Successfully()
    {
        var adapter = CreateAdapter();
        var result = await adapter.ConnectAsync(CancellationToken.None);
        Assert.Equal(HealthStatus.Healthy, result.Status);
    }
    
    [Fact]
    public async Task Should_Publish_Telemetry_When_Connected()
    {
        var adapter = CreateAdapter();
        var simulator = CreateSimulator();
        
        await adapter.ConnectAsync(CancellationToken.None);
        
        var telemetry = await adapter.SubscribeTelemetryAsync(CancellationToken.None)
            .FirstAsync();
        
        Assert.NotNull(telemetry);
        Assert.NotEmpty(telemetry.Metrics);
    }
    
    [Fact]
    public async Task Should_Execute_Command_And_Return_Result()
    {
        var adapter = CreateAdapter();
        await adapter.ConnectAsync(CancellationToken.None);
        
        var result = await adapter.ExecuteCommandAsync(
            new DeviceCommand { CommandType = "status", Parameters = {} },
            CancellationToken.None);
        
        Assert.True(result.Success);
    }
}
```

## 8.9 Adapter Versioning

| Aspect | Policy |
|--------|--------|
| **Versioning** | SemVer 2.0.0 |
| **Breaking changes** | Major version bump |
| **New features** | Minor version bump |
| **Bug fixes** | Patch version bump |
| **Backward compatibility** | N-2 versions supported |
| **Migration** | Adapter-specific migration guide |
| **Hot-swap** | Supported for patch/minor updates |
| **Restart required** | Major version changes only |
