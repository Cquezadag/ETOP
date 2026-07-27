# Event Catalog — Devices Bounded Context

**Version:** 1.2
**Date:** 2026-07-14
**Status:** Active
**Updated:** Sprint 6 — Event Handlers implemented for all telemetry, command, and adapter events

---

## Device Events

| Event | Trigger | Payload | Published By |
|-------|---------|---------|-------------|
| `DeviceCreated` | New device registered | DeviceId, DeviceName, SerialNumber, Model, Status | `Device` constructor |
| `DeviceConnected` | Device connects to adapter | DeviceId, AdapterId | `Device.Connect()` |
| `DeviceDisconnected` | Device disconnects from adapter | DeviceId, AdapterId | `Device.Disconnect()` |
| `DeviceStatusChanged` | Device status changes | DeviceId, OldStatus, NewStatus | `Device.SetStatus()`, `Device.Disable()` |
| `DeviceLocationUpdated` | Device location updated | DeviceId, Latitude, Longitude | `Device.UpdateLocation()` |
| `DeviceFirmwareUpdated` | Device firmware updated | DeviceId, OldVersion, NewVersion | `Device.UpdateFirmware()` |

## Adapter Events

| Event | Trigger | Payload | Published By | Handler |
|-------|---------|---------|-------------|---------|
| `AdapterDiscovered` | New adapter instance created | AdapterId, DisplayName, Manufacturer, SupportedDeviceTypes | `DeviceAdapter` constructor | — |
| `AdapterRegistered` | Adapter registered with configuration | AdapterId | `DeviceAdapter.Register()` | — |
| `AdapterConnected` | Adapter establishes connection | AdapterId | `DeviceAdapter.Connect()` | — |
| `AdapterDisconnected` | Adapter disconnects | AdapterId | `DeviceAdapter.Disconnect()` | — |
| `AdapterHealthChanged` | Adapter health status changes | AdapterId, OldStatus, NewStatus, Message | `DeviceAdapter.UpdateHealth()` | `AdapterHealthChangedHandler` — Logs health changes |
| `AdapterError` | Adapter encounters error | AdapterId, Severity, Error, ErrorCode | `AdapterHost` | — |

## Command Events

| Event | Trigger | Payload | Published By | Handler |
|-------|---------|---------|-------------|---------|
| `CommandDispatched` | Command sent to adapter | CommandId, DeviceId, CommandType | `Command.Dispatch()` | — |
| `CommandCompleted` | Command succeeds | CommandId, DeviceId, CommandType, Success | `Command.Complete()` | `CommandCompletedHandler` — Logs completed commands |
| `CommandFailed` | Command fails | CommandId, DeviceId, CommandType, Error, ErrorCode | `Command.Fail()` | `CommandFailedHandler` — Logs failed commands |
| `CommandTimedOut` | Command times out | CommandId, DeviceId, CommandType, Timeout | `Command.Timeout()` | — |

## Telemetry Events

| Event | Trigger | Payload | Published By | Handler |
|-------|---------|---------|-------------|---------|
| `TelemetryReceived` | Raw telemetry received | DeviceId, StreamName, MetricName, Value, Unit, Timestamp, ValidationStatus | `TelemetryIngestionPipeline` | `TelemetryReceivedHandler` — Evaluates rules, creates incidents, sends notifications |
| `TelemetryStored` | Telemetry persisted to storage | DeviceId, StreamName, MetricName, Value, Unit, Timestamp | `TelemetryRepository` | — |
| `TelemetryInvalid` | Telemetry fails validation | DeviceId, StreamName, Reason | `TelemetryIngestionPipeline` | `TelemetryInvalidHandler` — Logs invalid telemetry |

---

## Event Inheritance

All domain events extend `DomainEvent` base class which provides:
- `EventId` (Guid) — auto-generated unique identifier
- `OccurredOn` (DateTime) — UTC timestamp of event occurrence
- `EventType` (string) — event type name (overridden by each event)

## Event Publishing Rules

1. **All state transitions** must publish a domain event
2. **Events are published** by the entity that owns the state change
3. **Events are collected** by the AggregateRoot via `AddDomainEvent()`
4. **Events are dispatched** by the infrastructure layer after `SaveChanges()`
5. **Events are idempotent** — consumers must handle duplicate delivery

## Event Handlers (Sprint 6)

| Handler | Event | Action | Namespace |
|---------|-------|--------|-----------|
| `TelemetryReceivedHandler` | `TelemetryReceivedEvent` | Evaluates rules via `IRuleEvaluator`, creates incidents via `IIncidentService`, sends notifications via `INotificationService` | `ETOP.Infrastructure.EventHandlers` |
| `TelemetryInvalidHandler` | `TelemetryInvalidEvent` | Logs invalid telemetry with reason | `ETOP.Infrastructure.EventHandlers` |
| `CommandCompletedHandler` | `CommandCompletedEvent` | Logs successful command completion | `ETOP.Infrastructure.EventHandlers` |
| `CommandFailedHandler` | `CommandFailedEvent` | Logs failed command with error details | `ETOP.Infrastructure.EventHandlers` |
| `AdapterHealthChangedHandler` | `AdapterHealthChangedEvent` | Logs adapter health status transitions | `ETOP.Infrastructure.EventHandlers` |

### Handler Architecture
- Handlers implement `MediatR.INotificationHandler<DomainEventNotification<T>>`
- Handlers are auto-discovered by MediatR via assembly scanning
- No manual registration required — MediatR handles handler discovery
- All handlers are in `ETOP.Infrastructure.EventHandlers` namespace (outside `ETOP.Infrastructure.Services` for architecture compliance)

## P0 Remediation Notes

| Change | Before | After |
|--------|--------|-------|
| DeviceAdapter base class | `AuditableEntity` | `AggregateRoot` (enables `AddDomainEvent()`) |
| Command base class | `AuditableEntity` | `AggregateRoot` (enables `AddDomainEvent()`) |
| Command state tracking | Boolean flags (`IsPending`, `IsCompleted`, etc.) | `CommandStatus` enum |
| Device.TenantId | Missing | Added |
| Command.TenantId | Missing | Added |
| Event publishing | Events defined but never published | All entity methods now call `AddDomainEvent()` |
| Capability check | None in CommandDispatcher | Adapter capabilities validated before dispatch |
