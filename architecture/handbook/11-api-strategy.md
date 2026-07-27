# Chapter 11 — API Strategy

> **v2.0 Change**: Phased protocol delivery per ADR-013. Phase 1: REST + MQTT only. Phase 2: + WebSocket. Phase 3: + Webhooks. Phase 4: + GraphQL. Phase 5: + gRPC + SSE. All protocol definitions retained for future phases.

## 11.1 API Protocols

### Phase 1 (MVP): REST + MQTT

| Protocol | Use Case | Authentication | Format |
|----------|----------|---------------|--------|
| **REST** | CRUD operations, web clients | JWT Bearer / API Key | JSON |
| **MQTT** | Device communication | X.509 / Token | Binary/JSON |

### Phase 2+: Additional Protocols

| Protocol | Phase | Use Case | Authentication | Format |
|----------|-------|----------|---------------|--------|
| **WebSocket** | 2 | Real-time updates, dashboard | JWT (initial) | JSON |
| **Webhooks** | 3 | Outbound integrations | HMAC Signature | JSON |
| **GraphQL** | 4 | Flexible queries, mobile apps | JWT Bearer | JSON |
| **gRPC** | 5 | Service-to-service, high performance | mTLS / JWT | Protobuf |
| **SSE** | 5 | Server-sent events, monitoring | JWT Bearer | Text/JSON |

## 11.2 REST API Design

### URL Structure

```
/api/v{version}/{resource}
/api/v{version}/{resource}/{id}
/api/v{version}/{resource}/{id}/{sub-resource}
```

### Examples

```
GET    /api/v1/devices                    # List devices
POST   /api/v1/devices                    # Register device
GET    /api/v1/devices/{id}               # Get device
PATCH  /api/v1/devices/{id}               # Update device
DELETE /api/v1/devices/{id}               # Decommission device
GET    /api/v1/devices/{id}/telemetry     # Get device telemetry
POST   /api/v1/devices/{id}/commands      # Execute command
GET    /api/v1/devices/{id}/alarms        # List device alarms
GET    /api/v1/devices/{id}/digital-twin  # Get device twin
```

### Standard Response Envelope

```json
{
  "success": true,
  "data": { ... },
  "meta": {
    "page": 1,
    "pageSize": 25,
    "totalItems": 142,
    "totalPages": 6
  },
  "links": {
    "self": "/api/v1/devices?page=1&pageSize=25",
    "next": "/api/v1/devices?page=2&pageSize=25",
    "prev": null
  }
}
```

### Error Response

```json
{
  "success": false,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "The request body contains invalid fields",
    "details": [
      {
        "field": "serialNumber",
        "message": "Serial number is required",
        "code": "REQUIRED"
      }
    ]
  },
  "traceId": "abc-123-def-456"
}
```

### Standard HTTP Status Codes

| Code | Usage |
|------|-------|
| `200 OK` | Successful read/update |
| `201 Created` | Successful create |
| `204 No Content` | Successful delete |
| `400 Bad Request` | Validation error |
| `401 Unauthorized` | Missing or invalid authentication |
| `403 Forbidden` | Insufficient permissions |
| `404 Not Found` | Resource not found |
| `409 Conflict` | Resource conflict (duplicate) |
| `422 Unprocessable Entity` | Business rule violation |
| `429 Too Many Requests` | Rate limit exceeded |
| `500 Internal Server Error` | Server error |

### Filtering, Sorting, Pagination

```
GET /api/v1/devices?status=online&deviceTypeId=isatphone-pro&sort=-lastSeenAt&page=1&pageSize=50
```

### Field Selection

```
GET /api/v1/devices?fields=id,name,status,healthScore
```

### API Versioning

- URL-based versioning: `/api/v1/`, `/api/v2/`
- New versions for breaking changes only
- Minimum 12-month deprecation notice
- Sunset header for deprecated endpoints: `Sunset: Sat, 13 Jul 2027 00:00:00 GMT`

## 11.3 GraphQL API

### Schema

```graphql
type Query {
  device(id: ID!): Device
  devices(filter: DeviceFilter, page: PageInput): DeviceConnection!
  alarms(filter: AlarmFilter, page: PageInput): AlarmConnection!
  commands(filter: CommandFilter, page: PageInput): CommandConnection!
  incident(id: ID!): Incident
  incidents(filter: IncidentFilter, page: PageInput): IncidentConnection!
  me: User!
}

type Mutation {
  registerDevice(input: RegisterDeviceInput!): Device!
  updateDevice(id: ID!, input: UpdateDeviceInput!): Device!
  executeCommand(deviceId: ID!, input: ExecuteCommandInput!): Command!
  acknowledgeAlarm(id: ID!): Alarm!
  resolveAlarm(id: ID!): Alarm!
  createWorkflow(input: CreateWorkflowInput!): Workflow!
}

type Subscription {
  telemetryStream(deviceId: ID!): TelemetryPoint!
  alarmRaised(tenantId: ID): Alarm!
  deviceStatusChanged(deviceId: ID): DeviceStatusChange!
  commandProgress(commandId: ID!): CommandUpdate!
}

type Device {
  id: ID!
  name: String!
  serialNumber: String!
  status: DeviceStatus!
  healthScore: Int!
  deviceType: DeviceType!
  location: GeoLocation
  lastSeenAt: DateTime
  telemetry(interval: TelemetryInterval): [TelemetryPoint!]!
  alarms(status: AlarmStatus): [Alarm!]!
  commands(limit: Int): [Command!]!
  digitalTwin: DigitalTwin
}
```

### Subscriptions (WebSocket Transport)

```graphql
subscription OnAlarmRaised {
  alarmRaised {
    id
    severity
    message
    device {
      id
      name
      location {
        latitude
        longitude
      }
    }
    timestamp
  }
}
```

## 11.4 gRPC API

### Service Definitions

```protobuf
syntax = "proto3";
package etop.devices.v1;

service DeviceService {
  rpc GetDevice(GetDeviceRequest) returns (Device);
  rpc ListDevices(ListDevicesRequest) returns (stream Device);
  rpc RegisterDevice(RegisterDeviceRequest) returns (Device);
  rpc UpdateDevice(UpdateDeviceRequest) returns (Device);
  rpc ExecuteCommand(ExecuteCommandRequest) returns (stream CommandUpdate);
  rpc StreamTelemetry(StreamTelemetryRequest) returns (stream TelemetryPoint);
}

message Device {
  string id = 1;
  string name = 2;
  string serial_number = 3;
  DeviceStatus status = 4;
  int32 health_score = 5;
  GeoLocation location = 6;
  google.protobuf.Timestamp last_seen_at = 7;
}

enum DeviceStatus {
  DEVICE_STATUS_UNSPECIFIED = 0;
  DEVICE_STATUS_ONLINE = 1;
  DEVICE_STATUS_OFFLINE = 2;
  DEVICE_STATUS_DEGRADED = 3;
  DEVICE_STATUS_MAINTENANCE = 4;
}
```

## 11.5 WebSocket API

### Connection

```
wss://api.etop.io/ws?token={jwt_token}
```

### Message Format

```json
// Client → Server
{
  "type": "subscribe",
  "channel": "telemetry",
  "deviceId": "ISAT-001",
  "interval": 5000
}

// Server → Client
{
  "type": "telemetry",
  "deviceId": "ISAT-001",
  "timestamp": "2026-07-13T10:30:00Z",
  "data": {
    "signalStrength": -85,
    "batteryLevel": 78
  }
}
```

### Channels

| Channel | Description | Payload |
|---------|-------------|---------|
| `telemetry:{deviceId}` | Device telemetry stream | TelemetryPoint |
| `alarms` | All alarms for authenticated tenant | Alarm |
| `alarms:{deviceId}` | Device-specific alarms | Alarm |
| `commands:{commandId}` | Command progress updates | CommandUpdate |
| `incidents` | Incident updates | Incident |
| `devices:status` | Device status changes | StatusChange |

### Rate Limits

| Client Type | Max Connections | Max Subscriptions/Connection |
|-------------|----------------|----------------------------|
| Web Dashboard | 5 | 50 |
| Mobile App | 2 | 20 |
| Integration | 10 | 100 |

## 11.6 MQTT API

### Topics

```
etop/{tenantId}/{deviceId}/telemetry     # Device → Platform (QoS 1)
etop/{tenantId}/{deviceId}/command        # Platform → Device (QoS 1)
etop/{tenantId}/{deviceId}/response       # Device → Platform (QoS 1)
etop/{tenantId}/{deviceId}/status         # Device → Platform (QoS 0)
etop/{tenantId}/{deviceId}/config         # Bidirectional (QoS 1)
etop/{tenantId}/{deviceId}/ota            # Firmware update (QoS 1)
```

### QoS Levels

| Topic | QoS | Rationale |
|-------|-----|-----------|
| Telemetry | 1 | At-least-once delivery; duplicates handled by idempotency |
| Command | 1 | Must be delivered; timeout handles failure |
| Response | 1 | Command results must be received |
| Status | 0 | Frequent; latest state is what matters |
| Config | 1 | Configuration changes must be applied |
| OTA | 1 | Firmware updates must be delivered reliably |

## 11.7 Webhooks

### Configuration

```json
{
  "webhookId": "wh-001",
  "url": "https://customer.example.com/webhooks/etop",
  "events": ["alarm.raised", "incident.created"],
  "secret": "whsec_...",
  "active": true,
  "retryPolicy": {
    "maxRetries": 3,
    "retryInterval": "5m"
  },
  "headers": {
    "X-Custom-Header": "value"
  }
}
```

### Delivery Format

```json
{
  "id": "evt-123",
  "event": "alarm.raised",
  "timestamp": "2026-07-13T10:30:00Z",
  "tenantId": "org-123",
  "data": {
    "alarmId": "alarm-456",
    "deviceId": "ISAT-001",
    "severity": "critical",
    "message": "Signal lost"
  }
}
```

### Signature Verification

```
X-ETOP-Signature: sha256={hmac_sha256(body, secret)}
X-ETOP-Timestamp: 2026-07-13T10:30:00Z
X-ETOP-Event: alarm.raised
X-ETOP-Delivery-Id: del-789
```

### Retry Schedule

| Attempt | Delay | Total Elapsed |
|---------|-------|---------------|
| 1 | Immediate | 0s |
| 2 | 5 minutes | 5m |
| 3 | 30 minutes | 35m |
| 4 | 2 hours | 2h 35m |
| 5 | 8 hours | 10h 35m |

After 5 failures → webhook marked as failed, notification sent to admin.

## 11.8 SSE (Server-Sent Events)

```
GET /api/v1/events/stream
Accept: text/event-stream
Authorization: Bearer {token}
```

### Events

```
event: alarm.raised
data: {"alarmId":"alarm-456","severity":"critical","message":"Signal lost"}

event: device.status.changed
data: {"deviceId":"ISAT-001","oldStatus":"online","newStatus":"offline"}

event: heartbeat
data: {}
```

## 11.9 API Rate Limiting

| Client Type | Rate Limit | Burst |
|-------------|-----------|-------|
| Authenticated (JWT) | 1000 req/min | 100 req/sec |
| API Key | 500 req/min | 50 req/sec |
| Webhook | 100 deliveries/min | 20/sec |
| MQTT | 100 msg/sec per device | — |
| WebSocket | 50 messages/sec | — |

### Rate Limit Headers

```
X-RateLimit-Limit: 1000
X-RateLimit-Remaining: 750
X-RateLimit-Reset: 1689273600
Retry-After: 30  (when rate limited)
```

## 11.10 API Standards

| Standard | Description |
|----------|-------------|
| **Naming** | camelCase for JSON fields, PascalCase for C# |
| **Pagination** | Cursor-based preferred; offset-based for simple cases |
| **Filtering** | Query parameter-based; complex filters via POST |
| **Sorting** | `sort=field` (asc) or `sort=-field` (desc) |
| **Partial Response** | `fields=id,name,status` |
| **Idempotency** | `Idempotency-Key` header for POST/PUT |
| **Correlation** | `X-Correlation-Id` header propagated across services |
| **Documentation** | OpenAPI 3.1 spec auto-generated from code |
| **Testing** | Contract tests using Pact or similar |
