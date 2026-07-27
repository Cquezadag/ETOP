# ADR-024: Capability-Driven Device Integration

**Date:** 2026-07-13
**Status:** Accepted
**Deciders:** Architecture Team
**Relates to:** ADR-023 (Device Adapter Framework)

---

## Context

Telecom devices vary enormously in their capabilities:
- IsatPhone supports AT commands, SMS, GPS, voice
- Cisco routers support NETCONF, SNMP, SSH
- AudioCodes supports REST, SIP, voice recording
- Some devices only support telemetry (IoT sensors)

The platform must not assume what any device can do. If a user tries to send an SMS to a device that doesn't support SMS, the platform must reject the command with a clear error — not silently fail or crash.

## Decision

We implement a **Capability-Driven Integration** model:

1. **Adapters declare capabilities** in their manifest (`adapter.json`) and at runtime via `GetCapabilities()`
2. **Device types declare default capabilities** in `DeviceTypeDefinition`
3. **Platform checks capabilities before dispatching commands** — routing layer validates capability match
4. **Capabilities are discoverable** — UI shows only available operations per device
5. **Capabilities can change at runtime** — adapter notifies platform of capability changes via events

### Capability Taxonomy

```
Capabilities
├── Protocol: AT, SSH, SNMP, NETCONF, REST, MQTT
├── Data: Telemetry, GPS, Audio, Recording
├── Communication: SMS, Voice, Data
└── Management: FirmwareUpdate, RemoteConfig, DeviceDiscovery, BulkOps
```

### Capability Matching Rules

| Rule | Description |
|------|-------------|
| **Explicit Match** | Command requires `SupportsSMS` → device must have it |
| **Capability Discovery** | Platform queries adapter for runtime capabilities |
| **Graceful Degradation** | If capability unavailable, return clear error (not crash) |
| **Capability Change** | Adapter can emit `AdapterCapabilitiesChanged` event |

### Capability Validation Flow

```
Command: "Send SMS"
    │
    ▼
Get device's adapter
    │
    ▼
Check: adapter.SupportsSMS == true?
    │
┌───┴───┐
Yes      No
│        │
▼        ▼
Dispatch  Return error:
          "Device does not support SMS"
          ErrorCode: CAPABILITY_NOT_SUPPORTED
```

## Consequences

### Positive
- Platform never assumes device capabilities
- Clear error messages when capabilities missing
- UI dynamically shows available operations
- New capabilities added without platform changes
- Runtime capability changes supported

### Negative
- Extra round-trip for capability check on every command
- Adapter must accurately declare all capabilities (contract test verifies)
- Capability mismatches between manifest and runtime possible (mitigated by health checks)

### Risks
- Under-reporting capabilities → features unavailable (mitigated by contract tests)
- Over-reporting capabilities → runtime failures (mitigated by circuit breaker)

---

## References

- Device Adapter Framework Design v1.0: `architecture/designs/device-adapter-framework-v1.md`, Section 5
- Adapter Test Harness: `architecture/designs/device-adapter-framework-v1.md`, Section 12.2
