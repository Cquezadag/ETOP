# RFC-015: Multi-Protocol API Complexity Reduction

| Field | Value |
|-------|-------|
| RFC ID | RFC-015 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-41, H-42 |

---

## Problema

El soporte simultáneo de 7 protocolos API (REST, GraphQL, gRPC, WebSocket, MQTT, Webhooks, SSE) genera complejidad de implementación, testing, documentación, y mantenimiento que excede la capacidad del equipo.

## Contexto

### Análisis de Uso por Protocolo

| Protocolo | Uso en Phase 1 | Consumidores | Alternativa |
|-----------|---------------|-------------|-----------|
| REST | CRUD completo | Web dashboard, mobile, integraciones | Ninguna (esencial) |
| GraphQL | Queries flexibles | Mobile app (futura) | REST con `fields` param |
| gRPC | Service-to-service | No aplica (monolith) | Method calls directas |
| WebSocket | Real-time | Dashboard (futuro) | Polling (5-10s) |
| MQTT | Device communication | Dispositivos IoT | HTTP adapter |
| Webhooks | Outbound integrations | Sistemas externos | Polling |
| SSE | Server events | Monitoring (futuro) | Polling |

### Complejidad por Protocolo

| Protocolo | Implementación | Testing | Doc | Mantenimiento | Total |
|-----------|---------------|---------|-----|---------------|-------|
| REST | 2-3 sprints | 1 sprint | 0.5 | Continuo | ~4 sprints |
| GraphQL | 2-3 sprints | 1 sprint | 1 | Continuo | ~5 sprints |
| gRPC | 1-2 sprints | 0.5 | 0.5 | Continuo | ~3 sprints |
| WebSocket | 1-2 sprints | 0.5 | 0.5 | Continuo | ~3 sprints |
| MQTT | 1-2 sprints | 0.5 | 0.5 | Continuo | ~3 sprints |
| Webhooks | 0.5-1 sprint | 0.5 | 0.5 | Continuo | ~2 sprints |
| SSE | 0.5-1 sprint | 0.5 | 0.5 | Continuo | ~2 sprints |
| **Total** | — | — | — | — | **~22 sprints** |

22 sprints solo para APIs = 44 semanas = 11 meses. Esto es más que toda Phase 1.

## Motivación

1. **Velocidad** — Menos protocolos = más rápido al mercado
2. **Calidad** — Menos protocolos = más testing por protocolo
3. **Mantenibilidad** — Menos código = menos bugs
4. **Consistencia** — Mejor un protocolo bien implementado que siete mediocres

## Alternativas Evaluadas

### Opción A: 7 protocolos (actual)
- **Descripción:** Todos los protocolos desde Phase 1
- **Pros:** Cobertura completa
- **Contras:** 22 sprints; inviable

### Opción B: REST + MQTT (Recomendada)
- **Descripción:** REST para aplicaciones; MQTT para dispositivos
- **Pros:** ~7 sprints; cubre 90% de use cases
- **Contras:** Sin real-time; sin GraphQL

### Opción C: REST + WebSocket
- **Descripción:** REST para CRUD; WebSocket para real-time
- **Pros:** ~7 sprints; real-time incluido
- **Contras:** Sin MQTT para devices

### Opción D: REST only
- **Descripción:** Solo REST; todo lo demás se agrega después
- **Pros:** ~4 sprints; máxima simplicidad
- **Contras:** Sin MQTT; sin real-time

## Roadmap Propuesto

| Phase | Protocolos | Sprints | Justificación |
|-------|-----------|---------|---------------|
| Phase 1 | REST + MQTT | ~7 | Core functionality |
| Phase 2 | + WebSocket | ~3 | Real-time dashboards |
| Phase 3 | + Webhooks | ~2 | Outbound integrations |
| Phase 4 | + GraphQL | ~5 | Mobile optimization |
| Phase 5 | + gRPC + SSE | ~5 | Service-to-service + streaming |

**Total distribuido:** 22 sprints over 5 phases = ~4.4 sprints/phase (manejable)

## Opción B — Detalle

### REST (ASP.NET Core)

```csharp
[ApiController]
[Route("api/v1/[controller]")]
public class DevicesController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<DeviceDto>>> ListDevices(
        [FromQuery] DeviceFilter filter,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        // ...
    }
    
    [HttpGet("{id}")]
    public async Task<ActionResult<DeviceDto>> GetDevice(Guid id)
    {
        // ...
    }
    
    [HttpPost]
    public async Task<ActionResult<DeviceDto>> RegisterDevice(
        [FromBody] RegisterDeviceCommand command)
    {
        // ...
    }
}
```

### MQTT (Mosquitto + Adapter Host)

```csharp
// MQTT topic structure
// etop/{tenantId}/{deviceId}/telemetry
// etop/{tenantId}/{deviceId}/command
// etop/{tenantId}/{deviceId}/response

public class MqttTelemetryHandler
{
    public async Task HandleTelemetryAsync(string topic, byte[] payload)
    {
        var parts = topic.Split('/');
        var tenantId = parts[1];
        var deviceId = parts[2];
        
        var telemetry = JsonSerializer.Deserialize<TelemetryPayload>(payload);
        
        await _telemetryService.IngestAsync(tenantId, deviceId, telemetry);
    }
}
```

### Sin GraphQL (temporal)

Para mobile en Phase 1, usar REST con `fields` parameter:

```
GET /api/v1/devices?fields=id,name,status,healthScore
```

### Sin WebSocket (temporal)

Para real-time en Phase 1, usar polling:

```typescript
// Polling cada 5-10 segundos
useEffect(() => {
    const interval = setInterval(async () => {
        const status = await api.getDeviceStatus(deviceId);
        setStatus(status);
    }, 5000);
    
    return () => clearInterval(interval);
}, [deviceId]);
```

## Pro y Contras

### REST + MQTT — Pros
- REST cubre: CRUD, dashboards, mobile (polling), integraciones
- MQTT cubre: comunicación con dispositivos (estándar IoT)
- ~7 sprints (vs 22 sprints)
- 68% menos tiempo de desarrollo
- Más testing por protocolo
- Más calidad por protocolo

### REST + MQTT — Contras
- Sin real-time (polling como workaround)
- Sin GraphQL para mobile (REST con fields param)
- Sin Webhooks para integraciones outbound
- Sin gRPC para service-to-service

### Mitigaciones

| Limitación | Mitigación | Phase |
|-----------|-----------|-------|
| Sin real-time | Polling cada 5-10s | +WebSocket en Phase 2 |
| Sin GraphQL | REST con `fields` param | +GraphQL en Phase 4 |
| Sin Webhooks | API polling | +Webhooks en Phase 3 |
| Sin gRPC | REST para monolith | +gRPC en Phase 5 (si microservices) |

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Clientes necesitan real-time | Media | Bajo | Polling workaround; WebSocket en Phase 2 |
| Devices requieren HTTP | Baja | Bajo | MQTT es estándar para IoT |
| Integraciones requieren Webhooks | Media | Bajo | Polling; Webhooks en Phase 3 |

## Impacto

| Área | Impacto |
|------|---------|
| Desarrollo | -68% (7 vs 22 sprints) |
| Calidad | +200% más testing por protocolo |
| Mantenimiento | -68% menos código |
| Documentación | -68% menos docs |
| Time to market | -6 meses |

## Costos

| Concepto | 7 Protocolos | 2 Protocolos |
|----------|-------------|-------------|
| Desarrollo | 880-1100 horas | 280-350 horas |
| Testing | 330-440 horas | 100-150 horas |
| Documentación | 180-220 horas | 60-80 horas |
| **Total** | **1390-1760 horas** | **440-580 horas** |

**Ahorro: 950-1180 horas (68-67%)**

## Compatibilidad

- **REST:** Compatible con cualquier cliente
- **MQTT:** Estándar para dispositivos IoT
- **Futuro:** Protocolos adicionales se agregan sin breaking changes

## Plan de Migración

No hay migración — se reduce scope antes del código.

### Phase 1: REST + MQTT
1. Implementar REST API completa
2. Implementar MQTT broker y handlers
3. Documentar ambos protocolos

### Phase 2: + WebSocket
1. Implementar SignalR para real-time
2. Integrar con dashboard

### Phase 3: + Webhooks
1. Implementar outbound webhooks
2. Agregar HMAC signing

### Phase 4: + GraphQL
1. Implementar GraphQL schema
2. Integrar con mobile

### Phase 5: + gRPC + SSE
1. Implementar gRPC services
2. Implementar SSE endpoints

## Recomendación

**Implementar Opción B: REST + MQTT para Phase 1.**

Esta es la decisión de mayor impacto en la viabilidad del proyecto. Reducir de 7 a 2 protocolos ahorra 950-1180 horas y 6 meses de desarrollo. Los protocolos adicionales se agregan cuando hay demanda real y capacidad del equipo.

## Estado

**Proposed** — Pendiente de aprobación. **Esta es la recomendación de mayor prioridad del ARB.**

## ADR Relacionado

- **ADR pendiente:** ADR-013 — API Protocol Strategy by Phase
