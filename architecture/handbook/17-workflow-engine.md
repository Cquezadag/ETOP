# Chapter 17 — Workflow Engine

## 17.1 Design Goals

The Workflow Engine enables visual, no-code/low-code automation for telecom operations.

```
┌─────────────────────────────────────────────────────────────────┐
│                    WORKFLOW ENGINE                                │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐  │ │
│  │  │ Workflow  │  │ Workflow  │  │ Workflow  │  │ Workflow  │  │ │
│  │  │ Designer  │  │ Compiler  │  │ Executor  │  │ Scheduler │  │ │
│  │  │ (UI)      │  │ (DSL→IR) │  │ (Runtime) │  │ (Cron)    │  │ │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘  │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │  Activity Library                                            │ │
│  │                                                              │ │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐  │ │
│  │  │ Device   │  │ Alarm    │  │Notification│ │ AI       │  │ │
│  │  │ Activities│ │Activities│  │ Activities│  │Activities│  │ │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘  │ │
│  │                                                              │ │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐  │ │
│  │  │ Command  │  │ Telemetry│  │ HTTP     │  │ Custom   │  │ │
│  │  │ Activities│ │Activities│  │ Activities│  │Activities│  │ │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘  │ │
│  └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## 17.2 Workflow DSL

### JSON Definition

```json
{
  "workflowId": "wf-001",
  "name": "Auto-Reboot on Signal Loss",
  "version": 3,
  "trigger": {
    "type": "event",
    "event": "AlarmRaised",
    "filter": {
      "severity": "critical",
      "category": "connectivity"
    }
  },
  "variables": {
    "deviceId": { "type": "string", "source": "event.deviceId" },
    "alarmId": { "type": "string", "source": "event.alarmId" },
    "retryCount": { "type": "integer", "default": 0 }
  },
  "steps": [
    {
      "id": "step-1",
      "name": "Log Alarm Received",
      "activity": "log",
      "inputs": {
        "level": "info",
        "message": "Auto-reboot triggered for device {{deviceId}}"
      }
    },
    {
      "id": "step-2",
      "name": "Wait 2 Minutes",
      "activity": "delay",
      "inputs": {
        "duration": "PT2M"
      }
    },
    {
      "id": "step-3",
      "name": "Check Signal Recovery",
      "activity": "condition",
      "inputs": {
        "condition": "{{device.status}} == 'online'"
      },
      "branches": {
        "true": "step-6",
        "false": "step-4"
      }
    },
    {
      "id": "step-4",
      "name": "Send Reboot Command",
      "activity": "device.command",
      "inputs": {
        "deviceId": "{{deviceId}}",
        "commandType": "reboot",
        "timeout": 60
      },
      "onError": {
        "action": "retry",
        "maxRetries": 2,
        "retryInterval": "PT30S"
      }
    },
    {
      "id": "step-5",
      "name": "Wait for Device Online",
      "activity": "wait",
      "inputs": {
        "event": "DeviceStatusChanged",
        "filter": {
          "deviceId": "{{deviceId}}",
          "newStatus": "online"
        },
        "timeout": "PT5M"
      }
    },
    {
      "id": "step-6",
      "name": "Send Notification",
      "activity": "notification.send",
      "inputs": {
        "channel": "email",
        "recipients": ["ops@etop.io"],
        "subject": "Device {{deviceId}} rebooted automatically",
        "body": "Device {{deviceId}} was rebooted due to signal loss."
      }
    }
  ]
}
```

## 17.3 Activity Types

### Built-in Activities

| Category | Activity | Description |
|----------|----------|-------------|
| **Flow** | `condition` | Branch based on expression |
| **Flow** | `delay` | Wait for duration |
| **Flow** | `wait` | Wait for event |
| **Flow** | `parallel` | Execute multiple branches |
| **Flow** | `loop` | Iterate over collection |
| **Flow** | `switch` | Multi-way branching |
| **Device** | `device.command` | Send command to device |
| **Device** | `device.query` | Query device state |
| **Device** | `device.update` | Update device configuration |
| **Alarm** | `alarm.acknowledge` | Acknowledge alarm |
| **Alarm** | `alarm.resolve` | Resolve alarm |
| **Alarm** | `alarm.create` | Create custom alarm |
| **Notification** | `notification.send` | Send notification |
| **Notification** | `notification.escalate` | Escalate notification |
| **HTTP** | `http.request` | Call external API |
| **HTTP** | `http.webhook` | Send webhook |
| **AI** | `ai.analyze` | AI analysis |
| **AI** | `ai.classify` | AI classification |
| **Telemetry** | `telemetry.query` | Query telemetry data |
| **Telemetry** | `telemetry.aggregate` | Aggregate metrics |
| **Logic** | `log` | Write to workflow log |
| **Logic** | `set-variable` | Set workflow variable |
| **Logic** | `expression` | Evaluate expression |

## 17.4 Execution Engine

### Execution Model

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│  Trigger     │     │  Workflow    │     │  Step        │
│  Detector    │────►│  Executor    │────►│  Executor    │
└──────────────┘     └──────────────┘     └──────────────┘
                           │                     │
                           ▼                     ▼
                     ┌──────────────┐     ┌──────────────┐
                     │  State       │     │  Activity    │
                     │  Store       │     │  Library     │
                     │  (Redis/DB)  │     │              │
                     └──────────────┘     └──────────────┘
```

### Execution States

```
Created → Running → Completed
              │
              ├──→ Failed (retryable) → Retrying → Running
              │
              ├──→ Failed (terminal) → Failed
              │
              └──→ Cancelled → Cancelled
```

### Retry Policy

```json
{
  "retryPolicy": {
    "maxRetries": 3,
    "retryInterval": "PT30S",
    "backoffMultiplier": 2,
    "maxRetryInterval": "PT10M",
    "retryableErrors": ["timeout", "connection_refused", "rate_limit"]
  }
}
```

## 17.5 Scheduler

### Cron-Based Triggers

```json
{
  "trigger": {
    "type": "cron",
    "expression": "0 2 * * *",
    "timezone": "UTC",
    "payload": {
      "reportType": "daily_health",
      "recipients": ["ops@etop.io"]
    }
  }
}
```

### Schedule Types

| Type | Example | Use Case |
|------|---------|----------|
| `cron` | `0 2 * * *` | Daily reports at 2 AM |
| `interval` | `PT5M` | Every 5 minutes |
| `once` | `2026-07-13T10:00:00Z` | One-time execution |
| `event` | `AlarmRaised` | Event-triggered |
| `webhook` | POST endpoint | External trigger |

## 17.6 Rollback Support

```json
{
  "steps": [
    {
      "id": "step-1",
      "name": "Backup Configuration",
      "activity": "device.command",
      "inputs": {
        "commandType": "backup_config"
      },
      "compensatingActivity": {
        "activity": "device.command",
        "inputs": {
          "commandType": "restore_config",
          "configBackup": "{{step-1.result.backupId}}"
        }
      }
    },
    {
      "id": "step-2",
      "name": "Update Firmware",
      "activity": "device.firmware_update",
      "inputs": {
        "version": "{{newFirmwareVersion}}"
      },
      "compensatingActivity": {
        "activity": "device.firmware_update",
        "inputs": {
          "version": "{{previousFirmwareVersion}}"
        }
      }
    }
  ]
}
```

## 17.7 Error Handling

| Error Type | Strategy |
|-----------|----------|
| **Transient** | Auto-retry with backoff |
| **Timeout** | Cancel and retry or fail |
| **Business rule** | Fail with error message |
| **External API** | Retry, then fallback |
| **Activity not found** | Fail workflow immediately |
| **Invalid input** | Fail workflow immediately |
| **All retries exhausted** | Mark as failed, notify |

## 17.8 Workflow Versioning

| Version | Change | Migration |
|---------|--------|-----------|
| Patch | Fix activity inputs | Automatic |
| Minor | Add new steps | Automatic (new steps start at beginning) |
| Major | Remove/change steps | Manual migration required |

### Version Compatibility

- Active workflows continue running on their version
- New executions use the latest active version
- Version rollback supported within 24 hours
- Execution history preserved per version
