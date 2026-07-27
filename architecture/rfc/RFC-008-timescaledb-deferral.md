# RFC-008: TimescaleDB Deferral to Phase 2

| Field | Value |
|-------|-------|
| RFC ID | RFC-008 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-002 (Technology Stack Selection) |
| Related Finding | H-21 |

---

## Problema

TimescaleDB se incluye desde Phase 1 pero el volumen de telemetría inicial (< 1000 dispositivos, cada 5 segundos) no justifica la complejidad adicional de hypertables, continuous aggregates, y compression policies. PostgreSQL puro es suficiente.

## Contexto

### Volumen Estimado Phase 1

| Métrica | Valor |
|---------|-------|
| Dispositivos | < 1,000 |
| Intervalo de telemetría | 5 segundos |
| Métricas por dispositivo | ~10 |
| Points por día | 1,000 × 172,800 = ~173M |
| Storage por día | ~173M × 100 bytes = ~17 GB |
| Storage por mes | ~510 GB |

**Nota:** 173M points/día es significativo. TimescaleDB SÍ sería útil incluso en Phase 1 para este volumen.

### Re-evaluación

Tras analizar el volumen real, TimescaleDB es justificable desde Phase 1 para:
- Particionado automático por tiempo
- Compresión automática (10:1 ratio)
- Continuous aggregates para rollups
- Retention policies automáticas

## Motivación (Original)

1. **Complejidad** — TimescaleDB agrega configuración adicional
2. **Alternativa** — PostgreSQL con particionado manual podría funcionar
3. **Costo** — TimescaleDB es una extensión, no agrega costo directo

## Motivación (Re-evaluada)

1. **Volumen** — 173M points/día requiere particionado automático
2. **Compresión** — 10:1 ratio reduce storage significativamente
3. **Continuous aggregates** — Rollups automáticos sin jobs manuales
4. **Retención** — Policies automáticas sin código custom
5. **Costo** — TimescaleDB Community es gratuito; es una extensión de PostgreSQL

## Alternativas Evaluadas

### Opción A: TimescaleDB desde Phase 1 (actual)
- **Descripción:** Usar TimescaleDB para telemetría desde el inicio
- **Pros:** Compresión, particionado, aggregates automáticos
- **Contras:** Extensión adicional; learning curve

### Opción B: PostgreSQL puro con particionado manual
- **Descripción:** Usar PostgreSQL con tablas particionadas manualmente
- **Pros:** Sin extensiones adicionales
- **Contras:** Particionado manual es error-prone; sin compresión automática

### Opción C: Deferred time-series DB
- **Descripción:** Almacenar telemetry como JSONB en PostgreSQL; migrar después
- **Pros:** Simple al inicio
- **Contras:** Performance degradada; migración compleja después

## Decisión Revisada

**Mantener TimescaleDB desde Phase 1.** La extensión es gratuita, se instala fácilmente en PostgreSQL, y el volumen de telemetría lo justifica. La alternativa (particionado manual) es más compleja y propensa a errores.

### Cambios Requeridos

1. Agregar TimescaleDB a la fase de setup de infraestructura
2. Documentar installación en development setup guide
3. Mantener las hypertables y continuous aggregates definidas en el handbook

## Pro y Contras

### TimescaleDB desde Phase 1 — Pros
- Particionado automático por tiempo
- Compresión automática (10:1)
- Continuous aggregates para rollups
- Retención automática
- Compatible con PostgreSQL (es una extensión)

### TimescaleDB desde Phase 1 — Contras
- Extensión adicional (pero es gratuita)
- Learning curve para el equipo
- Algunas funciones SQL son diferentes (time_bucket vs date_trunc)

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Equipo no conoce TimescaleDB | Media | Bajo | Training de 1 día; documentación abundante |
| TimescaleDB no disponible en hosting | Baja | Bajo | La mayoría de PostgreSQL hosts lo soportan |
| Continuous aggregates fallan | Baja | Bajo | Monitoring; fallback a queries manuales |

## Impacto

| Área | Impacto |
|------|---------|
| Complejidad | +10% (extension management) |
| Performance | +200% para time-series queries |
| Storage | -90% con compresión |
| Mantenimiento | -50% (retention automática) |

## Costos

| Concepto | Costo |
|----------|-------|
| TimescaleDB setup | 4 horas |
| Hypertable creation | 4 horas |
| Continuous aggregates | 8 horas |
| Retention policies | 4 horas |
| **Total** | **20 horas** |

## Compatibilidad

- **Backward compatible:** Sí — es una extensión de PostgreSQL
- **EF Core:** Compatible — usa el mismo provider Npgsql
- **Queries:** TimescaleDB soporta SQL estándar + extensiones

## Plan de Migración

No hay migración — TimescaleDB se usa desde el inicio.

### Setup (4 horas)
```sql
CREATE EXTENSION IF NOT EXISTS timescaledb;

-- Create hypertable
SELECT create_hypertable('telemetry.raw_points', 'time',
    chunk_time_interval => INTERVAL '1 day');

-- Compression policy
ALTER TABLE telemetry.raw_points SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'device_id',
    timescaledb.compress_orderby = 'time DESC'
);
SELECT add_compression_policy('telemetry.raw_points', INTERVAL '7 days');

-- Retention policy
SELECT add_retention_policy('telemetry.raw_points', INTERVAL '2 years');
```

## Recomendación

**Mantener TimescaleDB desde Phase 1.** La extensión es gratuita, el volumen la justifica, y la alternativa (particionado manual) es más compleja.

El handbook se mantiene sin cambios para esta decisión.

## Estado

**Proposed** — Decisión original se mantiene. No se requiere cambio.

## ADR Relacionado

- **ADR-002:** Technology Stack Selection — TimescaleDB se mantiene. Sin cambios.
