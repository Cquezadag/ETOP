# RFC-004: Tenant Isolation Level Migration Strategy

| Field | Value |
|-------|-------|
| RFC ID | RFC-004 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-31, R-06 |

---

## Problema

El handbook define tres niveles de aislamiento multi-tenant (Shared, Schema-Bound, Dedicated) pero no documenta cómo migrar un tenant entre niveles. Sin una estrategia de migración, los tenants están permanentemente lock-in en su nivel inicial.

## Contexto

### Niveles Definidos

| Nivel | Descripción | Aislamiento |
|-------|-------------|-------------|
| Level 1: Shared | Todos los tenants comparten DB, Redis, app instances | Row-level (RLS) |
| Level 2: Schema-Bound | Schemas separados en DB compartida | Schema-level |
| Level 3: Dedicated | Instancias dedicadas de DB, Redis, app | Instance-level |

### Problema Específico

Un tenant que inicia en Level 1 (Shared) puede crecer y necesitar Level 2 (Schema-Bound) o Level 3 (Dedicated) por:
- Requisitos de compliance (datos no pueden compartir DB)
- Rendimiento (necesita recursos dedicados)
- Isolamiento de seguridad (datos sensibles)
- Branding completo (instancia dedicada)

Sin migración, el tenant debe ser re-registrado manualmente en el nuevo nivel, perdiendo datos orequiriendo downtime.

## Motivación

1. **Escalabilidad del negocio** — Los clientes enterprise necesitan niveles superiores de aislamiento
2. **Compliance** — GDPR, SOC2 pueden requerir aislamiento físico
3. **Retención de clientes** — Sin migración, los clientes pueden irse a competidores
4. **Revenue** — Niveles superiores justifican pricing premium

## Alternativas Evaluadas

### Opción A: No migrar (actual)
- **Descripción:** Los tenants quedan en su nivel inicial indefinidamente
- **Pros:** Sin implementación requerida
- **Contras:** Lock-in; loss de clientes enterprise

### Opción B: Migración manual con downtime ✅ Recomendada para Phase 2
- **Descripción:** Migración asistida por operadores con downtime planificado
- **Pros:** Simple de implementar; control total
- **Contras:** Requiere downtime (1-4 horas); intervención manual

### Opción C: Migración automática con dual-write
- **Descripción:** Dual-write durante migración; corte al completar
- **Pros:** Downtime mínimo (< 1 minuto)
- **Contras:** Complejo de implementar; riesgo de inconsistencia temporal

### Opción D: Migración con logical replication
- **Descripción:** Usar PostgreSQL logical replication para sincronizar datos
- **Pros:** Downtime mínimo; data consistency garantizada
- **Contras:** Requiere PostgreSQL 10+; complejidad de setup

## Pro y Contras

### Opción B — Pros
- Simple de implementar
- Control total sobre el proceso
- Sin riesgo de inconsistencia de datos
- Reutiliza herramientas existentes (pg_dump, pg_restore)

### Opción B — Contras
- Downtime de 1-4 horas dependiendo del tamaño
- Requiere ventanas de mantenimiento
- No apto para tenants con 24/7 uptime requirements

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Pérdida de datos durante migración | Baja | Crítico | Backup completo antes de migración; verificación post-migration |
| Downtime excesivo | Media | Alto | Estimar tiempo con datos reales; optimizar queries |
| Configuración incorrecta post-migration | Media | Alto | Checklist de verificación; testing post-migration |
| Tenant queda en estado inconsistente | Baja | Alto | Transacción atómica; rollback plan |

## Impacto

| Área | Impacto |
|------|---------|
| Negocio | Permite upgrade de tenants a niveles superiores |
| Compliance | Cumple requisitos de aislamiento enterprise |
| Operaciones | Agrega procedimiento de migración |
| Costo | Bajo (herramientas existentes) |

## Costos

| Concepto | Costo Estimado |
|----------|---------------|
| Implementación de migración | 120-160 horas |
| Testing con datos reales | 40-60 horas |
| Documentation | 16 horas |
| Training operadores | 8 horas |
| **Total** | **184-240 horas** |

## Compatibilidad

### Level 1 → Level 2 (Shared → Schema-Bound)

**Requisitos:**
- Crear schema dedicado en PostgreSQL
- Migrar tablas del tenant al schema nuevo
- Actualizar connection string del tenant
- Migrar datos de Redis (si aplica)
- Invalidar caches

**Tools:** `pg_dump`, `pg_restore`, `ALTER TABLE SET SCHEMA`

### Level 2 → Level 3 (Schema-Bound → Dedicated)

**Requisitos:**
- Crear instancia PostgreSQL separada
- Migrar schema completo a nueva instancia
- Actualizar DNS/connection strings
- Migrar Redis data
- Migrar MinIO data
- Actualizar Kubernetes configs

**Tools:** `pg_dump`, `pg_restore`, `rsync`, DNS update

## Plan de Migración

### Level 1 → Level 2

1. **Pre-migration:** Backup completo del tenant
2. **Freeze writes:** Poner tenant en modo lectura (opcional, para datos críticos)
3. **Create schema:** `CREATE SCHEMA tenant_{id};`
4. **Migrate tables:** `ALTER TABLE devices SET SCHEMA tenant_{id};` (por cada tabla)
5. **Migrate data:** Si los datos están en tablas compartidas con RLS, copiar a schema nuevo
6. **Update connection:** Actualizar tenant context para usar schema dedicado
7. **Verify:** Queries de verificación contra ambos esquemas
8. **Unfreeze:** Restaurar escritura
9. **Cleanup:** Eliminar datos del schema compartido (después de verification period)

**Estimated time:** 1-2 horas para tenant con < 1M registros

### Level 2 → Level 3

1. **Pre-migration:** Backup completo
2. **Provision:** Crear nueva instancia PostgreSQL dedicada
3. **Schema export:** `pg_dump --schema-only` del schema del tenant
4. **Schema import:** `pg_restore` en nueva instancia
5. **Data export:** `pg_dump --data-only` del schema
6. **Data import:** `pg_restore` en nueva instancia
7. **Redis migration:** Export/import de keys del tenant
8. **Config update:** Actualizar connection strings en Kubernetes
9. **DNS update:** Apuntar tenant a nueva instancia
10. **Verify:** Testing completo post-migration
11. **Cleanup:** Eliminar schema de instancia compartida

**Estimated time:** 2-4 horas para tenant con < 10M registros

## Recomendación

**Implementar Opción B (migración manual) en Phase 2.**

La migración automática (Opción C/D) es demasiado compleja para Phase 1-2. La migración manual con downtime planificado es suficiente para los primeros clientes enterprise.

La implementación debe incluir:
1. Script de migración automatizado (reduce intervención manual)
2. Checklist de verificación post-migration
3. Rollback procedure
4. Comunicación al tenant (72h advance notice)

## Estado

**Proposed** — Pendiente de aprobación. Debe implementarse antes de tener clientes enterprise.

## ADR Relacionado

- **ADR pendiente:** ADR-011 — Multi-Tenant Isolation Level Migration Strategy
