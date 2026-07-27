# Chapter 14 — Observability

## 14.0 Sprint 6 Implementation Status

**Implemented (v0.6.0):**

| Component | Status | Description |
|-----------|--------|-------------|
| Telemetry Pipeline | ✅ | Ingestion, normalization, persistence via `TelemetryIngestionPipeline` |
| Rule Engine | ✅ | `RuleEvaluator` with 4 default rules (LOW_RSSI, CRITICAL_RSSI, HIGH_CPU, HIGH_MEMORY) |
| Incident Service | ✅ | `IncidentService` — In-memory incident tracking |
| Notification Service | ✅ | `NotificationService` — Console + Webhook channels |
| Event Handlers | ✅ | 5 handlers for telemetry, command, and adapter events |
| Dashboard Query Service | ✅ | `DashboardQueryService` — Read Model for dashboard |
| Dashboard API | ✅ | `DashboardController` + `TelemetryController` |
| Dashboard Frontend | ✅ | React MVP — Device status, signal quality, incidents, telemetry, events |
| Background Service | ✅ | `TelemetryProcessorService` — Periodic telemetry evaluation |

**Deferred to Future Sprints:**
- OpenTelemetry integration (traces, metrics, logs)
- Grafana dashboards
- Prometheus metrics export
- Loki log aggregation
- Distributed tracing

---

## 14.1 Observability Stack

ETOP uses the **Grafana Observability Stack** with **OpenTelemetry** as the instrumentation standard.

```
┌─────────────────────────────────────────────────────────────────┐
│                      ETOP PLATFORM                               │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │              OpenTelemetry SDK (auto-instrumented)           │ │
│  │                                                              │ │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐                 │ │
│  │  │ Traces   │  │ Metrics  │  │ Logs     │                 │ │
│  │  │ (Spans)  │  │(Counters,│  │(Structured│                 │ │
│  │  │          │  │ Histograms│  │  JSON)   │                 │ │
│  │  └──────────┘  └──────────┘  └──────────┘                 │ │
│  └──────────────────────────────────┬──────────────────────────┘ │
│                                     │                           │
│  ┌──────────────────────────────────┴──────────────────────────┐ │
│  │              OpenTelemetry Collector                          │ │
│  │                                                              │ │
│  │  Receivers → Processors → Exporters                         │ │
│  └──────┬─────────────┬──────────────┬────────────────────────┘ │
│         │             │              │                           │
│         ▼             ▼              ▼                           │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐                     │
│  │  Tempo   │  │Prometheus│  │   Loki   │                     │
│  │(Traces)  │  │(Metrics) │  │ (Logs)   │                     │
│  └────┬─────┘  └────┬─────┘  └────┬─────┘                     │
│       │              │              │                            │
│       └──────────────┼──────────────┘                            │
│                      ▼                                           │
│              ┌──────────────┐                                    │
│              │   Grafana    │                                    │
│              │  (Dashboards │                                    │
│              │   & Alerts)  │                                    │
│              └──────────────┘                                    │
└─────────────────────────────────────────────────────────────────┘
```

## 14.2 OpenTelemetry Configuration

### Traces

```csharp
// Program.cs
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddEntityFrameworkCoreInstrumentation()
            .AddRedisInstrumentation()
            .AddSource("ETOP.DeviceAdapter")
            .AddSource("ETOP.EventBus")
            .AddSource("ETOP.WorkflowEngine")
            .AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri("http://otel-collector:4317");
            });
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation()
            .AddProcessInstrumentation()
            .AddMeter("ETOP.Platform")
            .AddMeter("ETOP.DeviceAdapter")
            .AddMeter("ETOP.EventBus")
            .AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri("http://otel-collector:4317");
            });
    })
    .WithLogging(logging =>
    {
        logging.AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri("http://otel-collector:4317");
        });
    });
```

### Custom Metrics

```csharp
public static class PlatformMetrics
{
    private static readonly Meter Meter = new("ETOP.Platform", "1.0");
    
    // Device metrics
    public static readonly Counter<long> DevicesRegistered = 
        Meter.CreateCounter<long>("etop.devices.registered", "devices");
    public static readonly Counter<long> DevicesOnline = 
        Meter.CreateCounter<long>("etop.devices.online", "devices");
    public static readonly Histogram<double> DeviceHealthScore = 
        Meter.CreateHistogram<double>("etop.devices.health_score");
    
    // Telemetry metrics
    public static readonly Counter<long> TelemetryPointsIngested = 
        Meter.CreateCounter<long>("etop.telemetry.ingested", "points");
    public static readonly Histogram<double> TelemetryIngestionLatency = 
        Meter.CreateHistogram<double>("etop.telemetry.ingestion_latency_ms");
    
    // Alarm metrics
    public static readonly Counter<long> AlarmsRaised = 
        Meter.CreateCounter<long>("etop.alarms.raised", "alarms");
    public static readonly Counter<long> AlarmsResolved = 
        Meter.CreateCounter<long>("etop.alarms.resolved", "alarms");
    public static readonly Histogram<double> AlarmResolutionTime = 
        Meter.CreateHistogram<double>("etop.alarms.resolution_time_minutes");
    
    // Command metrics
    public static readonly Counter<long> CommandsExecuted = 
        Meter.CreateCounter<long>("etop.commands.executed", "commands");
    public static readonly Histogram<double> CommandDuration = 
        Meter.CreateHistogram<double>("etop.commands.duration_ms");
    public static readonly Counter<long> CommandsFailed = 
        Meter.CreateCounter<long>("etop.commands.failed", "commands");
    
    // API metrics
    public static readonly Counter<long> ApiRequests = 
        Meter.CreateCounter<long>("etop.api.requests", "requests");
    public static readonly Histogram<double> ApiResponseTime = 
        Meter.CreateHistogram<double>("etop.api.response_time_ms");
    
    // Event bus metrics
    public static readonly Counter<long> EventsPublished = 
        Meter.CreateCounter<long>("etop.events.published", "events");
    public static readonly Counter<long> EventsConsumed = 
        Meter.CreateCounter<long>("etop.events.consumed", "events");
    public static readonly Counter<long> EventsFailed = 
        Meter.CreateCounter<long>("etop.events.failed", "events");
}
```

## 14.3 Structured Logging

### Log Format

```json
{
  "timestamp": "2026-07-13T10:30:00.123Z",
  "level": "Information",
  "messageTemplate": "Device {DeviceId} telemetry ingested in {ElapsedMs}ms",
  "properties": {
    "DeviceId": "ISAT-001",
    "ElapsedMs": 45.2,
    "TenantId": "tenant-456",
    "CorrelationId": "corr-abc-123",
    "SpanId": "span-789",
    "TraceId": "trace-012"
  }
}
```

### Log Levels

| Level | Usage |
|-------|-------|
| **Trace** | Very detailed, typically only useful for debugging |
| **Debug** | Internal flow, useful during development |
| **Information** | Normal operations, significant state changes |
| **Warning** | Unexpected but handled conditions |
| **Error** | Failures requiring attention |
| **Critical** | System-threatening failures |

### Correlation

Every log entry includes:
- `CorrelationId` — propagated from HTTP header `X-Correlation-Id`
- `SpanId` — current OpenTelemetry span
- `TraceId` — current distributed trace
- `TenantId` — tenant context
- `UserId` — authenticated user (if applicable)

## 14.4 Grafana Dashboards

### Platform Overview Dashboard

| Panel | Metric | Visualization |
|-------|--------|--------------|
| Platform Uptime | `etop_platform_uptime_seconds` | Stat |
| Active Tenants | `etop_organizations_active` | Stat |
| Devices Online | `etop_devices_online` | Stat |
| API Response Time (p99) | `etop_api_response_time_ms{quantile="0.99"}` | Time series |
| Telemetry Ingestion Rate | `rate(etop_telemetry_ingested_total[5m])` | Time series |
| Active Alarms | `etop_alarms_active` | Stat |
| Command Success Rate | `etop_commands_success_rate` | Gauge |
| Event Bus Lag | `etop_events_consumer_lag` | Time series |
| Error Rate | `rate(etop_api_requests_total{status=~"5.."}[5m])` | Time series |

### Device Health Dashboard

| Panel | Metric | Visualization |
|-------|--------|--------------|
| Device Status Distribution | `etop_devices_by_status` | Pie chart |
| Health Score Distribution | `etop_devices_health_score` | Histogram |
| Telemetry by Device | `etop_telemetry_by_device` | Heatmap |
| Alarm Timeline | `etop_alarms_by_time` | Time series |
| Top 10 Devices by Alarm Count | `topk(10, etop_alarms_by_device)` | Bar chart |

### Adapter Health Dashboard

| Panel | Metric | Visualization |
|-------|--------|--------------|
| Adapter Status | `etop_adapter_status` | Stat |
| Adapter Telemetry Rate | `rate(etop_adapter_telemetry_total[5m])` | Time series |
| Adapter Error Rate | `rate(etop_adapter_errors_total[5m])` | Time series |
| Adapter Latency | `etop_adapter_latency_ms` | Time series |
| Active Connections | `etop_adapter_connections_active` | Stat |

## 14.5 Alerting Rules

### Critical Alerts

```yaml
groups:
  - name: etop_critical
    rules:
      - alert: PlatformDown
        expr: up{job="etop-api"} == 0
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "ETOP API server is down"
          
      - alert: HighErrorRate
        expr: rate(etop_api_requests_total{status=~"5.."}[5m]) / rate(etop_api_requests_total[5m]) > 0.05
        for: 5m
        labels:
          severity: critical
        annotations:
          summary: "API error rate exceeds 5%"
          
      - alert: TelemetryIngestionLag
        expr: etop_events_consumer_lag{queue="telemetry"} > 10000
        for: 5m
        labels:
          severity: critical
        annotations:
          summary: "Telemetry ingestion lag exceeds 10,000 events"
          
      - alert: DatabaseConnectionPoolExhausted
        expr: etop_database_connections_active / etop_database_connections_max > 0.9
        for: 5m
        labels:
          severity: critical
        annotations:
          summary: "Database connection pool above 90%"
```

### Warning Alerts

```yaml
  - name: etop_warning
    rules:
      - alert: HighLatency
        expr: histogram_quantile(0.99, rate(etop_api_response_time_ms_bucket[5m])) > 500
        for: 10m
        labels:
          severity: warning
        annotations:
          summary: "API p99 latency exceeds 500ms"
          
      - alert: DeviceOffline
        expr: etop_devices_status{status="offline"} > 0
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "Device {{ $labels.device_id }} is offline"
          
      - alert: DiskSpaceLow
        expr: (etop_disk_usage_bytes / etop_disk_total_bytes) > 0.85
        for: 10m
        labels:
          severity: warning
        annotations:
          summary: "Disk usage above 85%"
```

## 14.6 Distributed Tracing

### Trace Propagation

```
HTTP Request Flow:
Client → API Gateway → API Server → Event Bus → Worker Process → Database

Trace Context propagated via:
• HTTP Header: traceparent (W3C Trace Context)
• RabbitMQ Header: traceparent
• EF Core: custom interceptor
• Redis: custom instrumentation
```

### Span Naming Convention

```
HTTP spans:     {METHOD} {path}           (e.g., "GET /api/v1/devices")
DB spans:       db.{system}.{operation}   (e.g., "db.sql.select.devices")
Event spans:    event.{type}.{action}     (e.g., "event.alarm.publish")
Adapter spans:  adapter.{id}.{command}    (e.g., "adapter.isatphone.execute")
Custom spans:   etop.{module}.{action}    (e.g., "etop.workflow.execute")
```

## 14.7 Health Checks

```csharp
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy())
    .AddNpgSql(connectionString, name: "postgresql", tags: new[] { "db", "ready" })
    .AddRedis(redisConnectionString, name: "redis", tags: new[] { "cache", "ready" })
    .AddRabbitMQ(rabbitConnectionString, name: "rabbitmq", tags: new[] { "messaging", "ready" })
    .AddElasticsearch(elasticsearchUri, name: "elasticsearch", tags: new[] { "search", "ready" })
    .AddMinIO(minioEndpoint, name: "minio", tags: new[] { "storage", "ready" })
    .AddCheck<AdapterHealthCheck>("adapters", tags: new[] { "adapters", "ready" })
    .AddCheck<PluginHealthCheck>("plugins", tags: new[] { "plugins", "ready" });
```

### Health Check Endpoints

```
GET /health/live     → Liveness (is the process alive?)
GET /health/ready    → Readiness (is the process ready to serve?)
GET /health/full     → Comprehensive health (all dependencies)
```

## 14.8 SLI/SLO Definition

| SLI | Description | SLO Target |
|-----|-------------|------------|
| Availability | API successful responses / total responses | 99.9% |
| Latency | p99 API response time | < 200ms |
| Freshness | Telemetry ingestion delay | < 5s |
| Correctness | Command success rate | > 99.5% |
| Error Budget | Allowed error budget per month | 43 minutes |

### Error Budget Policy

| Remaining Budget | Action |
|------------------|--------|
| > 50% | Normal development velocity |
| 25-50% | Additional review for risky changes |
| 10-25% | Freeze non-critical changes |
| < 10% | Only reliability improvements |
| 0% | Full freeze; incident response mode |
