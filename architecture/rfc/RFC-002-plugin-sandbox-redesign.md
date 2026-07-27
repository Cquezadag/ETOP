# RFC-002: Plugin Sandbox Redesign

| Field | Value |
|-------|-------|
| RFC ID | RFC-002 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-16, H-17, H-18, R-02 |

---

## Problema

El sandbox actual para plugins utiliza `AssemblyLoadContext` con `isCollectible: true`, que solo proporciona aislamiento a nivel de ensamblado. No proporciona aislamiento de proceso, límites de recursos, ni verificación real de permisos en runtime. Un plugin malicioso o defectuoso puede comprometer toda la plataforma.

## Contexto

El Plugin Framework (Ch. 9) define:

- Plugins se cargan en `AssemblyLoadContext` separado
- Permisos se declaran en el manifiesto pero no se verifican en runtime
- `IPluginContext` expone `IServiceProvider Services` que puede resolver cualquier servicio
- No hay límites de CPU, memoria, o red para plugins
- No hay aislamiento de proceso

### Vulnerabilidades Identificadas

1. **Acceso a memoria del proceso** — Un plugin puede usar reflection para acceder a objetos en memoria
2. **Bypass de permisos** — `IServiceProvider` permite resolver cualquier servicio registrado
3. **Resource exhaustion** — Un loop infinito puede colapsar la plataforma
4. **Network exfiltration** — Un plugin puede enviar datos a servidores externos
5. **Data access** — Un plugin con permiso `device:read` puede resolver repositorios y escribir

## Motivación

El plugin framework es un componente crítico de extensibilidad. Si el sandbox es inseguro:

1. **Riesgo de seguridad** — Plugins de terceros pueden comprometer datos de clientes
2. **Riesgo de estabilidad** — Plugins defectuosos pueden causar denegación de servicio
3. **Riesgo de compliance** — Auditorías de seguridad fallarán sin aislamiento real
4. **Riesgo de confianza** — Los clientes no instalarán plugins si no confían en el sandbox

## Alternativas Evaluadas

### Opción A: AssemblyLoadContext (actual) + restrictions
- **Descripción:** Mantener el actual pero agregar reflection whitelisting y resource quotas
- **Pros:** Sin cambios arquitectónicos; implementación rápida
- **Contras:** Seguridad débil; un attacker sofisticado puede bypass

### Opción B: Process-level isolation ✅ Recomendada
- **Descripción:** Cada plugin ejecuta en su propio proceso. Comunicación vía IPC (gRPC o named pipes)
- **Pros:** Aislamiento real; resource limits por OS; crash isolation
- **Contras:** Overhead de IPC (~1-5ms); más complejo de implementar

### Opción C: WASM sandbox
- **Descripción:** Plugins compilados a WebAssembly ejecutados en runtime WASM (Wasmtime, Wasmer)
- **Pros:** Aislamiento fuerte; portabilidad; sandbox nativo
- **Contras:** Limitaciones de lenguaje (solo C#, Rust, Go compiled to WASM); ecosistema inmaduro

### Opción D: gVisor/Kata containers
- **Descripción:** Cada plugin ejecuta en micro-VM ligero
- **Pros:** Aislamiento de VM; compatible con cualquier lenguaje
- **Contras:** Overhead significativo (~50-100MB por plugin); complejidad operativa

## Pro y Contras

### Opción B (Process-level) — Pros
- Aislamiento real garantizado por el OS
- Resource limits (CPU, memory) configurables por plugin
- Crash de un plugin no afecta al host
- Permisos verificables en IPC boundary
- Compatible con cualquier lenguaje de plugin

### Opción B — Contras
- Overhead de IPC (~1-5ms por llamada)
- Comunicación más compleja que llamadas directas
- Debugging entre procesos más difícil
- Require manages de procesos (start, stop, restart, health check)
- Memoria adicional por plugin (~20-50MB base)

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Overhead de IPC afecta rendimiento | Media | Medio | Usar gRPC con connection pooling; caching de resultados |
| Complejidad de debugging | Media | Bajo | Tooling dedicado; logging entre procesos |
| Gestión de procesos compleja | Media | Medio | Usar进程管理 existente (Kubernetes sidecar, systemd) |
| Plugins legacy no compatibles | Baja | Bajo | API contract estable; migration guide |

## Impacto

| Área | Impacto |
|------|---------|
| Seguridad | Significativamente mejorada |
| Estabilidad | Crash isolation mejorado |
| Rendimiento | ~1-5ms overhead por llamada a plugin |
| Complejidad | Aumentada (gestión de procesos) |
| Desarrollo | +2-3 sprints para implementación |

## Costos

| Concepto | Costo Estimado |
|----------|---------------|
| Desarrollo del sandbox | 200-300 horas |
| IPC framework | 80-120 horas |
| Process manager | 60-100 horas |
| Testing | 40-60 horas |
| **Total** | **380-580 horas** |

## Compatibilidad

- **Backward compatible:** Sí — la API de plugins (`IPlugin`, `IPluginContext`) no cambia
- **Migration:** Los plugins existentes necesitan recompilarse pero no reescribirse
- **IPC protocol:** Los plugins se comunican vía gRPC, que es eficiente y tipado

## Plan de Migración

### Fase 1: Definición (1 sprint)
- Definir IPC contract (protobuf)
- Definir resource limits configuration
- Definir permission verification middleware

### Fase 2: Core Implementation (2 sprints)
- Implementar process launcher
- Implementar IPC server/client
- Implementar resource monitor

### Fase 3: Integration (1 sprint)
- Integrar con Plugin Lifecycle
- Integrar con Event Bus (plugins pub/sub via IPC)
- Integrar con UI Extension Manager

### Fase 4: Hardening (1 sprint)
- Penetration testing del sandbox
- Resource exhaustion testing
- Performance benchmarking

**Total: 5 sprints (10 semanas)**

## Recomendación

**Implementar Opción B: Process-level isolation con gRPC IPC.**

Comenzar con:
1. Definir el IPC contract en Phase 1 (sin implementar)
2. Implementar el sandbox básico (sin todos los permisos) en Phase 3
3. Agregar resource limits y permission verification en Phase 4

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR-001:** Initial Architecture Decisions — El sandbox actual fue definido como "AssemblyLoadContext"; este RFC propone un cambio de estrategia de aislamiento. Requiere nuevo ADR.
- **ADR pendiente:** ADR-010 — Plugin Sandbox Isolation Strategy
