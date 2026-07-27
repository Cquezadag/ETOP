# RFC-001: Phase 1 Scope Reduction to MVP

| Field | Value |
|-------|-------|
| RFC ID | RFC-001 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-47, R-01 |

---

## Problema

El scope definido para Phase 1 (Months 1-6) incluye 16+ deliverables para un equipo de 3-5 ingenieros, lo que resulta en ~3 deliverables por sprint con una carga de trabajo inviable que comprometerá la calidad, el timeline, y la salud del equipo.

## Contexto

La Phase 1 del handbook define los siguientes deliverables:

- Core Platform (API server, database, authentication)
- IAM Module (user management, RBAC, authentication)
- Organizations Module (multi-tenant foundation)
- Devices Module (device registry, types, groups)
- Telemetry Module (ingestion, storage, basic queries)
- Alarms Module (basic alarm rules and lifecycle)
- Commands Module (remote command execution)
- IsatPhone Adapter (first device adapter)
- Web Dashboard (basic UI for device management)
- REST API (complete API for all modules)
- CI/CD Pipeline (automated build, test, deploy)
- Observability (basic metrics and logging)

El equipo estimado es de 3-5 ingenieros. Cada sprint dura 2 semanas. Phase 1 tiene ~12 sprints (6 meses). Esto significa que el equipo debe entregar infraestructura completa + 12 módulos + adapter + UI + CI/CD en 12 sprints.

## Motivación

Un scope excesivo en Phase 1 causa:

1. **Calidad comprometida** — El equipo apresurará implementaciones para cumplir deadlines
2. **Deuda técnica acumulada** — Atajos tomados bajo presión se convierten en deuda
3. **Burnout del equipo** — Sobrecarga sostenida leads a rotación
4. **scope creep** — Features incompletas que generan más trabajo
5. **Riesgo de cancelación** — Si Phase 1 no entrega valor, el proyecto puede perder apoyo

## Alternativas Evaluadas

### Opción A: Scope actual (16+ deliverables)
- **Descripción:** Implementar todo lo definido en el handbook para Phase 1
- **Pros:** Plataforma completa desde el inicio
- **Contras:** Inviable para el equipo; calidad comprometida; alto riesgo

### Opción B: MVP reducido (6 deliverables) ✅ Recomendada
- **Descripción:** Implementar solo los módulos fundamentales que demuestren valor
- **Pros:** Entrega rápida de valor; menor riesgo; calidad mantenible
- **Contras:** Funcionalidad limitada; puede no satisfacer todos los use cases iniciales

### Opción C: MVP ultra-minimal (3 deliverables)
- **Descripción:** Solo IAM + Device Registry + REST API
- **Pros:** Máxima simplicidad; entrega en 3-4 meses
- **Contras:** Sin telemetría; sin alarmas; sin UI; no demuestra valor del producto

## Pro y Contras

### Pros de la Reducción
- El equipo puede enfocarse en calidad sobre cantidad
- Cada deliverable puede tener testing completo
- La arquitectura se valida temprano con componentes fundamentales
- El equipo construye confianza y momentum
- Menor riesgo de burnout y rotación

### Contras de la Reducción
- Los early adopters no tendrán todas las features esperadas
- Puede requerir explicación a stakeholders sobre el timeline
- Algunas integraciones (ej: alarms + commands) no se demostrarán hasta Phase 2

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Stakeholders insatisfechos con scope reducido | Media | Medio | Comunicar valor del MVP; demostrar progreso temprano |
| Módulos diferidos acumulan complejidad | Baja | Bajo | Diseñar interfaces limpias desde Phase 1 |
| Competencia saca features primero | Baja | Medio | Enfocar en calidad y diferenciación, no velocidad |

## Impacto

| Área | Impacto |
|------|---------|
| Timeline | Phase 1: 4-5 meses (vs 6 actuales) |
| Calidad | Significativamente mejorada |
| Equipo | Sostenible; menor riesgo de burnout |
| Features | ~40% del scope actual |
| Valor demostrable | Alto (core + telemetry + dashboard básico) |

## Costos

| Concepto | Ahorro Estimado |
|----------|----------------|
| Horas de desarrollo | ~40% menos (1200-1800 horas ahorradas) |
| Infraestructura Phase 1 | ~30% menos (menos módulos = menos recursos) |
| Rework por calidad | ~60% menos (menos atajos) |

## Compatibilidad

- **Backward compatible:** Sí — los módulos eliminados se agregarán en Phase 2
- **API contract:** Los endpoints de módulos eliminados simplemente no existirán
- **Eventos:** Los eventos de módulos eliminados no se publicarán
- **Database:** Los schemas de módulos eliminados no se crearán

## Plan de Migración

No hay migración — el scope se reduce antes del inicio del desarrollo. No hay código existente que migrar.

### Phase 1 MVP (Recomendado)

| Deliverable | Módulo | Prioridad |
|-------------|--------|-----------|
| Core Platform | Infrastructure | P0 |
| IAM Module | Identity | P0 |
| Organizations Module | Multi-tenant | P0 |
| Devices Module | Registry | P0 |
| Telemetry Module (basic) | Ingestion | P0 |
| REST API (basic) | API | P0 |
| Web Dashboard (basic) | UI | P0 |
| CI/CD Pipeline | DevOps | P0 |
| Observability (basic) | Monitoring | P0 |

### Eliminados de Phase 1 (movidos a Phase 2)

| Deliverable | Razón de Eliminación |
|-------------|---------------------|
| Alarms Module | Depende de Telemetry madura |
| Commands Module | Depende de Adapter Framework maduro |
| IsatPhone Adapter | Requiere device testing setup |
| Dashboard avanzado | Requiere datos de múltiples módulos |

## Recomendación

**Implementar Opción B: MVP reducido con 6-9 deliverables fundamentales.**

Los módulos eliminados de Phase 1 se implementarán en Phase 2 cuando:
1. La infraestructura base esté validada
2. El equipo tenga momentum
3. Los requisitos de alarms/commands estén mejor definidos

## Estado

**Proposed** — Pendiente de aprobación por el ARB y validación con stakeholders.

## ADR Relacionado

- **ADR-001:** Initial Architecture Decisions — El scope actual fue definido en el handbook; este RFC modifica las fases de implementación sin cambiar la arquitectura subyacente.
