# ADR-027: Command Pipeline Architecture

**Date:** 2026-07-13
**Status:** Accepted
**Deciders:** Architecture Team
**Relates to:** ADR-023 (Device Adapter Framework), ADR-024 (Capability-Driven Integration)

---

## Context

Commands sent to devices must be validated, authorized, routed, executed, retried on failure, and audited. The pipeline must handle hundreds of concurrent commands across multiple adapters without deadlocking or losing commands.

## Decision

We implement a **7-Stage Command Pipeline** with MediatR integration:

### Pipeline Stages

```
1. Validation     → FluentValidation rules per command type
2. Authorization  → RBAC permission check + tenant access
3. Routing        → Resolve target adapter + check health + capability match
4. Translation    → Domain command → adapter-native protocol format
5. Execution      → IDeviceAdapter.ExecuteCommandAsync() with timeout
6. Retry          → Exponential backoff on transient failures
7. Response       → Build CommandResult, update Command aggregate
8. Events         → Publish CommandCompleted/Failed/TimedOut
9. Audit          → Log to audit trail with correlation ID
```

### Retry Policy

```
RetryPolicy
├── MaxRetries: 3 (default)
├── RetryInterval: 5s (default)
├── BackoffMultiplier: 2.0
├── MaxRetryInterval: 60s
└── RetryableErrors: ["ADAPTER_TIMEOUT", "CONN_RESET", "CONN_TIMEOUT"]
```

### Circuit Breaker

```
CircuitBreaker
├── FailureThreshold: 5 consecutive failures
├── RecoveryTimeout: 30s
├── HalfOpenMaxAttempts: 3
├── States: CLOSED → OPEN → HALF-OPEN → CLOSED
└── Behavior:
    CLOSED: Normal operation
    OPEN: All commands fail fast (503)
    HALF-OPEN: Test with limited commands
```

### Per-Device Serialization

```
Device A: Command 1 → Execute → Complete → Command 2 → Execute
Device A: Command 2 queued, waits for Command 1
Device B: Command 3 → Execute (parallel with Device A)

SemaphoreSlim per DeviceId ensures:
- Commands to same device are serialized
- Commands to different devices run in parallel
```

## Consequences

### Positive
- Every command is validated, authorized, and audited
- Transient failures automatically retried
- Circuit breaker prevents cascade failures
- Per-device serialization prevents command stacking

### Negative
- Pipeline adds ~10ms overhead per command
- Retry policy must be tuned per adapter type
- Circuit breaker may block legitimate commands during recovery

### Risks
- Command loss on platform crash (mitigated by Command aggregate persistence)
- Stale routing after adapter disconnect (mitigated by health checks)

---

## References

- Device Adapter Framework Design v1.0: `architecture/designs/device-adapter-framework-v1.md`, Section 7
