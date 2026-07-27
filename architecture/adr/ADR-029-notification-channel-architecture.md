# ADR-029: Notification Channel Architecture

**Status:** Accepted  
**Date:** 2026-07-21  
**Sprint:** 15  
**Deciders:** ETOP Team

---

## Context

Sprint 14 established tenant-configurable alert rules and notification preferences, but notifications were limited to Console output. Enterprise telecom operations require real notification channels (Email, Slack, Webhooks) to integrate with existing operational workflows.

The existing `INotificationChannel` interface was defined in the Application layer but only `ConsoleNotificationChannel` was implemented. `WebhookNotificationChannel` existed as a class but was not registered in DI.

## Decision

Implement a pluggable notification channel architecture with four channels:

1. **Console** — Development/debug output
2. **Webhook** — Generic HTTP POST integration
3. **Email** — SMTP-based email with HTML templates
4. **Slack** — Slack Incoming Webhook with Block Kit messages

### Architecture Pattern

```
NotificationService (routes by tenant preferences)
    ├── ConsoleNotificationChannel (default fallback)
    ├── WebhookNotificationChannel (HTTP POST)
    ├── EmailNotificationChannel (SMTP)
    └── SlackNotificationChannel (Slack Webhook)
```

### Layer Responsibilities

| Layer | Responsibility |
|-------|---------------|
| **Application** | `INotificationService`, `INotificationChannel`, `Notification`, `NotificationChannelType` enum |
| **Infrastructure** | `NotificationService` (routing), all channel implementations |
| **Domain** | `NotificationPreference` entity (tenant routing config) |

### Routing Logic

1. Look up `NotificationPreference` for tenant + rule
2. If preferences exist → fan-out to all matching channels
3. If no preferences → fall back to default channel on `Notification` object
4. Each channel receives a cloned `Notification` with channel-specific Recipient

### DI Lifetime

| Service | Lifetime | Rationale |
|---------|----------|-----------|
| `NotificationService` | Scoped | Depends on `INotificationPreferenceService` (Scoped) |
| `NotificationPreferenceService` | Scoped | Depends on `ApplicationDbContext` (Scoped) |
| `ConsoleNotificationChannel` | Singleton | Stateless |
| `WebhookNotificationChannel` | Singleton | HttpClient is thread-safe |
| `EmailNotificationChannel` | Singleton | SmtpClient is thread-safe for send |
| `SlackNotificationChannel` | Singleton | HttpClient is thread-safe |

## Configuration

```json
{
  "Notifications": {
    "Email": {
      "SmtpHost": "smtp.example.com",
      "SmtpPort": 587,
      "SmtpUser": "user@example.com",
      "SmtpPassword": "",
      "FromAddress": "noreply@etop.local"
    },
    "Webhook": {
      "Url": "https://example.com/webhook"
    },
    "Slack": {
      "WebhookUrl": "https://hooks.slack.com/services/T.../B.../xxx"
    }
  }
}
```

Startup validates configuration and logs warnings for missing settings.

## How to Add a New Channel

1. Create `XxxNotificationChannel : INotificationChannel` in `Infrastructure/Services/Telemetry/`
2. Implement `ChannelName` property and `SendAsync` method
3. Register in `DependencyInjection.cs` as `INotificationChannel`
4. Add to `NotificationChannelType` enum in `Application/Notifications/`
5. Add configuration section to `appsettings.json`
6. Add unit tests in `Tests/UnitTests/Alerting/NotificationChannelTests.cs`

## Consequences

**Positive:**
- Channels are independent and testable in isolation
- Tenant preferences override defaults automatically
- Fan-out supports multi-channel notifications
- Configuration-driven — no code changes to add/remove channels

**Negative:**
- `SmtpClient` is obsolete in .NET 8 (should migrate to MailKit in Sprint 16)
- No retry/circuit breaker for failed notifications (planned Sprint 16)
- No notification audit trail (planned Sprint 17)

## Related

- ADR-026: Tenant-Scoped Notification Preferences
- ADR-025: AlertRule Entity
- ADR-016: Cache Invalidation Strategy
