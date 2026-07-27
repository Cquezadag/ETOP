# Chapter 5 — Bounded Contexts

> **v2.0 Change**: Added `TenantIsolationLevelChanged` event to Organizations context (ADR-011). Event catalog consolidated to ~42 events (ADR-012).

## 5.1 Context Map Overview

```
┌─────────────────────────────────────────────────────────────────────────┐
│                          ETOP PLATFORM                                   │
│                                                                         │
│  ┌─────────┐    ┌──────────────┐    ┌──────────────┐    ┌───────────┐  │
│  │   IAM   │◄──►│ Organizations│◄──►│   Devices    │◄──►│ Telemetry │  │
│  └────┬────┘    └──────┬───────┘    └──────┬───────┘    └─────┬─────┘  │
│       │                │                   │                  │        │
│       ▼                ▼                   ▼                  ▼        │
│  ┌─────────┐    ┌──────────────┐    ┌──────────────┐    ┌───────────┐  │
│  │Commands │◄──►│   Alarms     │◄──►│  Incidents   │◄──►│Automation │  │
│  └────┬────┘    └──────┬───────┘    └──────┬───────┘    └─────┬─────┘  │
│       │                │                   │                  │        │
│       ▼                ▼                   ▼                  ▼        │
│  ┌─────────┐    ┌──────────────┐    ┌──────────────┐    ┌───────────┐  │
│  │Digital  │    │    Maps      │    │Notifications │    │    AI     │  │
│  │Twin     │    └──────────────┘    └──────────────┘    └───────────┘  │
│  └─────────┘                                                            │
│                                                                         │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐              │
│  │   Plugins    │    │   Reports    │    │Integrations  │              │
│  └──────────────┘    └──────────────┘    └──────────────┘              │
│                                                                         │
│  ┌──────────────┐    ┌──────────────┐                                  │
│  │Configuration │    │Observability │                                  │
│  └──────────────┘    └──────────────┘                                  │
└─────────────────────────────────────────────────────────────────────────┘
```

## 5.2 Context Relationships

| Relationship Pattern | Examples |
|---------------------|----------|
| **Customer–Supplier** | Organizations (supplier) → Devices (customer) |
| **Conformist** | AI context conforms to external LLM provider APIs |
| **Anti-Corruption Layer** | Devices ↔ Device Adapters (protocol translation) |
| **Shared Kernel** | IAM identity model shared across all contexts |
| **Open Host Service** | REST/GraphQL APIs exposed by each context |
| **Published Language** | Domain events as the integration language |

## 5.3 IAM Context

### Purpose
Manages identity, authentication, authorization, and access control for all users and service accounts.

### Aggregates
- `User` — Represents a human or service identity
- `Role` — Named collection of permissions
- `Permission` — Fine-grained access right (e.g., `device:read`, `alarm:acknowledge`)
- `Policy` — ABAC rule evaluating attributes for access decisions
- `Session` — Active authenticated session
- `ApiKey` — Programmatic access credential
- `MfaDevice` — Multi-factor authentication device registration
- `OAuthClient` — Registered OAuth2 client application

### Responsibilities
- User registration, activation, deactivation
- Password management (hashing, reset, expiration)
- MFA enrollment and verification (TOTP, WebAuthn/Passkeys)
- OAuth2/OIDC provider functionality
- RBAC role assignment and permission evaluation
- ABAC policy evaluation
- API key management (rotation, scoping, revocation)
- Session management (creation, validation, expiry)
- LDAP/AD federation
- Audit logging for all access events

### Published Events
- `UserRegistered`
- `UserActivated`
- `UserDeactivated`
- `UserRoleChanged`
- `UserPasswordChanged`
- `MfaEnabled`
- `MfaDisabled`
- `ApiKeyCreated`
- `ApiKeyRevoked`
- `SessionCreated`
- `SessionExpired`

### Consumed Events
- `OrganizationCreated` → create default admin user
- `TenantProvisioned` → create tenant-scoped roles

### External Integrations
- LDAP/Active Directory (via ACL)
- OIDC Providers (via ACL)
- SMTP (for email verification, password reset)

## 5.4 Organizations Context

### Purpose
Manages multi-tenant hierarchy, billing plans, quotas, and organizational settings.

### Aggregates
- `Organization` — Top-level customer entity
- `Tenant` — Sub-unit within an organization (can be a customer, site, or division)
- `Site` — Physical location grouping devices
- `SubscriptionPlan` — Defines quotas and feature access
- `OrganizationSettings` — Branding, preferences, defaults
- `AuditLog` — Immutable record of all mutations

### Responsibilities
- Organization CRUD and lifecycle (create, suspend, delete)
- Tenant provisioning and management
- Site management (locations, hierarchies)
- Subscription plan enforcement
- Quota management (devices, users, API calls, storage)
- Branding customization (white-label support)
- Audit trail maintenance
- Data residency and retention policies

### Published Events
- `OrganizationCreated`
- `OrganizationUpdated`
- `OrganizationSuspended`
- `OrganizationDeleted`
- `TenantProvisioned`
- `TenantSuspended`
- `TenantIsolationLevelChanged`
- `SiteCreated`
- `SiteUpdated`
- `TenantQuotaWarning`
- `TenantQuotaExceeded`

### Consumed Events
- (None — this is a foundational context)

## 5.5 Devices Context

### Purpose
Manages the lifecycle, registry, configuration, and capabilities of all telecom devices.

### Aggregates
- `Device` — Core device entity
- `DeviceType` — Device category with default capabilities
- `DeviceAdapter` — Registered adapter for a device type
- `DeviceGroup` — Logical grouping of devices
- `DeviceTag` — Key-value metadata tags
- `FirmwareVersion` — Known firmware versions
- `DeviceCapability` — Declared device capability

### Responsibilities
- Device registration and deregistration
- Device type management
- Adapter registration and health monitoring
- Device grouping and tagging
- Firmware version tracking
- Capability declaration and matching
- Device search and filtering
- Bulk operations (mass register, mass update)

### Published Events
- `DeviceRegistered`
- `DeviceUpdated`
- `DeviceStatusChanged`
- `DeviceHealthUpdated`
- `DeviceLocationUpdated`
- `DeviceFirmwareUpdated`
- `DeviceDecommissioned`
- `DeviceGroupCreated`
- `DeviceGroupUpdated`

### Consumed Events
- `TelemetryIngested` → update device last seen, status
- `CommandCompleted` → update device state
- `AlarmRaised` → update device health

## 5.6 Telemetry Context

### Purpose
Ingests, processes, stores, and serves time-series data from all devices.

### Aggregates
- `TelemetryStream` — A named stream of telemetry data
- `TelemetryPoint` — A single data point (metric, value, timestamp)
- `TelemetryRollup` — Pre-aggregated data (5m, 1h, 1d)
- `TelemetryQuery` — Parameterized query against stored telemetry
- `AlertRule` — Threshold-based alerting rule

### Responsibilities
- Real-time telemetry ingestion from adapters
- Data validation and normalization
- Time-series storage (TimescaleDB)
- Real-time caching (Redis)
- Rollup computation (5-minute, hourly, daily)
- Telemetry query API (raw and aggregated)
- Alert rule evaluation
- Data retention and archival
- Bulk historical import

### Published Events
- `TelemetryIngested`
- `TelemetryAlertTriggered`
- `TelemetryRollupCompleted`

### Consumed Events
- `DeviceRegistered` → create telemetry stream
- `DeviceDecommissioned` → archive telemetry stream
- `AlarmRaised` → log telemetry context

## 5.7 Alarms Context

### Purpose
Manages alarm lifecycle, rule evaluation, correlation, and escalation.

### Aggregates
- `Alarm` — Individual alarm instance
- `AlarmRule` — Defines conditions that generate alarms
- `AlarmCorrelationRule` — Defines how alarms group into incidents
- `AlarmEscalationPolicy` — Defines escalation paths and timeouts
- `AlarmSuppressionRule` — Defines conditions to suppress alarms

### Responsibilities
- Alarm rule creation and management
- Real-time alarm evaluation against incoming telemetry
- Alarm lifecycle management (raise, acknowledge, resolve, close)
- Alarm correlation (grouping related alarms)
- Alarm escalation (auto-escalation on timeout)
- Alarm suppression (maintenance windows, known issues)
- Alarm history and audit
- Alarm statistics and reporting

### Published Events
- `AlarmRaised`
- `AlarmAcknowledged`
- `AlarmResolved`
- `AlarmEscalated`
- `AlarmSuppressed`
- `AlarmCorrelated`
- `AlarmRuleCreated`
- `AlarmRuleUpdated`

### Consumed Events
- `TelemetryIngested` → evaluate alarm rules
- `CommandCompleted` → suppress alarms during maintenance
- `WorkflowExecuted` → log alarm handling actions

## 5.8 Commands Context

### Purpose
Manages remote command execution against devices, including dispatching, tracking, and result collection.

### Aggregates
- `Command` — A command instance
- `CommandTemplate` — Reusable command definition
- `CommandPolicy` — Rules governing command execution (approval, timeouts, retries)
- `CommandAuditEntry` — Record of command execution

### Responsibilities
- Command creation and validation
- Command dispatching to adapters
- Command status tracking
- Retry and timeout management
- Command approval workflows (for dangerous operations)
- Command history and audit
- Bulk command execution
- Command template management

### Published Events
- `CommandDispatched`
- `CommandStarted`
- `CommandCompleted`
- `CommandFailed`
- `CommandTimedOut`
- `CommandRetried`
- `CommandApproved`
- `CommandRejected`

### Consumed Events
- `DeviceRegistered` → update available command types
- `AlarmRaised` → trigger automated diagnostic commands
- `WorkflowExecuted` → dispatch commands from workflows

## 5.9 Incidents Context

### Purpose
Manages incident lifecycle, correlation from alarms, and resolution tracking.

### Aggregates
- `Incident` — A correlated incident
- `IncidentTimeline` — Chronological event log
- `IncidentAssignment` — Assignment and escalation record

### Responsibilities
- Incident creation from alarm correlation
- Incident lifecycle management
- Incident assignment and escalation
- Incident timeline tracking
- Incident resolution and post-mortem
- Incident SLA tracking
- Incident reporting and metrics (MTTR, MTTA)

### Published Events
- `IncidentCreated`
- `IncidentUpdated`
- `IncidentAssigned`
- `IncidentEscalated`
- `IncidentResolved`
- `IncidentReopened`

### Consumed Events
- `AlarmCorrelated` → create or update incident
- `AlarmResolved` → check if incident can be resolved
- `CommandCompleted` → log resolution action

## 5.10 Automation Context

### Purpose
Manages workflow definitions, execution, scheduling, and automation rules.

### Aggregates
- `Workflow` — Workflow definition
- `WorkflowExecution` — A single workflow run
- `WorkflowStep` — Individual step in a workflow
- `ScheduledTask` — Cron-based scheduled execution
- `AutomationRule` — Event-triggered automation

### Responsibilities
- Visual workflow definition (DSL)
- Workflow execution engine
- Step sequencing and branching
- Error handling and retry within workflows
- Cron-based scheduling
- Event-triggered automation
- Workflow versioning
- Execution history and logging
- Rollback support

### Published Events
- `WorkflowCreated`
- `WorkflowActivated`
- `WorkflowDeactivated`
- `WorkflowExecuted`
- `WorkflowFailed`
- `ScheduledTaskTriggered`

### Consumed Events
- `AlarmRaised` → trigger diagnostic workflows
- `CommandFailed` → trigger remediation workflows
- `DeviceStatusChanged` → trigger notification workflows
- `IncidentCreated` → trigger escalation workflows

## 5.11 AI Context

### Purpose
Provides vendor-agnostic AI/ML capabilities for diagnostics, prediction, and natural language interaction.

### Aggregates
- `AiProvider` — Registered AI provider configuration
- `AiModel` — Available model within a provider
- `AiSession` — Conversation session with context
- `AiPrompt` — Templated prompt definition
- `AiAnalysis` — Result of an AI analysis
- `AiTrainingJob` — Custom model training job

### Responsibilities
- Multi-provider LLM integration (OpenAI, Gemini, Claude, DeepSeek, Mistral, Ollama)
- Prompt template management
- Conversation context management
- Anomaly detection models
- Predictive maintenance models
- Natural language device query
- Root cause analysis
- Report generation
- Model performance tracking
- Cost tracking per provider

### Published Events
- `AiAnalysisCompleted`
- `AiAnomalyDetected`
- `AiPredictionGenerated`
- `AiSessionCreated`

### Consumed Events
- `AlarmRaised` → AI-powered root cause analysis
- `TelemetryIngested` → anomaly detection
- `IncidentCreated` → AI-assisted diagnosis

## 5.12 Maps Context

### Purpose
Provides geospatial visualization, device tracking, and location-based queries.

### Aggregates
- `MapConfiguration` — Provider and styling configuration
- `Geofence` — Defined geographic boundary
- `TrackPoint` — Historical location data point
- `MapView` — Saved map view configuration

### Responsibilities
- Device location visualization
- Geofence creation and monitoring
- Geofence breach detection
- Historical track playback
- Distance and routing calculations
- Geocoding and reverse geocoding
- Map tile rendering
- Saved map views

### Published Events
- `GeofenceCreated`
- `GeofenceBreached`
- `DeviceLocationUpdated`

### Consumed Events
- `DeviceLocationUpdated` → update map display, check geofences
- `TelemetryIngested` → extract GPS coordinates

## 5.13 Notifications Context

### Purpose
Manages multi-channel notification delivery, preferences, and routing.

### Aggregates
- `NotificationTemplate` — Reusable notification template
- `NotificationPreference` — User notification preferences
- `NotificationDelivery` — Delivery record with status
- `NotificationChannel` — Channel configuration (email, SMS, push, webhook)

### Responsibilities
- Multi-channel notification delivery (email, SMS, push, webhook, Slack)
- Template management with variable interpolation
- User preference management
- Notification grouping and throttling
- Delivery tracking and retry
- Escalation notification routing
- Notification history

### Published Events
- `NotificationSent`
- `NotificationDelivered`
- `NotificationFailed`
- `NotificationOpened`

### Consumed Events
- `AlarmRaised` → notify on-call engineer
- `IncidentCreated` → notify escalation chain
- `CommandFailed` → notify operator
- `TenantQuotaWarning` → notify admin

## 5.14 Reports Context

### Purpose
Manages report definition, generation, scheduling, and delivery.

### Aggregates
- `ReportTemplate` — Report definition
- `ReportInstance` — Generated report
- `ReportSchedule` — Scheduled generation
- `ReportExport` — Exported report in specific format

### Responsibilities
- Report template creation (table, chart, map)
- Data aggregation for reports
- Report generation (PDF, Excel, CSV, HTML)
- Scheduled report generation
- Report delivery via email or download
- Custom report builder
- Dashboard widget data provider

### Published Events
- `ReportGenerated`
- `ReportScheduled`
- `ReportDeliveryFailed`

### Consumed Events
- `ScheduledTaskTriggered` → generate scheduled reports

## 5.15 Plugins Context

### Purpose
Manages the plugin ecosystem, lifecycle, marketplace, and sandbox execution.

### Aggregates
- `Plugin` — Installed plugin
- `PluginManifest` — Plugin metadata and capabilities
- `PluginVersion` — Versioned release of a plugin
- `PluginPermission` — Permission granted to plugin
- `PluginMarketplace` — Marketplace listing

### Responsibilities
- Plugin installation, enable, disable, uninstall
- Plugin manifest validation
- Plugin dependency resolution
- Plugin permission management
- Plugin sandbox execution
- Plugin marketplace management
- Plugin version management
- Plugin health monitoring
- Plugin update notifications

### Published Events
- `PluginInstalled`
- `PluginEnabled`
- `PluginDisabled`
- `PluginUninstalled`
- `PluginUpdated`
- `PluginHealthChanged`

### Consumed Events
- `OrganizationCreated` → initialize plugin marketplace for tenant

## 5.16 Configuration Context

### Purpose
Manages platform configuration, feature flags, and dynamic settings.

### Aggregates
- `FeatureFlag` — Toggleable feature
- `SystemSetting` — Platform-wide setting
- `TenantSetting` — Tenant-specific setting override
- `ConfigurationSchema` — JSON schema for configuration validation

### Responsibilities
- Feature flag management (boolean, percentage, variant)
- Dynamic configuration without restart
- Configuration versioning and rollback
- Tenant-specific configuration overrides
- Configuration audit trail
- Configuration API for frontend and services

### Published Events
- `FeatureFlagChanged`
- `SystemSettingChanged`
- `TenantSettingChanged`

### Consumed Events
- (All contexts consume configuration)

## 5.17 Observability Context

### Purpose
Provides internal platform observability — metrics, traces, and logs for ETOP itself.

### Aggregates
- `TraceSpan` — Distributed trace span
- `MetricSeries` — Collected metric
- `LogEntry` — Structured log entry
- `HealthCheck` — Service health status

### Responsibilities
- OpenTelemetry collector
- Trace aggregation and storage
- Metric collection and querying
- Structured log aggregation
- Health check aggregation
- SLA/SLO monitoring
- Performance dashboards
- Alert on platform degradation

### Published Events
- `ServiceHealthChanged`
- `SloBreachDetected`

### Consumed Events
- (All contexts emit telemetry consumed here)

## 5.18 Integrations Context

### Purpose
Manages connections to external systems (NMS, OSS, third-party APIs).

### Aggregates
- `Integration` — External system connection
- `IntegrationMapping` — Data mapping between ETOP and external
- `WebhookSubscription` — Outbound webhook
- `NorthboundApi` — API exposed to external systems

### Responsibilities
- External system registration
- Data synchronization (bidirectional)
- Webhook management (create, test, deliver)
- Northbound API for NMS/OSS integration
- Data transformation and mapping
- Sync conflict resolution
- Integration health monitoring

### Published Events
- `IntegrationConnected`
- `IntegrationDisconnected`
- `WebhookDelivered`
- `WebhookDeliveryFailed`

### Consumed Events
- `DeviceRegistered` → sync to external NMS
- `AlarmRaised` → forward to external systems
- `IncidentCreated` → forward to ticketing system
