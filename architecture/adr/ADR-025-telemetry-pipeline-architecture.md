# ADR-025: Telemetry Pipeline Architecture

**Date:** 2026-07-13
**Status:** Accepted
**Deciders:** Architecture Team
**Relates to:** ADR-023 (Device Adapter Framework), ADR-017 (Event Store Partitioning)

---

## Context

ETOP must ingest, process, store, and serve telemetry from hundreds of devices simultaneously. Telemetry arrives at irregular intervals, with varying quality, and must be available for dashboards, alerting, and AI analysis within 500ms end-to-end.

## Decision

We implement a **Multi-Stage Telemetry Pipeline** with backpressure:

### Pipeline Stages

1. **Receive** — Adapter yields `TelemetryEvent` via `IAsyncEnumerable<T>`
2. **Normalize** — Map adapter-specific metric names to canonical names
3. **Validate** — Schema validation, range checks, duplicate detection, staleness
4. **Enrich** — Add device metadata, computed metrics, tenant context
5. **Store** — TimescaleDB hypertable (batch inserts), Redis cache (latest values)
6. **Event Bus** — `TelemetryIngested` event for downstream subscribers
7. **Rules** — Alarm rule evaluation, anomaly detection, pattern matching
8. **Dashboard** — WebSocket push for real-time view, historical query for charts

### Backpressure Strategy

```
Adapter produces telemetry
    │
    ▼
Channel<TelemetryEvent> (bounded: 10,000 items)
    │
    ▼
Consumer reads from channel
    │
    ├── Validate → Enrich → Store in batch
    │
    └── Publish TelemetryIngested event

If channel full:
  - Adapter blocks on WriteAsync (natural backpressure)
  - No data loss, no OOM
```

### Storage Strategy

| Layer | Technology | Purpose |
|-------|-----------|---------|
| **Hot** | Redis | Latest values per device (last 5 min) |
| **Warm** | TimescaleDB (recent) | Raw data (last 7 days, uncompressed) |
| **Cold** | TimescaleDB (compressed) | Historical data (7 days - 24 months, 10:1 compression) |
| **Archive** | MinIO | Data older than 24 months |

### Throughput Targets

| Metric | Target |
|--------|--------|
| Ingestion Rate | 10,000 points/sec per adapter |
| End-to-End Latency | < 500ms (device → dashboard) |
| Batch Size | 1,000 points per TimescaleDB insert |
| Dedup Window | 5 seconds |

## Consequences

### Positive
- Natural backpressure prevents OOM
- Batch inserts optimize TimescaleDB write performance
- Redis cache enables sub-millisecond dashboard queries
- Multi-tier storage balances cost and performance

### Negative
- Dedup window means 5s of potential duplicate data
- Batch inserts add up to 1s latency for real-time scenarios
- Redis cache must be invalidated on device decommission

### Risks
- Channel overflow under extreme load (mitigated by configurable bounds)
- TimescaleDB write contention at high throughput (mitigated by hypertable partitioning)

---

## References

- Device Adapter Framework Design v1.0: `architecture/designs/device-adapter-framework-v1.md`, Section 8
- ADR-017: Event Store Partitioning
- Handbook Chapter 8: `architecture/handbook/08-device-adapter-framework.md`
