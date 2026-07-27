# ETOP Architecture Review Board (ARB) — Independent Audit Report

| Field | Value |
|-------|-------|
| Report Version | 1.0 |
| Date | 2026-07-13 |
| Status | REVIEW COMPLETE |
| Classification | Internal — Confidential |
| Handbook Under Review | ETOP Architecture Handbook v1.0 |
| Reviewer | Architecture Review Board (Simulated Committee) |

---

# 1. RESUMEN EJECUTIVO

El Architecture Handbook v1.0 de ETOP es un documento **excepcionalmente exhaustivo** que cubre 26 capítulos y 3 ADRs. La amplitud y profundidad son comparables a handbooks de plataformas empresariales de gran escala. Sin embargo, la revisión independiente ha identificado **42 hallazgos** de severidad variable, incluyendo **6 decisiones que deben replantearse**, **8 gaps críticos**, y **12 architecture smells**.

**Dictamen: ⚠️ APROBADO CON OBSERVACIONES**

La arquitectura es sólida en sus fundamentos pero requiere correcciones significativas antes de que comience el desarrollo. Los problemas más críticos están en:

1. Aislamiento de plugins (insuficiente para producción)
2. Estrategia de migración de niveles de aislamiento multi-tenant
3. Ausencia de plan de disaster recovery (RTO/RPO)
4. Sobre-ingeniería en la cantidad de protocolos API soportados simultáneamente
5. Acoplamiento oculto entre módulos vía eventos
6. Complejidad operativa excesiva para la fase inicial

---

# 2. HALLAZGOS

## 2.1 Arquitectura General

### H-01: Sobre-ingeniería inicial (Over-Engineering)
- **Severidad:** Alta
- **Detalle:** El handbook define 7 protocolos API (REST, GraphQL, gRPC, WebSocket, MQTT, Webhooks, SSE), 6 tecnologías de persistencia, 9 proveedores AI, 4 proveedores de mapas, y 84 tipos de eventos — todo para una fase 1 que aún no tiene código.
- **Impacto:** Complejidad de implementación excesiva; el equipo pequeño (3-5 ingenieros) no podrá mantener todo simultáneamente.
- **Recomendación:** Reducir a REST + MQTT para Phase 1. Agregar GraphQL, gRPC, SSE progresivamente. Empezar con 2 proveedores AI, no 9.

### H-02: Complejidad del catálogo de eventos
- **Severidad:** Alta
- **Detalle:** 84 tipos de eventos definidos antes de escribir una línea de código. Muchos eventos son redundantes o pueden derivarse de otros.
- **Impacto:** Mantenimiento excesivo; eventos como `AlarmRuleCreated` y `AlarmRuleUpdated` pueden ser reemplazados por un genérico `EntityChanged`.
- **Recomendación:** Consolidar a ~40-50 eventos esenciales. Usar eventos genéricos `EntityCreated/Updated/Deleted` para operaciones CRUD rutinarias.

### H-03: Falta de Disaster Recovery Plan
- **Severidad:** Crítica
- **Detalle:** No existe RTO, RPO, ni procedimientos de disaster recovery. Para una plataforma que apunta a 99.99% de disponibilidad (43 minutos de downtime al año), esto es inaceptable.
- **Impacto:** Sin DR plan, una falla catastrófica puede causar pérdida de datos o downtime prolongado.
- **Recomendación:** Definir RTO (< 4 horas), RPO (< 1 hora), procedimientos de failover, y runbooks de recuperación.

### H-04: Ausencia de capacity planning
- **Severidad:** Media
- **Detalle:** No hay estimaciones de recursos (CPU, memoria, disco, red) para cada fase. Sin esto, es imposible dimensionar infraestructura correctamente.
- **Impacto:** Sobre-provisionamiento (costos innecesarios) o sub-provisionamiento (degradación).
- **Recomendación:** Agregar tabla de capacity planning por fase con estimaciones de throughput, almacenamiento, y conexiones.

## 2.2 Domain Driven Design

### H-05: Bounded Context "Tenant" duplicado
- **Severidad:** Alta
- **Detalle:** `Tenant` aparece como agregado en el contexto de Organizations (Ch. 4) y como agregado separado en IAM (Ch. 5). No está claro si son el mismo concepto o entidades distintas.
- **Impacto:** Confusión en el dominio; potencial inconsistencia de datos.
- **Recomendación:** Unificar en un solo `Tenant` aggregate. El contexto IAM gestiona autenticación del tenant; Organizations gestiona jerarquía y facturación.

### H-06: Bounded Context "Integrations" incompleto
- **Severidad:** Media
- **Detalle:** El contexto Integrations (Ch. 5) menciona "Northbound API" y "Data Synchronization" pero no define agregados concretos, eventos detallados, ni reglas de negocio.
- **Impacto:** Este contexto será implementado sin guía clara, lo que leads a implementaciones ad-hoc.
- **Recomendación:** Completar el contexto con agregados, eventos, y reglas de negocio antes de fase 3.

### H-07: Digital Twin modeling incompleto
- **Severidad:** Media
- **Detalle:** El Digital Twin (Ch. 18) modela estado, configuración, capacidades, salud, ubicación, historial y relaciones. Pero no modela **firmware** como entidad separada con versionado, compatibilidad, y rollout tracking.
- **Impacto:** El firmware update es una operación crítica en telecom; sin modelado adecuado, el tracking será ad-hoc.
- **Recomendación:** Agregar `FirmwareVersion` como entidad con compatibilidad por device type, rollback support, y rollout tracking.

### H-08: Domain Events no capturan todos los invariantes
- **Severidad:** Media
- **Detalle:** La regla BR-07 dice "An incident is auto-created when ≥3 alarms correlate within 5 minutos" pero el evento `AlarmCorrelated` no especifica la ventana temporal ni el umbral. El domain service `AlarmCorrelationService` tiene la lógica pero los eventos no reflejan las condiciones.
- **Impacto:** Los consumidores no pueden evaluar si un evento les relevante sin ejecutar la lógica completa.
- **Recomendación:** Enricher el payload de `AlarmCorrelated` con `correlationWindow`, `threshold`, y `matchedRule`.

## 2.3 Modular Monolith

### H-09: Módulo "Plugins" tiene acoplamiento excesivo
- **Severidad:** Alta
- **Detalle:** La matriz de dependencias (Ch. 7) muestra que el módulo Plugins depende de prácticamente todos los demás módulos (IAM, Organizations, Devices, Telemetry, Alarms, Commands, Incidents, Automation, Maps, Notifications, Reports, DigitalTwin, Configuration, AI).
- **Impacto:** Un módulo que depende de todo no puede ser desarrollado, testeado, o mantenido independientemente. Viola el principio de bajo acoplamiento.
- **Recomendación:** Plugins debe exponer interfaces genéricas (`IPluginContext`) que no dependan de módulos específicos. Los módulos deben registrar sus extension points, no al revés.

### H-10: Módulo "AI" demasiado grande
- **Severidad:** Media
- **Detalle:** El módulo AI (Ch. 5) gestiona: providers, modelos, sesiones, prompts, análisis, entrenamiento, detección de anomalías, predicciones, NLP, root cause analysis, y costos. Esto es demasiado para un solo módulo.
- **Impacto:** Viola Single Responsibility; será difícil de mantener y escalar.
- **Recomendación:** Dividir en: `AI.Core` (abstraction layer), `AI.Providers` (multi-provider), `AI.Analytics` (anomaly, prediction), `AI.Cost` (tracking).

### H-11: Configuración de módulos no estandarizada
- **Severidad:** Media
- **Detalle:** Cada módulo define su propio esquema de configuración. No hay estándar para cómo los módulos descubren y cargan su configuración.
- **Impacto:** Configuración inconsistente entre módulos; dificultad para operadores.
- **Recomendación:** Definir un `IModuleConfiguration` interface estándar que todos los módulos implementen.

## 2.4 Event Driven Architecture

### H-12: Eventos de CRUD innecesarios
- **Severidad:** Media
- **Detalle:** Eventos como `OrganizationUpdated`, `DeviceUpdated`, `AlarmRuleCreated`, `AlarmRuleUpdated`, `WorkflowCreated`, `WorkflowActivated` son eventos CRUD genéricos que no aportan valor semántico.
- **Impacto:** Ruido en el event bus; overhead de procesamiento sin valor.
- **Recomendación:** Consolidar en eventos genéricos `EntityChanged { entityType, entityId, changeType }` o eliminar los que no tienen consumidores reales.

### H-13: Falta evento de "Tenant Migrated"
- **Severidad:** Alta
- **Detalle:** No existe evento para cuando un tenant migra entre niveles de aislamiento (Shared → Schema-Bound → Dedicated). Este evento es crítico para la operación.
- **Impacto:** La migración entre niveles no será observable ni auditada.
- **Recomendación:** Agregar `TenantIsolationLevelChanged` con `fromLevel`, `toLevel`, `migrationId`.

### H-14: Correlación de eventos ambigua
- **Severidad:** Media
- **Detalle:** El campo `CorrelationId` se usa para tracing distribuido, pero también se usa `CausationId` para eventos que causan otros eventos. No está claro cuándo usar cada uno en la práctica.
- **Impacto:** Inconsistencia en el uso; dificultad para debugging.
- **Recomendación:** Documentar reglas claras: `CorrelationId` = misma transacción de usuario; `CausationId` = evento que desencadenó este evento.

### H-15: Event store sin particionado
- **Severidad:** Alta
- **Detalle:** La tabla `event_store` no tiene estrategia de particionado. A 10,000 eventos/segundo, esta tabla crecerá ~864 millones de registros por día.
- **Impacto:** Degradación severa de rendimiento en semanas.
- **Recomendación:** Particionar por tiempo (mensual) usando TimescaleDB o pg_partman. Implementar retención y archivado.

## 2.5 Plugin Framework

### H-16: Sandbox de plugins insuficiente
- **Severidad:** Crítica
- **Detalle:** `AssemblyLoadContext` no proporciona aislamiento de proceso. Un plugin malicioso puede: acceder a memoria del proceso, usar reflection para bypass de permisos, consumir CPU/memoria ilimitadamente, o hacer llamadas de red a hosts no autorizados.
- **Impacto:** Vulnerabilidad de seguridad crítica; un plugin comprometido puede comprometer toda la plataforma.
- **Recomendación:** Implementar aislamiento real: process-level isolation (separate process per plugin), gVisor/Kata containers, o WASM sandbox. Nunca confiar en `AssemblyLoadContext` solo para seguridad.

### H-17: Permisos de plugins no auditados
- **Severidad:** Alta
- **Detalle:** El manifiesto declara permisos pero no hay mecanismo de verificación en runtime de que el plugin solo accede a los recursos declarados. El `IServiceProvider` expuesto puede resolver cualquier servicio registrado.
- **Impacto:** Un plugin que declara `device:read` puede potencialmente resolver un repositorio de dispositivos y escribir.
- **Recomendación:** Implementar proxy de permisos que intercepte llamadas del plugin y verifique permisos en runtime. No exponer `IServiceProvider` directamente.

### H-18: Sin sandbox de recursos
- **Severidad:** Alta
- **Detalle:** No hay límites de CPU, memoria, o red para plugins. Un plugin con loop infinito puede colapsar toda la plataforma.
- **Impacto:** Denegación de servicio por plugins defectuosos o maliciosos.
- **Recomendación:** Implementar resource quotas: max CPU time, max memory, max network requests/min, max file I/O.

## 2.6 Device Adapter Framework

### H-19: Falta protocolo de descubrimiento de dispositivos
- **Severidad:** Media
- **Detalle:** El framework (Ch. 8) soporta `GetCapabilities()` y `SubscribeTelemetryAsync()` pero no define un protocolo de descubrimiento automático de dispositivos. Cada dispositivo debe ser registrado manualmente.
- **Impacto:** En operaciones con miles de dispositivos, el registro manual es inviable.
- **Recomendación:** Agregar `IDeviceDiscovery` interface con `DiscoverDevicesAsync()` que permita a adapters escanear y auto-registrar dispositivos.

### H-20: Sin health check de adapter en tiempo real
- **Severidad:** Media
- **Detalle:** `GetHealth()` es un health check síncrono. No hay mecanismo de heartbeats periódicos del adapter al core para detectar desconexiones tempranas.
- **Impacto:** Un adapter puede desconectarse silenciosamente sin que el sistema lo detecte hasta que falle un command.
- **Recomendación:** Implementar heartbeats periódicos (cada 30s) con timeout y alerta automática.

## 2.7 Persistencia

### H-21: PostgreSQL como único motor relacional para Phase 1
- **Severidad:** Baja
- **Detalle:** PostgreSQL es una excelente elección. Sin embargo, para la fase inicial (single-tenant, <1000 dispositivos), la complejidad de TimescaleDB + PgBouncer + read replicas es excesiva.
- **Impacto:** Overhead operativo innecesario en fase 1.
- **Recomendación:** Empezar con PostgreSQL puro. Introducir TimescaleDB en Phase 2 cuando el volumen de telemetría lo justifique.

### H-22: Elasticsearch prematuro
- **Severidad:** Media
- **Detalle:** Elasticsearch se incluye desde Phase 1 pero su uso principal (búsqueda full-text, analytics) no es crítico hasta Phase 2-3. Agregarlo incrementa la complejidad operativa significativamente.
- **Impacto:** Mantener cluster de Elasticsearch funcionando para un uso marginal.
- **Recomendación:** Deferir Elasticsearch a Phase 2. Usar PostgreSQL full-text search (tsvector) para la fase inicial.

### H-23: Estrategia de cache invalidation ausente
- **Severidad:** Alta
- **Detalle:** Redis caching con TTLs está definido pero no hay estrategia de invalidación cuando los datos cambian. Por ejemplo, cuando un dispositivo se actualiza, ¿cómo se invalida el cache de 60s? ¿Se espera a que expire?
- **Impacto:** Datos stale en dashboards; usuarios ven estado desactualizado durante el TTL.
- **Recomendación:** Implementar cache invalidation via eventos: cuando `DeviceUpdated` se publica, invalidar la clave Redis del dispositivo. Usar pattern: `DELETE etop:device:{id}` en el event handler.

### H-24: Read replicas sin configuración detallada
- **Severidad:** Media
- **Detalle:** El diagrama de connection pooling muestra read replicas pero no hay estrategia de read/write splitting, lag monitoring, o routing de queries.
- **Impacto:** Queries de lectura pueden obtener datos stale o fallar si el replica está desactualizado.
- **Recomendación:** Definir: queries de lectura van a replicas (con tolerancia a lag); writes siempre a primary. Monitorear replication lag con alerta si > 1s.

## 2.8 Seguridad

### H-25: SQL injection potencial en TenantInterceptor
- **Severidad:** Alta
- **Detalle:** `TenantDbContextInterceptor` usa interpolación de strings: `$"SET app.current_tenant_id = '{_tenantContext.TenantId}'"`. Aunque TenantId es un GUID, este patrón es frágil y potencialmente vulnerable si la implementación cambia.
- **Impacto:** Si TenantId fuera controlado por el usuario (cambio futuro), sería SQL injection.
- **Recomendación:** Usar `NpgsqlCommand` con parámetros: `cmd.Parameters.AddWithValue("tenant_id", tenantId)`.

### H-26: JWT sin audience validation
- **Severidad:** Media
- **Detalle:** El token JWT incluye `aud` claim pero no se documenta la validación de audience en el receptor. Un token emitido para un servicio podría usarse en otro.
- **Impacto:** Token replay across services.
- **Recomendación:** Implementar audience validation en todos los receptores JWT.

### H-27: Sin token rotation para API Keys
- **Severidad:** Media
- **Detalle:** API Keys tienen expiración máxima de 2 años pero no hay mecanismo de rotación automática con overlap period. La rotación manual es propensa a errores.
- **Impacto:** API Keys comprometidas no pueden ser rotadas automáticamente.
- **Recomendación:** Implementar rotación automática con overlap de 24h donde ambas keys son válidas.

### H-28: Falta rate limiting por tenant
- **Severidad:** Media
- **Detalle:** Rate limiting se define por tipo de cliente (JWT, API Key) pero no por tenant. Un tenant podría consumir todo el rate limit compartido.
- **Impacto:** Denegación de servicio entre tenants.
- **Recomendación:** Implementar rate limiting por tenant además de por cliente. Usar Redis con key `ratelimit:{tenantId}:{clientId}`.

## 2.9 Observabilidad

### H-29: Confusión entre módulo Observability y stack de observabilidad
- **Severidad:** Media
- **Detalle:** El módulo Observability (Ch. 5) define `TraceSpan`, `MetricSeries`, `LogEntry` como agregados, pero el stack de observabilidad (Ch. 14) usa Tempo, Prometheus, Loki. No está claro si el módulo almacena datos independientemente o es un wrapper sobre las herramientas externas.
- **Impacto:** Duplicación potencial de datos; inconsistencia en fuentes de verdad.
- **Recomendación:** El módulo Observability debe ser un facade sobre las herramientas externas, no un store independiente. Las queries van directamente a Prometheus/Tempo/Loki.

### H-30: Sin SLO definitions específicas
- **Severidad:** Media
- **Detalle:** Los SLIs se definen pero los SLOs son genéricos (99.9% availability, <200ms p99). No hay SLOs por módulo o por tipo de operación.
- **Impacto:** Dificultad para evaluar si un módulo específico cumple sus objetivos.
- **Recomendación:** Definir SLOs por módulo: Devices API (99.9%, <200ms), Telemetry Ingestion (99.99%, <5s latency), Alarm Processing (99.9%, <10s evaluation).

## 2.10 Multi Tenant

### H-31: Sin estrategia de migración entre niveles de aislamiento
- **Severidad:** Crítica
- **Detalle:** Se definen 3 niveles de aislamiento (Shared, Schema-Bound, Dedicated) pero no hay estrategia de migración entre ellos. Un tenant que necesita upgrading de nivel no tiene camino claro.
- **Impacto:** Tenant lock-in en el nivel inicial; imposibilidad de escalar para clientes enterprise.
- **Recomendación:** Definir migración: Shared → Schema-Bound (mover tablas a schema dedicado con pg_dump/pg_restore); Schema-Bound → Dedicated (migrar a instancia separada con logical replication).

### H-32: Branding sin validación
- **Severidad:** Baja
- **Detalle:** El esquema de branding permite `customCss` pero no hay validación de CSS malicioso (CSS injection, data exfiltration via CSS).
- **Impacto:** Un tenant malicioso podría inyectar CSS que robe datos de otros tenants.
- **Recomendación:** Validar/sanitizar CSS; limitar propiedades CSS permitidas; o usar CSS sandboxing (iframe sandbox).

## 2.11 Workflow Engine

### H-33: Workflow state persistence ambigua
- **Severidad:** Alta
- **Detalle:** El workflow engine (Ch. 17) menciona "State Store (Redis/DB)" pero no especifica qué estado va a cada uno. Workflows de larga ejecución (horas/días) necesitan persistencia duradera, no Redis volátil.
- **Impacto:** Pérdida de estado de workflows en caso de restart del servidor si el estado está en Redis.
- **Recomendación:** Estado de workflows siempre en PostgreSQL (persistente). Redis solo para caché de estado de workflows activos (con invalidación al completar).

### H-34: Sin límite de concurrencia de workflows
- **Severidad:** Media
- **Detalle:** No hay límite definido para el número de workflows ejecutándose simultáneamente. Un workflow que llama a APIs externas podría agotar conexiones.
- **Impacto:** Resource exhaustion por workflows concurrentes.
- **Recomendación:** Implementar semáforo con límite configurable de workflows concurrentes por tenant y global.

### H-35: Rollback compensatorio sin garantía de idempotencia
- **Severidad:** Alta
- **Detalle:** El patrón de compensación (Ch. 17) ejecuta actividades compensatorias pero no garantiza que sean idempotentes. Si la compensación falla parcialmente, el workflow queda en estado inconsistente.
- **Impacto:** Datos corruptos en caso de fallo parcial de compensación.
- **Recomendación:** Toda actividad compensatoria debe ser idempotente. Implementar tracking de pasos compensados con retry automático.

## 2.12 AI Framework

### H-36: Sin límites de costos por defecto
- **Severidad:** Alta
- **Detalle:** El framework AI (Ch. 15) tiene alertas de costos pero no tiene límites duros por defecto. Un prompt mal configurado podría generar miles de dólares en llamadas a la API.
- **Impacto:** Facturas inesperadas de proveedores AI.
- **Recomendación:** Implementar hard limits: max $10/día por tenant por defecto, max 1000 requests/hora, max 100K tokens por request. Configurable por admin.

### H-37: Semantic cache con umbral demasiado alto
- **Severidad:** Media
- **Detalle:** El umbral de similitud coseno > 0.95 es demasiado conservador. En la práctica, prompts semánticamente similares suelen tener similitud 0.85-0.95. La caché será inefectiva.
- **Impacto:** Caché AI con tasa de hit < 5%; desperdicio de embedding compute.
- **Recomendación:** Reducir umbral a 0.90, implementar TTL corto (5min) para cached responses, y monitorear hit rate.

### H-38: Sin privacidad de datos en prompts
- **Severidad:** Alta
- **Detalle:** No hay mecanismo para prevenir que datos sensibles de clientes (PII, secrets) se envíen a proveedores AI externos. Los prompts pueden contener información confidencial.
- **Impacto:** Violación de GDPR/privacidad; datos de clientes en entrenamiento de modelos externos.
- **Recomendación:** Implementar PII scanner en prompts antes de enviar a proveedores externos. Usar Ollama (local) para datos sensibles. Agregar data classification policy.

## 2.13 Maps Engine

### H-39: Sin cache de tiles
- **Severidad:** Media
- **Detalle:** El Maps Framework (Ch. 16) menciona tile caching en Redis/CDN pero no define la estrategia de cache (TTL, invalidation, max size).
- **Impacto:** Requests excesivos a proveedores de mapas; costos elevados.
- **Recomendación:** Implementar: cache de tiles en Redis (TTL 24h), CDN para tiles estáticos, local cache para tiles frecuentes.

### H-40: Sin rate limiting por proveedor de mapas
- **Severidad:** Media
- **Detalle:** Cada proveedor de mapas tiene límites de uso diferentes pero no hay rate limiting por proveedor. Si Google Maps quota se agota, el fallback a OSM puede no estar preparado.
- **Impacto:** Fallos en geocoding/routing cuando quotas se agotan.
- **Recomendación:** Implementar rate limiter por proveedor con monitoreo de quota usage y alertas al 80%.

## 2.14 API Strategy

### H-41: Complejidad excesiva de protocolos
- **Severidad:** Alta
- **Detalle:** Soportar 7 protocolos API simultáneamente desde Phase 1 es excesivo. Cada protocolo requiere: implementación, testing, documentación, monitoreo, y mantenimiento.
- **Impacto:** El equipo pequeño no puede mantener 7 protocolos con calidad.
- **Recomendación:** Phase 1: REST + MQTT. Phase 2: +WebSocket. Phase 3: +GraphQL +Webhooks. Phase 4: +gRPC +SSE.

### H-42: GraphQL sin estrategia de versionado
- **Severidad:** Media
- **Detalle:** REST tiene versionado URL claro pero GraphQL no tiene estrategia definida. GraphQL schemas evolucionan diferente (deprecated fields, schema stitching).
- **Impacto**: Breaking changes en GraphQL afectarán consumidores sin aviso.
- **Recomendación:** Definir: usar `@deprecated` directive, mantener schemas antiguos 6 meses, usar schema registry (Apollo Studio o similar).

## 2.15 Frontend

### H-43: WebSocket reconnect sin backoff implementado
- **Severidad:** Baja
- **Detalle:** El hook `useWebSocket` (Ch. 20) tiene `setTimeout(() => reconnect(), 1000)` pero `reconnect` no está definida, y el backoff exponencial mencionado en el comentario no está implementado.
- **Impacto:** Reconexión sin backoff puede causar thundering herd.
- **Recomendación:** Implementar exponential backoff con jitter: `delay = min(baseDelay * 2^attempt + random(0, 1000), maxDelay)`.

## 2.16 Backend

### H-44: Result pattern sin differentiation de errors
- **Severidad:** Baja
- **Detalle:** `Result<T>` tiene `ErrorCode` y `Error` pero no diferencia entre errores de negocio (retryable), errores de validación (no retryable), y errores de sistema (retryable con backoff).
- **Impacto**: Consumidores no pueden decidir retry strategy basada en tipo de error.
- **Recomendación:** Agregar `ErrorType` enum: `BusinessRule`, `Validation`, `NotFound`, `Unauthorized`, `Conflict`, `System`.

## 2.17 DevOps

### H-45: Sin strategy de database migration en CI/CD
- **Severidad:** Alta
- **Detalle:** El pipeline CI/CD (Ch. 24) ejecuta tests y deploy pero no incluye migraciones de base de datos. ¿Quién ejecuta las migraciones? ¿Automático al deploy? ¿Manual?
- **Impacto**: Migraciones manuales son propensas a errores; deployments fallan si las migraciones no se ejecutan.
- **Recomendación:** Ejecutar `dotnet ef database update` como paso del pipeline de deployment, con dry-run en staging y verificación de backward compatibility.

### H-46: Sin rollback strategy para deployments
- **Severidad:** Alta
- **Detalle:** El pipeline despliega con `helm upgrade --install` pero no define rollback strategy. Si el deployment falla, ¿cómo se revierte?
- **Impacto**: Downtime prolongado si un deployment introduce bugs.
- **Recomendación:** Implementar: Helm rollback automático en health check failure, blue-green deployments, canary releases con métricas.

## 2.18 Riesgos

### H-47: Team capacity vs. scope mismatch
- **Severidad:** Crítica
- **Detalle:** Phase 1 define 16+ deliverables para un equipo de 3-5 ingenieros en 10 sprints (~5 meses). Esto es ~3 deliverables por sprint para un equipo pequeño, incluyendo infraestructura, dominio, API, UI, y adapters.
- **Impacto**: Imposibilidad de completar Phase 1 en el tiempo estimado; burnout del equipo; calidad comprometida.
- **Recomendación:** Reducir scope de Phase 1 a: IAM + Organizations + Devices + Telemetry (basic) + REST API + Dashboard (basic). Deferir Alarms, Commands, IsatPhone adapter a Phase 2.

## 2.19 Deuda Técnica Potencial

### H-48: Event catalog maintenance debt
- **Detalle:** 84 eventos sin implementación crearán deuda cuando se descubran eventos innecesarios o se necesiten eventos no definidos.
- **Mitigación:** Empezar con ~30 eventos esenciales; agregar según necesidad real.

### H-49: Plugin framework complexity debt
- **Detalle:** El plugin framework completo (sandbox, marketplace, versioning, UI extensions) es demasiado para Phase 3. La implementación parcial creará deuda.
- **Mitigación:** Empezar con plugin loading básico (sin sandbox) en Phase 3; sandbox en Phase 4.

### H-50: Multi-protocol API maintenance debt
- **Detalle:** Mantener REST + GraphQL + gRPC + WebSocket + MQTT + Webhooks + SSE requiere testing y mantenimiento significativo.
- **Mitigación:** Reducir a REST + MQTT + WebSocket. Agregar otros protocoles solo cuando haya demanda real.

## 2.20 Costos

### H-51: Elasticsearch cluster cost
- **Detalle:** Elasticsearch 8 requiere cluster mínimo de 3 nodos. En Kubernetes, esto es ~6 vCPU + 12GB RAM dedicados solo para search.
- **Costo estimado:** $500-1000/mes en cloud.
- **Mitigación:** Deferir a Phase 2. Usar PostgreSQL full-text search inicialmente.

### H-52: AI API costs sin control
- **Detalle:** 9 proveedores AI con rate limits pero sin cost caps por defecto.
- **Costo potencial:** $10,000+/mes si prompts no se optimizan.
- **Mitigación:** Hard limits por defecto; caching agresivo; usar Ollama para desarrollo/testing.

### H-53: Infrastructure over-provisioning
- **Detalle:** Kubernetes + Redis cluster + RabbitMQ cluster + PostgreSQL + TimescaleDB + Elasticsearch + MinIO = ~20+ pods mínimo.
- **Costo estimado:** $2,000-5,000/mes en cloud para Phase 1.
- **Mitigación:** Empezar con compose/docker-compose para desarrollo; Kubernetes solo en staging/production.

## 2.21 Complejidad

| Módulo | Complejidad | Justificación |
|--------|------------|---------------|
| IAM | **Alta** | RBAC + ABAC + MFA + LDAP + OAuth2 + Passkeys + API Keys |
| Organizations | **Media** | Multi-tenant hierarchy + quotas + branding |
| Devices | **Media** | Registry + types + groups + firmware |
| Telemetry | **Muy Alta** | Ingestion +TimescaleDB + rollups + retention + compression |
| Alarms | **Alta** | Rules + correlation + escalation + suppression |
| Commands | **Media** | Dispatch + retry + timeout + approval |
| Incidents | **Baja** | Lifecycle management from alarms |
| Automation | **Muy Alta** | DSL + execution engine + scheduler + rollback |
| Maps | **Media** | Provider abstraction + geofencing + PostGIS |
| Notifications | **Media** | Multi-channel + templates + preferences |
| Reports | **Media** | Templates + generation + scheduling |
| Digital Twin | **Alta** | State sync + drift detection + prediction |
| Configuration | **Baja** | Feature flags + settings |
| Observability | **Baja** | Facade over existing tools |
| AI | **Muy Alta** | 9 providers + cost tracking + semantic cache + fallback |
| Plugins | **Muy Alta** | Sandbox + marketplace + UI extensions + versioning |

**Recomendación:** Los 4 módulos de complejidad "Muy Alta" (Telemetry, Automation, AI, Plugins) deberían tener spikes técnicos antes de implementación para validar viabilidad.

## 2.22 Architecture Smells

| Smell | Ubicación | Severidad |
|-------|-----------|-----------|
| **Over-Engineering** | API Strategy (7 protocolos), AI Framework (9 providers), Maps (4 providers) | Alta |
| **God Object** | Plugin Module (depende de todo), AI Module (hace todo) | Alta |
| **Tight Coupling** | Plugins → todos los módulos; Events como único mecanismo de comunicación | Alta |
| **Shared Database** | Single PostgreSQL con schemas (aceptable para monolith pero riesgo para extracción) | Media |
| **Chatty Interfaces** | Event catalog excesivo (84 eventos) | Media |
| **Feature Envy** | Digital Twin accede a datos de múltiples módulos | Media |
| **Premature Optimization** | ClickHouse, 9 AI providers, 4 map providers para Phase 1 | Alta |
| **Anemic Domain Model** | Domain events sin suficiente lógica de negocio en payloads | Media |

## 2.23 Revisión Tecnológica

| Tecnología | ¿Adecuada? | Alternativa Mejor | Costo de Cambio | Decisión |
|-----------|------------|-------------------|----------------|----------|
| .NET 8 | ✅ Sí | — | Alto | Mantener |
| PostgreSQL | ✅ Sí | — | Alto | Mantener |
| TimescaleDB | ⚠️ Prematuro | PostgreSQL pures (Phase 1) | Bajo | Deferir a Phase 2 |
| Redis | ✅ Sí | — | Medio | Mantener |
| Elasticsearch | ⚠️ Prematuro | PostgreSQL FTS (Phase 1) | Medio | Deferir a Phase 2 |
| MinIO | ✅ Sí | — | Bajo | Mantener |
| ClickHouse | ⚠️ Prematuro | TimescaleDB (Phase 1-3) | Bajo | Deferir a Phase 4 |
| RabbitMQ | ✅ Sí | NATS (más simple) | Medio | Mantener (evaluar NATS) |
| Mosquitto | ✅ Sí | RabbitMQ MQTT plugin | Bajo | Mantener |
| MediatR | ✅ Sí | — | Bajo | Mantener |
| Mapster | ✅ Sí | AutoMapper | Bajo | Mantener |
| FluentValidation | ✅ Sí | — | Bajo | Mantener |
| React 18 | ✅ Sí | — | Alto | Mantener |
| Tailwind CSS | ✅ Sí | — | Medio | Mantener |
| Shadcn/ui | ✅ Sí | Radix UI | Bajo | Mantener |
| Leaflet | ✅ Sí | Mapbox GL JS | Bajo | Mantener |
| Kubernetes | ⚠️ Prematuro | Docker Compose (Phase 1) | Medio | Deferir a Phase 2 |
| Terraform | ✅ Sí | — | Medio | Mantener |
| GitHub Actions | ✅ Sí | — | Bajo | Mantener |
| OpenTelemetry | ✅ Sí | — | Bajo | Mantener |

## 2.24 Preparación para Microservicios

### Evalación de extracción futura

| Módulo | Facilidad de Extracción | Riesgo | Notas |
|--------|------------------------|--------|-------|
| IAM | **Media** | Alto | Identidad compartida; extracción requiere API contract estable |
| Organizations | **Alta** | Bajo | Bounded context claro; pocos eventos salientes |
| Devices | **Media** | Medio | Dependencia de telemetry y alarms |
| Telemetry | **Alta** | Bajo | Alto volumen; natural candidato a extracción |
| Alarms | **Media** | Medio | Dependencia de telemetry y devices |
| Commands | **Media** | Medio | Dependencia de devices y adapters |
| Incidents | **Alta** | Bajo | Bounded context claro; depende de alarms |
| Automation | **Media** | Medio | Dependencia de múltiples módulos para activities |
| Maps | **Alta** | Bajo | Independiente; usa eventos de devices |
| Notifications | **Alta** | Bajo | Independiente; consume eventos |
| Reports | **Alta** | Bajo | Independiente; consume datos |
| Digital Twin | **Baja** | Alto | Dependencia de múltiples módulos; alto acoplamiento |
| Configuration | **Alta** | Bajo | Independiente; solo lectura por otros módulos |
| Observability | **Alta** | Bajo | Facade; no tiene estado propio |
| AI | **Media** | Medio | Independiente pero depende de datos de otros módulos |
| Plugins | **Baja** | Alto | Acoplamiento excesivo con todos los módulos |

**Conclusión:** El dominio está razonablemente preparado para extracción. Los módulos con mayor riesgo son Digital Twin y Plugins, que deberían reestructurarse antes de la extracción.

## 2.25 Preparación para Microservicios — Validación

✅ Los bounded contexts están bien definidos
✅ Cada módulo tiene su propio schema de BD
✅ La comunicación es primariamente vía eventos
✅ Las interfaces públicas son explícitas
⚠️ El módulo Plugins tiene demasiadas dependencias (requiere reestructuración)
⚠️ El módulo AI tiene demasiadas responsabilidades (requiere división)
⚠️ Falta definir qué eventos son synchronous vs. async
⚠️ No hay definición de consistency boundaries entre módulos

---

# 3. RIESGOS

| ID | Riesgo | Impacto | Probabilidad | Mitigación | Prioridad |
|----|--------|---------|-------------|-----------|-----------|
| R-01 | Team capacity < scope de Phase 1 | Crítica | Alta | Reducir scope; priorizar MVP | **P0** |
| R-02 | Plugin sandbox compromete seguridad | Crítica | Media | Process-level isolation; WASM sandbox | **P0** |
| R-03 | Sin DR plan causa pérdida de datos | Crítica | Baja | Definir RTO/RPO; implementar failover | **P0** |
| R-04 | Event store crece sin control | Alta | Alta | Particionar por tiempo; retención automática | **P1** |
| R-05 | Over-engineering retrasa entrega | Alta | Alta | Reducir protocolos; simplificar AI framework | **P1** |
| R-06 | Migración multi-tenant imposible | Alta | Media | Definir estrategia de migración entre niveles | **P1** |
| R-07 | Costos AI incontrolables | Alta | Media | Hard limits; cost caps por tenant | **P1** |
| R-08 | Workflow state perdido en restart | Alta | Media | Persistir en PostgreSQL, no Redis | **P1** |
| R-09 | Elasticsearch innecesario en Phase 1 | Media | Alta | Deferir a Phase 2; usar PG FTS | **P2** |
| R-10 | Complejidad operativa excesiva | Media | Alta | Empezar con Docker Compose; Kubernetes después | **P2** |
| R-11 | API versioning GraphQL no definido | Media | Media | Definir strategy antes de Phase 2 | **P2** |
| R-12 | Cache invalidation inexistente | Media | Alta | Implementar via eventos | **P2** |

---

# 4. RECOMENDACIONES

## 4.1 Recomendaciones Críticas (Implementar antes de código)

1. **Reducir scope de Phase 1** a MVP: IAM + Organizations + Devices + Telemetry (básico) + REST API + Dashboard (básico). Todo lo demás va a Phase 2+.

2. **Definir DR plan** con RTO (<4h), RPO (<1h), procedimientos de failover, y runbooks.

3. **Rediseñar plugin sandbox** con process-level isolation o WASM. No usar `AssemblyLoadContext` como única barrera de seguridad.

4. **Definir migración multi-tenant** entre niveles de aislamiento (Shared → Schema-Bound → Dedicated).

5. **Consolidar eventos** a ~40-50 esenciales. Eliminar eventos CRUD genéricos sin consumidores.

## 4.2 Recomendaciones Importantes (Implementar en Phase 1)

6. **Deferir Elasticsearch** a Phase 2. Usar PostgreSQL FTS para Phase 1.

7. **Deferir TimescaleDB** a Phase 2. Empezar con PostgreSQL puro para telemetría inicial.

8. **Deferir Kubernetes** a Phase 2. Usar Docker Compose para desarrollo y staging inicial.

9. **Reducir protocolos API** a REST + MQTT para Phase 1.

10. **Reducir proveedores AI** a 2-3 para Phase 1 (OpenAI + Ollama).

11. **Implementar cache invalidation** via eventos para Redis.

12. **Implementar hard limits de costos AI** por tenant.

## 4.3 Recomendaciones de Mejora (Implementar en Phase 1-2)

13. **Particionar event_store** por tiempo desde el inicio.

14. **Definir SLOs por módulo**, no solo globales.

15. **Implementar rate limiting por tenant** además de por cliente.

16. **Documentar read replica strategy** y lag monitoring.

17. **Agregar capacity planning** por fase.

18. **Definir workflow state persistence** claramente (PostgreSQL, no Redis).

---

# 5. MEJORAS PRIORITARIAS

| # | Mejora | Esfuerzo | Impacto | Prioridad |
|---|--------|----------|---------|-----------|
| 1 | Reducir scope Phase 1 a MVP | Bajo | Crítico | **P0** |
| 2 | Definir DR plan (RTO/RPO) | Bajo | Crítico | **P0** |
| 3 | Rediseñar plugin sandbox | Alto | Crítico | **P0** |
| 4 | Definir migración multi-tenant | Medio | Alto | **P1** |
| 5 | Consolidar eventos a ~50 | Medio | Alto | **P1** |
| 6 | Deferir Elasticsearch/TimescaleDB | Bajo | Alto | **P1** |
| 7 | Reducir protocolos API a 2-3 | Bajo | Alto | **P1** |
| 8 | Implementar cache invalidation | Medio | Alto | **P1** |
| 9 | AI cost hard limits | Bajo | Alto | **P1** |
| 10 | Particionar event_store | Medio | Alto | **P1** |

---

# 6. QUICK WINS

| # | Quick Win | Esfuerzo | Impacto |
|---|-----------|----------|---------|
| 1 | Corregir SQL injection en TenantInterceptor | 30 min | Alto |
| 2 | Agregar RTO/RPO a DR section | 1 hora | Alto |
| 3 | Corregir inconsistencias de eventos entre capítulos | 2 horas | Medio |
| 4 | Agregar capacity planning por fase | 2 horas | Medio |
| 5 | Definir SLOs por módulo | 2 horas | Medio |
| 6 | Implementar WebSocket backoff en frontend | 1 hora | Bajo |
| 7 | Agregar audience validation a JWT | 2 horas | Medio |
| 8 | Documentar database migration en CI/CD | 1 hora | Alto |

---

# 7. DECISIONES QUE DEBEN PLANTEARSE

| # | Decisión Actual | Problema | Alternativa Recomendada | ADR Necesario |
|---|----------------|----------|------------------------|---------------|
| 1 | 7 protocolos API desde Phase 1 | Over-engineering; equipo pequeño | REST + MQTT para Phase 1 | ADR-004 |
| 2 | 9 proveedores AI | Complejidad; costos | 2-3 proveedores para Phase 1 | ADR-005 |
| 3 | Plugin sandbox vía AssemblyLoadContext | Seguridad insuficiente | Process-level isolation o WASM | ADR-006 |
| 4 | Elasticsearch desde Phase 1 | Complejidad operativa innecesaria | PostgreSQL FTS para Phase 1 | ADR-007 |
| 5 | Kubernetes desde Phase 1 | Complejidad operativa innecesaria | Docker Compose para Phase 1 | ADR-008 |
| 6 | 84 eventos desde Phase 1 | Mantenimiento excesivo | ~40-50 eventos esenciales | ADR-009 |

---

# 8. ASPECTOS SOBRESALIENTES

1. **Calidad del domain model**: La modelación del dominio con DDD es exhaustiva y bien pensada. Los bounded contexts, agregados, value objects, y eventos de dominio están correctamente identificados.

2. **Seguridad integral**: El modelo de seguridad (RBAC + ABAC + MFA + Passkeys + API Keys + Audit) es robusto y cumple con estándares enterprise.

3. **Event catalog completo**: La documentación de ~84 eventos con productores, consumidores, payloads, e idempotencia es excepcionalmente detallada.

4. **Strategy de persistencia clara**: La justificación para cada tecnología de persistencia es sólida y bien razonada.

5. **Quality gates definidos**: Los 6 quality gates con métricas específicas proporcionan un marco claro para mantener calidad.

6. **C4 model documentado**: Los diagramas System Context, Container, Component, y Dynamic proporcionan una visión completa de la arquitectura.

7. **Roadmap realista**: Las fases con criterios de aceptación y dependencias claras son bien pensadas.

8. **Coding standards completos**: Naming, testing, logging, API standards, y git conventions están bien definidos.

---

# 9. CHECKLIST DE CUMPLIMIENTO

| # | Criterio | Estado | Notas |
|---|----------|--------|-------|
| 1 | Arquitectura claramente definida | ✅ | Modular Monolith con Clean Architecture |
| 2 | Domain model completo | ✅ | DDD con bounded contexts, aggregates, events |
| 3 | Tecnologías justificadas | ✅ | Cada elección con pros/cons |
| 4 | Seguridad integral | ✅ | RBAC+ABAC, MFA, encryption, audit |
| 5 | API strategy definida | ⚠️ | Excesivamente ambiciosa; reducir |
| 6 | Persistencia estrategia clara | ⚠️ | Demasiadas tecnologías para Phase 1 |
| 7 | Event-driven architecture | ✅ | Catálogo exhaustivo |
| 8 | Multi-tenant soporte | ⚠️ | Falta migración entre niveles |
| 9 | Observabilidad by default | ✅ | OpenTelemetry + Grafana |
| 10 | CI/CD pipeline | ✅ | GitHub Actions con quality gates |
| 11 | Testing strategy | ✅ | Unit, integration, architecture tests |
| 12 | Documentation | ✅ | Handbook completo + ADRs |
| 13 | DR/BC plan | ❌ | No definido |
| 14 | Capacity planning | ❌ | No definido |
| 15 | Plugin framework seguro | ❌ | Sandbox insuficiente |
| 16 | Phase 1 scope realista | ❌ | Excesivo para equipo pequeño |
| 17 | Cost estimation | ❌ | No definido |
| 18 | Team structure | ❌ | No definido |

**Cumplimiento: 11/18 (61%)**

---

# 10. DICTAMEN FINAL

## ⚠️ APROBADO CON OBSERVACIONES

### Justificación

La arquitectura de ETOP es **fundamentalmente sólida**. Los patrones elegidos (Modular Monolith, Clean Architecture, DDD, Event-Driven) son apropiados para el dominio y los requisitos. La documentación es de calidad excepcional.

Sin embargo, existen **6 decisiones que deben replantearse** y **8 gaps críticos** que impiden que el desarrollo comience de forma segura:

### Bloqueadores (Resolver antes de código)

1. **Scope de Phase 1 reducido a MVP** — El scope actual es inviable para el equipo
2. **Plugin sandbox rediseñado** — El actual no cumple requisitos de seguridad
3. **DR plan definido** — RTO/RPO y procedimientos obligatorios
4. **Migración multi-tenant definida** — Sin esto, el modelo de negocio es inviable

### Observaciones (Resolver en Phase 1)

5. **Deferir Elasticsearch, TimescaleDB, Kubernetes** a Phase 2
6. **Reducir protocolos API** a REST + MQTT
7. **Consolidar eventos** a ~50 esenciales
8. **Implementar cache invalidation** para Redis

### Condiciones de Aprobación

La aprobación está condicionada a:

1. Crear ADRs para las 6 decisiones que deben replantearse
2. Actualizar el handbook con las correcciones identificadas
3. Revisión del handbook actualizado por el ARB
4. El desarrollo NO comenzará hasta que los 4 bloqueadores estén resueltos

### Valoración General

| Aspecto | Calificación (1-5) |
|---------|-------------------|
| Amplitud de cobertura | ⭐⭐⭐⭐⭐ (5/5) |
| Profundidad técnica | ⭐⭐⭐⭐ (4/5) |
| Consistencia interna | ⭐⭐⭐ (3/5) |
| Realismo práctico | ⭐⭐⭐ (3/5) |
| Seguridad | ⭐⭐⭐⭐ (4/5) |
| Escalabilidad | ⭐⭐⭐⭐ (4/5) |
| Mantenibilidad | ⭐⭐⭐⭐ (4/5) |
| Documentación | ⭐⭐⭐⭐⭐ (5/5) |

**Promedio: 3.75/5** — Muy bueno, pero con espacio para mejora significativa en consistencia y realismo práctico.

---

*Informe generado por el Architecture Review Board*
*Fecha: 2026-07-13*
*Próxima revisión: Tras corrección de bloqueadores*
