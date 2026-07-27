# RFC-005: Event Catalog Consolidation

| Field | Value |
|-------|-------|
| RFC ID | RFC-005 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-02, H-12, H-48 |

---

## Problema

El catálogo de eventos define ~84 tipos de eventos antes de escribir código. Muchos son CRUD genéricos (`OrganizationUpdated`, `DeviceUpdated`) que no aportan valor semántico, lo que genera ruido en el event bus y overhead de mantenimiento innecesario.

## Contexto

### Eventos Actuales por Categoría

| Categoría | Count | Ejemplos |
|-----------|-------|----------|
| IAM | 9 | UserRegistered, UserActivated, MfaEnabled... |
| Organizations | 7 | OrganizationCreated, TenantProvisioned... |
| Devices | 8 | DeviceRegistered, DeviceStatusChanged... |
| Telemetry | 3 | TelemetryIngested, TelemetryAlertTriggered... |
| Alarms | 8 | AlarmRaised, AlarmAcknowledged... |
| Commands | 8 | CommandDispatched, CommandCompleted... |
| Incidents | 6 | IncidentCreated, IncidentResolved... |
| Automation | 6 | WorkflowCreated, WorkflowExecuted... |
| Plugins | 6 | PluginInstalled, PluginEnabled... |
| Notifications | 4 | NotificationSent, NotificationDelivered... |
| AI | 4 | AiAnalysisCompleted, AiAnomalyDetected... |
| Maps | 3 | GeofenceCreated, GeofenceBreached... |
| Reports | 3 | ReportGenerated, ReportScheduled... |
| Configuration | 3 | FeatureFlagChanged, SystemSettingChanged... |
| Observability | 2 | ServiceHealthChanged, SloBreachDetected... |
| Integrations | 4 | IntegrationConnected, WebhookDelivered... |
| **Total** | **~84** | |

### Problemas Identificados

1. **Eventos CRUD genéricos** — `OrganizationUpdated`, `DeviceUpdated`, `AlarmRuleCreated`, `AlarmRuleUpdated` son operaciones CRUD que no tienen consumidores reales
2. **Eventos sin consumidores** — Algunos eventos son publicados pero ningún módulo los consume
3. **Granularidad excesiva** — `AlarmRuleCreated` y `AlarmRuleUpdated` podrían ser un solo `AlarmRuleChanged`
4. **Duplicación** — `DeviceLocationUpdated` aparece en Devices y Maps como evento diferente

## Motivación

1. **Mantenimiento** — Cada evento requiere: definición, serialización, testing, documentación
2. **Rendimiento** — Más eventos = más carga en el event bus
3. **Complejidad** — Más eventos = más razonamiento para desarrolladores
4. **Debugging** — Más eventos = más ruido en logs y traces

## Alternativas Evaluadas

### Opción A: 84 eventos (actual)
- **Descripción:** Mantener todos los eventos definidos
- **Pros:** Cobertura completa; cada operación tiene su evento
- **Contras:** Excesivo mantenimiento; ruido; overhead

### Opción B: Consolidar a ~40-50 eventos esenciales ✅ Recomendada
- **Descripción:** Eliminar eventos CRUD genéricos; consolidar eventos relacionados
- **Pros:** Menos mantenimiento; menos ruido; más enfocado
- **Contras:** Algunos consumidores pierden granularidad

### Opción C: Event sourcing completo
- **Descripción:** Cada operación CRUD genera un evento; reconstruir estado desde eventos
- **Pros:** Audit trail completo; time travel
- **Contras:** Complejidad extrema; overhead de almacenamiento

## Eventos Propuestos (Consolidación)

### Eliminar (sin consumidores reales)

| Evento | Razón de Eliminación |
|--------|---------------------|
| `OrganizationUpdated` | Consumidor: Audit solamente → usar genérico `EntityChanged` |
| `DeviceUpdated` | Consumidor: DigitalTwin, Audit → consolidar con `DeviceStatusChanged` |
| `AlarmRuleCreated` | Consolidar con `AlarmRuleChanged` |
| `AlarmRuleUpdated` | Consolidar con `AlarmRuleChanged` |
| `WorkflowActivated` | Consolidar con `WorkflowStatusChanged` |
| `WorkflowDeactivated` | Consolidar con `WorkflowStatusChanged` |
| `CommandApproved` | Consolidar con `CommandStatusChanged` |
| `CommandRejected` | Consolidar con `CommandStatusChanged` |
| `ApiKeyCreated` | Consolidar con `ApiKeyChanged` |
| `ApiKeyRevoked` | Consolidar con `ApiKeyChanged` |
| `IntegrationConnected` | Consolidar con `IntegrationStatusChanged` |
| `IntegrationDisconnected` | Consolidar con `IntegrationStatusChanged` |

### Consolidar

| Eventos | Nuevo Nombre |
|---------|-------------|
| AlarmRuleCreated + AlarmRuleUpdated | `AlarmRuleChanged` |
| WorkflowActivated + WorkflowDeactivated | `WorkflowStatusChanged` |
| CommandApproved + CommandRejected + CommandStarted | `CommandStatusChanged` |
| ApiKeyCreated + ApiKeyRevoked | `ApiKeyChanged` |
| IntegrationConnected + IntegrationDisconnected | `IntegrationStatusChanged` |
| PluginEnabled + PluginDisabled + PluginUninstalled + PluginUpdated | `PluginStatusChanged` |
| NotificationSent + NotificationDelivered + NotificationFailed + NotificationOpened | `NotificationStatusChanged` |
| ReportGenerated + ReportScheduled + ReportDeliveryFailed | `ReportStatusChanged` |
| FeatureFlagChanged + SystemSettingChanged + TenantSettingChanged | `ConfigChanged` |

### Eventos Finales (~45)

| Domain | Eventos |
|--------|---------|
| IAM | UserRegistered, UserActivated, UserDeactivated, UserRoleChanged, UserPasswordChanged, MfaEnabled, MfaDisabled, ApiKeyChanged |
| Organizations | OrganizationCreated, OrganizationSuspended, OrganizationDeleted, TenantProvisioned, TenantSuspended, TenantIsolationLevelChanged, SiteCreated |
| Devices | DeviceRegistered, DeviceStatusChanged, DeviceHealthUpdated, DeviceLocationUpdated, DeviceFirmwareUpdated, DeviceDecommissioned, DeviceGroupChanged |
| Telemetry | TelemetryIngested, TelemetryAlertTriggered, TelemetryRollupCompleted |
| Alarms | AlarmRaised, AlarmAcknowledged, AlarmResolved, AlarmEscalated, AlarmSuppressed, AlarmCorrelated, AlarmRuleChanged |
| Commands | CommandDispatched, CommandStatusChanged, CommandCompleted, CommandFailed, CommandTimedOut, CommandRetried |
| Incidents | IncidentCreated, IncidentAssigned, IncidentEscalated, IncidentResolved, IncidentReopened |
| Automation | WorkflowCreated, WorkflowStatusChanged, WorkflowExecuted, WorkflowFailed, ScheduledTaskTriggered |
| Plugins | PluginInstalled, PluginStatusChanged, PluginHealthChanged |
| Notifications | NotificationDispatched, NotificationStatusChanged |
| AI | AiAnalysisCompleted, AiAnomalyDetected, AiPredictionGenerated |
| Maps | GeofenceCreated, GeofenceBreached |
| Reports | ReportGenerated, ReportStatusChanged |
| Configuration | ConfigChanged |
| Integrations | WebhookDelivered, WebhookDeliveryFailed, IntegrationStatusChanged |
| Observability | ServiceHealthChanged, SloBreachDetected |

**Total: ~48 eventos** (reducción de 84 a 48 = 43% menos)

## Pro y Contras

### Pros
- 43% menos eventos para mantener
- Menos ruido en el event bus
- Eventos más significativos (semantically rich)
- Testing simplificado
- Documentación simplificada

### Contras
- Algunos consumidores pierden granularidad (ej: `AlarmRuleCreated` vs `AlarmRuleChanged`)
- Necesitan usar `changeType` en payload para distinguir operaciones
- Consumidores existentes necesitan refactor (pero aún no hay código)

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Consumidores pierden información | Media | Bajo | Agregar `changeType` field en payloads genéricos |
| Eventos genéricos son menos semantically rich | Media | Bajo | Documentar claramente los payloads |
| Confusión sobre cuándo usar eventos genéricos | Media | Bajo | Guía de eventos en el handbook |

## Impacto

| Área | Impacto |
|------|---------|
| Mantenimiento | -43% de eventos a mantener |
| Rendimiento | Menos carga en event bus |
| Desarrollo | Menos complejidad para nuevos desarrolladores |
| Testing | Menos tests de eventos |
| Documentación | Menos documentación |

## Costos

| Concepto | Costo Estimado |
|----------|---------------|
| Revisión del catálogo | 16 horas |
| Actualización del handbook | 8 horas |
| Actualización de diagramas | 4 horas |
| **Total** | **28 horas** |

## Compatibilidad

- **Backward compatible:** Sí — no hay código existente que migrar
- **Event consumers:** Los consumidores que necesiten granularidad fina pueden usar el `changeType` field
- **Event versioning:** La consolidación es un cambio de diseño, no de versión

## Plan de Migración

No hay migración — la consolidación se aplica antes del código.

1. Actualizar Chapter 10 (Event Bus) con el catálogo consolidado
2. Actualizar Chapter 5 (Bounded Contexts) con eventos reducidos
3. Actualizar Chapter 4 (Domain Model) con eventos reducidos
4. Verificar consistencia entre capítulos

## Recomendación

**Implementar Opción B: Consolidar a ~48 eventos esenciales.**

La reducción de 84 a 48 eventos es significativa y no compromete funcionalidad. Los eventos eliminados no tenían consumidores reales o eran CRUD genéricos.

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR pendiente:** ADR-012 — Event Catalog Design Principles
