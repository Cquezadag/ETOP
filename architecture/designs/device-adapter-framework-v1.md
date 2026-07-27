# Device Adapter Framework — Design v1.0

**Version:** 1.0
**Date:** 2026-07-13
**Status:** Draft — Pending Review
**Author:** Architecture Team
**Scope:** Sprint 3 — Device Adapter Certification

---

## Table of Contents

1. [Design Goals & Principles](#1-design-goals--principles)
2. [Domain Model](#2-domain-model)
3. [Public Interfaces](#3-public-interfaces)
4. [Adapter Lifecycle](#4-adapter-lifecycle)
5. [Capability Model](#5-capability-model)
6. [Connection Model](#6-connection-model)
7. [Command Pipeline](#7-command-pipeline)
8. [Telemetry Pipeline](#8-telemetry-pipeline)
9. [Error Handling](#9-error-handling)
10. [Concurrency Model](#10-concurrency-model)
11. [Extensibility — Adding a New Manufacturer](#11-extensibility--adding-a-new-manufacturer)
12. [Sprint 3 Scope & Certification Criteria](#12-sprint-3-scope--certification-criteria)

---

## 1. Design Goals & Principles

### 1.1 Primary Goals

| Goal | Description |
|------|-------------|
| **Open for Extension** | Add new manufacturers without modifying ETOP Core |
| **Closed for Modification** | Core abstractions never change for a single adapter |
| **Protocol Agnostic** | Platform never assumes MQTT, REST, SSH, etc. |
| **Capability Driven** | Platform discovers what devices can do, never assumes |
| **Fault Tolerant** | One broken adapter never crashes the platform |
| **Observable** | Every adapter operation is traceable and measurable |

### 1.2 Architectural Principles

| Principle | Rule |
|-----------|------|
| **Anti-Corruption Layer** | Adapters live behind an ACL; the Domain never sees adapter-specific types |
| **Hexagonal Ports & Adapters** | Core defines ports (interfaces); adapters are adapters (implementations) |
| **Single Responsibility** | One adapter = one manufacturer protocol family |
| **No Shared State** | Adapters do not share memory, connections, or resources between instances |
| **Idempotent Commands** | All command executions must be safely retryable |
| **Event Sourcing Ready** | Domain events capture all state changes; adapters emit events, never mutate state directly |

---

## 2. Domain Model

### 2.1 Aggregate Map

```
┌─────────────────────────────────────────────────────────────────┐
│                    DEVICES BOUNDED CONTEXT                       │
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐  │
│  │  Device (AggregateRoot)                                    │  │
│  │  ├── DeviceId          (Guid)                              │  │
│  │  ├── TenantId          (Guid)                              │  │
│  │  ├── Name              (string)                            │  │
│  │  ├── DeviceTypeId      (string)                            │  │
│  │  ├── SerialNumber      (string)                            │  │
│  │  ├── FirmwareVersion   (string)                            │  │
│  │  ├── Status            (DeviceStatus enum)                 │  │
│  │  ├── HealthScore       (0-100)                             │  │
│  │  ├── Location          (GeoLocation value object)          │  │
│  │  ├── Capabilities      (DeviceCapabilities value object)   │  │
│  │  ├── Configuration     (DeviceConfiguration value object)  │  │
│  │  ├── Metadata          (Dictionary<string, string>)        │  │
│  │  ├── LastSeenAt        (DateTime?)                         │  │
│  │  ├── RegisteredAt      (DateTime)                          │  │
│  │  ├── AdapterId         (string) — FK to adapter            │  │
│  │  └── Tags              (List<DeviceTag>)                   │  │
│  │                                                           │  │
│  │  Domain Events:                                           │  │
│  │  ├── DeviceRegistered                                     │  │
│  │  ├── DeviceStatusChanged                                  │  │
│  │  ├── DeviceHealthUpdated                                  │  │
│  │  ├── DeviceLocationUpdated                                │  │
│  │  ├── DeviceFirmwareUpdated                                │  │
│  │  └── DeviceDecommissioned                                 │  │
│  └───────────────────────────────────────────────────────────┘  │
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐  │
│  │  DeviceType (Entity)                                       │  │
│  │  ├── DeviceTypeId      (string, unique)                    │  │
│  │  ├── Name              (string)                            │  │
│  │  ├── Manufacturer      (string)                            │  │
│  │  ├── Description       (string)                            │  │
│  │  ├── DefaultCapabilities (DeviceCapabilities)              │  │
│  │  ├── SupportedCommands (List<CommandDefinition>)           │  │
│  │  └── TelemetryStreams  (List<TelemetryStreamDefinition>)   │  │
│  └───────────────────────────────────────────────────────────┘  │
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐  │
│  │  DeviceAdapter (Entity — tracks registrations)             │  │
│  │  ├── AdapterId         (string, unique)                    │  │
│  │  ├── DisplayName       (string)                            │  │
│  │  ├── Version           (string)                            │  │
│  │  ├── Manufacturer      (string)                            │  │
│  │  ├── Status            (AdapterStatus enum)                │  │
│  │  ├── SupportedDeviceTypes (List<string>)                   │  │
│  │  ├── Capabilities      (AdapterCapabilities)               │  │
│  │  ├── Configuration     (AdapterConfiguration)              │  │
│  │  ├── Health            (AdapterHealth)                     │  │
│  │  ├── RegisteredAt      (DateTime)                          │  │
│  │  └── LastHealthCheckAt (DateTime?)                         │  │
│  │                                                           │  │
│  │  Domain Events:                                           │  │
│  │  ├── AdapterRegistered                                    │  │
│  │  ├── AdapterStatusChanged                                 │  │
│  │  ├── AdapterHealthChecked                                 │  │
│  │  └── AdapterUnregistered                                  │  │
│  └───────────────────────────────────────────────────────────┘  │
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐  │
│  │  DeviceGroup (Entity)                                      │  │
│  │  ├── GroupId           (Guid)                              │  │
│  │  ├── Name              (string)                            │  │
│  │  ├── Description       (string)                            │  │
│  │  ├── ParentGroupId     (Guid?)                             │  │
│  │  └── DeviceIds         (List<Guid>)                        │  │
│  └───────────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│                    COMMANDS BOUNDED CONTEXT                      │
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐  │
│  │  Command (AggregateRoot)                                   │  │
│  │  ├── CommandId         (Guid)                              │  │
│  │  ├── TenantId          (Guid)                              │  │
│  │  ├── DeviceId          (Guid)                              │  │
│  │  ├── CommandType       (string)                            │  │
│  │  ├── Parameters        (Dictionary<string, object>)        │  │
│  │  ├── Status            (CommandStatus enum)                │  │
│  │  ├── Result            (CommandResult value object)        │  │
│  │  ├── RequestedBy       (Guid — UserId)                     │  │
│  │  ├── RequestedAt       (DateTime)                          │  │
│  │  ├── StartedAt         (DateTime?)                         │  │
│  │  ├── CompletedAt       (DateTime?)                         │  │
│  │  ├── Timeout           (TimeSpan)                          │  │
│  │  ├── RetryPolicy       (RetryPolicy value object)         │  │
│  │  └── RetryCount        (int)                               │  │
│  │                                                           │  │
│  │  Domain Events:                                           │  │
│  │  ├── CommandDispatched                                     │  │
│  │  ├── CommandStarted                                       │  │
│  │  ├── CommandCompleted                                     │  │
│  │  ├── CommandFailed                                        │  │
│  │  ├── CommandTimedOut                                      │  │
│  │  └── CommandRetried                                       │  │
│  └───────────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│                    TELEMETRY BOUNDED CONTEXT                     │
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐  │
│  │  TelemetryStream (Entity)                                  │  │
│  │  ├── StreamId          (Guid)                              │  │
│  │  ├── DeviceId          (Guid)                              │  │
│  │  ├── StreamName        (string)                            │  │
│  │  ├── Metrics           (List<MetricDefinition>)            │  │
│  │  ├── Interval          (TimeSpan)                          │  │
│  │  └── IsActive          (bool)                              │  │
│  └───────────────────────────────────────────────────────────┘  │
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐  │
│  │  TelemetryPoint (Value Object — stored in TimescaleDB)     │  │
│  │  ├── DeviceId          (Guid)                              │  │
│  │  ├── MetricName        (string)                            │  │
│  │  ├── Value             (double)                            │  │
│  │  ├── Timestamp         (DateTime)                          │  │
│  │  └── Tags              (Dictionary<string, string>)        │  │
│  └───────────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘
```

### 2.2 Value Objects

| Value Object | Properties | Validation |
|---|---|---|
| `GeoLocation` | Latitude, Longitude, Altitude?, Accuracy? | Lat: [-90,90], Lon: [-180,180] |
| `DeviceCapabilities` | SupportsAT, SupportsSSH, SupportsAudio, SupportsGPS, SupportsSMS, SupportsVoice, SupportsRecording, SupportsTelemetry, SupportsFirmwareUpdate, SupportsRemoteConfig, SupportsDeviceDiscovery, SupportsBulkOps | All bool, defaults false |
| `DeviceConfiguration` | Settings (Dict<string,object>), SchemaVersion, LastUpdated | Schema validated on save |
| `RetryPolicy` | MaxRetries, RetryInterval, BackoffMultiplier, MaxRetryInterval | MaxRetries: [0,10] |
| `CommandResult` | Success, Output, Error, Duration, Metadata | Duration >= 0 |
| `AdapterHealth` | Status, Message, LastCheckAt, Uptime, ActiveDevices, FailedDevices, Details | Status in enum |
| `AdapterCapabilities` | SupportsRealTimeTelemetry, SupportsCommandExecution, SupportsFirmwareUpdate, SupportsRemoteConfig, SupportsDeviceDiscovery, SupportsBulkOps, Protocols | All bool/list |
| `AdapterConfiguration` | AdapterId, TenantId, Settings, ProtocolEndpoint, Authentication, RetryPolicy, TelemetryInterval | Endpoint must be valid URI |
| `AuthenticationConfig` | AuthType, Credentials, TokenEndpoint, RefreshToken | AuthType in enum |

### 2.3 Enums

```csharp
public enum DeviceStatus
{
    Online = 0,
    Offline = 1,
    Degraded = 2,
    Maintenance = 3,
    Decommissioned = 4
}

public enum AdapterStatus
{
    Discovered = 0,
    Registered = 1,
    Initializing = 2,
    Connected = 3,
    Active = 4,
    Degraded = 5,
    Disabled = 6,
    Disconnected = 7,
    Error = 8
}

public enum CommandStatus
{
    Pending = 0,
    Dispatched = 1,
    InProgress = 2,
    Completed = 3,
    Failed = 4,
    TimedOut = 5,
    Cancelled = 6
}

public enum ConnectionType
{
    Serial = 0,
    USB = 1,
    TCP = 2,
    UDP = 3,
    SSH = 4,
    REST = 5,
    MQTT = 6,
    SIP = 7,
    WebSocket = 8
}

public enum HealthStatus
{
    Healthy = 0,
    Degraded = 1,
    Unhealthy = 2
}

public enum TelemetryNormalizationStatus
{
    Valid = 0,
    InvalidSchema = 1,
    OutOfRange = 2,
    Duplicate = 3,
    Expired = 4
}

public enum AdapterErrorSeverity
{
    Transient = 0,    // Retry will likely succeed
    Persistent = 1,   // Retry will likely fail, needs intervention
    Fatal = 2         // Adapter must restart
}
```

---

## 3. Public Interfaces

### 3.1 Core Adapter Contract

The `IDeviceAdapter` interface is the single port between the platform and any adapter implementation. Adapters implement this; the platform consumes it.

```
IDeviceAdapter : IAsyncDisposable
│
├── Identity
│   ├── AdapterId : string
│   ├── Version : string
│   └── DisplayName : string
│
├── Device Registration
│   ├── SupportedDeviceTypes : IReadOnlyList<DeviceTypeDefinition>
│   └── GetCapabilities() : AdapterCapabilities
│
├── Lifecycle
│   ├── InitializeAsync(config, ct) : Task<AdapterInitResult>
│   ├── ConnectAsync(ct) : Task<AdapterHealth>
│   └── DisconnectAsync(ct) : Task
│
├── Command Execution
│   └── ExecuteCommandAsync(command, ct) : Task<CommandResult>
│
├── Telemetry
│   └── SubscribeTelemetryAsync(ct) : IAsyncEnumerable<TelemetryEvent>
│
├── Health
│   └── GetHealth() : AdapterHealth
│
└── Events
    └── AdapterStateChanged : event EventHandler<AdapterStateChangedEventArgs>
```

### 3.2 Adapter Registry Contract

```
IAdapterRegistry
│
├── Registration
│   ├── RegisterAsync(registration, ct) : Task
│   ├── UnregisterAsync(adapterId, ct) : Task
│   └── ExistsAsync(adapterId) : Task<bool>
│
├── Retrieval
│   ├── GetByIdAsync(adapterId) : Task<AdapterRegistration>
│   ├── GetByDeviceTypeAsync(deviceTypeId) : Task<IDeviceAdapter>
│   ├── ListAsync() : Task<IReadOnlyList<AdapterRegistration>>
│   └── ListHealthyAsync() : Task<IReadOnlyList<AdapterRegistration>>
│
├── Configuration
│   ├── UpdateConfigurationAsync(adapterId, config, ct) : Task
│   └── GetConfigurationAsync(adapterId) : Task<AdapterConfiguration>
│
├── Health
│   ├── GetHealthAsync(adapterId) : Task<AdapterHealth>
│   ├── GetHealthAllAsync() : Task<IReadOnlyList<AdapterHealth>>
│   └── StartHealthCheckAsync(interval, ct) : Task
│
└── Lifecycle
    ├── EnableAsync(adapterId, ct) : Task
    ├── DisableAsync(adapterId, ct) : Task
    └── RestartAsync(adapterId, ct) : Task
```

### 3.3 Command Dispatcher Contract

```
ICommandDispatcher
│
├── DispatchAsync(command, ct) : Task<CommandResult>
├── DispatchBatchAsync(commands, ct) : Task<IReadOnlyList<CommandResult>>
├── CancelAsync(commandId, ct) : Task
├── GetStatusAsync(commandId) : Task<CommandStatus>
└── GetHistoryAsync(deviceId, ct) : Task<IReadOnlyList<CommandSummary>>
```

### 3.4 Telemetry Ingestion Contract

```
ITelemetryIngestionService
│
├── IngestAsync(telemetryPoint, ct) : Task
├── IngestBatchAsync(telemetryPoints, ct) : Task<int>
├── ValidateAsync(telemetryPoint) : ValidationResult
├── NormalizeAsync(rawTelemetry) : TelemetryPoint
└── GetLatestAsync(deviceId, metricName) : Task<TelemetryPoint>
```

### 3.5 Adapter Factory Contract

```
IAdapterFactory
│
├── CreateAdapterAsync(manifest, ct) : Task<IDeviceAdapter>
├── CreateSimulatorAsync(deviceTypeId) : Task<IDeviceAdapter>
└── GetManifestAsync(adapterPath) : Task<AdapterManifest>
```

### 3.6 Adapter Test Harness Contract

```
IAdapterTestHarness
│
├── RunConnectivityTestAsync(adapterId, ct) : Task<TestResult>
├── RunCommandTestAsync(adapterId, commandType, ct) : Task<TestResult>
├── RunTelemetryTestAsync(adapterId, duration, ct) : Task<TestResult>
├── RunPerformanceBaselineAsync(adapterId, ct) : Task<PerformanceBaseline>
└── RunCapabilityDiscoveryAsync(adapterId, ct) : Task<CapabilityReport>
```

---

## 4. Adapter Lifecycle

### 4.1 State Machine

```
                    ┌─────────────────────────────────────────┐
                    │                                         │
                    ▼                                         │
┌──────────┐   ┌──────────┐   ┌──────────┐   ┌──────────┐   │
│DISCOVERED│──►│REGISTERED│──►│INITIALIZING│─►│CONNECTING│   │
└──────────┘   └──────────┘   └──────────┘   └────┬─────┘   │
                                                   │         │
                                                   ▼         │
                                               ┌──────────┐  │
                                          ┌───►│  ACTIVE  │  │
                                          │    └────┬─────┘  │
                                          │         │        │
                              ┌───────────┤         │        │
                              │           │         ▼        │
                         ┌──────────┐     │    ┌──────────┐  │
                         │UPDATING  │◄────┤    │ DEGRADED │──┘
                         └──────────┘     │    └──────────┘
                              │           │         │
                              │           │         ▼
                              │           │    ┌──────────┐
                              └───────────┼───►│DISABLED  │
                                          │    └────┬─────┘
                                          │         │
                                          │         ▼
                                          │    ┌──────────┐
                                          └────┤DISCONNECT│
                                               └────┬─────┘
                                                    │
                                                    ▼
                                               ┌──────────┐
                                               │ DISPOSED │
                                               └──────────┘
```

### 4.2 Lifecycle Events

| Event | From → To | Adapter Responsibility | Platform Responsibility |
|-------|-----------|----------------------|------------------------|
| `AdapterDiscovered` | — → Discovered | Provide manifest | Validate manifest, create registration record |
| `AdapterRegistered` | Discovered → Registered | Provide factory type | Load assembly, create adapter instance |
| `AdapterInitializing` | Registered → Initializing | Parse config, prepare resources | Pass configuration, wait for completion |
| `AdapterConnecting` | Initializing → Connecting | Establish protocol connection | Monitor timeout, handle failure |
| `AdapterConnected` | Connecting → Active | Start telemetry subscription | Begin routing commands and telemetry |
| `AdapterActive` | — → Active | Process telemetry & commands | Normal operation mode |
| `AdapterDegraded` | Active → Degraded | Report partial functionality | Reduce command load, alert operators |
| `AdapterUpdating` | Active → Updating | Hot-swap or restart | Drain commands, preserve state |
| `AdapterDisabled` | Active → Disabled | Stop telemetry, release connections | Remove from routing, maintain config |
| `AdapterDisconnecting` | Disabled → Disconnecting | Cleanup protocol resources | Wait for graceful shutdown |
| `AdapterDisposed` | Disconnecting → Disposed | Full cleanup | Remove from registry, release memory |

### 4.3 Lifecycle State Transitions — Detailed

**Discovery → Registration:**
1. Adapter directory scanned (`ETOP.Adapter.*.dll`)
2. `adapter.json` manifest parsed and validated
3. `IAdapterFactory.CreateAdapterAsync()` called
4. Adapter instance stored in registry
5. `AdapterRegistered` event published

**Registration → Initialization:**
1. `AdapterConfiguration` provided to adapter
2. `InitializeAsync()` called with configuration
3. Adapter parses config, validates settings, prepares internal resources
4. Adapter returns `AdapterInitResult` (success/failure + diagnostics)
5. On success: `AdapterInitialized` event published

**Initialization → Connection:**
1. `ConnectAsync()` called
2. Adapter establishes protocol connection (MQTT connect, SSH handshake, etc.)
3. Adapter returns `AdapterHealth` indicating connection status
4. On success: `AdapterConnected` event published
5. Platform begins routing commands to this adapter

**Connection → Active:**
1. Adapter starts telemetry subscription (if supported)
2. Health check loop begins (periodic `GetHealth()` calls)
3. Adapter is now fully operational
4. `AdapterActive` event published

**Active → Degraded:**
1. Adapter detects partial failure (e.g., 50% of devices unreachable)
2. `GetHealth()` returns `HealthStatus.Degraded`
3. Platform reduces command load, alerts operators
4. Adapter continues processing with reduced capacity

**Active → Disabled (operator-initiated):**
1. Operator issues disable command
2. Platform calls `DisconnectAsync()`
3. Adapter stops telemetry, releases connections
4. `AdapterDisabled` event published
5. Adapter remains in registry but is not routed to

**Disabled → Disposed (operator-initiated):**
1. Operator issues unregister command
2. Platform calls `DisposeAsync()`
3. Adapter performs full cleanup
4. `AdapterDisposed` event published
5. Adapter removed from registry

### 4.4 Recovery Mechanism

```
Failure Detected
       │
       ▼
┌──────────────┐
│ Is Transient? │
└──────┬───────┘
       │
   ┌───┴───┐
   │       │
  Yes      No
   │       │
   ▼       ▼
┌────────┐ ┌──────────────┐
│ Retry  │ │ Is Fatal?    │
│ Policy │ └──────┬───────┘
└────────┘    ┌───┴───┐
              │       │
             Yes      No
              │       │
              ▼       ▼
        ┌─────────┐ ┌──────────────┐
        │ Restart │ │ Disable &    │
        │ Adapter │ │ Alert Admin  │
        └─────────┘ └──────────────┘
```

---

## 5. Capability Model

### 5.1 Design Philosophy

The platform **never assumes** what a device can do. Every capability must be **declared by the adapter** and **discovered by the platform** at runtime.

### 5.2 Capability Taxonomy

#### Protocol Capabilities

| Capability | Description | Example Devices |
|------------|-------------|-----------------|
| `SupportsAT` | AT command set (Hayes-compatible) | IsatPhone, GSM modems |
| `SupportsSSH` | SSH remote access | Cisco, Mikrotik, Linux routers |
| `SupportsSNMP` | SNMP v2c/v3 management | Enterprise switches, routers |
| `SupportsNETCONF` | NETCONF/YANG configuration | Juniper, Cisco IOS-XR |
| `SupportsREST` | REST API management | Cloud-managed devices |

#### Data Capabilities

| Capability | Description | Example Devices |
|------------|-------------|-----------------|
| `SupportsTelemetry` | Continuous metric streaming | All IoT devices |
| `SupportsGPS` | Location/GPS data | IsatPhone, vehicle trackers |
| `SupportsAudio` | Audio streaming/recording | IsatDock, VoIP phones |
| `SupportsRecording` | Call/event recording | VoIP gateways, recorders |

#### Communication Capabilities

| Capability | Description | Example Devices |
|------------|-------------|-----------------|
| `SupportsSMS` | SMS send/receive | IsatPhone, GSM modems |
| `SupportsVoice` | Voice call initiation | IsatPhone, SIP phones |
| `SupportsData` | IP data transfer | LTE routers, VSAT |

#### Management Capabilities

| Capability | Description | Example Devices |
|------------|-------------|-----------------|
| `SupportsFirmwareUpdate` | Remote firmware upgrade | All managed devices |
| `SupportsRemoteConfig` | Remote configuration push | Routers, switches |
| `SupportsDeviceDiscovery` | Auto-discover devices on network | SNMP-capable devices |
| `SupportsBulkOperations` | Batch command execution | Enterprise fleets |

### 5.3 Capability Declaration

Each adapter declares capabilities in its manifest:

```
adapter.json
├── capabilities
│   ├── protocol: ["AT", "MQTT"]
│   ├── data: ["telemetry", "GPS"]
│   ├── communication: ["SMS", "voice"]
│   └── management: ["firmware-update", "remote-config"]
└── deviceTypes[]
    └── capabilities: ["telemetry", "GPS", "SMS"]  // per device type
```

### 5.4 Capability Matching

When the platform needs to perform an operation, it checks capabilities:

```
Platform needs: "Send SMS to device"
       │
       ▼
┌──────────────────────┐
│ Get device's adapter │
└──────────┬───────────┘
           │
           ▼
┌──────────────────────┐
│ Check adapter         │
│ capabilities          │
│ SupportsSMS == true?  │
└──────────┬───────────┘
       ┌───┴───┐
       │       │
      Yes      No
       │       │
       ▼       ▼
┌──────────┐ ┌──────────────────┐
│ Dispatch │ │ Return error:    │
│ command  │ │ "Device does not │
│          │ │  support SMS"    │
└──────────┘ └──────────────────┘
```

### 5.5 Capability Discovery at Runtime

Adapters can dynamically report capability changes:

```
IDeviceAdapter
└── event AdapterCapabilitiesChanged
    ├── New capabilities added
    ├── Capabilities removed
    └── Platform re-evaluates routing
```

---

## 6. Connection Model

### 6.1 Connection Abstraction

All connection types are abstracted behind `IConnection`:

```
IConnection : IAsyncDisposable
│
├── ConnectionId : string
├── ConnectionType : ConnectionType
├── IsConnected : bool
│
├── ConnectAsync(endpoint, config, ct) : Task<ConnectionResult>
├── DisconnectAsync(ct) : Task
├── SendAsync(data, ct) : Task<SendResult>
├── ReceiveAsync(ct) : Task<ReceiveResult>
├── SendReceiveAsync(data, timeout, ct) : Task<ReceiveResult>
│
├── OnDataReceived : event EventHandler<DataReceivedEventArgs>
├── OnConnectionLost : event EventHandler<ConnectionLostEventArgs>
└── OnConnectionRestored : event EventHandler<ConnectionRestoredEventArgs>
```

### 6.2 Connection Types

| Type | Class | Transport | Use Case |
|------|-------|-----------|----------|
| **TCP** | `TcpConnection` | Socket | Industrial devices, custom protocols |
| **UDP** | `UdpConnection` | Datagram | SNMP, lightweight telemetry |
| **MQTT** | `MqttConnection` | MQTT client | IoT devices, IsatPhone |
| **REST** | `RestConnection` | HTTP client | Cloud-managed devices |
| **SSH** | `SshConnection` | SSH tunnel | Routers, switches |
| **Serial** | `SerialConnection` | COM port | Legacy industrial equipment |
| **USB** | `UsbConnection` | USB serial | Local设备 direct connection |
| **WebSocket** | `WebSocketConnection` | WS/WSS | Real-time bidirectional |
| **SIP** | `SipConnection` | SIP/RTP | VoIP phones, gateways |

### 6.3 Connection Pool

For adapters managing many devices (e.g., SNMP polling 500 switches):

```
IConnectionPool
│
├── AcquireAsync(deviceId, ct) : Task<IConnection>
├── ReleaseAsync(connectionId) : Task
├── GetActiveCount() : int
├── GetIdleCount() : int
└── ConfigurePool(maxActive, maxIdle, timeout) : void
```

**Pool Configuration:**

| Setting | Default | Description |
|---------|---------|-------------|
| `MaxActiveConnections` | 100 | Max simultaneous connections |
| `MaxIdleConnections` | 20 | Kept warm for fast reconnection |
| `ConnectionTimeout` | 30s | Timeout for acquiring a connection |
| `IdleTimeout` | 300s | Idle connection closed after this |
| `HealthCheckInterval` | 60s | How often idle connections are checked |

### 6.4 Connection Lifecycle within Adapter

```
Adapter.InitializeAsync()
    │
    ├── Parse endpoint configuration
    ├── Validate connection parameters
    └── Prepare connection factory
            │
Adapter.ConnectAsync()
    │
    ├── Create connection from pool
    ├── Authenticate (if required)
    ├── Start keep-alive loop
    └── Return health status
            │
Adapter.ExecuteCommandAsync()
    │
    ├── Acquire connection from pool
    ├── Send command data
    ├── Wait for response (with timeout)
    ├── Return result
    └── Release connection back to pool
            │
Adapter.DisconnectAsync()
    │
    ├── Stop keep-alive loop
    ├── Drain pending operations
    ├── Close all pooled connections
    └── Return health status
```

---

## 7. Command Pipeline

### 7.1 Pipeline Stages

```
┌─────────────────────────────────────────────────────────────────┐
│                     COMMAND PIPELINE                             │
│                                                                 │
│  ┌──────────┐                                                    │
│  │ Command  │  User submits: {deviceId, commandType, params}    │
│  │ Received │                                                    │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  FluentValidation rules per command type           │
│  │Validation│  • Required fields present                         │
│  │          │  • Parameter types correct                         │
│  │          │  • Values within allowed ranges                    │
│  └────┬─────┘  • Device exists and is online                     │
│       │        FAIL → 400 Bad Request                            │
│       ▼                                                          │
│  ┌──────────┐  Check user permissions                            │
│  │Authorization│  • User has device:command permission           │
│  │          │  • User has access to device's tenant              │
│  │          │  • Command requires approval? (dangerous ops)      │
│  └────┬─────┘  FAIL → 403 Forbidden                             │
│       │        INFO → Create approval request                    │
│       ▼                                                          │
│  ┌──────────┐  Resolve target adapter                            │
│  │ Routing  │  • Get device's adapter ID                         │
│  │          │  • Check adapter health                            │
│  │          │  • Check adapter capabilities                      │
│  │          │  • Verify command type supported                   │
│  └────┬─────┘  FAIL → 503 Service Unavailable                   │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Translate to adapter-native format                │
│  │Translation│  • Convert domain command → protocol command      │
│  │          │  • Apply adapter-specific encoding                 │
│  │          │  • Set timeouts from policy                        │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Dispatch to adapter                               │
│  │Execution │  • IDeviceAdapter.ExecuteCommandAsync()            │
│  │          │  • Monitor with timeout cancellation token         │
│  │          │  • Capture response and timing                     │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  If failed and retries remaining                   │
│  │  Retry   │  • Exponential backoff                             │
│  │  Logic   │  • Max retries from RetryPolicy                   │
│  │          │  • Publish CommandRetried event                    │
│  └────┬─────┘  FAIL after max retries → CommandFailed            │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Build CommandResult                               │
│  │ Response │  • Success/Failure + Output/Error                  │
│  │          │  • Duration, Metadata                              │
│  │          │  • Update Command aggregate status                 │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Publish domain event                              │
│  │  Events  │  • CommandCompleted or CommandFailed               │
│  │          │  • CommandTimedOut (if timeout)                    │
│  │          │  • Update device health score                      │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Log to audit trail                                │
│  │  Audit  │  • Who, what, when, result                         │
│  │          │  • Correlation ID for tracing                      │
│  │          │  • Store in audit log table                        │
│  └──────────┘                                                    │
└─────────────────────────────────────────────────────────────────┘
```

### 7.2 Command Types Registry

Adapters declare supported command types:

```
CommandDefinition
├── CommandType (string): "reboot", "status", "config_set", etc.
├── Description (string)
├── Parameters (List<ParameterDefinition>)
│   └── ParameterDefinition
│       ├── Name (string)
│       ├── Type (string): "string", "int", "bool", "json"
│       ├── Required (bool)
│       ├── DefaultValue (object?)
│       └── ValidationRules (string[])
├── RequiresApproval (bool)
├── Timeout (TimeSpan)
└── Idempotent (bool)
```

### 7.3 Command Result Schema

```
CommandResult
├── Success (bool)
├── Output (string) — human-readable result
├── Error (string?) — error message if failed
├── ErrorCode (string?) — machine-readable error code
├── Duration (TimeSpan)
├── Metadata (Dictionary<string, object>)
│   ├── rawResponse — adapter-native response
│   ├── deviceTimestamp — device's own timestamp
│   └── signalQuality — if applicable
└── Timestamp (DateTime)
```

---

## 8. Telemetry Pipeline

### 8.1 Pipeline Stages

```
┌─────────────────────────────────────────────────────────────────┐
│                    TELEMETRY PIPELINE                            │
│                                                                 │
│  ┌──────────┐                                                    │
│  │  Device  │  Device generates metric data                     │
│  │  Source  │  (sensor reading, GPS position, status)           │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Adapter receives raw data                        │
│  │ Adapter  │  • Parse protocol-specific format                 │
│  │ Receive  │  • Extract metric values                          │
│  │          │  • Attach device ID and timestamp                 │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Convert to platform format                       │
│  │Normalization│  • Map adapter metric names → canonical names  │
│  │          │  • Convert units (e.g., dBm → signal_strength)    │
│  │          │  • Add metadata (device type, firmware version)   │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Validate telemetry quality                       │
│  │Validation│  • Schema validation (all required fields)        │
│  │          │  • Range validation (values within bounds)        │
│  │          │  • Duplicate detection (dedup window: 5s)         │
│  │          │  • Staleness check (timestamp freshness)          │
│  └────┬─────┘  FAIL → Log warning, discard (don't block)       │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Enrich telemetry                                 │
│  │Enrichment│  • Add device metadata (name, location, tags)     │
│  │          │  • Compute derived metrics (e.g., uptime)         │
│  │          │  • Apply tenant-specific transformations          │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Store in time-series database                    │
│  │ Storage  │  • TimescaleDB hypertable insert                  │
│  │          │  • Update Redis cache (latest values)             │
│  │          │  • Batch inserts for high-throughput              │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Publish event                                     │
│  │Event Bus │  • TelemetryIngested event                        │
│  │          │  • Subscribers: Alarms, Rules, Digital Twin, AI   │
│  └────┬─────┘                                                    │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Evaluate alert rules                             │
│  │  Rules   │  • Threshold checks (e.g., battery < 20%)        │
│  │          │  • Anomaly detection (ML-based)                   │
│  │          │  • Pattern matching (sequence of events)          │
│  └────┬─────┘  TRIGGER → Create Alarm                           │
│       │                                                          │
│       ▼                                                          │
│  ┌──────────┐  Feed dashboards                                  │
│  │Dashboard │  • WebSocket push for real-time view              │
│  │          │  • Historical query for charts                    │
│  │          │  • Aggregated metrics for KPIs                    │
│  └──────────┘                                                    │
└─────────────────────────────────────────────────────────────────┘
```

### 8.2 Telemetry Event Schema

```
TelemetryEvent
├── EventId (Guid)
├── DeviceId (Guid)
├── AdapterId (string)
├── Timestamp (DateTime — device time)
├── ReceivedAt (DateTime — platform time)
├── Metrics (List<MetricValue>)
│   └── MetricValue
│       ├── Name (string): "signal_strength", "battery_level"
│       ├── Value (double)
│       ├── Unit (string): "dBm", "percent", "celsius"
│       └── Quality (MetricQuality): Good, Uncertain, Bad
├── Events (List<string>): ["low_battery_warning", "geofence_breach"]
├── FirmwareVersion (string)
└── Metadata (Dictionary<string, string>)
```

### 8.3 Throughput Requirements

| Metric | Target | Notes |
|--------|--------|-------|
| **Ingestion Rate** | 10,000 points/second | Per adapter instance |
| **End-to-End Latency** | < 500ms | Device → Dashboard |
| **Batch Size** | 1,000 points | TimescaleDB insert batch |
| **Dedup Window** | 5 seconds | Prevent duplicate processing |
| **Retention** | 24 months | Raw data; compressed after 7 days |

---

## 9. Error Handling

### 9.1 Error Classification

#### Adapter Errors

| Error Code | Severity | Description | Recovery |
|------------|----------|-------------|----------|
| `ADAPTER_INIT_FAILED` | Fatal | Adapter cannot initialize | Restart adapter host |
| `ADAPTER_CONNECT_FAILED` | Persistent | Cannot establish connection | Retry with backoff |
| `ADAPTER_AUTH_FAILED` | Persistent | Authentication failure | Alert admin, check credentials |
| `ADAPTER_PROTOCOL_ERROR` | Transient | Malformed protocol message | Retry, log for analysis |
| `ADAPTER_TIMEOUT` | Transient | Operation timed out | Retry with longer timeout |
| `ADAPTER_RATE_LIMITED` | Transient | Too many requests | Backoff, respect rate limits |
| `ADAPTER_DEVICE_NOT_FOUND` | Persistent | Device not registered | Register device first |
| `ADAPTER_UNSUPPORTED_COMMAND` | Persistent | Command not supported | Check capabilities |

#### Connection Errors

| Error Code | Severity | Description | Recovery |
|------------|----------|-------------|----------|
| `CONN_REFUSED` | Persistent | Endpoint refused connection | Check endpoint, retry later |
| `CONN_TIMEOUT` | Transient | Connection attempt timed out | Retry with backoff |
| `CONN_RESET` | Transient | Connection was reset | Reconnect automatically |
| `CONN_CLOSED` | Transient | Connection closed by peer | Reconnect automatically |
| `CONN_DNS_FAILED` | Persistent | DNS resolution failed | Check hostname |
| `CONN_TLS_FAILED` | Persistent | TLS handshake failed | Check certificates |

### 9.2 Retry Policy

```
RetryPolicy
├── MaxRetries (int): default 3
├── RetryInterval (TimeSpan): default 5s
├── BackoffMultiplier (double): default 2.0
├── MaxRetryInterval (TimeSpan): default 60s
└── RetryableErrors (string[]): error codes that trigger retry
```

**Retry Flow:**

```
Attempt 1 → Fail → Wait 5s
Attempt 2 → Fail → Wait 10s  (5s × 2.0)
Attempt 3 → Fail → Wait 20s  (10s × 2.0)
Attempt 4 → Fail → Give up, return CommandFailed
```

### 9.3 Circuit Breaker

For adapters with persistent failures:

```
CircuitBreaker
├── FailureThreshold (int): 5 consecutive failures
├── RecoveryTimeout (TimeSpan): 30s
├── HalfOpenMaxAttempts (int): 3
│
├── States:
│   ├── CLOSED → Normal operation
│   ├── OPEN → All commands fail fast (503)
│   └── HALF-OPEN → Test with limited commands
│
└── Transitions:
    ├── CLOSED + 5 failures → OPEN
    ├── OPEN + 30s timeout → HALF-OPEN
    ├── HALF-OPEN + success → CLOSED
    └── HALF-OPEN + failure → OPEN
```

### 9.4 Timeout Handling

| Operation | Default Timeout | Configurable |
|-----------|----------------|--------------|
| `InitializeAsync` | 30s | Yes |
| `ConnectAsync` | 15s | Yes |
| `ExecuteCommandAsync` | 30s | Yes (per command) |
| `DisconnectAsync` | 10s | Yes |
| `SubscribeTelemetry` | N/A (streaming) | No |
| Health Check | 5s | Yes |

### 9.5 Error Propagation

```
Adapter throws exception
       │
       ▼
┌──────────────────┐
│ Exception type?  │
└────────┬─────────┘
         │
    ┌────┼────┬────────────┐
    │    │    │            │
    ▼    ▼    ▼            ▼
Timeout Protocol Auth    Unknown
    │    │    │            │
    ▼    ▼    ▼            ▼
Retry  Retry  Fail      Fail
    │    │    │            │
    ▼    ▼    ▼            ▼
  ┌──────────────────────────┐
  │ Publish CommandFailed    │
  │ or CommandTimedOut event │
  │ Update Command aggregate │
  │ Update Device health     │
  │ Log to audit trail       │
  │ Alert if critical        │
  └──────────────────────────┘
```

---

## 10. Concurrency Model

### 10.1 Concurrency Strategy

| Concern | Strategy | Rationale |
|---------|----------|-----------|
| **Adapter Instances** | One instance per adapter type, shared across tenants | Reduces resource consumption |
| **Device Connections** | Connection pool per adapter instance | Handles hundreds of devices |
| **Command Execution** | `SemaphoreSlim` per device | Prevents command stacking on slow devices |
| **Telemetry Ingestion** | `Channel<T>` with bounded capacity | Backpressure without blocking adapters |
| **Health Checks** | `PeriodicTimer` in background service | Non-blocking, independent of commands |
| **Event Publishing** | `Channel<T>` → Background publisher | Decouples adapters from event bus |

### 10.2 Concurrency Patterns

**Per-Device Command Serialization:**
```
Device A ──► Command 1 ──► Execute ──► Complete ──► Command 2 ──► Execute
Device A ──► Command 2 (queued, waits for Command 1)
Device B ──► Command 3 ──► Execute (parallel with Device A)

SemaphoreSlim per DeviceId ensures:
- Commands to same device are serialized
- Commands to different devices run in parallel
```

**Telemetry Backpressure:**
```
Adapter produces telemetry → Channel<T> (bounded: 10,000 items)
                                    │
                                    ▼
                            Consumer reads from channel
                            Writes to TimescaleDB in batches
                                    │
                            If channel full:
                            - Adapter blocks on WriteAsync
                            - Natural backpressure applied
```

### 10.3 Resource Limits

| Resource | Limit | Action on Exceed |
|----------|-------|-----------------|
| Concurrent adapter instances | 20 | Reject new registrations |
| Connections per adapter | 500 | Reject new device connections |
| Commands per device per minute | 60 | Rate limit, return 429 |
| Telemetry buffer size | 10,000 events | Apply backpressure |
| Health check concurrent | 10 | Queue health checks |

---

## 11. Extensibility — Adding a New Manufacturer

### 11.1 Step-by-Step: Adding IsatDock

**Scenario:** A customer wants to integrate IsatDock (Inmarsat's fixed installation terminal) alongside IsatPhone.

#### Step 1: Create Adapter Project

```
ETOP.Adapter.IsatDock/
├── ETOP.Adapter.IsatDock.csproj
├── IsatDockAdapter.cs          : IDeviceAdapter
├── IsatDockAdapterFactory.cs   : IAdapterFactory
├── Protocol/
│   ├── IsatDockProtocol.cs     : Connection protocol
│   ├── CommandTranslator.cs    : Domain → Protocol commands
│   └── TelemetryParser.cs      : Protocol → Domain telemetry
├── adapter.json                : Manifest
└── Tests/
    ├── UnitTests/
    ├── IntegrationTests/
    └── ContractTests/
```

#### Step 2: Implement Manifest (adapter.json)

```json
{
  "adapterId": "isatdock",
  "name": "Inmarsat IsatDock Adapter",
  "version": "1.0.0",
  "description": "Adapter for Inmarsat IsatDock fixed terminals",
  "manufacturer": "Inmarsat",
  "entryPoint": "ETOP.Adapter.IsatDock.dll",
  "factoryType": "ETOP.Adapter.IsatDock.IsatDockAdapterFactory",
  "supportedDeviceTypes": [
    {
      "deviceTypeId": "isatdock-100",
      "name": "IsatDock 100",
      "capabilities": ["telemetry", "GPS", "voice", "recording", "firmware-update"]
    },
    {
      "deviceTypeId": "isatdock-200",
      "name": "IsatDock 200",
      "capabilities": ["telemetry", "GPS", "voice", "recording", "data", "firmware-update"]
    }
  ],
  "protocols": ["MQTT", "SIP"],
  "requirements": {
    "minPlatformVersion": "1.0.0",
    "permissions": ["device:read", "device:write", "telemetry:write"]
  }
}
```

#### Step 3: Implement IDeviceAdapter

```csharp
public class IsatDockAdapter : IDeviceAdapter
{
    public string AdapterId => "isatdock";
    public string Version => "1.0.0";
    public string DisplayName => "Inmarsat IsatDock Adapter";

    public IReadOnlyList<DeviceTypeDefinition> SupportedDeviceTypes => new[]
    {
        new DeviceTypeDefinition { DeviceTypeId = "isatdock-100", ... },
        new DeviceTypeDefinition { DeviceTypeId = "isatdock-200", ... }
    };

    public async Task<AdapterInitResult> InitializeAsync(
        AdapterConfiguration config, CancellationToken ct)
    {
        // Parse MQTT broker URL, credentials
        // Validate configuration
        // Prepare protocol handler
    }

    public async Task<AdapterHealth> ConnectAsync(CancellationToken ct)
    {
        // Connect to MQTT broker
        // Subscribe to device topics
        // Start telemetry listener
    }

    public async Task<CommandResult> ExecuteCommandAsync(
        DeviceCommand command, CancellationToken ct)
    {
        // Translate command to IsatDock MQTT payload
        // Publish to device topic
        // Wait for response (with timeout)
        // Parse response
    }

    public IAsyncEnumerable<TelemetryEvent> SubscribeTelemetryAsync(
        CancellationToken ct)
    {
        // Yield telemetry events from MQTT subscription
    }

    // ... other interface members
}
```

#### Step 4: Run Contract Tests

```csharp
public class IsatDockContractTests : AdapterTestHarness
{
    protected override IDeviceAdapter CreateAdapter()
        => new IsatDockAdapter();

    protected override MockDeviceSimulator CreateSimulator()
        => new MockIsatDockSimulator();

    // All base class tests run automatically
    // Verify IDeviceAdapter contract compliance
}
```

#### Step 5: Deploy

1. Build adapter package
2. Place DLL in adapter directory
3. Platform auto-discovers on next scan
4. Register via API or UI
5. Configure MQTT endpoint and credentials
6. Adapter connects, reports capabilities
7. Devices are discoverable through adapter

### 11.2 Adding Other Manufacturers

| Manufacturer | Protocol | Connection Type | Key Differences |
|---|---|---|---|
| **AudioCodes** | REST API + SIP | REST + SIP | REST for config, SIP for voice |
| **Cisco** | NETCONF + SNMP | SSH + UDP | NETCONF for config, SNMP for monitoring |
| **Mikrotik** | REST API + SNMP | REST + UDP | REST for commands, SNMP for telemetry |
| **Iridium** | ISU Protocol | TCP | Binary protocol, SBD messaging |

Each follows the same pattern:
1. Create adapter project
2. Implement `IDeviceAdapter`
3. Declare capabilities in manifest
4. Write contract tests
5. Deploy to adapter directory

### 11.3 No Core Modifications

The platform **never** needs to be modified to add a new adapter:

```
Before adding IsatDock:
  Core: [DeviceRegistry] [CommandRouter] [TelemetryIngestion]
  Adapters: [IsatPhone]

After adding IsatDock:
  Core: [DeviceRegistry] [CommandRouter] [TelemetryIngestion]  ← UNCHANGED
  Adapters: [IsatPhone] [IsatDock]  ← NEW adapter only
```

---

## 12. Sprint 3 Scope & Certification Criteria

### 12.1 Sprint 3 Deliverables

| Deliverable | Description | Priority |
|---|---|---|
| **Device Domain** | Device, DeviceType, DeviceAdapter, DeviceGroup aggregates | Must Have |
| **Command Domain** | Command aggregate, CommandStatus, CommandResult | Must Have |
| **Adapter Framework Core** | IDeviceAdapter, IAdapterRegistry, IAdapterFactory interfaces | Must Have |
| **Adapter Lifecycle Service** | Background service managing adapter state machine | Must Have |
| **Command Pipeline** | Validation → Authorization → Routing → Execution → Events → Audit | Must Have |
| **Telemetry Pipeline** | Receive → Normalize → Validate → Store → Events → Rules | Must Have |
| **Connection Abstractions** | IConnection, IConnectionPool for all connection types | Must Have |
| **Capability Model** | DeviceCapabilities, AdapterCapabilities, Capability Discovery | Must Have |
| **Error Handling** | Retry policy, Circuit breaker, Timeout handling | Must Have |
| **Concurrency** | Per-device command serialization, telemetry backpressure | Must Have |
| **IsatPhone Adapter** | Reference implementation (MQTT + AT commands) | Must Have |
| **Adapter Test Harness** | Base class for adapter contract tests | Should Have |
| **Architecture Tests** | Device module Clean Architecture enforcement | Must Have |
| **Integration Tests** | API endpoint testing with InMemory DB + mock adapters | Must Have |
| **Unit Tests** | 90%+ coverage on Domain, 80%+ on Application | Must Have |

### 12.2 Adapter Certification Checklist

Every adapter must pass these criteria before being considered "certified":

| # | Criterion | Test Type | Pass Criteria |
|---|-----------|-----------|---------------|
| 1 | **Connect** | Integration | Adapter connects to simulated device successfully |
| 2 | **Disconnect** | Integration | Adapter disconnects gracefully, no resource leaks |
| 3 | **Reconnect** | Integration | Adapter recovers from connection loss automatically |
| 4 | **Health Check** | Unit | `GetHealth()` returns accurate status at all lifecycle states |
| 5 | **Command Execution** | Integration | All supported command types execute and return results |
| 6 | **Timeout Handling** | Integration | Commands timeout correctly, adapter doesn't hang |
| 7 | **Retry Logic** | Integration | Transient failures trigger retry with exponential backoff |
| 8 | **Telemetry Reception** | Integration | Telemetry events stream correctly to platform |
| 9 | **Event Publishing** | Integration | Domain events published for all state changes |
| 10 | **Audit Logging** | Integration | All operations logged with correlation ID |
| 11 | **Capability Discovery** | Unit | `GetCapabilities()` returns correct capabilities |
| 12 | **Configuration Validation** | Unit | Invalid config rejected with clear error messages |
| 13 | **Performance Baseline** | Performance | Meets throughput targets (10K points/sec telemetry) |
| 14 | **Contract Tests** | Unit | 100% pass rate on `AdapterTestHarness` base tests |
| 15 | **Error Isolation** | Integration | Adapter crash doesn't affect other adapters or platform |

### 12.3 Performance Targets

| Metric | Target | Measurement |
|---|---|---|
| Command Latency (p50) | < 100ms | Adapter execution time only |
| Command Latency (p99) | < 1s | Adapter execution time only |
| Telemetry Ingestion | 10K points/sec | Per adapter instance |
| Memory per Adapter | < 50MB | Steady state, 100 devices |
| Startup Time | < 5s | Initialize + Connect |
| Reconnection Time | < 10s | After connection loss |

---

## Appendix A — Glossary

| Term | Definition |
|------|-----------|
| **Adapter** | A module that translates between ETOP's domain model and a device manufacturer's native protocol |
| **Adapter Host** | The .NET 8 process that loads and runs adapters |
| **Capability** | A declared ability of a device or adapter (e.g., "supports GPS") |
| **Connection** | A communication channel to a device (MQTT, SSH, REST, etc.) |
| **Device** | A physical or virtual telecom device managed by ETOP |
| **Device Type** | A category of devices with shared capabilities and command sets |
| **Driver** | A lower-level protocol implementation used by an adapter (deprecated term — use Connection) |
| **Health Score** | A 0-100 score indicating device operational health |
| **Session** | An authenticated connection to a device (for protocols that require it) |
| **Telemetry** | Time-series data points generated by devices |
| **Telemetry Stream** | A named collection of related metrics from a device |

## Appendix B — Related Documents

| Document | Reference |
|----------|-----------|
| ADR-010 | Plugin Sandbox Isolation |
| ADR-012 | Event Catalog Design |
| ADR-020 | Phase 1 MVP Scope |
| Chapter 5 | Bounded Contexts |
| Chapter 8 | Device Adapter Framework (Handbook) |
| Sprint 2 Closure Review | architecture/reviews/sprint-2-closure-review.md |
