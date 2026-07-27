# RFC-012: Event Store Partitioning Strategy

| Field | Value |
|-------|-------|
| RFC ID | RFC-012 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-15 |

---

## Problema

La tabla `event_store` no tiene estrategia de particionado. A 10,000 eventos/segundo, la tabla crecerá ~864 millones de registros por día, causando degradación severa de rendimiento en semanas.

## Contexto

### Volumen Estimado

| Métrica | Valor |
|---------|-------|
| Eventos/segundo | 10,000 (target Phase 3) |
| Eventos/día | ~864M |
| Tamaño por evento | ~500 bytes |
| Crecimiento diario | ~432 GB |
| Crecimiento mensual | ~13 TB |

### Schema Actual

```sql
CREATE TABLE event_store (
    event_id        UUID PRIMARY KEY,
    event_type      VARCHAR(255) NOT NULL,
    schema_version  INT NOT NULL DEFAULT 1,
    tenant_id       UUID NOT NULL,
    aggregate_type  VARCHAR(255) NOT NULL,
    aggregate_id    VARCHAR(255) NOT NULL,
    user_id         UUID,
    correlation_id  UUID NOT NULL,
    causation_id    UUID,
    payload         JSONB NOT NULL,
    metadata        JSONB,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    processed_at    TIMESTAMPTZ
);
```

### Índices Actuales

```sql
CREATE INDEX idx_events_tenant ON event_store(tenant_id);
CREATE INDEX idx_events_aggregate ON event_store(aggregate_type, aggregate_id);
CREATE INDEX idx_events_type ON event_store(event_type);
CREATE INDEX idx_events_correlation ON event_store(correlation_id);
CREATE INDEX idx_events_created ON event_store(created_at);
```

**Problema:** Con 864M registros/día, estos índices serán inmensos y las queries serán lentas.

## Motivación

1. **Performance** — Queries sobre billones de registros son lentas
2. **Almacenamiento** — 13TB/mes es insostenible sin compresión
3. **Mantenimiento** — VACUUM, REINDEX, y backups son problemáticos con tablas enormes
4. **Retención** — No se pueden mantener eventos de 10 años en una tabla

## Alternativas Evaluadas

### Opción A: Sin particionado (actual)
- **Descripción:** Tabla única sin particionado
- **Pros:** Sin complejidad adicional
- **Contras:** Performance degradada; almacenamiento insostenible

### Opción B: Particionado por tiempo (mensual) ✅ Recomendada
- **Descripción:** Tablas particionadas por mes using pg_partman o TimescaleDB
- **Pros:** Queries rápidas; retención fácil; compresión por partición
- **Contras:** Complejidad de setup; management de particiones

### Opción C: Event sourcing con Kafka
- **Descripción:** Usar Apache Kafka como event store
- **Pros:** Built-in retention; high throughput
- **Contras:** Complejidad adicional; otro componente

### Opción D: Event store separado (EventStoreDB)
- **Descricción:** Usar EventStoreDB dedicado
- **Pros:** Optimizado para event sourcing
- **Contras:** Otro componente; learning curve

## Opción B — Implementación

### Particionado con pg_partman

```sql
-- Install pg_partman
CREATE EXTENSION pg_partman;

-- Create partitioned table
CREATE TABLE event_store (
    event_id        UUID NOT NULL DEFAULT gen_random_uuid(),
    event_type      VARCHAR(255) NOT NULL,
    schema_version  INT NOT NULL DEFAULT 1,
    tenant_id       UUID NOT NULL,
    aggregate_type  VARCHAR(255) NOT NULL,
    aggregate_id    VARCHAR(255) NOT NULL,
    user_id         UUID,
    correlation_id  UUID NOT NULL,
    causation_id    UUID,
    payload         JSONB NOT NULL,
    metadata        JSONB,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    processed_at    TIMESTAMPTZ,
    PRIMARY KEY (event_id, created_at)  -- Incluir partition key
) PARTITION BY RANGE (created_at);

-- Create monthly partitions
SELECT partman.create_parent(
    p_parent_table := 'public.event_store',
    p_control := 'created_at',
    p_type := 'range',
    p_interval := '1 month',
    p_premake := 3  -- Create 3 months ahead
);

-- Configure auto-partitioning
UPDATE partman.part_config
SET retention = '24 months',
    retention_keep_table = false
WHERE parent_table = 'public.event_store';
```

### Compresión por Partición

```sql
-- Compress old partitions (using TimescaleDB or native PG compression)
ALTER TABLE event_store_2026_01 SET (
    timescaledb.compress,
    timescaledb.compress_orderby = 'created_at DESC'
);
```

### Retención Automática

```sql
-- Drop partitions older than 24 months
SELECT partman.run_maintenance();
```

### Queries Optimizadas

```sql
-- Query por tenant y rango de tiempo (solo particiones relevantes)
SELECT * FROM event_store
WHERE tenant_id = 'tenant-123'
  AND created_at >= '2026-07-01'
  AND created_at < '2026-08-01';

-- Query por aggregate (particiones relevantes por tiempo)
SELECT * FROM event_store
WHERE aggregate_type = 'Device'
  AND aggregate_id = 'device-456'
  AND created_at >= '2026-07-01'
  AND created_at < '2026-08-01';
```

## Pro y Contras

### Particionado por Tiempo — Pros
- Queries rápidas (solo escanean particiones relevantes)
- Retención automática (drop particiones antiguas)
- Compresión por partición (10:1 ratio)
- Backups incrementales por partición
- VACUUM por partición (más eficiente)

### Particionado por Tiempo — Contras
- Complejidad de setup inicial
- Queries跨-partition son más lentas
- Requiere pg_partman o TimescaleDB
- Particionamiento por tenant requeriría particionamiento compuesto

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Queries跨-partition lentas | Media | Bajo | Indexación adecuada; queries con rango de tiempo |
| Particiones se acumulan | Baja | Bajo | Retención automática |
| pg_partman falla | Baja | Bajo | Monitoring; fallback manual |

## Impacto

| Área | Impacto |
|------|---------|
| Performance queries | +500-1000% (particionado vs sin particionado) |
| Almacenamiento | -90% con compresión |
| Retención | Automática vs manual |
| Mantenimiento | -50% (VACUUM por partición) |

## Costos

| Concepto | Costo Estimado |
|----------|---------------|
| Setup particionado | 16-24 horas |
| Configuración pg_partman | 8 horas |
| Compresión | 8 horas |
| Retención | 4 horas |
| Testing | 8 horas |
| **Total** | **44-52 horas** |

## Compatibilidad

- **Backward compatible:** Sí — el schema no cambia (solo se agrega particionamiento)
- **Queries:** Las queries existentes funcionan sin cambios (pg_partman maneja routing)
- **EF Core:** Sin cambios — las queries van a la tabla base

## Plan de Migración

### Preparación (Phase 1)
1. Instalar pg_partman
2. Crear tabla particionada
3. Configurar auto-partitioning
4. Configurar retención

### Migración de Datos (si hay datos existentes)
1. Crear tabla particionada
2. Migrar datos de tabla existente
3. Renombrar tablas
4. Verificar queries
5. Cleanup

**Estimated time:** 8-12 horas

## Recomendación

**Implementar Opción B: Particionado por tiempo con pg_partman desde Phase 1.**

El setup es simple (44-52 horas) y previene problemas de performance futuros. Es mucho más fácil particionar desde el inicio que migrar después.

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR pendiente:** ADR-017 — Event Store Partitioning Strategy
