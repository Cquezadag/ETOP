# Chapter 18 — Digital Twin

## 18.1 Design Goals

The Digital Twin provides a virtual representation of every managed device — its current state, configuration, capabilities, health, and history.

```
┌─────────────────────────────────────────────────────────────────┐
│                      DIGITAL TWIN                                │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                    Twin Model                                 │ │
│  │                                                              │ │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐  │ │
│  │  │ Identity │  │ State    │  │ Config   │  │Capabilit.│  │ │
│  │  │          │  │          │  │          │  │          │  │ │
│  │  │ • ID     │  │ • Status │  │ • Params │  │ • Features│ │ │
│  │  │ • Name   │  │ • Health │  │ • FW Ver │  │ • Protos │  │ │
│  │  │ • Type   │  │ • Metrics│  │ • Settings│ │ • Limits │  │ │
│  │  │ • Serial │  │ • Location│ │ • Limits │  │          │  │ │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘  │ │
│  │                                                              │ │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐  │ │
│  │  │ Relations│  │ History  │  │ Events   │  │ Predict. │  │ │
│  │  │          │  │          │  │          │  │          │  │ │
│  │  │ • Parent │  │ • State  │  │ • Alarm  │  │ • Health │  │ │
│  │  │ • Children│ │ • Config │  │ • Command│  │ • Failure│  │ │
│  │  │ • Peers  │  │ • Metrics│  │ • Telem. │  │ • MTBF   │  │ │
│  │  │ • Site   │  │ • Events │  │ • Audit  │  │ • MTTR   │  │ │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘  │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                    Twin Services                              │ │
│  │                                                              │ │
│  │  • State Synchronization (real-time from telemetry)          │ │
│  │  • Configuration Drift Detection                             │ │
│  │  • Health Prediction (AI-powered)                            │ │
│  │  • Impact Analysis (what-if scenarios)                       │ │
│  │  • Capacity Planning                                         │ │
│  │  • Dependency Mapping                                        │ │
│  └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## 18.2 Twin Model

```csharp
public record DigitalTwin
{
    // Identity
    public TwinId TwinId { get; init; }
    public DeviceId DeviceId { get; init; }
    public TenantId TenantId { get; init; }
    public string Name { get; init; }
    public DeviceTypeDefinition DeviceType { get; init; }
    public string SerialNumber { get; init; }
    public string FirmwareVersion { get; init; }
    
    // Current State
    public TwinState State { get; init; }
    
    // Configuration
    public TwinConfiguration Configuration { get; init; }
    
    // Capabilities
    public CapabilitySet Capabilities { get; init; }
    
    // Health
    public TwinHealth Health { get; init; }
    
    // Location
    public GeoLocation? Location { get; init; }
    
    // Relationships
    public TwinRelationships Relationships { get; init; }
    
    // History
    public TwinHistory History { get; init; }
    
    // Metadata
    public Dictionary<string, object> Metadata { get; init; }
    public Instant LastUpdatedAt { get; init; }
    public Instant CreatedAt { get; init; }
}

public record TwinState
{
    public DeviceStatus Status { get; init; }
    public HealthScore HealthScore { get; init; }
    public Dictionary<string, object> CurrentMetrics { get; init; }
    public Dictionary<string, object> CustomState { get; init; }
    public Instant LastTelemetryAt { get; init; }
}

public record TwinConfiguration
{
    public Dictionary<string, object> Parameters { get; init; }
    public string FirmwareVersion { get; init; }
    public Instant LastConfiguredAt { get; init; }
    public Guid? ConfiguredBy { get; init; }
    public IReadOnlyList<ConfigChangeEntry> ChangeHistory { get; init; }
}

public record TwinHealth
{
    public HealthScore Score { get; init; }
    public HealthTrend Trend { get; init; }  // Improving, Stable, Degrading
    public IReadOnlyList<HealthFactor> Factors { get; init; }
    public Instant LastEvaluatedAt { get; init; }
    public TimeSpan Uptime { get; init; }
    public int TotalAlarms { get; init; }
    public int ActiveAlarms { get; init; }
    public TimeSpan MeanTimeBetweenFailures { get; init; }
    public TimeSpan MeanTimeToRepair { get; init; }
}

public record TwinRelationships
{
    public DeviceId? ParentDeviceId { get; init; }
    public IReadOnlyList<DeviceId> ChildDeviceIds { get; init; }
    public IReadOnlyList<DeviceId> PeerDeviceIds { get; init; }
    public SiteId? SiteId { get; init; }
    public IReadOnlyList<string> DependentServices { get; init; }
}

public record TwinHistory
{
    public IReadOnlyList<StateChangeEntry> StateChanges { get; init; }
    public IReadOnlyList<ConfigChangeEntry> ConfigChanges { get; init; }
    public IReadOnlyList<MetricSnapshot> MetricSnapshots { get; init; }
    public IReadOnlyList<EventSummary> RecentEvents { get; init; }
}
```

## 18.3 State Synchronization

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│  Device      │     │  Telemetry   │     │  Digital     │
│  Adapter     │────►│  Handler     │────►│  Twin        │
│              │     │              │     │  Service     │
└──────────────┘     └──────────────┘     └──────┬───────┘
                                                  │
                           ┌──────────────────────┼──────────────┐
                           ▼                      ▼              ▼
                    ┌──────────────┐     ┌──────────────┐ ┌──────────┐
                    │  Update      │     │  Detect      │ │Publish   │
                    │  State       │     │  Drift       │ │TwinUpdated│
                    │              │     │              │ │Event     │
                    └──────────────┘     └──────────────┘ └──────────┘
```

### Synchronization Rules

| Event | Action |
|-------|--------|
| `TelemetryIngested` | Update metrics, recalculate health |
| `DeviceStatusChanged` | Update status, record state change |
| `CommandCompleted` | Update state if command affected config |
| `AlarmRaised` | Increment alarm count, recalculate health |
| `AlarmResolved` | Decrement alarm count, recalculate health |
| `DeviceFirmwareUpdated` | Update firmware version, record config change |

## 18.4 Configuration Drift Detection

```json
{
  "driftId": "drift-001",
  "twinId": "twin-ISAT-001",
  "deviceId": "ISAT-001",
  "detectedAt": "2026-07-13T10:30:00Z",
  "parameter": "powerMode",
  "expectedValue": "low_power",
  "actualValue": "full_power",
  "severity": "minor",
  "source": "telemetry_inference",
  "remediation": {
    "type": "auto",
    "workflowId": "wf-config-remediation",
    "status": "pending"
  }
}
```

### Drift Detection Strategies

| Strategy | Description | Confidence |
|----------|-------------|------------|
| **Telemetry inference** | Infer config from telemetry patterns | Medium |
| **Command audit** | Compare expected vs actual after commands | High |
| **Periodic poll** | Regular config query to device | High |
| **User report** | Manual flagging by operator | Low |

## 18.5 Health Prediction

### AI-Powered Prediction

```json
{
  "predictionId": "pred-001",
  "twinId": "twin-ISAT-001",
  "deviceId": "ISAT-001",
  "predictedAt": "2026-07-13T10:30:00Z",
  "forecastHorizon": "7d",
  "predictions": [
    {
      "metric": "batteryLevel",
      "currentValue": 78,
      "predictedValues": [
        { "date": "2026-07-14", "value": 72 },
        { "date": "2026-07-15", "value": 65 },
        { "date": "2026-07-16", "value": 58 },
        { "date": "2026-07-17", "value": 50 },
        { "date": "2026-07-18", "value": 42 },
        { "date": "2026-07-19", "value": 35 },
        { "date": "2026-07-20", "value": 28 }
      ],
      "threshold": 20,
      "estimatedBreachDate": "2026-07-22",
      "confidence": 0.85,
      "recommendation": "Schedule battery replacement within 10 days"
    }
  ],
  "overallHealthTrend": "degrading",
  "confidenceScore": 0.82
}
```

## 18.6 Impact Analysis

```json
{
  "analysisId": "impact-001",
  "scenario": "What happens if device ISAT-001 goes offline?",
  "affectedDevices": [
    { "deviceId": "ISAT-002", "impact": "degraded", "reason": "Dependent for relay" }
  ],
  "affectedServices": [
    { "service": "Site-A-Voice", "impact": "partial_outage" },
    { "service": "Site-A-Data", "impact": "degraded" }
  ],
  "estimatedDowntime": "PT2H",
  "estimatedCostUsd": 5000,
  "recommendedMitigation": "Failover to ISAT-003 backup link"
}
```

## 18.7 Twin API

```
GET    /api/v1/digital-twins                    # List all twins
GET    /api/v1/digital-twins/{id}               # Get twin
GET    /api/v1/digital-twins/{id}/state         # Get current state
GET    /api/v1/digital-twins/{id}/history       # Get history
GET    /api/v1/digital-twins/{id}/health        # Get health details
GET    /api/v1/digital-twins/{id}/predictions   # Get AI predictions
GET    /api/v1/digital-twins/{id}/relationships # Get dependencies
POST   /api/v1/digital-twins/{id}/impact-analysis  # Run impact analysis
GET    /api/v1/digital-twins/{id}/config-drift  # Check config drift
POST   /api/v1/digital-twins/{id}/remediate     # Auto-remediate drift
```
