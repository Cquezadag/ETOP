# ETOP Release Notes

## Version 0.3.0 — Sprint 3: Device Adapter Framework

**Release Date:** 2026-07-14
**Status:** Release Candidate

---

### Overview

Sprint 3 delivers the **Device Adapter Framework** — the core infrastructure for integrating telecom devices from multiple manufacturers into ETOP. This release establishes the Domain Model, Application Interfaces, Connection Abstractions, and API Endpoints for device management and command execution.

### Key Features

#### Device Management
- Register and manage devices with multi-tenant isolation
- Track device status (Online, Offline, Degraded, Maintenance)
- Store device capabilities, location, and configuration
- Support for device groups and hierarchy

#### Adapter Framework
- Plugin architecture for manufacturer-specific adapters
- Hexagonal Ports & Adapters pattern
- Adapter lifecycle state machine (Discovered → Registered → Active)
- Health monitoring with status tracking

#### Command Execution
- Send commands to devices through adapters
- Capability validation before dispatch
- Command status tracking (Pending → Dispatched → Completed/Failed/TimedOut)
- Batch command support

#### Connection Abstractions
- Protocol-agnostic connection interface
- 8 connection types: TCP, UDP, SSH, Serial, REST, MQTT, SIP, WebSocket
- Connection pooling with acquire/release pattern
- Stale connection cleanup

#### Error Handling
- Retry policy with exponential backoff (configurable max retries, interval, multiplier)
- Circuit breaker pattern (Closed → Open → Half-Open)
- Structured error codes for adapter failures

### Technical Details

#### New Database Tables
| Table | Schema | Description |
|-------|--------|-------------|
| `Devices` | devices | Device registry with tenant isolation |
| `DeviceTypes` | devices | Device type definitions |
| `DeviceAdapters` | devices | Adapter registrations |
| `Commands` | devices | Command history and results |
| `TelemetryStreams` | devices | Telemetry data points |

#### API Endpoints
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/devices` | List devices for tenant |
| GET | `/api/devices/{id}` | Get device details |
| POST | `/api/devices` | Register new device |
| POST | `/api/commands` | Send command to device |

#### Domain Events (16 total)
- Device: Created, Connected, Disconnected, StatusChanged, LocationUpdated, FirmwareUpdated
- Adapter: Discovered, Registered, Connected, Disconnected, HealthChanged, Error
- Command: Dispatched, Completed, Failed, TimedOut
- Telemetry: Received, Stored, Invalid

### Migration Notes

This release includes a database migration (`AddDevicesModule`) that:
- Creates 5 new tables in the `devices` schema
- **Does not modify** any existing tables
- **Does not delete** any existing data
- Is fully compatible with multi-tenant architecture

### Known Issues
- Integration tests fail due to HealthCheck DI registration conflict (pre-existing)
- Connection implementations are stubs (no real protocol logic)
- No per-device command routing (single adapter injection)

### Breaking Changes
None. This is an additive release.

### Upgrade Path
1. Apply migration: `dotnet ef database update`
2. Seed data will auto-populate device types
3. No code changes required for existing functionality

---

## Version 0.2.0 — Sprint 2: Organizations

**Release Date:** 2026-07-13

### Overview
Organizations module with CRUD operations, multi-tenant support, and integration tests.

---

## Version 0.1.0 — Sprint 1: IAM

**Release Date:** 2026-07-12

### Overview
Initial release with User/Role/Permission management, JWT authentication, and health checks.
