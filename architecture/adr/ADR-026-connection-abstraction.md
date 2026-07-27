# ADR-026: Connection Abstraction Model

**Date:** 2026-07-13
**Status:** Accepted
**Deciders:** Architecture Team
**Relates to:** ADR-023 (Device Adapter Framework)

---

## Context

Telecom devices use diverse connection protocols: MQTT for IoT devices, SSH for routers, REST for cloud-managed devices, Serial for legacy equipment, SIP for VoIP. The platform must support all these without coupling to any specific protocol.

## Decision

We implement a **Unified Connection Abstraction** with protocol-specific implementations:

### IConnection Interface

```csharp
IConnection : IAsyncDisposable
├── ConnectAsync(endpoint, config, ct) : Task<ConnectionResult>
├── DisconnectAsync(ct) : Task
├── SendAsync(data, ct) : Task<SendResult>
├── ReceiveAsync(ct) : Task<ReceiveResult>
├── SendReceiveAsync(data, timeout, ct) : Task<ReceiveResult>
├── IsConnected : bool
├── OnDataReceived : event
├── OnConnectionLost : event
└── OnConnectionRestored : event
```

### Supported Connection Types

| Type | Class | Transport | Use Case |
|------|-------|-----------|----------|
| TCP | `TcpConnection` | Socket | Industrial devices, custom protocols |
| UDP | `UdpConnection` | Datagram | SNMP, lightweight telemetry |
| MQTT | `MqttConnection` | MQTT client | IoT devices, IsatPhone |
| REST | `RestConnection` | HTTP client | Cloud-managed devices |
| SSH | `SshConnection` | SSH tunnel | Routers, switches |
| Serial | `SerialConnection` | COM port | Legacy industrial equipment |
| USB | `UsbConnection` | USB serial | Direct device connection |
| WebSocket | `WebSocketConnection` | WS/WSS | Real-time bidirectional |
| SIP | `SipConnection` | SIP/RTP | VoIP phones, gateways |

### Connection Pool

For adapters managing many devices (e.g., SNMP polling 500 switches):

```
IConnectionPool
├── AcquireAsync(deviceId, ct) : Task<IConnection>
├── ReleaseAsync(connectionId) : Task
├── MaxActiveConnections: 100 (default)
├── MaxIdleConnections: 20 (default)
├── ConnectionTimeout: 30s
└── IdleTimeout: 300s
```

### Connection Lifecycle

```
Adapter.InitializeAsync()
  └── Parse endpoint, validate params, prepare factory

Adapter.ConnectAsync()
  └── Create connection → Authenticate → Start keep-alive

Adapter.ExecuteCommandAsync()
  └── Acquire from pool → Send → Wait → Release back to pool

Adapter.DisconnectAsync()
  └── Stop keep-alive → Drain pending → Close all connections
```

## Consequences

### Positive
- Adapters don't implement raw socket/protocol handling
- Connection pooling optimizes resource usage
- Connection events enable automatic reconnection
- Unified API across all connection types

### Negative
- Additional abstraction layer adds ~5ms overhead
- Connection pool tuning required per adapter type
- SIP/WebSocket connections harder to pool (long-lived)

### Risks
- Connection leak from poorly written adapters (mitigated by `IAsyncDisposable` + pool idle timeout)
- Pool exhaustion under extreme load (mitigated by configurable limits + backpressure)

---

## References

- Device Adapter Framework Design v1.0: `architecture/designs/device-adapter-framework-v1.md`, Section 6
