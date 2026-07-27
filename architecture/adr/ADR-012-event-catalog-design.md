# ADR-012: Event Catalog Design Principles

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-005 |

## Context

The original event catalog defined ~84 event types before any code was written. Analysis revealed that ~36 events were CRUD operations without real consumers (e.g., `OrganizationUpdated`, `DeviceUpdated`, `AlarmRuleCreated`). This creates maintenance overhead, event bus noise, and developer confusion.

## Decision

### Event Catalog Size

Consolidate from ~84 to **~42 events** (50% reduction).

### Design Principles

1. **Events represent domain state changes, not database mutations.** `DeviceStatusChanged` is a domain event; `DeviceUpdated` is a CRUD mutation.

2. **Every event must have at least one consumer.** Events without consumers are noise.

3. **Events are named in past tense.** `AlarmRaised`, not `RaiseAlarm`.

4. **Events carry semantic payloads.** Include enough context for consumers to act without additional queries.

5. **Events are versioned.** Schema version in envelope; backward-compatible changes are minor bumps.

6. **Events are idempotent.** Consumers must handle duplicate delivery gracefully using `EventId`.

### Consolidated Event Catalog

#### IAM (7 events)
- `UserRegistered`
- `UserActivated`
- `UserDeactivated`
- `UserRoleChanged`
- `UserPasswordChanged`
- `MfaEnabled`
- `MfaDisabled`

#### Organizations (6 events)
- `OrganizationCreated`
- `OrganizationSuspended`
- `OrganizationDeleted`
- `TenantProvisioned`
- `TenantSuspended`
- `SiteCreated`

#### Devices (7 events)
- `DeviceRegistered`
- `DeviceStatusChanged`
- `DeviceHealthUpdated`
- `DeviceLocationUpdated`
- `DeviceFirmwareUpdated`
- `DeviceDecommissioned`
- `DeviceGroupChanged`

#### Telemetry (3 events)
- `TelemetryIngested`
- `TelemetryAlertTriggered`
- `TelemetryRollupCompleted`

#### Alarms (7 events)
- `AlarmRaised`
- `AlarmAcknowledged`
- `AlarmResolved`
- `AlarmEscalated`
- `AlarmSuppressed`
- `AlarmCorrelated`
- `AlarmRuleChanged`

#### Commands (5 events)
- `CommandDispatched`
- `CommandStatusChanged`
- `CommandCompleted`
- `CommandFailed`
- `CommandTimedOut`

#### Incidents (5 events)
- `IncidentCreated`
- `IncidentAssigned`
- `IncidentEscalated`
- `IncidentResolved`
- `IncidentReopened`

#### Automation (4 events)
- `WorkflowCreated`
- `WorkflowStatusChanged`
- `WorkflowExecuted`
- `ScheduledTaskTriggered`

#### Other (remaining events)
- Maps: `GeofenceCreated`, `GeofenceBreached` (2)
- Notifications: `NotificationDispatched`, `NotificationStatusChanged` (2)
- Reports: `ReportGenerated`, `ReportStatusChanged` (2)
- Configuration: `ConfigChanged` (1)
- Plugins: `PluginInstalled`, `PluginStatusChanged`, `PluginHealthChanged` (3)
- AI: `AiAnalysisCompleted`, `AiAnomalyDetected`, `AiPredictionGenerated` (3)
- Integrations: `WebhookDelivered`, `WebhookDeliveryFailed`, `IntegrationStatusChanged` (3)
- Observability: `ServiceHealthChanged`, `SloBreachDetected` (2)

**Total: ~42 events**

### Events Removed

| Original Event | Reason for Removal |
|---------------|-------------------|
| `OrganizationUpdated` | CRUD mutation; no domain semantics |
| `DeviceUpdated` | CRUD mutation; use `DeviceStatusChanged` or `DeviceFirmwareUpdated` |
| `AlarmRuleCreated` | Consolidated into `AlarmRuleChanged` |
| `AlarmRuleUpdated` | Consolidated into `AlarmRuleChanged` |
| `WorkflowActivated` | Consolidated into `WorkflowStatusChanged` |
| `WorkflowDeactivated` | Consolidated into `WorkflowStatusChanged` |
| `CommandApproved` | Consolidated into `CommandStatusChanged` |
| `CommandRejected` | Consolidated into `CommandStatusChanged` |
| `CommandStarted` | Consolidated into `CommandStatusChanged` |
| `ApiKeyCreated` | Consolidated into `ApiKeyChanged` (or removed) |
| `ApiKeyRevoked` | Consolidated into `ApiKeyChanged` (or removed) |
| `IntegrationConnected` | Consolidated into `IntegrationStatusChanged` |
| `IntegrationDisconnected` | Consolidated into `IntegrationStatusChanged` |
| `PluginEnabled` | Consolidated into `PluginStatusChanged` |
| `PluginDisabled` | Consolidated into `PluginStatusChanged` |
| `PluginUninstalled` | Consolidated into `PluginStatusChanged` |
| `PluginUpdated` | Consolidated into `PluginStatusChanged` |
| `NotificationSent` | Consolidated into `NotificationStatusChanged` |
| `NotificationDelivered` | Consolidated into `NotificationStatusChanged` |
| `NotificationFailed` | Consolidated into `NotificationStatusChanged` |
| `NotificationOpened` | Consolidated into `NotificationStatusChanged` |
| `ReportScheduled` | Consolidated into `ReportStatusChanged` |
| `ReportDeliveryFailed` | Consolidated into `ReportStatusChanged` |
| `FeatureFlagChanged` | Consolidated into `ConfigChanged` |
| `SystemSettingChanged` | Consolidated into `ConfigChanged` |
| `TenantSettingChanged` | Consolidated into `ConfigChanged` |
| `AiSessionCreated` | No real consumer |
| `TenantQuotaWarning` | Consolidated into `ConfigChanged` |
| `TenantQuotaExceeded` | Consolidated into `ConfigChanged` |

### Event Envelope (Unchanged)

```csharp
public record EventEnvelope
{
    public Guid EventId { get; init; }
    public string EventType { get; init; }
    public int SchemaVersion { get; init; }
    public Instant Timestamp { get; init; }
    public Guid TenantId { get; init; }
    public string AggregateType { get; init; }
    public string AggregateId { get; init; }
    public Guid? UserId { get; init; }
    public Guid CorrelationId { get; init; }
    public Guid? CausationId { get; init; }
    public object Payload { get; init; }
    public Dictionary<string, string> Metadata { get; init; }
}
```

## Alternatives Considered

### Option A: 84 Events (Original)
- **Pros:** Complete coverage; every mutation has an event
- **Cons:** Excessive maintenance; noise; 43% without real consumers
- **Decision:** Rejected

### Option B: ~42 Events (Consolidated) ✅
- **Pros:** 50% reduction; semantically rich; manageable
- **Cons:** Some granularity loss (mitigated by `changeType` in payload)
- **Decision:** Accepted

### Option C: Event Sourcing Complete
- **Pros:** Every mutation is an event; full audit trail
- **Cons:** Extreme complexity; storage overhead; premature
- **Decision:** Rejected — revisit in Phase 5 if needed

## Consequences

### Positive
- 50% fewer events to maintain
- Less noise on event bus
- Semantically richer events
- Simpler testing and documentation
- Faster developer onboarding

### Negative
- Consumers of removed events need to use consolidated events with `changeType`
- Some granularity loss (e.g., `AlarmRuleCreated` vs `AlarmRuleChanged`)
- Event catalog must be maintained as a living document

### Neutral
- Event envelope structure unchanged
- Idempotency strategy unchanged
- DLQ strategy unchanged

## Compliance

- Event catalog maintained in Chapter 10
- New events require ADR
- Event consumer mapping documented
- Quarterly review of event usage
