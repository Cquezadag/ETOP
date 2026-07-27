# ADR-013: API Protocol Strategy by Phase

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFCs | RFC-006, RFC-015 |

## Context

The original API strategy defined 7 protocols (REST, GraphQL, gRPC, WebSocket, MQTT, Webhooks, SSE) from Phase 1. Each protocol requires implementation, testing, documentation, and maintenance. Analysis shows 7 protocols require ~22 sprints, exceeding the entire Phase 1 capacity.

## Decision

### Phased Protocol Delivery

| Phase | Protocols | Sprints | Justification |
|-------|-----------|---------|---------------|
| Phase 1 | REST + MQTT | ~7 | Core functionality |
| Phase 2 | + WebSocket | ~3 | Real-time dashboards |
| Phase 3 | + Webhooks | ~2 | Outbound integrations |
| Phase 4 | + GraphQL | ~5 | Mobile optimization |
| Phase 5 | + gRPC + SSE | ~5 | Service-to-service + streaming |

### Phase 1: REST + MQTT

**REST (ASP.NET Core):**
- All CRUD operations
- Dashboard, mobile (polling), integrations
- OpenAPI 3.1 documentation
- Standard response envelope
- Rate limiting, pagination, filtering

**MQTT (Mosquitto):**
- Device communication
- Topics: `etop/{tenantId}/{deviceId}/{telemetry|command|response|status}`
- QoS levels as defined in handbook

**Workarounds for deferred protocols:**

| Deferred Protocol | Phase 1 Workaround |
|------------------|-------------------|
| WebSocket | REST polling (5-10s intervals) |
| GraphQL | REST with `fields` parameter |
| Webhooks | API polling by external systems |
| gRPC | Method calls (monolith) |
| SSE | REST polling |

### WebSocket Contract (Defined in Phase 1, Implemented in Phase 2)

```csharp
// SignalR Hub definition (Phase 1 contract; Phase 2 implementation)
[Authorize]
public class EtopHub : Hub
{
    public async Task SubscribeToDevice(string deviceId) { }
    public async Task UnsubscribeFromDevice(string deviceId) { }
    public async Task SubscribeToAlarms() { }
    public async Task SendCommand(CommandRequest request) { }
}

// Client-side contract
interface EtopSignalR {
    subscribeToDevice(deviceId: string): void;
    unsubscribeFromDevice(deviceId: string): void;
    subscribeToAlarms(): void;
    onTelemetry(callback: (data: TelemetryPoint) => void): void;
    onAlarm(callback: (alarm: Alarm) => void): void;
    onDeviceStatus(callback: (status: StatusChange) => void): void;
}
```

## Alternatives Considered

### Option A: 7 Protocols from Phase 1 (Original)
- **Pros:** Complete protocol support from day 1
- **Cons:** 22 sprints; inviable for team size
- **Decision:** Rejected

### Option B: REST + MQTT for Phase 1 ✅
- **Pros:** 7 sprints; covers 90% of use cases
- **Cons:** No real-time; no GraphQL
- **Decision:** Accepted

### Option C: REST Only for Phase 1
- **Pros:** 4 sprints; maximum simplicity
- **Cons:** No MQTT for devices; requires HTTP adapter
- **Decision:** Rejected — MQTT is the standard for IoT

## Consequences

### Positive
- 68% reduction in API development time (7 vs 22 sprints)
- Higher quality per protocol (more testing time)
- Faster time to market
- Clear roadmap for protocol additions

### Negative
- No real-time in Phase 1 (polling workaround)
- No GraphQL for mobile in Phase 1
- No webhooks for integrations in Phase 1

### Neutral
- All protocols share the same authentication (JWT)
- All protocols share the same rate limiting
- All protocols share the same audit logging

## Compliance

- REST API documented with OpenAPI 3.1
- MQTT topics documented in Chapter 11
- WebSocket contract defined in Phase 1
- New protocols require ADR
- Phase 2+ protocols added incrementally
