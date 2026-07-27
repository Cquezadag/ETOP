# ADR-023: Device Adapter Framework Architecture

**Date:** 2026-07-13
**Status:** Accepted
**Deciders:** Architecture Team
**Relates to:** ADR-010 (Plugin Sandbox), ADR-020 (Phase 1 MVP)

---

## Context

ETOP needs to integrate multiple device manufacturers (IsatPhone, Iridium, AudioCodes, Cisco, Mikrotik, etc.) without modifying the core platform. Each manufacturer has different protocols, capabilities, and connection patterns. The framework must be extensible, fault-tolerant, and capable of handling hundreds of devices simultaneously.

## Decision

We adopt a **Hexagonal Architecture (Ports and Adapters)** pattern for the Device Adapter Framework:

1. **Core defines ports** (`IDeviceAdapter`, `IAdapterRegistry`, `ICommandDispatcher`, `ITelemetryIngestionService`, `IConnection`)
2. **Adapters implement ports** — each manufacturer provides an `IDeviceAdapter` implementation
3. **Platform consumes ports only** — the Domain never sees adapter-specific types
4. **Capability-driven routing** — platform discovers device capabilities at runtime, never assumes them
5. **Connection abstraction** — all protocol differences hidden behind `IConnection`

### Key Design Choices

| Choice | Rationale |
|--------|-----------|
| Single `IDeviceAdapter` interface | One contract to implement, one contract to test, one contract to version |
| Capability declaration (not inference) | Prevents assumption bugs; adapter declares what device can do |
| Connection pool per adapter | Handles hundreds of devices without exhausting resources |
| Per-device command serialization | Prevents command stacking on slow devices |
| Telemetry via `IAsyncEnumerable` | Natural backpressure, no callback hell |
| Circuit breaker per adapter | One broken adapter never crashes the platform |
| Adapter manifest (adapter.json) | Declarative metadata for discovery, validation, and UI |

### Excluded Alternatives

| Alternative | Rejected Because |
|-------------|-----------------|
| gRPC per adapter | Too heavy for resource-constrained adapters; MQTT/REST simpler |
| Shared base class | Forces inheritance hierarchy; interface + composition more flexible |
| Code generation from schema | Adds build complexity; manifest + reflection sufficient |
| Plugin marketplace (Phase 1) | Deferred per ADR-010; convention-based scanning sufficient |

## Consequences

### Positive
- New manufacturers added without core modifications
- Adapters independently deployable, testable, versioned
- Platform can mix adapters from different manufacturers
- Capability discovery enables dynamic feature matching
- Connection pooling handles scale efficiently

### Negative
- Adapter developers must implement full `IDeviceAdapter` contract (15+ methods)
- Protocol translation adds latency (~10ms per command)
- Adapter bugs could degrade platform health (mitigated by circuit breaker)
- Testing requires mock device simulators

### Risks
- Adapter DLL compatibility across platform versions (mitigated by SemVer + N-2 policy)
- Resource leaks from poorly written adapters (mitigated by `IAsyncDisposable` + lifecycle management)
- Connection pool exhaustion under extreme load (mitigated by configurable limits + backpressure)

---

## References

- Device Adapter Framework Design v1.0: `architecture/designs/device-adapter-framework-v1.md`
- C4 Model Chapter 6: `architecture/c4/06-c4-model.md`
- Handbook Chapter 8: `architecture/handbook/08-device-adapter-framework.md`
