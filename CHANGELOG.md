# Changelog

All notable changes to ETOP will be documented in this file.

Format based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/).

---

## [0.8.0] - 2026-07-21

### Sprint 15: Enterprise Notification Channels & Routing

#### Added
- **EmailNotificationChannel**: SMTP-based email notifications with HTML templates and severity-colored headers
- **SlackNotificationChannel**: Slack Incoming Webhook integration with Block Kit rich messages
- **WebhookNotificationChannel**: Registered in DI (was implemented but not wired)
- **NotificationChannelType enum**: `Console`, `Webhook`, `Email`, `Slack`
- **Startup validation**: Warns if SMTP user configured without password, logs disabled channels
- **Frontend routes**: `/rules` and `/notifications` pages now accessible via nav
- **Multi-tenant security**: Tenant ownership checks on Rules GET/PUT/DELETE

#### Fixed
- **TD-017**: `Device_Disable_ShouldSetStatusMaintenance` test updated to expect `Decommissioned` (correct behavior)
- **DI lifetime**: `NotificationService` changed from Singleton to Scoped (was capturing stale Scoped `NotificationPreferenceService`)
- **Missing indexes**: `Devices(TenantId, Status)`, `Commands(TenantId, DeviceId)`, `NotificationPreferences(TenantId, IsEnabled)`

#### Changed
- Version bumped from 0.7.1 to 0.8.0
- `NotificationPreferenceService` now uses `IMemoryCache` with 5-minute TTL
- AlertBroadcastHandler now includes `Metadata["ruleId"]` for preference routing

#### Security
- RulesController: Added tenant ownership checks on GET/PUT/DELETE endpoints
- NotificationPreferencesController: Already had proper tenant validation (verified)

---

## [0.7.1] - 2026-07-18

### Sprint 14: Tenant-Configurable Rules & Notifications

#### Added
- AlertRule entity with Default Rules + Tenant Override strategy
- NotificationPreference entity for tenant-scoped notification routing
- Incident entity moved to Domain layer with lifecycle invariants
- RulesController and NotificationPreferencesController
- Frontend pages for rules and notification preferences management
- 10 default alert rules seeded via SQL migration

#### Fixed
- TelemetryProcessorService: Looks up Device.TenantId from DB instead of using Guid.Empty
- RuleEvaluator: Now loads rules from DB via IAlertRuleService

#### ADRs
- ADR-003: Resolved (Incident in Domain)
- ADR-004: Resolved (In-memory rules → DB)
- ADR-025: Accepted (AlertRule entity)
- ADR-026: Accepted (Notification preferences)

---

## [0.7.0] - 2026-07-15

### Sprint 13: NOC Dashboard & Alert Engine Foundation

#### Added
- NOC Dashboard with real-time telemetry display
- Alert engine with background DeviceOfflineDetector
- AlertService for alert queries and management
- DashboardQueryService with N+1 query fix
- SignalR hub for real-time updates

---

## [0.6.0] - 2026-07-12

### Sprint 12: SignalR Real-Time Telemetry

#### Added
- SignalR hub at `/hubs/telemetry`
- Real-time telemetry broadcasting
- JWT authentication for SignalR connections
- Device group management

---

## [0.5.0] - 2026-07-09

### Sprint 11: Command Execution Framework

#### Added
- Command execution pipeline
- Command status tracking
- MockDeviceAdapter for testing
- Command Dispatcher with queue management

---

## [0.4.0] - 2026-07-06

### Sprint 10: Device Adapter Framework

#### Added
- Plugin architecture for device adapters
- Adapter SDK with lifecycle management
- Adapter Registry and Host
- MockAdapter implementation

---

## [0.3.0] - 2026-07-03

### Sprint 9: Device Details & Multi-Tenant JWT

#### Added
- Device detail pages
- Multi-tenant JWT claims
- Device command history
- Telemetry visualization

---

## [0.2.0] - 2026-06-30

### Sprint 8: Device Management CRUD

#### Added
- Device CRUD operations
- Device list with filtering
- Device form for create/edit
- PostgreSQL + TimescaleDB setup

---

## [0.1.0] - 2026-06-27

### Sprint 7: Foundation

#### Added
- Clean Architecture solution structure
- Domain entities (Device, User, Organization)
- JWT authentication
- PostgreSQL identity schema
- React frontend with Vite
