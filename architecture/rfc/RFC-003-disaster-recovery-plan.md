# RFC-003: Disaster Recovery Plan Definition

| Field | Value |
|-------|-------|
| RFC ID | RFC-003 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-03, R-03 |

---

## Problema

El Architecture Handbook no define Recovery Time Objective (RTO), Recovery Point Objective (RPO), ni procedimientos de disaster recovery. Para una plataforma que apunta a 99.99% de disponibilidad (43 minutos de downtime al año), la ausencia de un DR plan es un riesgo crítico.

## Contexto

El handbook define:
- 99.9% availability target (Phase 1), 99.99% (Phase 3+)
- Backup strategy: daily full, WAL archiving, weekly logical
- Point-in-time recovery available on demand
- Multi-region deployment planned para Phase 5

Pero no define:
- RTO (cuánto tiempo máximo de inactividad aceptable)
- RPO (cuánta pérdida de datos es aceptable)
- Procedimientos de failover
- Runbooks de recuperación
- Testing de DR
- Comunicación de incidentes

## Motivación

Sin un DR plan:

1. **Pérdida de datos** — Sin RPO, no se sabe cuántos datos se pueden perder
2. **Downtime prolongado** — Sin RTO, no hay target de recuperación
3. **Response caótico** — Sin runbooks, el equipo improvisa durante incidentes
4. **Incumplimiento contractual** — Los SLAs con clientes requieren RTO/RPO definidos
5. **Pérdida de confianza** — Los clientes no confiarán en una plataforma sin DR plan

## Alternativas Evaluadas

### Opción A: DR manual (actual — sin plan)
- **Descripción:** No hay plan; se improvisa durante incidentes
- **Pros:** Sin costo de implementación
- **Contras:** Riesgo extremo; response lento e inconsistente

### Opción B: DR básico con backups ✅ Recomendada para Phase 1
- **Descripción:** Definir RTO/RPO, documentar procedimientos, testear quarterly
- **Pros:** Costo bajo; reduce riesgo significativamente
- **Contras:** Recovery manual; no cubre failover automático

### Opción C: DR avanzado con failover automático
- **Descripción:** Active-passive con DNS failover, replication automática
- **Pros:** Recovery casi automático; RTO < 15 minutos
- **Contras:** Costo alto (2x infraestructura); complejidad operativa

### Opción D: DR multi-region activo-activo
- **Descripción:** Múltiples regiones activas con routing inteligente
- **Pros:** Máxima disponibilidad; RTO ~0
- **Contras:** Complejidad extrema; costo 3-4x; data consistency challenges

## Pro y Contras

### Opción B — Pros
- Costo bajo (documentación + processos)
- Reduce tiempo de recovery de horas a minutos
- Cumple requisitos de compliance básico
- Establece fundamento para DR avanzado
- Testing quarterly valide el plan

### Opción B — Contras
- Recovery manual requiere intervención humana
- No cubre falla de región completa (Phase 1)
- Requiere training del equipo

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| DR plan no se testea | Media | Alto | Agendar quarterly DR tests |
| Equipo no conoce runbooks | Media | Alto | Training mensual; tabletop exercises |
| Backups corruptos | Baja | Crítico | Test restore monthly; verify checksums |
| Failover manual lento | Media | Medio | Automatizar lo posible; DNS pre-configurado |

## Impacto

| Área | Impacto |
|------|---------|
| Disponibilidad | De 99.9% a 99.95% (con DR testing) |
| Recovery time | De horas a < 1 hora |
| Data loss | De desconocido a < 1 hora (RPO) |
| Compliance | Cumple requisitos básicos de SOC2/ISO27001 |
| Costo | Bajo (documentación + procesos) |

## Costos

| Concepto | Costo Estimado |
|----------|---------------|
| Definición de RTO/RPO | 8 horas |
| Runbooks de recuperación | 24 horas |
| Procedimientos de failover | 16 horas |
| Testing quarterly | 8 horas/cuarter |
| Training del equipo | 16 horas |
| **Total inicial** | **64 horas** |
| **Mantenimiento anual** | **32 horas** |

## Compatibilidad

- **Backward compatible:** Sí — no cambia la arquitectura
- **Infraestructura:** Requiere DNS configurable para failover
- **Database:** Los backups existentes son la base del DR
- **Monitoring:** Requiere health checks que alimenten el DR

## Plan de Migración

### Semana 1: Definición
- Definir RTO: < 4 horas (Phase 1), < 1 hora (Phase 3+)
- Definir RPO: < 1 hora (Phase 1), < 15 minutos (Phase 3+)
- Identificar componentes críticos y dependencies

### Semana 2: Runbooks
- Runbook: Database recovery from backup
- Runbook: Application server recovery
- Runbook: Redis recovery
- Runbook: RabbitMQ recovery
- Runbook: DNS failover

### Semana 3: Procedimientos
- Procedimiento de declarar incidente
- Procedimiento de escalamiento
- Procedimiento de comunicación a clientes
- Procedimiento de post-mortem

### Semana 4: Testing
- Tabletop exercise (simulación)
- Backup restore test
- DNS failover test
- Full DR drill

### Ongoing: Quarterly
- DR drill completo
- Actualización de runbooks
- Review de RTO/RPO achievement

## Recomendación

**Implementar Opción B inmediatamente antes de Phase 1.**

Los DR runbooks deben estar documentados y testeados antes de que la plataforma tenga usuarios en producción. El costo es bajo (64 horas) y el impacto en reducción de riesgo es enorme.

## Estado

**Proposed** — Pendiente de aprobación. Debe completarse antes del inicio de Phase 1.

## ADR Relacionado

- **ADR-001:** Initial Architecture Decisions — No se definió DR strategy. Este RFC agrega un aspecto operacional crítico que no fue cubierto.
