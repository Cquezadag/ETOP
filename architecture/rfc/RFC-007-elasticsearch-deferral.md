# RFC-007: Elasticsearch Deferral to Phase 2

| Field | Value |
|-------|-------|
| RFC ID | RFC-007 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-002 (Technology Stack Selection) |
| Related Finding | H-22, H-51 |

---

## Problema

Elasticsearch 8 se incluye desde Phase 1 pero su uso principal (búsqueda full-text, log analytics, audit search) no es crítico hasta Phase 2-3. Mantener un cluster de Elasticsearch desde el inicio incrementa la complejidad operativa y costos innecesariamente.

## Contexto

### Uso Actual de Elasticsearch

| Uso Case | Phase | Alternativa Temporal |
|----------|-------|---------------------|
| Full-text search (devices, alarms) | Phase 1-2 | PostgreSQL `tsvector` + `pg_trgm` |
| Log analytics | Phase 2-3 | Structured logs en PostgreSQL |
| Audit search | Phase 2-3 | PostgreSQL con índices GIN |
| Complex aggregations | Phase 3 | PostgreSQL `GROUP BY` + vistas materializadas |

### Costo Operativo

| Componente | Recursos | Costo Mensual (Cloud) |
|-----------|----------|---------------------|
| Elasticsearch cluster (3 nodos) | 6 vCPU, 12GB RAM | $500-1000 |
| Storage (50GB) | SSD | $50-100 |
| **Total** | — | **$550-1100/mes** |

### Complejidad Operativa

- Cluster management (3 nodos mínimo)
- Index lifecycle management
- Mapping management
- Backup y restore
- Monitoring y alerting
- Version upgrades

## Motivación

1. **Costos** — $550-1100/mes innecesarios en Phase 1
2. **Complejidad** — Cluster management requiere expertise
3. **Alternativa viable** — PostgreSQL FTS es suficiente para Phase 1
4. **Menos moving parts** — Menos componentes = menos fallas

## Alternativas Evaluadas

### Opción A: Elasticsearch desde Phase 1 (actual)
- **Descripción:** Mantener cluster desde el inicio
- **Pros:** Búsqueda full-text completa desde el día 1
- **Contras:** Costo alto; complejidad innecesaria

### Opción B: PostgreSQL FTS + defer Elasticsearch ✅ Recomendada
- **Descripción:** Usar PostgreSQL para búsqueda; agregar Elasticsearch en Phase 2
- **Pros:** Sin costo adicional; simplifica Phase 1
- **Contras:** Búsqueda full-text menos sofisticada

### Opción C: SQLite FTS (no recomendado)
- **Descripción:** Usar SQLite FTS para búsqueda
- **Pros:** Extremadamente simple
- **Contras:** No escala; no es production-ready para este caso

## PostgreSQL FTS — Capacidad

```sql
-- Búsqueda full-text en dispositivos
SELECT * FROM devices.devices
WHERE to_tsvector('english', name || ' ' || serial_number) @@ plainto_tsquery('english', 'ISAT');

-- Búsqueda fuzzy con pg_trgm
SELECT * FROM devices.devices
WHERE name % 'ISAT-001';  -- similarity match

-- Índice GIN para performance
CREATE INDEX idx_devices_search ON devices.devices 
USING GIN (to_tsvector('english', name || ' ' || serial_number));
```

**Limitaciones:**
- Sin analización de lenguaje natural
- Sin fuzzy matching avanzado
- Sin aggregations complejas
- Sin search across schemas easily

**Suficiente para Phase 1:** Sí — las búsquedas iniciales son por nombre, serial, status.

## Pro y Contras

### PostgreSQL FTS — Pros
- Sin costo adicional (PostgreSQL ya existe)
- Sin cluster management
- Integración nativa con EF Core
- Backup incluido en backup de PostgreSQL
- Conocimiento del equipo (ya usan PostgreSQL)

### PostgreSQL FTS — Contras
- Sin fuzzy matching avanzado
- Sin aggregations complejas
- Sin log analytics nativo
- Sin search across schemas easily
- Performance degradada con > 1M registros

### Mitigación

| Limitación | Mitigación |
|-----------|-----------|
| Sin fuzzy matching | Usar `pg_trgm` extension para similaridad |
| Sin aggregations | Usar vistas materializadas de PostgreSQL |
| Sin log analytics | PostgreSQL con índices para analytics básico |
| Performance con muchos datos | Agregar Elasticsearch cuando sea necesario (Phase 2) |

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| PostgreSQL FTS insuficiente para Phase 1 | Baja | Bajo | Evaluar en Phase 1; agregar ES si es necesario |
| Migración de PostgreSQL FTS a ES compleja | Media | Bajo | Diseñar abstracción de búsqueda desde el inicio |
| Performance degradada con muchos dispositivos | Baja | Bajo | Monitorear; ES se agrega en Phase 2 |

## Impacto

| Área | Impacto |
|------|---------|
| Costo Phase 1 | -$550-1100/mes |
| Complejidad operativa | -30% (sin cluster ES) |
| Búsqueda full-text | Menos sofisticada pero funcional |
| Timeline Phase 1 | -1 sprint (sin setup ES) |

## Costos

| Concepto | Costo |
|----------|-------|
| PostgreSQL FTS setup | 8 horas (una vez) |
| Índices GIN | 4 horas |
| Abstracción de búsqueda | 16 horas |
| **Total** | **28 horas** |

vs. Elasticsearch:
| Concepto | Costo |
|----------|-------|
| Cluster setup | 40 horas |
| Index management | 20 horas |
| Monitoring | 16 horas |
| **Total** | **76 horas** + $550-1100/mes

**Ahorro: 48 horas + $550-1100/mes**

## Compatibilidad

- **Backward compatible:** Sí — la interfaz de búsqueda es igual
- **API:** Sin cambios — los endpoints de search son los mismos
- **Migración:** Cuando se agregue Elasticsearch, se migra la data una vez

## Plan de Migración

### Phase 1: PostgreSQL FTS
1. Agregar extensión `pg_trgm` a PostgreSQL
2. Crear columnas `tsvector` para búsqueda
3. Crear índices GIN
4. Implementar `ISearchService` con implementación PostgreSQL

### Phase 2: Migración a Elasticsearch (si es necesario)
1. Provisionar cluster Elasticsearch
2. Crear índices con mappings
3. Migrar data de PostgreSQL a ES
4. Actualizar `ISearchService` con implementación ES
5. Dual-write durante período de transición
6. Cortar a ES

**Abstracción推荐:**

```csharp
public interface ISearchService
{
    Task<IReadOnlyList<T>> SearchAsync<T>(string query, SearchOptions options, CancellationToken ct);
    Task IndexAsync<T>(T document, CancellationToken ct);
    Task DeleteAsync<T>(string id, CancellationToken ct);
}
```

## Recomendación

**Implementar Opción B: PostgreSQL FTS para Phase 1, defer Elasticsearch a Phase 2.**

El ahorro es significativo ($550-1100/mes + 48 horas) y PostgreSQL FTS es suficiente para los requisitos iniciales. La abstracción `ISearchService` permite migrar a Elasticsearch sin cambios en los consumidores.

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR-002:** Technology Stack Selection — PostgreSQL se mantiene; Elasticsearch se defiere. Actualización del ADR requerida.
