# Chapter 13 — Persistence

> **v2.0 Change**: Elasticsearch deferred to Phase 2 (ADR-007). Phase 1 uses PostgreSQL FTS with `pg_trgm` extension. `ISearchService` abstraction defined for transparent migration. Event store partitioned via TimescaleDB hypertable (ADR-017).

## 13.1 Persistence Strategy Overview

ETOP uses a **polyglot persistence** approach — each data storage technology is chosen for its specific strength.

```
┌─────────────────────────────────────────────────────────────────┐
│                     PERSISTENCE LAYER                             │
│                                                                   │
│  ┌──────────────────┐  ┌──────────────────┐  ┌──────────────┐  │
│  │   PostgreSQL     │  │  TimescaleDB     │  │    Redis     │  │
│  │                  │  │                  │  │              │  │
│  │  • IAM data      │  │  • Telemetry     │  │  • Cache     │  │
│  │  • Organizations │  │  • Time-series   │  │  • Sessions  │  │
│  │  • Devices       │  │  • Rollups       │  │  • Pub/Sub   │  │
│  │  • Alarms        │  │  • Metrics       │  │  • Rate Limit│  │
│  │  • Commands      │  │                  │  │  • Locks     │  │
│  │  • Incidents     │  │                  │  │              │  │
│  │  • Workflows     │  │                  │  │              │  │
│  │  • Config        │  │                  │  │              │  │
│  └──────────────────┘  └──────────────────┘  └──────────────┘  │
│                                                                   │
│  ┌──────────────────┐  ┌──────────────────┐  ┌──────────────┐  │
│  │  Elasticsearch   │  │     MinIO        │  │  ClickHouse  │  │
│  │                  │  │                  │  │  (Future)    │  │
│  │  • Full-text     │  │  • Firmware      │  │              │  │
│  │    search        │  │  • Reports       │  │  • Advanced  │  │
│  │  • Log analytics │  │  • Attachments   │  │    analytics │  │
│  │  • Audit search  │  │  • Backups       │  │  • OLAP      │  │
│  └──────────────────┘  └──────────────────┘  └──────────────┘  │
└─────────────────────────────────────────────────────────────────┘
```

## 13.2 PostgreSQL

### Purpose
Primary relational data store for all domain entities, configuration, and transactional data.

### Why PostgreSQL

| Reason | Detail |
|--------|--------|
| **ACID compliance** | Critical for financial, identity, and configuration data |
| **JSONB support** | Flexible schema for dynamic fields without NoSQL |
| **Extensibility** | TimescaleDB, PostGIS, pg_trgm extensions |
| **Maturity** | 30+ years of production use |
| **Performance** | Handles millions of rows with proper indexing |
| **Ecosystem** | Excellent .NET support via Npgsql + EF Core |
| **Licensing** | PostgreSQL License (permissive, MIT-like) |

### Schema Strategy

Schema-per-module for isolation:

```sql
-- Each module owns its schema
CREATE SCHEMA iam;
CREATE SCHEMA organizations;
CREATE SCHEMA devices;
CREATE SCHEMA telemetry;
CREATE SCHEMA alarms;
CREATE SCHEMA commands;
CREATE SCHEMA incidents;
CREATE SCHEMA automation;
CREATE SCHEMA notifications;
CREATE SCHEMA reports;
CREATE SCHEMA digital_twin;
CREATE SCHEMA configuration;
CREATE SCHEMA plugins;
CREATE SCHEMA ai;

-- Cross-schema access is controlled via GRANT
GRANT USAGE ON SCHEMA devices TO etop_app;
GRANT SELECT ON ALL TABLES IN SCHEMA devices TO etop_app;
```

### Connection Pooling

```
Application → PgBouncer → PostgreSQL Primary
                         → PostgreSQL Read Replica(s)
```

| Setting | Value |
|---------|-------|
| Pool mode | Transaction |
| Min connections | 5 |
| Max connections | 100 |
| Connection timeout | 5s |
| Idle timeout | 300s |

### Backup Strategy

| Type | Frequency | Retention | Storage |
|------|-----------|-----------|---------|
| Full backup | Daily (02:00 UTC) | 30 days | S3/MinIO |
| WAL archiving | Continuous | 7 days | S3/MinIO |
| Logical backup | Weekly | 90 days | S3/MinIO |
| Point-in-time recovery | On-demand | 30 days | WAL + Full |

## 13.3 TimescaleDB

### Purpose
Time-series data storage for device telemetry, metrics, and rollups.

### Why TimescaleDB

| Reason | Detail |
|--------|--------|
| **PostgreSQL extension** | No new infrastructure; existing skills apply |
| **Hypertables** | Automatic time-based partitioning |
| **Continuous aggregates** | Real-time rollups without manual jobs |
| **Compression** | Automatic compression for older data |
| **Retention policies** | Automatic data expiry |
| **PostGIS compatible** | Geospatial queries on telemetry |
| **Performance** | 10-100x faster than plain PostgreSQL for time-series |

### Hypertable Design

```sql
-- Raw telemetry data
CREATE TABLE telemetry.raw_points (
    time        TIMESTAMPTZ NOT NULL,
    device_id   UUID NOT NULL,
    metric_name VARCHAR(100) NOT NULL,
    value       DOUBLE PRECISION NOT NULL,
    tags        JSONB
);

SELECT create_hypertable('telemetry.raw_points', 'time',
    chunk_time_interval => INTERVAL '1 day');

-- Compression policy (compress chunks older than 7 days)
ALTER TABLE telemetry.raw_points SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'device_id',
    timescaledb.compress_orderby = 'time DESC'
);

SELECT add_compression_policy('telemetry.raw_points', INTERVAL '7 days');

-- Retention policy (drop data older than 2 years)
SELECT add_retention_policy('telemetry.raw_points', INTERVAL '2 years');
```

### Continuous Aggregates

```sql
-- 5-minute rollup
CREATE MATERIALIZED VIEW telemetry.rollup_5m
WITH (timescaledb.continuous) AS
SELECT
    time_bucket('5 minutes', time) AS bucket,
    device_id,
    metric_name,
    AVG(value) AS avg_value,
    MIN(value) AS min_value,
    MAX(value) AS max_value,
    COUNT(*) AS sample_count
FROM telemetry.raw_points
GROUP BY bucket, device_id, metric_name;

-- Hourly rollup
CREATE MATERIALIZED VIEW telemetry.rollup_1h
WITH (timescaledb.continuous) AS
SELECT
    time_bucket('1 hour', time) AS bucket,
    device_id,
    metric_name,
    AVG(value) AS avg_value,
    MIN(value) AS min_value,
    MAX(value) AS max_value,
    COUNT(*) AS sample_count
FROM telemetry.raw_points
GROUP BY bucket, device_id, metric_name;

-- Daily rollup
CREATE MATERIALIZED VIEW telemetry.rollup_1d
WITH (timescaledb.continuous) AS
SELECT
    time_bucket('1 day', time) AS bucket,
    device_id,
    metric_name,
    AVG(value) AS avg_value,
    MIN(value) AS min_value,
    MAX(value) AS max_value,
    COUNT(*) AS sample_count
FROM telemetry.raw_points
GROUP BY bucket, device_id, metric_name;
```

### Data Lifecycle

```
Raw Data (5s intervals)
    │
    ├── After 7 days → Compressed (10:1 ratio)
    │
    ├── Continuous Aggregates
    │   ├── 5-minute rollup → retained 90 days
    │   ├── Hourly rollup → retained 1 year
    │   └── Daily rollup → retained 5 years
    │
    └── After 2 years → Dropped (raw only)
```

## 13.4 Redis

### Purpose
High-speed caching, real-time pub/sub, session storage, rate limiting, and distributed locking.

### Why Redis

| Reason | Detail |
|--------|--------|
| **Sub-millisecond latency** | Critical for real-time dashboards |
| **Pub/Sub** | Real-time event streaming to connected clients |
| **Data structures** | Rich structures (sorted sets, hashes, streams) |
| **Geospatial** | Built-in geospatial indexing for device locations |
| **TTL** | Automatic key expiration for cache and sessions |
| **Lua scripting** | Atomic operations for rate limiting |

### Usage Patterns

| Pattern | Data | TTL |
|---------|------|-----|
| **Device cache** | Device state, last telemetry | 60s |
| **Session store** | User sessions | 24h |
| **Rate limiting** | Request counts per API key | 60s sliding window |
| **Distributed lock** | Command execution locks | 30s |
| **Real-time pub/sub** | Device status changes | N/A (ephemeral) |
| **Geospatial index** | Device locations | Updated on telemetry |
| **Leaderboard** | Device health rankings | 5m |
| **Feature flags** | Feature toggle state | 5m (with local fallback) |

### Redis Cluster Topology

```
┌──────────────────────────────────────────────────────────┐
│                    Redis Cluster (6 nodes)                 │
│                                                            │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐              │
│  │ Master 1 │  │ Master 2 │  │ Master 3 │              │
│  │(0-5460)  │  │(5461-    │  │(10923-   │              │
│  │          │  │ 10922)   │  │ 16383)   │              │
│  └────┬─────┘  └────┬─────┘  └────┬─────┘              │
│       │              │              │                     │
│  ┌────┴─────┐  ┌────┴─────┐  ┌────┴─────┐              │
│  │ Replica 1│  │ Replica 2│  │ Replica 3│              │
│  └──────────┘  └──────────┘  └──────────┘              │
└──────────────────────────────────────────────────────────┘
```

## 13.5 Search (Phase 1: PostgreSQL FTS)

> **v2.0 Change**: Elasticsearch deferred to Phase 2 (ADR-007). Phase 1 uses PostgreSQL FTS with `pg_trgm` extension. `ISearchService` abstraction allows transparent migration.

### Phase 1: PostgreSQL FTS

```sql
-- Enable pg_trgm extension
CREATE EXTENSION IF NOT EXISTS pg_trgm;

-- Full-text search on devices
CREATE INDEX idx_devices_name_trgm ON devices USING gin (name gin_trgm_ops);
CREATE INDEX idx_devices_serial_trgm ON devices USING gin (serial_number gin_trgm_ops);

-- Full-text search on alarms
CREATE INDEX idx_alarms_message_trgm ON alarms USING gin (message gin_trgm_ops);
```

### ISearchService Abstraction

```csharp
public interface ISearchService
{
    Task<SearchResult<T>> SearchAsync<T>(
        string query,
        SearchOptions options,
        CancellationToken ct = default) where T : class;
    
    Task IndexAsync<T>(T document, CancellationToken ct = default) where T : class;
    Task DeleteAsync<T>(string id, CancellationToken ct = default) where T : class;
}
```

### Phase 2: Elasticsearch Migration

When Elasticsearch is added in Phase 2:
- `PostgresSearchService` → `ElasticsearchSearchService`
- Data migration script: PostgreSQL → Elasticsearch
- No API changes required (same `ISearchService` interface)

### Index Design (Phase 2+)

```
etop-devices-{tenant_id}     # Device documents
etop-alarms-{tenant_id}      # Alarm documents
etop-audit-{YYYY.MM}         # Audit log documents (monthly)
etop-logs-{YYYY.MM.DD}       # Application logs (daily)
etop-commands-{tenant_id}    # Command history
```

## 13.6 MinIO

### Purpose
S3-compatible object storage for firmware files, report exports, attachments, and backups.

### Why MinIO

| Reason | Detail |
|--------|--------|
| **S3-compatible** | Standard API; no vendor lock-in |
| **On-premise capable** | Meets data residency requirements |
| **Performance** | High throughput for large file transfers |
| **Erasure coding** | Data durability without RAID |
| **Encryption** | Server-side encryption at rest |

### Bucket Structure

```
etop-firmware/                    # Firmware binaries
├── {adapter-id}/
│   ├── {device-type}/
│   │   ├── {version}/
│   │   │   ├── firmware.bin
│   │   │   ├── checksum.sha256
│   │   │   └── manifest.json

etop-reports/                     # Generated reports
├── {tenant-id}/
│   ├── {report-id}.pdf
│   ├── {report-id}.xlsx

etop-attachments/                 # User-uploaded files
├── {tenant-id}/
│   ├── {entity-type}/
│   │   ├── {entity-id}/
│   │   │   ├── {filename}

etop-backups/                     # Database backups
├── {date}/
│   ├── full-backup.sql.gz
│   ├── wal-archive/
```

## 13.7 ClickHouse (Future Phase)

### Purpose
OLAP analytics for large-scale telemetry analysis, historical reporting, and business intelligence.

### Why ClickHouse (Phase 4+)

| Reason | Detail |
|--------|--------|
| **Columnar storage** | 10-100x compression for analytical queries |
| **Real-time ingestion** | Handles millions of rows per second |
| **SQL interface** | Familiar query language |
| **Materialized views** | Real-time aggregation |
| **Cost effective** | Much cheaper than TimescaleDB for large-scale analytics |

### Migration Path

```
Phase 1-3: TimescaleDB for all time-series
Phase 4:   ClickHouse for historical analytics
           TimescaleDB for real-time (last 90 days)
           ClickHouse for everything older
```

## 13.8 Entity Framework Core Configuration

### DbContext per Module

```csharp
// Each module has its own DbContext
public class DevicesDbContext : DbContext
{
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<DeviceType> DeviceTypes => Set<DeviceType>();
    public DbSet<DeviceGroup> DeviceGroups => Set<DeviceGroup>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("devices");
        
        modelBuilder.Entity<Device>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
            entity.HasIndex(e => e.TenantId);
            entity.HasIndex(e => e.SerialNumber).IsUnique();
            entity.HasIndex(e => e.Status);
        });
    }
}
```

### Migration Strategy

| Rule | Description |
|------|-------------|
| **Additive only** | New tables, columns, indexes are safe |
| **No destructive** | Never drop columns in place; use dual-write |
| **Backward compatible** | Old code must work with new schema |
| **Reversible** | Every migration has a down migration |
| **Tested** | Migrations tested against production-like data |
| **Versioned** | EF Core migrations with timestamp prefix |

## 13.9 Data Access Patterns

| Pattern | Implementation | Use Case |
|---------|---------------|----------|
| **Repository** | EF Core repositories | Domain aggregate persistence |
| **Unit of Work** | DbContext lifecycle | Transactional operations |
| **CQRS** | Separate read/write models | Complex queries, reporting |
| **Event Sourcing** | Event store table | Audit trail, time travel |
| **Cache-Aside** | Redis + DB | Frequently read data |
| **Write-Through** | Redis + DB | Real-time dashboard data |
| **Materialized View** | TimescaleDB aggregates | Telemetry rollups |
