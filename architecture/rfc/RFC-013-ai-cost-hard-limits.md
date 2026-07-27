# RFC-013: AI Cost Hard Limits

| Field | Value |
|-------|-------|
| RFC ID | RFC-013 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-36, R-07 |

---

## Problema

El framework AI tiene alertas de costos pero no tiene límites duros por defecto. Un prompt mal configurado, un loop infinito, o un ataque podría generar miles de dólares en llamadas a proveedores AI externos.

## Contexto

### Costos Actuales

| Proveedor | Costo por 1K tokens (input) | Costo por 1K tokens (output) | Max diario (sin límite) |
|-----------|---------------------------|-----------------------------|------------------------|
| OpenAI GPT-4o | $0.005 | $0.015 | Ilimitado |
| OpenAI GPT-4o-mini | $0.00015 | $0.0006 | Ilimitado |
| Claude 3.5 Sonnet | $0.003 | $0.015 | Ilimitado |
| Gemini 1.5 Pro | $0.00125 | $0.005 | Ilimitado |

### Escenario de Peor Caso

| Escenario | Requests/día | Tokens/request | Costo/día |
|-----------|-------------|---------------|-----------|
| Loop infinito de prompts | 100,000 | 4,096 | $2,000-5,000 |
| Ataque de prompting | 1,000,000 | 1,000 | $500-1,500 |
| Prompt mal configurado | 10,000 | 10,000 | $500-1,500 |

## Motivación

1. **Protección financiera** — Prevenir facturas inesperadas
2. **Compliance** — Los clientes enterprise requieren cost controls
3. **Confianza** — Los usuarios saben que no pueden generar costos ilimitados
4. **Fair usage** — Prevenir abuso del sistema

## Alternativas Evaluadas

### Opción A: Sin límites (actual)
- **Descripción:** Alertas pero sin hard limits
- **Pros:** Sin restricciones para usuarios legítimos
- **Contras:** Riesgo financiero ilimitado

### Opción B: Hard limits por tenant ✅ Recomendada
- **Descripción:** Límites configurables por tenant con defaults conservadores
- **Pros:** Protección financiera; configurable por tenant
- **Contras:** Puede restringir usuarios legítimos

### Opción C: Hard limits globales
- **Descripción:** Límites globales para todos los tenants
- **Pros:** Simple de implementar
- **Contras:** Un tenant afecta a todos los demás

## Límites Propuestos

### Defaults por Tenant

| Límite | Default | Configurable |
|--------|---------|-------------|
| Costo diario | $10 USD | Sí (admin) |
| Costo mensual | $200 USD | Sí (admin) |
| Requests por hora | 1,000 | Sí (admin) |
| Tokens por request | 100,000 | No (hard limit) |
| Tokens por día | 500,000 | Sí (admin) |
| Prompt size máximo | 50,000 chars | No (hard limit) |

### Niveles de Plan

| Plan | Costo diario | Costo mensual | Requests/hora |
|------|-------------|---------------|---------------|
| Free | $1 | $20 | 100 |
| Starter | $5 | $100 | 500 |
| Professional | $20 | $500 | 2,000 |
| Enterprise | $100 | $2,000 | 10,000 |
| Unlimited | Configurable | Configurable | Configurable |

## Implementación

### Rate Limiter

```csharp
public class AiCostLimiter
{
    private readonly IRedisCache _cache;
    private readonly ITenantContext _tenantContext;
    
    public async Task<bool> IsAllowedAsync(AiRequest request, CancellationToken ct)
    {
        var tenantId = _tenantContext.TenantId;
        var plan = await GetPlanAsync(tenantId);
        
        // Check daily cost
        var dailyCost = await _cache.GetAsync<decimal>($"ai:cost:{tenantId}:daily");
        if (dailyCost >= plan.DailyCostLimit)
        {
            throw new AiCostLimitExceededException("Daily cost limit exceeded");
        }
        
        // Check hourly requests
        var hourlyRequests = await _cache.GetAsync<int>($"ai:requests:{tenantId}:hourly");
        if (hourlyRequests >= plan.HourlyRequestLimit)
        {
            throw new AiRateLimitExceededException("Hourly request limit exceeded");
        }
        
        // Check token limit
        if (request.MaxTokens > plan.MaxTokensPerRequest)
        {
            throw new AiTokenLimitExceededException("Token limit per request exceeded");
        }
        
        return true;
    }
    
    public async Task TrackUsageAsync(string tenantId, decimal cost, int tokens, CancellationToken ct)
    {
        // Increment daily cost
        await _cache.IncrementAsync($"ai:cost:{tenantId}:daily", cost, TimeSpan.FromHours(24));
        
        // Increment hourly requests
        await _cache.IncrementAsync($"ai:requests:{tenantId}:hourly", 1, TimeSpan.FromHours(1));
        
        // Increment daily tokens
        await _cache.IncrementAsync($"ai:tokens:{tenantId}:daily", tokens, TimeSpan.FromHours(24));
        
        // Log for audit
        await LogUsageAsync(tenantId, cost, tokens);
    }
}
```

### Alerting

```yaml
# Cost alerts
- alert: AiDailyCostWarning
  expr: etop_ai_cost_daily > 8  # 80% of $10 limit
  labels:
    severity: warning
    
- alert: AiDailyCostCritical
  expr: etop_ai_cost_daily > 9.5  # 95% of $10 limit
  labels:
    severity: critical
    
- alert: AiHourlyRequestWarning
  expr: etop_ai_requests_hourly > 800  # 80% of 1000 limit
  labels:
    severity: warning
```

### Configuration API

```json
{
  "tenantId": "tenant-123",
  "aiLimits": {
    "dailyCostUsd": 50,
    "monthlyCostUsd": 1000,
    "hourlyRequests": 5000,
    "maxTokensPerRequest": 50000,
    "dailyTokens": 2000000
  }
}
```

## Pro y Contras

### Hard Limits — Pros
- Protección financiera garantizada
- Configurable por tenant (flexibilidad)
- Prevención de abuso
- Cumple requisitos de compliance
- Transparencia para usuarios

### Hard Limits — Contras
- Puede restringir usuarios legítimos
- Requiere configuración inicial
- Complejidad adicional

### Mitigación

| Limitación | Mitigación |
|-----------|-----------|
| Restringe usuarios legítimos | Límites configurables por admin |
| Complejidad | Implementación simple con Redis |
| Configuración | Defaults razonables; override por tenant |

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Límites muy bajos | Media | Bajo | Defaults configurables |
| Límites muy altos | Baja | Medio | Review de config por admin |
| Redis failure = sin limits | Baja | Alto | Fallback a in-memory; fail-closed |

## Impacto

| Área | Impacto |
|------|---------|
| Seguridad financiera | Crítico — previene facturas inesperadas |
| Complejidad | Baja — implementación simple |
| Performance | Negligible — Redis operations |
| Experiencia de usuario | Positiva — transparencia de costos |

## Costos

| Concepto | Costo Estimado |
|----------|---------------|
| Rate limiter implementation | 16 horas |
| Configuration API | 8 horas |
| Alerting | 4 horas |
| Testing | 8 horas |
| Documentation | 4 horas |
| **Total** | **40 horas** |

## Compatibilidad

- **Backward compatible:** Sí — defaults se aplican a tenants existentes
- **API:** Se agrega endpoint de configuración
- **Monitoring:** Se agregan métricas de costos

## Plan de Migración

No hay migración — se implementa desde el inicio.

### Phase 1
1. Implementar rate limiter
2. Configurar defaults
3. Implementar tracking
4. Configurar alerting

### Post-Launch
1. Monitorear uso real
2. Ajustar defaults si es necesario
3. Agregar más granularidad

## Recomendación

**Implementar Opción B: Hard limits por tenant con defaults conservadores.**

La inversión es baja (40 horas) y el impacto en protección financiera es crítico. Los defaults deben ser conservadores ($10/día) y configurables por admin.

## Estado

**Proposed** — Pendiente de aprobación. Debe implementarse antes de Phase 1.

## ADR Relacionado

- **ADR pendiente:** ADR-018 — AI Cost Control Strategy
