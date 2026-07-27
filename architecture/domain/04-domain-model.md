# Chapter 4 — Domain Model

> **v2.0 Change**: Added `TenantIsolationLevelChanged` event to Tenant aggregate (ADR-011).

## 4.1 Ubiquitous Language

The following terms are used consistently across code, APIs, documentation, and conversations:

| Term | Definition |
|------|-----------|
| **Device** | A physical or virtual piece of telecom equipment managed by ETOP |
| **Device Type** | A category of device (e.g., IsatPhone, Router, PBX) |
| **Device Adapter** | A software component that translates between ETOP and a specific device type |
| **Telemetry** | Time-series data points emitted by devices (metrics, states, events) |
| **Alarm** | A condition detected on a device that requires attention |
| **Incident** | A correlated group of alarms representing a larger problem |
| **Command** | An operation sent to a device (e.g., reboot, firmware update, config push) |
| **Workflow** | A sequence of automated actions triggered by events or schedules |
| **Digital Twin** | A virtual representation of a device's state, config, and capabilities |
| **Tenant** | An organizational unit that owns and manages devices |
| **Organization** | The top-level entity representing a customer or business unit |
| **Site** | A physical location where devices are deployed |
| **Firmware** | Software version running on a device |
| **Capability** | A feature or function a device supports |
| **Health Score** | A computed metric representing device health (0–100) |

## 4.2 Aggregates

### 4.2.1 Organization Aggregate

```
Organization (Aggregate Root)
├── OrganizationId (Value Object - GUID)
├── Name (Value Object - NonEmptyString)
├── Slug (Value Object - URLSafeSlug)
├── Plan (Value Object - SubscriptionPlan)
├── Settings (Value Object - OrganizationSettings)
├── Status (Value Object - OrganizationStatus)
├── CreatedAt (Value Object - Instant)
├── UpdatedAt (Value Object - Instant)
└── Events
    ├── OrganizationCreated
    ├── OrganizationUpdated
    ├── OrganizationSuspended
    └── OrganizationDeleted
```

### 4.2.2 Device Aggregate

```
Device (Aggregate Root)
├── DeviceId (Value Object - GUID)
├── TenantId (Value Object - GUID) → references Organization
├── Name (Value Object - NonEmptyString)
├── DeviceTypeId (Value Object - GUID)
├── SerialNumber (Value Object - SerialNumber)
├── FirmwareVersion (Value Object - SemVer)
├── Status (Value Object - DeviceStatus)
├── HealthScore (Value Object - HealthScore 0-100)
├── Location (Value Object - GeoLocation)
├── Capabilities (Value Object - CapabilitySet)
├── Configuration (Value Object - DeviceConfiguration)
├── Metadata (Value Object - JsonBag)
├── LastSeenAt (Value Object - Instant?)
├── RegisteredAt (Value Object - Instant)
└── Events
    ├── DeviceRegistered
    ├── DeviceStatusChanged
    ├── DeviceHealthUpdated
    ├── DeviceLocationUpdated
    ├── DeviceFirmwareUpdated
    └── DeviceDecommissioned
```

### 4.2.3 Alarm Aggregate

```
Alarm (Aggregate Root)
├── AlarmId (Value Object - GUID)
├── TenantId (Value Object - GUID)
├── DeviceId (Value Object - GUID)
├── Severity (Value Object - AlarmSeverity)
├── Category (Value Object - AlarmCategory)
├── Message (Value Object - LocalizedText)
├── Source (Value Object - AlarmSource)
├── Status (Value Object - AlarmStatus)
├── OccurredAt (Value Object - Instant)
├── AcknowledgedAt (Value Object - Instant?)
├── ResolvedAt (Value Object - Instant?)
├── AcknowledgedBy (Value Object - UserId?)
├── CorrelationId (Value Object - CorrelationId?)
├── IncidentId (Value Object - IncidentId?)
├── Metrics (Value Object - AlarmMetrics)
└── Events
    ├── AlarmRaised
    ├── AlarmAcknowledged
    ├── AlarmResolved
    ├── AlarmEscalated
    └── AlarmCorrelated
```

### 4.2.4 Command Aggregate

```
Command (Aggregate Root)
├── CommandId (Value Object - GUID)
├── TenantId (Value Object - GUID)
├── DeviceId (Value Object - GUID)
├── CommandType (Value Object - CommandType)
├── Parameters (Value Object - JsonBag)
├── Status (Value Object - CommandStatus)
├── Result (Value Object - CommandResult?)
├── RequestedBy (Value Object - UserId)
├── RequestedAt (Value Object - Instant)
├── StartedAt (Value Object - Instant?)
├── CompletedAt (Value Object - Instant?)
├── Timeout (Value Object - TimeSpan)
├── RetryCount (Value Object - int)
└── Events
    ├── CommandDispatched
    ├── CommandStarted
    ├── CommandCompleted
    ├── CommandFailed
    ├── CommandTimedOut
    └── CommandRetried
```

### 4.2.5 Workflow Aggregate

```
Workflow (Aggregate Root)
├── WorkflowId (Value Object - GUID)
├── TenantId (Value Object - GUID)
├── Name (Value Object - NonEmptyString)
├── Description (Value Object - Text?)
├── Definition (Value Object - WorkflowDefinition)
├── Status (Value Object - WorkflowStatus)
├── TriggerType (Value Event - TriggerType)
├── TriggerConfig (Value Object - JsonBag)
├── Version (Value Object - int)
├── CreatedBy (Value Object - UserId)
├── CreatedAt (Value Object - Instant)
├── UpdatedAt (Value Object - Instant)
└── Events
    ├── WorkflowCreated
    ├── WorkflowActivated
    ├── WorkflowDeactivated
    ├── WorkflowExecuted
    └── WorkflowFailed

WorkflowExecution (Entity - within Workflow context)
├── ExecutionId (Value Object - GUID)
├── WorkflowId (Value Object - GUID)
├── Status (Value Object - ExecutionStatus)
├── Input (Value Object - JsonBag)
├── Output (Value Object - JsonBag?)
├── StartedAt (Value Object - Instant)
├── CompletedAt (Value Object - Instant?)
├── StepExecutions (Collection of StepExecution)
└── Events
    ├── ExecutionStarted
    ├── ExecutionCompleted
    ├── ExecutionFailed
    └── ExecutionRetried
```

### 4.2.6 Incident Aggregate

```
Incident (Aggregate Root)
├── IncidentId (Value Object - GUID)
├── TenantId (Value Object - GUID)
├── Title (Value Object - NonEmptyString)
├── Description (Value Object - Text?)
├── Severity (Value Object - IncidentSeverity)
├── Status (Value Object - IncidentStatus)
├── AlarmIds (Value Object - Collection<AlarmId>)
├── DeviceIds (Value Object - Collection<DeviceId>)
├── AssignedTo (Value Object - UserId?)
├── CreatedAt (Value Object - Instant)
├── UpdatedAt (Value Object - Instant)
├── ResolvedAt (Value Object - Instant?)
└── Events
    ├── IncidentCreated
    ├── IncidentAssigned
    ├── IncidentEscalated
    ├── IncidentResolved
    └── IncidentReopened
```

### 4.2.7 Tenant/User Aggregate (IAM)

```
Tenant (Aggregate Root)
├── TenantId (Value Object - GUID)
├── OrganizationId (Value Object - GUID)
├── Name (Value Object - NonEmptyString)
├── Plan (Value Object - TenantPlan)
├── Quotas (Value Object - TenantQuotas)
├── IsolationLevel (Value Object - TenantIsolationLevel)
├── Status (Value Object - TenantStatus)
└── Events
    ├── TenantProvisioned
    ├── TenantSuspended
    ├── TenantQuotaUpdated
    └── TenantIsolationLevelChanged

User (Aggregate Root)
├── UserId (Value Object - GUID)
├── Email (Value Object - Email)
├── DisplayName (Value Object - NonEmptyString)
├── PasswordHash (Value Object - PasswordHash)
├── Status (Value Object - UserStatus)
├── Roles (Value Object - Collection<Role>)
├── MfaEnabled (Value Object - bool)
├── LastLoginAt (Value Object - Instant?)
├── CreatedAt (Value Object - Instant)
└── Events
    ├── UserRegistered
    ├── UserActivated
    ├── UserDeactivated
    ├── UserRoleChanged
    └── UserPasswordChanged
```

## 4.3 Value Objects

| Value Object | Type | Invariants |
|-------------|------|-----------|
| `GUID` | Identifier | Must be valid GUID v4 |
| `Email` | String | Must match email regex; lowercase normalized |
| `NonEmptyString` | String | Length 1–255; trimmed |
| `SemVer` | String | Must follow SemVer 2.0.0 |
| `URLSafeSlug` | String | Lowercase alphanumeric + hyphens; 1–63 chars |
| `GeoLocation` | Composite | Latitude (-90 to 90), Longitude (-180 to 180), Altitude? |
| `HealthScore` | Integer | 0–100 |
| `AlarmSeverity` | Enum | Critical, Major, Minor, Warning, Info |
| `AlarmStatus` | Enum | Active, Acknowledged, Resolved, Closed |
| `DeviceStatus` | Enum | Online, Offline, Degraded, Maintenance, Decommissioned |
| `TenantIsolationLevel` | Enum | Shared, DedicatedSchema, DedicatedDatabase |
| `CommandStatus` | Enum | Pending, Dispatched, InProgress, Completed, Failed, TimedOut |
| `WorkflowStatus` | Enum | Draft, Active, Paused, Disabled |
| `ExecutionStatus` | Enum | Running, Completed, Failed, Cancelled, Retrying |
| `IncidentStatus` | Enum | Open, Investigating, Identified, Monitoring, Resolved, Closed |
| `Instant` | Timestamp | UTC; ISO 8601 |
| `TimeSpan` | Duration | Must be positive |
| `JsonBag` | JSON | Valid JSON object |
| `PasswordHash` | String | bcrypt hash |
| `CorrelationId` | GUID | Used for distributed tracing |
| `SerialNumber` | String | Device-specific format; validated per adapter |

## 4.4 Domain Services

| Service | Aggregate | Responsibility |
|---------|-----------|---------------|
| `AlarmCorrelationService` | Alarm, Incident | Groups related alarms into incidents using rules and AI |
| `HealthScoringService` | Device | Computes device health score from telemetry and alarms |
| `CommandOrchestrationService` | Command | Dispatches commands to adapters with retry and timeout |
| `WorkflowExecutionService` | Workflow | Executes workflow definitions, manages step sequencing |
| `TelemetryAggregationService` | Device | Aggregates raw telemetry into rollups (5m, 1h, 1d) |
| `DigitalTwinSynchronizationService` | DigitalTwin | Syncs twin state from device telemetry and commands |
| `NotificationDispatchService` | Notification | Routes notifications to appropriate channels based on rules |
| `AccessControlService` | User, Tenant | Enforces RBAC and ABAC policies |
| `AdapterRegistryService` | Device | Manages adapter discovery, health, and routing |
| `PluginLifecycleService` | Plugin | Manages plugin install, enable, disable, uninstall |

## 4.5 Business Rules

| Rule ID | Rule | Enforcement Point |
|---------|------|-------------------|
| BR-01 | A device must be registered to exactly one tenant | Device Aggregate |
| BR-02 | A device cannot send telemetry while in Decommissioned status | Telemetry Handler |
| BR-03 | An alarm can only be acknowledged by a user with `alarm:ack` permission | Access Control |
| BR-04 | A command can only target a device belonging to the same tenant | Command Handler |
| BR-05 | A workflow cannot be activated without at least one step | Workflow Aggregate |
| BR-06 | Health score is recalculated on every telemetry ingestion | Health Scoring Service |
| BR-07 | An incident is auto-created when ≥3 alarms correlate within 5 minutes | Alarm Correlation Service |
| BR-08 | Firmware updates require explicit user confirmation (double opt-in) | Command Handler |
| BR-09 | A user cannot delete their own account if they are the last admin | User Aggregate |
| BR-10 | Plugin installation requires admin role and security scan approval | Plugin Lifecycle Service |
| BR-11 | Tenant quotas cannot be exceeded; soft limits trigger notifications | Tenant Aggregate |
| BR-12 | All mutations must be audited with actor, timestamp, and change diff | Event Handler |

## 4.6 Domain Events Catalog

| Event | Aggregate | Trigger | Consumers |
|-------|-----------|---------|-----------|
| `OrganizationCreated` | Organization | New org provisioned | IAM, Billing, Notification |
| `DeviceRegistered` | Device | Device onboarded | Telemetry, Maps, DigitalTwin |
| `DeviceStatusChanged` | Device | Status transition | Alarms, Dashboard, Notification |
| `DeviceHealthUpdated` | Device | Health score recalculated | Dashboard, AI, Notification |
| `AlarmRaised` | Alarm | Threshold exceeded | Correlation, Notification, Workflow |
| `AlarmAcknowledged` | Alarm | User acknowledges | Audit, Dashboard |
| `AlarmResolved` | Alarm | Condition cleared | Audit, Incident, Dashboard |
| `CommandDispatched` | Command | Command sent to adapter | Audit, Adapter |
| `CommandCompleted` | Command | Command succeeded | Audit, Dashboard, DigitalTwin |
| `CommandFailed` | Command | Command failed | Audit, Notification, Workflow |
| `WorkflowExecuted` | Workflow | Workflow run completed | Audit, Dashboard |
| `IncidentCreated` | Incident | Correlation engine triggers | Notification, Dashboard, AI |
| `IncidentResolved` | Incident | All alarms resolved | Audit, Dashboard, Notification |
| `TelemetryIngested` | Telemetry | Raw data received | TimeSeries, Health, DigitalTwin |
| `PluginInstalled` | Plugin | Plugin deployed | Marketplace, Notification |
| `UserRegistered` | User | New user created | IAM, Notification |
| `TenantQuotaWarning` | Tenant | Approaching limit | Notification, Dashboard |
| `TenantIsolationLevelChanged` | Tenant | Isolation level migrated | IAM, Devices, Notification |

## 4.7 Anti-Corruption Layers

Each bounded context communicates with external systems through an anti-corruption layer:

| Context | External System | ACL Responsibility |
|---------|----------------|-------------------|
| Devices | Device Adapters | Translates adapter-specific protocols to domain events |
| AI | LLM Providers | Normalizes request/response across providers (OpenAI, Gemini, etc.) |
| Maps | Map Providers | Normalizes geocoding, routing, tile rendering |
| Notifications | Email/SMS/Push Providers | Normalizes send/receipt across providers |
| IAM | LDAP/AD/OIDC Providers | Normalizes authentication across identity providers |
| Integrations | External NMS/OSS | Normalizes northbound API integrations |
