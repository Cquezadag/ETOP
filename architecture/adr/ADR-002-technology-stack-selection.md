# ADR-002: Technology Stack Selection

| Field | Value |
|-------|-------|
| Status | Updated |
| Date | 2026-07-13 |
| Updated | 2026-07-13 |
| Deciders | Chief Architect, Architecture Review Board |
| Related RFCs | RFC-007, RFC-008, RFC-010 |

## Context

ETOP requires a technology stack that supports high-throughput telemetry, real-time connections, complex domain logic, multi-tenant isolation, plugin sandbox, AI integration, and geospatial queries.

## Decision

### Confirmed Stack

| Layer | Technology | Phase | Decision |
|-------|-----------|-------|----------|
| Backend Runtime | .NET 8 (C#) | 1+ | Confirmed |
| Web Framework | ASP.NET Core 8 | 1+ | Confirmed |
| ORM | Entity Framework Core 8 | 1+ | Confirmed |
| Mediator | MediatR | 1+ | Confirmed |
| Validation | FluentValidation | 1+ | Confirmed |
| Mapping | Mapster | 1+ | Confirmed |
| Frontend | React 18 + TypeScript 5 | 1+ | Confirmed |
| Styling | Tailwind CSS 3 | 1+ | Confirmed |
| Components | Shadcn/ui | 1+ | Confirmed |
| Primary DB | PostgreSQL 16 | 1+ | Confirmed |
| Time Series | TimescaleDB | 1+ | Confirmed (see ADR-017) |
| Cache | Redis 7 | 1+ | Confirmed |
| Object Storage | MinIO | 1+ | Confirmed |
| MQTT Broker | Mosquitto | 1+ | Confirmed |
| Message Broker | RabbitMQ 3.13 | 1+ | Confirmed |
| Observability | OpenTelemetry + Grafana | 1+ | Confirmed |

### Changes from Original

| Technology | Original Decision | Updated Decision | RFC |
|-----------|-------------------|-----------------|-----|
| Elasticsearch | Phase 1 | **Phase 2** | RFC-007 |
| ClickHouse | Phase 4 | Phase 4 (no change) | — |
| Kubernetes | Phase 1 | **Phase 2** | RFC-009 |

### Elasticsearch Deferral (RFC-007)

**Decision:** Defer Elasticsearch to Phase 2. Use PostgreSQL FTS (`tsvector` + `pg_trgm`) for Phase 1 search needs.

**Rationale:**
- Elasticsearch cluster requires 3 nodes, 6 vCPU, 12GB RAM = $550-1100/month
- Phase 1 search needs are simple (device name, serial number, alarm message)
- PostgreSQL FTS handles these adequately
- `ISearchService` abstraction allows transparent migration

**Phase 1 Implementation:**
```sql
CREATE EXTENSION IF NOT EXISTS pg_trgm;
-- tsvector columns for search
-- GIN indexes for performance
```

### TimescaleDB Retention (RFC-008 — Rejected Deferral)

**Decision:** Keep TimescaleDB from Phase 1.

**Rationale:**
- 173M telemetry points/day requires automatic partitioning
- TimescaleDB is free (Community edition)
- Manual partitioning is more complex
- Compression (10:1) saves ~460GB/month

## Alternatives Considered

### Backend: Java/Spring Boot
- **Pros:** Mature ecosystem, large talent pool
- **Cons:** Higher memory footprint, slower startup, more verbose
- **Decision:** Rejected — .NET 8 is superior for this use case

### Backend: Go
- **Pros:** Excellent performance, simple concurrency
- **Cons:** Smaller ecosystem for enterprise patterns
- **Decision:** Rejected — DDD patterns less mature in Go

### Backend: Node.js/TypeScript
- **Pros:** Full-stack TypeScript
- **Cons:** Single-threaded limitations, less mature enterprise patterns
- **Decision:** Rejected — not suitable for high-throughput telemetry

### Database: MongoDB
- **Pros:** Flexible schema, horizontal scaling
- **Cons:** No ACID transactions, weaker consistency
- **Decision:** Rejected — ACID required for financial/identity data

### Message Broker: Apache Kafka
- **Pros:** Higher throughput, event sourcing
- **Cons:** Higher operational complexity, overkill for current scale
- **Decision:** Rejected — RabbitMQ sufficient; revisit for Phase 4+

## Consequences

### Positive
- .NET 8 provides excellent performance and modern C# features
- PostgreSQL + TimescaleDB covers relational and time-series
- Redis provides sub-millisecond caching
- React ecosystem is the largest frontend ecosystem
- Elasticsearch deferred saves $550-1100/month in Phase 1

### Negative
- .NET talent pool smaller than Java/Node.js
- Elasticsearch deferred means less sophisticated search in Phase 1
- TimescaleDB is a PostgreSQL extension (single point of dependency)

### Neutral
- Technology choices reviewed quarterly against tech radar
- New technology adoption requires new ADR
- Architecture tests enforce framework choices

## Compliance

- Technology choices documented in this ADR and ADR-017
- Stack choices reviewed quarterly
- New technology adoption requires new ADR
- Elasticsearch migration plan required before Phase 2
