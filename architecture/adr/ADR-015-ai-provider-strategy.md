# ADR-015: AI Provider Strategy by Phase

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-010 |

## Context

The original plan included 9 AI providers from Phase 1. Each provider requires implementation, testing, and maintenance. For a 3-5 person team, maintaining 9 provider integrations alongside core platform development is unsustainable.

## Decision

### Phased Provider Delivery

| Phase | Providers | Use Case |
|-------|-----------|----------|
| Phase 1 | OpenAI + Ollama | Cloud AI + Local/Dev AI |
| Phase 2 | + Gemini | Google ecosystem |
| Phase 3 | + Claude | Premium alternative |
| Phase 4 | + Azure OpenAI | Enterprise compliance |
| Phase 5 | + Bedrock, Vertex AI, DeepSeek, Mistral | Complete coverage |

### Provider Responsibilities

| Provider | Role | Data Sensitivity |
|----------|------|-----------------|
| OpenAI (GPT-4o) | Production analytics, alarm correlation, RCA | Non-sensitive only |
| Ollama (Llama 3) | Development, testing, data-sensitive scenarios | All data (local) |
| Gemini | Google ecosystem integrations | Non-sensitive only |

### Interface Contract

```csharp
public interface IAiProvider
{
    string Name { get; }
    bool IsAvailable { get; }
    
    Task<AiResponse> CompleteAsync(
        AiRequest request,
        CancellationToken ct = default);
    
    IAsyncEnumerable<AiChunk> StreamAsync(
        AiRequest request,
        CancellationToken ct = default);
    
    Task<AiUsage> GetUsageAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct = default);
}
```

All 9 planned providers implement this interface. No provider-specific code leaks into business logic.

## Alternatives Considered

### Option A: All 9 Providers from Phase 1
- **Pros:** Full coverage from day 1
- **Cons:** 9 implementations × 2 sprints each = 18 sprints; maintenance burden
- **Decision:** Rejected

### Option B: OpenAI + Ollama for Phase 1 ✅
- **Pros:** 4 sprints; covers cloud + local; most use cases
- **Cons:** No Google/Enterprise providers until Phase 2-4
- **Decision:** Accepted

### Option C: Ollama Only
- **Pros:** No API costs; full data privacy
- **Cons:** Limited capability; no production-grade analytics
- **Decision:** Rejected — OpenAI required for production analytics

## Consequences

### Positive
- 78% reduction in provider implementation work (4 sprints vs 18)
- Clear provider roadmap for stakeholders
- OpenAI covers primary production use case
- Ollama covers development and data-sensitive scenarios
- Interface supports all 9 providers without changes

### Negative
- No Google ecosystem integration until Phase 2
- No enterprise compliance (Azure OpenAI) until Phase 4
- Limited provider fallback options in Phase 1

### Neutral
- Provider configuration simplified for Phase 1
- Cost tracking implemented from Phase 1

## Compliance

- All providers must implement `IAiProvider`
- Provider-specific code confined to adapter classes
- Configuration loaded from `appsettings.json` per environment
- Provider health checks required
- Cost tracking required for all providers
