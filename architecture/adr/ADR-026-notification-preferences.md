# ADR-026: Tenant-Scoped Notification Preferences

## Status
Accepted

## Context
Notifications were hardcoded to send via "Console" channel to "admin@etop.local" for all tenants. There was no mechanism for tenants to configure their own notification routing.

## Decision
Create `NotificationPreference` entity in `ETOP.Domain/NotificationPreferences/Entities/` with the following design:

### Entity Model
- `Id` (Guid) - Primary key
- `TenantId` (Guid) - Required, scoped to tenant
- `RuleId` (string?) - Null = applies to all rules, set = specific rule
- `Channel` (string) - "Console", "Webhook", "Email", "Slack" (Email/Slack deferred to Sprint 15)
- `Recipient` (string) - Channel-specific recipient (email address, webhook URL, etc.)
- `IsEnabled` (bool) - Enable/disable toggle
- `SeverityFilter` (string?) - Optional filter (e.g., "Critical" = only critical alerts)

### Notification Routing Logic
1. `NotificationService` looks up `NotificationPreference` for the tenant + rule
2. If preferences exist, sends to each matching channel/recipient
3. If no preferences exist, falls back to default channel from the notification
4. Supports fan-out: one alert can go to multiple channels

### Database
- Table: `notifications.NotificationPreferences` schema
- Indexes: `(TenantId)`, `(TenantId, RuleId)`

### Implementation Scope (Sprint 14)
- CRUD API for managing preferences
- Console and Webhook channels functional
- Email, SMS, Slack channels: deferred to Sprint 15

## Consequences
- Tenants can now configure where alerts are sent
- Multi-channel fan-out supported (e.g., Console + Webhook)
- Severity-based filtering reduces noise
- Real-time channel implementations (Email, SMS, Slack) are Sprint 15 work
- Notification routing is now tenant-aware and configurable

## Related
- ADR-025: AlertRule Entity
- Sprint 14: Tenant-Configurable Rules & Notifications
