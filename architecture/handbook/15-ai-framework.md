# Chapter 15 — AI Framework

> **v2.0 Change**: Phased provider delivery per ADR-015. Phase 1: OpenAI + Ollama only. Cost hard limits enforced per ADR-018 ($5/day default, $100/month, 100K tokens/request hard limit).

## 15.1 Design Goals

The AI Framework provides vendor-agnostic AI/ML capabilities. ETOP must support multiple LLM providers without coupling the core to any specific vendor.

```
┌─────────────────────────────────────────────────────────────────┐
│                        AI MODULE                                  │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                  AI Abstraction Layer                         │ │
│  │                                                              │ │
│  │  ┌──────────────────────────────────────────────────────┐  │ │
│  │  │  IAiProvider Interface                                 │  │ │
│  │  │  • Complete(prompt, options) → Response                │  │ │
│  │  │  • Stream(prompt, options) → AsyncEnumerable          │  │ │
│  │  │  • Embed(text) → Vector                               │  │ │
│  │  │  • GetModels() → Model[]                              │  │ │
│  │  │  • GetUsage() → UsageStats                            │  │ │
│  │  └──────────────────────────────────────────────────────┘  │ │
│  │                                                              │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐     │ │
│  │  │ OpenAI   │ │ Gemini   │ │ Claude   │ │ DeepSeek │     │ │
│  │  │ Provider │ │ Provider │ │ Provider │ │ Provider │     │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘     │ │
│  │                                                              │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐     │ │
│  │  │ Mistral  │ │ Ollama   │ │ Azure    │ │ Bedrock  │     │ │
│  │  │ Provider │ │ Provider │ │ OpenAI   │ │ Provider │     │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘     │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                  AI Services                                  │ │
│  │                                                              │ │
│  │  • Prompt Manager (templates, versioning)                    │ │
│  │  • Context Manager (conversation history)                    │ │
│  │  • Cost Tracker (per-provider, per-tenant)                   │ │
│  │  • Rate Limiter (per-provider quotas)                        │ │
│  │  • Fallback Manager (automatic provider switching)           │ │
│  │  • Cache Layer (semantic caching)                            │ │
│  └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## 15.2 Provider Interface

```csharp
public interface IAiProvider
{
    /// <summary>Provider identifier (e.g., "openai", "gemini").</summary>
    string ProviderId { get; }
    
    /// <summary>Provider display name.</summary>
    string DisplayName { get; }
    
    /// <summary>Available models from this provider.</summary>
    IReadOnlyList<AiModel> GetModels();
    
    /// <summary>Complete a prompt and return full response.</summary>
    Task<AiResponse> CompleteAsync(AiRequest request, CancellationToken ct);
    
    /// <summary>Stream a response token by token.</summary>
    IAsyncEnumerable<AiStreamChunk> StreamAsync(AiRequest request, CancellationToken ct);
    
    /// <summary>Generate an embedding vector for text.</summary>
    Task<AiEmbedding> EmbedAsync(string text, string model, CancellationToken ct);
    
    /// <summary>Get current usage and cost statistics.</summary>
    Task<AiUsageStats> GetUsageAsync(CancellationToken ct);
    
    /// <summary>Check provider health.</summary>
    Task<AiProviderHealth> GetHealthAsync(CancellationToken ct);
}

public record AiRequest
{
    public string Model { get; init; }
    public string SystemPrompt { get; init; }
    public string Prompt { get; init; }
    public IReadOnlyList<AiMessage> History { get; init; }
    public float Temperature { get; init; } = 0.7f;
    public int MaxTokens { get; init; } = 4096;
    public bool Stream { get; init; }
    public Dictionary<string, object> Metadata { get; init; }
}

public record AiResponse
{
    public string Content { get; init; }
    public string Model { get; init; }
    public string ProviderId { get; init; }
    public int PromptTokens { get; init; }
    public int CompletionTokens { get; init; }
    public int TotalTokens { get; init; }
    public TimeSpan Duration { get; init; }
    public decimal CostUsd { get; init; }
    public AiFinishReason FinishReason { get; init; }
}

public record AiModel
{
    public string ModelId { get; init; }
    public string DisplayName { get; init; }
    public int MaxTokens { get; init; }
    public decimal CostPer1kInputTokens { get; init; }
    public decimal CostPer1kOutputTokens { get; init; }
    public bool SupportsStreaming { get; init; }
    public bool SupportsEmbeddings { get; init; }
    public IReadOnlyList<string> Capabilities { get; init; }
}
```

## 15.3 Provider Implementations

### Supported Providers

> **v2.0 Change**: Phase 1 includes OpenAI + Ollama only. Other providers added in subsequent phases.

| Provider | Phase | Models | Auth | Streaming | Embeddings |
|----------|-------|--------|------|-----------|------------|
| **OpenAI** | 1 | GPT-4o, GPT-4o-mini | API Key | Yes | Yes |
| **Ollama** | 1 | Llama 3, Mistral, Phi-3 (local) | None | Yes | Yes |
| **Google Gemini** | 2 | Gemini 2.0 Flash, Gemini 1.5 Pro | API Key | Yes | Yes |
| **Anthropic Claude** | 3 | Claude 3.5 Sonnet, Claude 3 Opus | API Key | Yes | No |
| **Azure OpenAI** | 4 | Same as OpenAI (hosted) | Azure AD | Yes | Yes |
| **AWS Bedrock** | 5 | Claude, Llama, Titan (AWS) | IAM | Yes | Yes |
| **Vertex AI** | 5 | Gemini, PaLM (GCP) | GCP SA | Yes | Yes |
| **DeepSeek** | 5 | DeepSeek-V3, DeepSeek-R1 | API Key | Yes | Yes |
| **Mistral** | 5 | Mistral Large, Mistral Small, Codestral | API Key | Yes | Yes |

### Provider Configuration

```json
{
  "ai": {
    "defaultProvider": "openai",
    "providers": {
      "openai": {
        "enabled": true,
        "apiKey": "${OPENAI_API_KEY}",
        "organization": "${OPENAI_ORG_ID}",
        "defaultModel": "gpt-4o",
        "maxTokensPerRequest": 128000,
        "rateLimit": {
          "requestsPerMinute": 60,
          "tokensPerMinute": 150000
        },
        "timeout": 60,
        "retries": 3
      },
      "gemini": {
        "enabled": true,
        "apiKey": "${GEMINI_API_KEY}",
        "defaultModel": "gemini-2.0-flash",
        "rateLimit": {
          "requestsPerMinute": 60,
          "tokensPerMinute": 1000000
        }
      },
      "ollama": {
        "enabled": true,
        "endpoint": "http://localhost:11434",
        "defaultModel": "llama3",
        "rateLimit": {
          "requestsPerMinute": 30,
          "tokensPerMinute": 50000
        }
      }
    },
    "fallback": {
      "enabled": true,
      "chain": ["openai", "gemini", "ollama"],
      "triggerOn": ["rate_limit", "timeout", "error"]
    },
    "cache": {
      "enabled": true,
      "provider": "redis",
      "ttl": "1h",
      "maxEntries": 10000
    }
  }
}
```

## 15.4 Fallback Strategy

```
Request → Primary Provider (OpenAI)
              │
              ├── Success → Return response
              │
              ├── Rate Limited → Try Provider #2 (Gemini)
              │                        │
              │                        ├── Success → Return response
              │                        │
              │                        └── Rate Limited → Try Provider #3 (Ollama)
              │                                             │
              │                                             ├── Success → Return response
              │                                             │
              │                                             └── Failed → Return error
              │
              └── Error → Try Provider #2 (Gemini)
                             │
                             └── ...
```

## 15.5 AI Use Cases in ETOP

### Anomaly Detection

```json
{
  "useCase": "anomaly_detection",
  "description": "Detect abnormal device behavior from telemetry patterns",
  "model": "gpt-4o",
  "prompt": "Analyze the following telemetry data for device {deviceId} over the last 24 hours. Identify any anomalies in: signal strength, battery level, temperature, data usage. Provide a severity score (1-10) and explanation.",
  "schedule": "every_5_minutes",
  "trigger": "telemetry_ingested"
}
```

### Root Cause Analysis

```json
{
  "useCase": "root_cause_analysis",
  "description": "Analyze alarm patterns to identify root cause",
  "model": "gpt-4o",
  "prompt": "Given the following alarm sequence for device {deviceId}: {alarmHistory}. Analyze the temporal patterns, correlate with recent telemetry, and suggest the most likely root cause with confidence level."
}
```

### Natural Language Query

```json
{
  "useCase": "nl_query",
  "description": "Allow users to query device data using natural language",
  "model": "gpt-4o-mini",
  "prompt": "Convert the following natural language query into a structured API call: \"{userQuery}\". Available endpoints: /devices, /telemetry, /alarms, /commands."
}
```

### Report Generation

```json
{
  "useCase": "report_generation",
  "description": "Generate narrative reports from data",
  "model": "gpt-4o",
  "prompt": "Generate an executive summary report for tenant {tenantId} for the period {startDate} to {endDate}. Include: device health overview, alarm trends, uptime statistics, and recommendations."
}
```

### Firmware Changelog

```json
{
  "useCase": "firmware_changelog",
  "description": "Generate human-readable changelogs from firmware diffs",
  "model": "gpt-4o-mini",
  "prompt": "Generate a user-friendly changelog for firmware version {newVersion} compared to {oldVersion}. Focus on: new features, bug fixes, security improvements, and required actions."
}
```

## 15.6 Prompt Management

```csharp
public record PromptTemplate
{
    public string PromptId { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    public string SystemPrompt { get; init; }
    public string UserPromptTemplate { get; init; }
    public string Model { get; init; }
    public float DefaultTemperature { get; init; }
    public int DefaultMaxTokens { get; init; }
    public IReadOnlyList<PromptVariable> Variables { get; init; }
    public int Version { get; init; }
    public PromptCategory Category { get; init; }
}

public record PromptVariable
{
    public string Name { get; init; }
    public string Description { get; init; }
    public string Type { get; init; }  // string, number, boolean, json
    public bool Required { get; init; }
    public string DefaultValue { get; init; }
}
```

### Prompt Versioning

| Version | Change | Breaking |
|---------|--------|----------|
| Patch | Fix typos, adjust wording | No |
| Minor | Add new variable, extend context | No |
| Major | Change output format, change logic | Yes |

## 15.7 Cost Management

> **v2.0 Change**: Hard cost limits enforced per ADR-018. Default $5/day, $100/month. Fail-closed behavior: if Redis unavailable, deny AI requests.

### Default Limits

| Limit | Default | Max Configurable | Scope |
|-------|---------|-----------------|-------|
| Daily cost | $5 | $1,000 | Per tenant |
| Monthly cost | $100 | $10,000 | Per tenant |
| Requests/hour | 500 | 10,000 | Per tenant |
| Tokens/request | 100,000 | 100,000 (hard) | Per request |
| Daily tokens | 200,000 | 5,000,000 | Per tenant |

### Cost Tracking

```sql
CREATE TABLE ai.cost_log (
    id              UUID PRIMARY KEY,
    tenant_id       UUID NOT NULL,
    provider_id     VARCHAR(50) NOT NULL,
    model_id        VARCHAR(100) NOT NULL,
    use_case        VARCHAR(100) NOT NULL,
    prompt_tokens   INT NOT NULL,
    completion_tokens INT NOT NULL,
    total_tokens    INT NOT NULL,
    cost_usd        DECIMAL(10,6) NOT NULL,
    duration_ms     INT NOT NULL,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

### Cost Alerts

> **v2.0 Change**: Updated thresholds to match hard limits (ADR-018).

| Threshold | Action |
|-----------|--------|
| Daily cost > $5 | Warning notification |
| Daily cost > $10 | Alert to admin |
| Monthly cost > $100 | Auto-throttle |
| Monthly cost > $500 | Auto-fallback to cheaper provider |
| Monthly cost > $1000 | Auto-disable non-essential AI features |

## 15.8 Semantic Caching

```csharp
public class SemanticCache
{
    private readonly IRedisCache _cache;
    private readonly IAiProvider _embeddingProvider;
    
    public async Task<AiResponse?> GetCachedAsync(AiRequest request, CancellationToken ct)
    {
        // Generate embedding for the prompt
        var embedding = await _embeddingProvider.EmbedAsync(request.Prompt, "text-embedding-3-small", ct);
        
        // Search for similar cached prompts (cosine similarity > 0.95)
        var cached = await _cache.SearchSimilarAsync("ai:cache", embedding.Vector, threshold: 0.95);
        
        if (cached != null)
        {
            // Cache hit — return cached response
            return JsonSerializer.Deserialize<AiResponse>(cached.Response);
        }
        
        return null;
    }
    
    public async Task CacheAsync(AiRequest request, AiResponse response, CancellationToken ct)
    {
        var embedding = await _embeddingProvider.EmbedAsync(request.Prompt, "text-embedding-3-small", ct);
        
        await _cache.SetAsync("ai:cache", embedding.Vector, new
        {
            Prompt = request.Prompt,
            Response = JsonSerializer.Serialize(response),
            Model = response.Model,
            Timestamp = Instant.UtcNow()
        }, TimeSpan.FromHours(1));
    }
}
```
