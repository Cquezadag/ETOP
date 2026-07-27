# ADR-017: Event Store Partitioning Strategy

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-012 |

## Context

The event store is append-only and grows continuously. At 10,000 events/second:
- 864M rows/day
- ~432 GB/day raw
- Queries across billions of rows are unusable without partitioning

Without partitioning from day one, the event store becomes unmanageable within weeks. Retrofitting partitioning later is significantly harder than starting with it.

## Decision

### TimescaleDB Hypertable

Use TimescaleDB for automatic time-based partitioning. TimescaleDB is already in the stack (PostgreSQL extension) and provides superior time-series optimization compared to manual partitioning.

### Partitioning Configuration

```sql
-- Create hypertable (automatic partitioning by time)
SELECT create_hypertable('event_store', 'created_at',
    chunk_time_interval => INTERVAL '1 day');

-- Compression policy (compress chunks older than 7 days)
ALTER TABLE event_store SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'tenant_id',
    timescaledb.compress_orderby = 'created_at DESC'
);
SELECT add_compression_policy('event_store', INTERVAL '7 days');

-- Retention policy (drop raw events older than 24 months)
SELECT add_retention_policy('event_store', INTERVAL '24 months');
```

### Data Lifecycle

| Stage | Age | Storage | Access Pattern |
|-------|-----|---------|----------------|
| Hot | 0-7 days | Uncompressed | Real-time queries, live dashboard |
| Warm | 7 days - 6 months | Compressed (10:1) | Historical analysis, reporting |
| Cold | 6-24 months | Compressed (10:1) | Audit, compliance |
| Archive | 24+ months | MinIO/S3 | Long-term retention |

### Query Optimization

```sql
-- Time-range queries (most common)
CREATE INDEX idx_event_store_time_tenant 
    ON event_store (created_at DESC, tenant_id);

-- Event type queries
CREATE INDEX idx_event_store_type_time 
    ON event_store (event_type, created_at DESC);

-- Device-specific queries
CREATE INDEX idx_event_store_device_time 
    ON event_store (metadata->>'deviceId', created_at DESC);
```

## Alternatives Considered

### Option A: No Partitioning
- **Pros:** Simple; no configuration
- **Cons:** Unmanageable within weeks; queries timeout
- **Decision:** Rejected

### Option B: pg_partman (Manual Partitioning)
- **Pros:** Standard PostgreSQL extension
- **Cons:** Manual configuration; less optimized for time-series
- **Decision:** Rejected — TimescaleDB is superior

### Option C: TimescaleDB Hypertable ✅
- **Pros:** Automatic partitioning; compression; retention; time-series optimized
- **Cons:** Extension dependency (already in stack)
- **Decision:** Accepted

## Consequences

### Positive
- Event store partitioned from day one
- Automatic compression (10:1 ratio) reduces storage 90%
- Automatic retention manages data lifecycle
- Queries optimized for time-range and tenant
- No manual partition management

### Negative
- TimescaleDB extension required (already in stack)
- Compression introduces slight read latency for warm data
- Retention policy requires archive strategy

### Neutral
- Storage costs predictable and managed
- Query performance maintained as data grows

## Compliance

- All event store tables must use TimescaleDB hypertables
- Compression policy must be configured before production
- Retention policy must be configured before production
- Archive strategy documented before data drops
- Monthly storage monitoring required
