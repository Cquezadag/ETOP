# Chapter 10 — Event Bus

> **v2.0 Change**: Event catalog consolidated from ~84 to ~42 events (ADR-012). CRUD operations without real consumers removed. Event store partitioning via TimescaleDB hypertable from day one (ADR-017).

## 10.1 Architecture

ETOP uses a **dual event bus** architecture:

| Layer | Technology | Purpose |
|-------|-----------|---------|
| **In-Process** | MediatR / Custom | Synchronous module-to-module communication within the same process |
| **Inter-Process** | RabbitMQ | Asynchronous cross-process and cross-service communication |

```
┌─────────────────────────────────────────────────────────────────┐
│                        API Server Process                         │
│                                                                   │
│  ┌──────────────┐     ┌──────────────┐     ┌──────────────┐    │
│  │ Module A     │     │ Module B     │     │ Module C     │    │
│  │ Handler      │     │ Handler      │     │ Handler      │    │
│  └──────┬───────┘     └──────┬───────┘     └──────┬───────┘    │
│         │                    │                    │              │
│         ▼                    ▼                    ▼              │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │              In-Process Event Bus (MediatR)              │   │
│  └──────────────────────────┬──────────────────────────────┘   │
│                              │                                   │
│  ┌──────────────────────────┴──────────────────────────────┐   │
│  │           Event Bridge (publishes to RabbitMQ)           │   │
│  └──────────────────────────┬──────────────────────────────┘   │
└──────────────────────────────┼───────────────────────────────────┘
                               │
                               ▼
                    ┌──────────────────┐
                    │    RabbitMQ      │
                    │    Cluster       │
                    └────────┬─────────┘
                             │
              ┌──────────────┼──────────────┐
              │              │              │
              ▼              ▼              ▼
       ┌────────────┐ ┌────────────┐ ┌────────────┐
       │ API Server │ │  Worker    │ │ Adapter    │
       │ (Other     │ │  Process   │ │ Host       │
       │  Instances)│ │            │ │            │
       └────────────┘ └────────────┘ └────────────┘
```

## 10.2 Event Envelope

Every event carries a standard envelope:

```csharp
public record EventEnvelope
{
    /// <summary>Globally unique event identifier.</summary>
    public Guid EventId { get; init; }
    
    /// <summary>Event type name (e.g., "DeviceRegistered").</summary>
    public string EventType { get; init; }
    
    /// <summary>Event schema version.</summary>
    public int SchemaVersion { get; init; }
    
    /// <summary>Timestamp when the event occurred.</summary>
    public Instant Timestamp { get; init; }
    
    /// <summary>Tenant that owns this event.</summary>
    public Guid TenantId { get; init; }
    
    /// <summary>Aggregate root type (e.g., "Device").</summary>
    public string AggregateType { get; init; }
    
    /// <summary>Aggregate root identifier.</summary>
    public string AggregateId { get; init; }
    
    /// <summary>User who triggered the event (if applicable).</summary>
    public Guid? UserId { get; init; }
    
    /// <summary>Correlation ID for distributed tracing.</summary>
    public Guid CorrelationId { get; init; }
    
    /// <summary>Causation ID — the event that caused this event.</summary>
    public Guid? CausationId { get; init; }
    
    /// <summary>Event payload (the actual event data).</summary>
    public object Payload { get; init; }
    
    /// <summary>Additional metadata.</summary>
    public Dictionary<string, string> Metadata { get; init; }
}
```

## 10.3 Complete Event Catalog

> **v2.0 Change**: Consolidated to ~42 events. Removed CRUD events without real consumers (OrganizationUpdated, DeviceGroupCreated, DeviceGroupUpdated, AlarmRuleCreated, AlarmRuleUpdated, PluginEnabled, PluginDisabled, PluginUninstalled, IncidentUpdated, IncidentReopened). Kept DeviceUpdated (consumed by DigitalTwin), WorkflowActivated/Deactivated (intentional state transitions). Added TenantIsolationLevelChanged.

### IAM Events (6)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `UserRegistered` | IAM | Notifications, Audit | userId, email, displayName | Yes (userId) |
| `UserActivated` | IAM | Notifications, Audit | userId | Yes (userId) |
| `UserDeactivated` | IAM | Notifications, Audit, Devices | userId | Yes (userId) |
| `UserRoleChanged` | IAM | Audit | userId, oldRoles, newRoles | Yes (userId+roles) |
| `MfaEnabled` | IAM | Notifications, Audit | userId, method | Yes (userId) |
| `ApiKeyCreated` | IAM | Audit | apiKeyId, userId, scopes | Yes (apiKeyId) |

### Organization Events (8)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `OrganizationCreated` | Organizations | IAM, Billing, Notification | orgId, name, plan | Yes (orgId) |
| `OrganizationSuspended` | Organizations | IAM, Devices, Notification | orgId, reason | Yes (orgId) |
| `OrganizationDeleted` | Organizations | IAM, All Modules | orgId | Yes (orgId) |
| `TenantProvisioned` | Organizations | IAM, Devices | tenantId, orgId, name | Yes (tenantId) |
| `TenantSuspended` | Organizations | IAM, Devices | tenantId | Yes (tenantId) |
| `TenantIsolationLevelChanged` | Organizations | IAM, Devices, Notification | tenantId, oldLevel, newLevel | Yes (tenantId) |
| `SiteCreated` | Organizations | Devices, Maps | siteId, tenantId, location | Yes (siteId) |
| `TenantQuotaWarning` | Organizations | Notification, Dashboard | tenantId, resource, usage | Yes (tenantId+resource) |

### Device Events (7)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `DeviceRegistered` | Devices | Telemetry, Maps, DigitalTwin, Notification | deviceId, tenantId, deviceTypeId | Yes (deviceId) |
| `DeviceUpdated` | Devices | DigitalTwin, Audit | deviceId, changes | Yes (deviceId+timestamp) |
| `DeviceStatusChanged` | Devices | Alarms, Dashboard, Notification | deviceId, oldStatus, newStatus | Yes (deviceId+status) |
| `DeviceHealthUpdated` | Devices | Dashboard, AI, Notification | deviceId, oldScore, newScore | Yes (deviceId+score) |
| `DeviceLocationUpdated` | Devices | Maps, DigitalTwin | deviceId, lat, lng, altitude | Yes (deviceId+timestamp) |
| `DeviceFirmwareUpdated` | Devices | Audit, Notification | deviceId, oldVersion, newVersion | Yes (deviceId+version) |
| `DeviceDecommissioned` | Devices | Telemetry, DigitalTwin, Notification | deviceId | Yes (deviceId) |

### Telemetry Events (3)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `TelemetryIngested` | Telemetry | Alarms, Health, DigitalTwin | deviceId, timestamp, metrics | Yes (deviceId+timestamp) |
| `TelemetryAlertTriggered` | Telemetry | Alarms | deviceId, ruleId, value, threshold | Yes (deviceId+ruleId+timestamp) |
| `TelemetryRollupCompleted` | Telemetry | Reports, Dashboard | streamId, period, aggregations | Yes (streamId+period) |

### Alarm Events (5)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `AlarmRaised` | Alarms | Correlation, Notification, Workflow, AI, Dashboard | alarmId, deviceId, severity, message | Yes (alarmId) |
| `AlarmAcknowledged` | Alarms | Audit, Dashboard | alarmId, userId | Yes (alarmId) |
| `AlarmResolved` | Alarms | Audit, Incident, Dashboard | alarmId | Yes (alarmId) |
| `AlarmEscalated` | Alarms | Notification, Incident | alarmId, escalationLevel | Yes (alarmId+level) |
| `AlarmCorrelated` | Alarms | Incidents | alarmIds, incidentId | Yes (incidentId) |

### Command Events (5)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `CommandDispatched` | Commands | Audit, Adapter | commandId, deviceId, commandType | Yes (commandId) |
| `CommandCompleted` | Commands | Audit, Dashboard, DigitalTwin | commandId, result | Yes (commandId) |
| `CommandFailed` | Commands | Audit, Notification, Workflow | commandId, error | Yes (commandId) |
| `CommandTimedOut` | Commands | Notification, Workflow | commandId | Yes (commandId) |
| `CommandRetried` | Commands | Audit | commandId, attempt | Yes (commandId+attempt) |

### Incident Events (3)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `IncidentCreated` | Incidents | Notification, Dashboard, AI | incidentId, title, severity | Yes (incidentId) |
| `IncidentAssigned` | Incidents | Notification, Audit | incidentId, userId | Yes (incidentId+userId) |
| `IncidentResolved` | Incidents | Audit, Dashboard, Notification | incidentId | Yes (incidentId) |

### Automation Events (5)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `WorkflowCreated` | Automation | Audit | workflowId, name | Yes (workflowId) |
| `WorkflowActivated` | Automation | Audit | workflowId | Yes (workflowId) |
| `WorkflowDeactivated` | Automation | Audit | workflowId | Yes (workflowId) |
| `WorkflowExecuted` | Automation | Audit, Reports | workflowId, executionId, status | Yes (executionId) |
| `WorkflowFailed` | Automation | Notification, Audit | workflowId, executionId, error | Yes (executionId) |

### Plugin Events (2)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `PluginInstalled` | Plugins | Audit, Notification | pluginId, version | Yes (pluginId+version) |
| `PluginHealthChanged` | Plugins | Dashboard, Notification | pluginId, oldHealth, newHealth | Yes (pluginId+timestamp) |

### Integration Events (4)

| Event | Producer | Consumers | Payload | Idempotent |
|-------|----------|-----------|---------|------------|
| `IntegrationConnected` | Integrations | Audit, Dashboard | integrationId | Yes (integrationId) |
| `IntegrationDisconnected` | Integrations | Audit, Notification | integrationId, reason | Yes (integrationId) |
| `WebhookDelivered` | Integrations | Audit | webhookId, url, statusCode | Yes (webhookId+timestamp) |
| `WebhookDeliveryFailed` | Integrations | Notification, Audit | webhookId, error | Yes (webhookId+timestamp) |

**Total: ~42 events** (down from 84)

## 10.4 Event Versioning

```csharp
// Version 1
public record DeviceRegisteredEventV1
{
    public Guid DeviceId { get; init; }
    public Guid TenantId { get; init; }
    public string DeviceTypeId { get; init; }
}

// Version 2 — added new field (backward compatible)
public record DeviceRegisteredEventV2
{
    public Guid DeviceId { get; init; }
    public Guid TenantId { get; init; }
    public string DeviceTypeId { get; init; }
    public string SerialNumber { get; init; }  // NEW — optional
}

// Version 3 — breaking change (new event type)
public record DeviceRegisteredEventV3
{
    public Guid DeviceId { get; init; }
    public Guid TenantId { get; init; }
    public DeviceTypeReference DeviceType { get; init; }  // CHANGED — complex type
    public string SerialNumber { get; init; }
    public DeviceRegistrationSource Source { get; init; }  // NEW — required
}
```

### Versioning Rules

1. **Add optional fields** → minor version bump (V1 → V2)
2. **Remove or rename fields** → major version bump (new event type)
3. **Consumers must handle unknown fields** gracefully
4. **Producers must emit events compatible with N-2 versions**
5. **Event routing** is based on event type prefix (e.g., `DeviceRegistered` routes all versions)

## 10.5 Idempotency

Every consumer must be idempotent. The `EventId` serves as the idempotency key.

```csharp
public class AlarmRaisedEventHandler : IEventHandler<AlarmRaisedEvent>
{
    private readonly IEventStore _eventStore;
    
    public async Task HandleAsync(EventEnvelope<AlarmRaisedEvent> envelope, CancellationToken ct)
    {
        // Check if already processed
        if (await _eventStore.HasBeenProcessedAsync(envelope.EventId, ct))
        {
            return; // Skip — already processed
        }
        
        // Process the event
        await ProcessAlarmAsync(envelope.Payload, ct);
        
        // Mark as processed
        await _eventStore.MarkProcessedAsync(envelope.EventId, ct);
    }
}
```

## 10.6 Event Store

> **v2.0 Change**: Event store partitioned from day one using TimescaleDB hypertable (ADR-017). Automatic compression (10:1 ratio) after 7 days. Retention policy: 24 months.

Events are persisted for audit, replay, and debugging:

```sql
CREATE TABLE event_store (
    event_id        UUID PRIMARY KEY,
    event_type      VARCHAR(255) NOT NULL,
    schema_version  INT NOT NULL DEFAULT 1,
    tenant_id       UUID NOT NULL,
    aggregate_type  VARCHAR(255) NOT NULL,
    aggregate_id    VARCHAR(255) NOT NULL,
    user_id         UUID,
    correlation_id  UUID NOT NULL,
    causation_id    UUID,
    payload         JSONB NOT NULL,
    metadata        JSONB,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    processed_at    TIMESTAMPTZ
);

-- TimescaleDB hypertable (automatic partitioning by time)
SELECT create_hypertable('event_store', 'created_at',
    chunk_time_interval => INTERVAL '1 day');

-- Compression (7 days)
ALTER TABLE event_store SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'tenant_id',
    timescaledb.compress_orderby = 'created_at DESC'
);
SELECT add_compression_policy('event_store', INTERVAL '7 days');

-- Retention (24 months)
SELECT add_retention_policy('event_store', INTERVAL '24 months');

CREATE INDEX idx_events_tenant ON event_store(tenant_id);
CREATE INDEX idx_events_aggregate ON event_store(aggregate_type, aggregate_id);
CREATE INDEX idx_events_type ON event_store(event_type);
CREATE INDEX idx_events_correlation ON event_store(correlation_id);
CREATE INDEX idx_events_created ON event_store(created_at);
```

## 10.7 Dead Letter Queue

Events that fail processing after 3 retries are routed to a dead letter queue (DLQ):

```
RabbitMQ Topology:
├── Exchange: etop.events
│   ├── Queue: etop.events.alarms        (consumers: Alarms module)
│   ├── Queue: etop.events.devices       (consumers: Devices module)
│   ├── Queue: etop.events.telemetry     (consumers: Telemetry module)
│   └── ...
├── Exchange: etop.events.dlq
│   └── Queue: etop.events.dlq           (monitoring, manual retry)
```

### DLQ Handling

1. Event published to main exchange
2. Consumer fails → retry with exponential backoff (3 attempts)
3. All retries exhausted → publish to DLQ exchange
4. DLQ events are logged with full context
5. Operators can inspect, retry, or discard DLQ events via admin UI
6. DLQ events older than 30 days are archived to cold storage

## 10.8 Event Bus Performance

| Metric | Target |
|--------|--------|
| In-process event dispatch | < 1ms |
| RabbitMQ publish | < 5ms |
| RabbitMQ consume | < 10ms |
| Throughput (per node) | 10,000 events/sec |
| Consumer lag alerting | > 1000 events |
| DLQ rate alerting | > 0.1% of total |
| Event retention | 30 days (hot), 1 year (archive) |
