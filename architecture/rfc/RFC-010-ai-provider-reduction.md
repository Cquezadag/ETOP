# RFC-010: AI Provider Reduction for Phase 1

| Field | Value |
|-------|-------|
| RFC ID | RFC-010 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-01, H-36, H-37, R-07 |

---

## Problema

El framework AI define soporte para 9 proveedores (OpenAI, Gemini, Claude, DeepSeek, Mantinel, Ollama, Azure OpenAI, Bedrock, Vertex AI) desde Phase 1. Cada proveedor requiere: implementación del adaptador, testing, documentación, rate limiting, cost tracking, y manejo de errores. Esto es excesivo para la fase inicial.

## Contexto

### Proveedores Actuales

| Proveedor | Complejidad | Costo API | Notas |
|-----------|------------|-----------|-------|
| OpenAI | Baja | $$ | GPT-4o, GPT-4o-mini |
| Gemini | Baja | $ | Gemini 2.0 Flash |
| Claude | Baja | $$$ | Claude 3.5 Sonnet |
| DeepSeek | Baja | $ | DeepSeek-V3 |
| Mistral | Baja | $$ | Mistral Large |
| Ollama | Media | Gratis | Local inference |
| Azure OpenAI | Media | $$$ | Enterprise |
| Bedrock | Alta | $$$ | AWS managed |
| Vertex AI | Alta | $$$ | GCP managed |

### Carga de Trabajo por Proveedor

| Proveedor | Implementación | Testing | Mantenimiento |
|-----------|---------------|---------|---------------|
| OpenAI | 1 sprint | 0.5 sprint | Continuo |
| Gemini | 0.5 sprint | 0.5 sprint | Continuo |
| Claude | 0.5 sprint | 0.5 sprint | Continuo |
| DeepSeek | 0.5 sprint | 0.5 sprint | Continuo |
| Mistral | 0.5 sprint | 0.5 sprint | Continuo |
| Ollama | 1 sprint | 0.5 sprint | Continuo |
| Azure OpenAI | 1 sprint | 0.5 sprint | Continuo |
| Bedrock | 1.5 sprints | 0.5 sprint | Continuo |
| Vertex AI | 1.5 sprints | 0.5 sprint | Continuo |
| **Total** | **7-8 sprints** | **4.5 sprints** | — |

## Motivación

1. **Velocidad** — Menos proveedores = más rápido al mercado
2. **Costos** — Desarrollo y testing de proveedores cuesta
3. **Mantenimiento** — APIs de proveedores cambian frecuentemente
4. **Enfoque** — Mejor 2 proveedores bien implementados que 9 mediocres

## Alternativas Evaluadas

### Opción A: 9 proveedores desde Phase 1 (actual)
- **Descripción:** Implementar todos los proveedores
- **Pros:** Máxima flexibilidad desde el día 1
- **Contras:** Excesivo desarrollo y mantenimiento

### Opción B: 2 proveedores para Phase 1 ✅ Recomendada
- **Descripción:** OpenAI (cloud) + Ollama (local) para Phase 1
- **Pros:** Cubre cloud y local; simple; bajo costo
- **Contras:** Sin alternativas cloud multi-provider

### Opción C: 1 proveedor para Phase 1
- **Descripción:** Solo OpenAI
- **Pros:** Máxima simplicidad
- **Contras:** Vendor lock-in; sin alternativa local

## Proveedores Propuestos por Phase

| Phase | Proveedores | Justificación |
|-------|-----------|---------------|
| Phase 1 | OpenAI + Ollama | Cloud + Local |
| Phase 2 | + Gemini | Multi-cloud |
| Phase 3 | + Claude | Alternativa premium |
| Phase 4 | + Azure OpenAI | Enterprise |
| Phase 5 | + Bedrock + Vertex AI + DeepSeek + Mistral | Completo |

## Opción B — Detalle

### OpenAI (Cloud)
- **Modelos:** GPT-4o (principal), GPT-4o-mini (rápido/barato)
- **Uso:** Análisis complejo, root cause analysis, reportes
- **API Key:** Requerida
- **Costo estimado:** $100-500/mes

### Ollama (Local)
- **Modelos:** Llama 3 (principal), Mistral (alternativa)
- **Uso:** Desarrollo, testing, datos sensibles
- **API Key:** No requerida
- **Costo:** Gratis (hardware local)

### Abstracción (sin cambios)

```csharp
// La interfaz IAiProvider no cambia
public interface IAiProvider
{
    string ProviderId { get; }
    Task<AiResponse> CompleteAsync(AiRequest request, CancellationToken ct);
    IAsyncEnumerable<AiStreamChunk> StreamAsync(AiRequest request, CancellationToken ct);
}
```

Los proveedores futuros se agregan implementando `IAiProvider` sin modificar el core.

## Pro y Contras

### OpenAI + Ollama — Pros
- Cloud + Local cubre la mayoría de use cases
- OpenAI tiene la mejor calidad para análisis complejo
- Ollama es gratis y funciona offline
- testing con Ollama no tiene costo
- Desarrollo rápido (2 proveedores vs 9)

### OpenAI + Ollama — Contras
- Sin alternativa cloud multi-provider
- Ollama requiere hardware local (GPU recomendada)
- Sin soporte enterprise (Azure OpenAI)
- Sin fallback automático entre cloud providers

### Mitigación

| Limitación | Mitigación |
|-----------|-----------|
| Sin multi-cloud | Agregar Gemini en Phase 2 |
| Sin Azure | Agregar Azure OpenAI en Phase 3 |
| Sin fallback | Implementar fallback manual primero |

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| OpenAI API cambia | Media | Medio | Abstract layer; testing |
| OpenAI rate limit | Media | Bajo | Ollama como fallback |
| Ollama performance insuficiente | Media | Bajo | Hardware adecuado |
| Clientes requieren otros providers | Baja | Medio | Roadmap de providers |

## Impacto

| Área | Impacto |
|------|---------|
| Desarrollo | -75% (2 vs 9 providers) |
| Testing | -55% |
| Mantenimiento | -80% |
| Costos API Phase 1 | $100-500/mes (solo OpenAI) |
| Flexibilidad | Reducida temporalmente |

## Costos

| Concepto | 9 Providers | 2 Providers |
|----------|------------|-------------|
| Desarrollo | 350-450 horas | 80-120 horas |
| Testing | 180-220 horas | 40-60 horas |
| Mantenimiento anual | 200-300 horas | 40-60 horas |
| **Total Phase 1** | **730-970 horas** | **160-240 horas** |

**Ahorro: 570-730 horas**

## Compatibilidad

- **Interface:** `IAiProvider` no cambia
- **Configuration:** Se simplifica (2 providers vs 9)
- **Cost tracking:** Se mantiene pero con menos providers
- **Fallback:** Se implementa entre OpenAI y Ollama primero

## Plan de Migración

No hay migración — se reduce el scope antes del código.

### Phase 1: OpenAI + Ollama
1. Implementar `OpenAiProvider`
2. Implementar `OllamaProvider`
3. Configurar fallback chain: OpenAI → Ollama
4. Implementar cost tracking para ambos
5. Testing con ambos

### Phase 2: + Gemini
1. Implementar `GeminiProvider`
2. Agregar a fallback chain
3. Testing

### Phase 3+: + Claude, Azure, etc.
1. Implementar providers uno por uno
2. Agregar a fallback chain
3. Testing

## Recomendación

**Implementar Opción B: OpenAI + Ollama para Phase 1.**

Esta combinación cubre cloud y local con la menor complejidad. Los proveedores adicionales se agregan en fases posteriores cuando hay demanda real.

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR pendiente:** ADR-015 — AI Provider Strategy by Phase
