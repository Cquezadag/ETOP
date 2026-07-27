# RFC-006: API Protocol Reduction for Phase 1

| Field | Value |
|-------|-------|
| RFC ID | RFC-006 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-41, H-01 |

---

## Problema

El handbook define 7 protocolos API (REST, GraphQL, gRPC, WebSocket, MQTT, Webhooks, SSE) desde Phase 1. Cada protocolo requiere: implementación, testing, documentación, monitoreo, y mantenimiento. Para un equipo de 3-5 personas, esto es inviable.

## Contexto

### Protocolos Definidos

| Protocol | Use Case | Complejidad |
|----------|----------|------------|
| REST | CRUD, web clients | Baja |
| GraphQL | Flexible queries, mobile | Alta |
| gRPC | Service-to-service | Media |
| WebSocket | Real-time dashboard | Media |
| MQTT | Device communication | Media |
| Webhooks | Outbound integrations | Baja |
| SSE | Server-sent events | Baja |

### Carga de Trabajo por Protocolo

| Protocolo | Implementación | Testing | Documentación | Mantenimiento |
|-----------|---------------|---------|---------------|---------------|
| REST | 2-3 sprints | 1 sprint | 0.5 sprint | Continuo |
| GraphQL | 2-3 sprints | 1 sprint | 1 sprint | Continuo |
| gRPC | 1-2 sprints | 0.5 sprint | 0.5 sprint | Continuo |
| WebSocket | 1-2 sprints | 0.5 sprint | 0.5 sprint | Continuo |
| MQTT | 1-2 sprints | 0.5 sprint | 0.5 sprint | Continuo |
| Webhooks | 0.5-1 sprint | 0.5 sprint | 0.5 sprint | Continuo |
| SSE | 0.5-1 sprint | 0.5 sprint | 0.5 sprint | Continuo |
| **Total** | **8-14 sprints** | **4-5 sprints** | **3.5-4 sprints** | — |

Esto es ~16-23 sprints solo para APIs, sin contar módulos de dominio.

## Motivación

1. **Velocidad de entrega** — Menos protocolos = más rápido al mercado
2. **Calidad** — Menos protocolos = más testing por protocolo
3. **Mantenibilidad** — Menos código = menos bugs
4. **Consistencia** — Un protocolo bien implementado胜 a siete mal implementados

## Alternativas Evaluadas

### Opción A: 7 protocolos desde Phase 1 (actual)
- **Descripción:** Implementar todo desde el inicio
- **Pros:** Cobertura completa desde el día 1
- **Contras:** Inviable para el equipo; calidad comprometida

### Opción B: REST + MQTT para Phase 1 ✅ Recomendada
- **Descripción:** REST para web/mobile clients; MQTT para devices
- **Pros:** Cubre 90% de use cases iniciales; simple
- **Contras:** Sin real-time para dashboards; sin GraphQL para mobile

### Opción C: REST + WebSocket para Phase 1
- **Descripción:** REST para CRUD; WebSocket para real-time
- **Pros:** REST completo + real-time en dashboards
- **Contras:** Sin MQTT para devices (requiere adaptador HTTP para devices)

### Opción D: REST only para Phase 1
- **Descripción:** Solo REST; todo lo demás se agrega después
- **Pros:** Máxima simplicidad
- **Contras:** Sin MQTT para devices; sin real-time

## Roadmap Propuesto

| Phase | Protocolos | Justificación |
|-------|-----------|---------------|
| Phase 1 | REST + MQTT | CRUD + device communication |
| Phase 2 | + WebSocket | Real-time dashboards |
| Phase 3 | + Webhooks | Outbound integrations |
| Phase 4 | + GraphQL | Mobile optimization |
| Phase 5 | + gRPC + SSE | Service-to-service + streaming |

## Pro y Contras

### Opción B (REST + MQTT) — Pros
- REST cubre: CRUD, dashboards, mobile (polling), integraciones
- MQTT cubre: comunicación con dispositivos
- Combinación cubre ~90% de use cases de Phase 1
- Menor complejidad de testing y mantenimiento
- Equipo puede enfocarse en calidad

### Opción B — Contras
- Sin real-time para dashboards (usar polling cada 5-10s)
- Sin GraphQL para mobile (REST con field selection)
- Webhooks no disponibles para integraciones outbound
- gRPC no disponible para service-to-service

### Mitigaciones

| Limitación | Mitigación |
|-----------|-----------|
| Sin real-time | Polling cada 5-10s; agregar WebSocket en Phase 2 |
| Sin GraphQL | REST con `fields` parameter; agregar en Phase 4 |
| Sin Webhooks | Polling para integraciones; agregar en Phase 3 |
| Sin gRPC | REST para service-to-service (aceptable en monolith) |

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Clientes necesitan real-time desde Phase 1 | Media | Medio | Polling como workaround; WebSocket en Phase 2 |
| Devices requieren MQTT específico | Baja | Bajo | MQTT adapter con HTTP fallback |
| Integraciones requieren Webhooks | Media | Medio | API polling; Webhooks en Phase 3 |

## Impacto

| Área | Impacto |
|------|---------|
| Velocidad de entrega | +40% más rápido |
| Calidad por protocolo | Significativamente mejor |
| Complejidad | -60% menos código de API |
| Testing | -50% menos tests de API |
| Documentación | -50% menos docs de API |

## Costos

| Concepto | Ahorro Estimado |
|----------|----------------|
| Desarrollo API | ~400-600 horas ahorradas |
| Testing API | ~150-200 horas ahorradas |
| Documentación API | ~80-120 horas ahorradas |
| **Total ahorro** | **630-920 horas** |

## Compatibilidad

- **REST:** Compatible con cualquier cliente; es el protocolo base
- **MQTT:** Compatible con dispositivos; es el protocolo estándar para IoT
- **Futuro:** Los protocolos eliminados se agregarán sin breaking changes

## Plan de Migración

No hay migración — los protocolos se agregan progresivamente.

### Phase 1: REST + MQTT
- REST: ASP.NET Core controllers con OpenAPI
- MQTT: Mosquitto broker con adapter host

### Phase 2: + WebSocket
- WebSocket: SignalR para real-time

### Phase 3: + Webhooks
- Webhooks: Outbound HTTP con HMAC signing

### Phase 4: + GraphQL
- GraphQL: HotChocolate o StrawberryShake

### Phase 5: + gRPC + SSE
- gRPC: ASP.NET Core gRPC services
- SSE: Server-Sent Events middleware

## Recomendación

**Implementar Opción B: REST + MQTT para Phase 1.**

Esta combinación cubre el 90% de los use cases iniciales con la menor complejidad. Los protocolos adicionales se agregan en fases posteriores cuando hay demanda real y capacidad del equipo.

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR pendiente:** ADR-013 — API Protocol Strategy by Phase
