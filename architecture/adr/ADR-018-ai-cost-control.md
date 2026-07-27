# ADR-018: AI Cost Control Strategy

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-013 |

## Context

Without hard limits, a single misconfigured prompt or malicious user could generate thousands of dollars in AI API costs. OpenAI GPT-4o charges ~$5-15 per million tokens. A runaway loop or adversarial prompt could consume $1000+ in minutes.

## Decision

### Hard Limits with Fail-Closed Behavior

All AI requests must pass through a cost limiter before reaching the provider. If the cost limiter is unavailable (Redis down), requests are denied — fail closed, not open.

### Default Limits

| Limit | Default | Max Configurable | Scope |
|-------|---------|-----------------|-------|
| Daily cost | $5 | $1,000 | Per tenant |
| Monthly cost | $100 | $10,000 | Per tenant |
| Requests/hour | 500 | 10,000 | Per tenant |
| Tokens/request | 100,000 | 100,000 (hard) | Per request |
| Daily tokens | 200,000 | 5,000,000 | Per tenant |

### Cost Limiter Implementation

```csharp
public class AiCostLimiter
{
    private readonly IDistributedCache _cache;
    
    public async Task<CostCheckResult> CheckCostAsync(
        Guid tenantId, 
        AiRequest request)
    {
        // 1. Check daily cost
        var dailyCost = await GetDailyCostAsync(tenantId);
        var config = await GetTenantConfigAsync(tenantId);
        
        if (dailyCost >= config.DailyCostLimit)
            return CostCheckResult.DailyLimitExceeded(dailyCost, config.DailyCostLimit);
        
        // 2. Check hourly requests
        var hourlyRequests = await GetHourlyRequestsAsync(tenantId);
        if (hourlyRequests >= config.RequestsPerHourLimit)
            return CostCheckResult.RateLimitExceeded(hourlyRequests, config.RequestsPerHourLimit);
        
        // 3. Check token limit
        if (request.MaxTokens > config.MaxTokensPerRequest)
            return CostCheckResult.TokenLimitExceeded(request.MaxTokens, config.MaxTokensPerRequest);
        
        return CostCheckResult.Allowed;
    }
    
    public async Task RecordUsageAsync(
        Guid tenantId, 
        AiUsage usage)
    {
        // Record cost and tokens for tracking
        await IncrementDailyCostAsync(tenantId, usage.Cost);
        await IncrementMonthlyCostAsync(tenantId, usage.Cost);
        await IncrementHourlyRequestsAsync(tenantId);
        await IncrementDailyTokensAsync(tenantId, usage.TotalTokens);
    }
}
```

### Fail-Closed Behavior

```csharp
public class AiProviderWithCostControl : IAiProvider
{
    public async Task<AiResponse> CompleteAsync(
        AiRequest request, 
        CancellationToken ct)
    {
        var costCheck = await _costLimiter.CheckCostAsync(
            _tenantContext.TenantId, request);
        
        if (!costCheck.IsAllowed)
        {
            throw new AiCostLimitException(
                costCheck.Reason, 
                costCheck.CurrentUsage, 
                costCheck.Limit);
        }
        
        var response = await _innerProvider.CompleteAsync(request, ct);
        await _costLimiter.RecordUsageAsync(
            _tenantContext.TenantId, response.Usage);
        
        return response;
    }
}
```

### Cost Dashboard

Real-time cost tracking for administrators:

```csharp
public class AiCostDashboard
{
    public async Task<CostDashboardData> GetDashboardAsync()
    {
        return new CostDashboardData
        {
            TodayCost = await GetTodayCostAsync(),
            MonthCost = await GetMonthCostAsync(),
            CostByProvider = await GetCostByProviderAsync(),
            CostByTenant = await GetCostByTenantAsync(),
            CostTrend = await GetCostTrendAsync(days: 30),
            TopConsumers = await GetTopConsumersAsync(top: 10)
        };
    }
}
```

## Alternatives Considered

### Option A: No Cost Limits
- **Pros:** No overhead; no rate limiting
- **Cons:** Unlimited financial exposure; unacceptable
- **Decision:** Rejected

### Option B: Soft Limits (Warnings Only)
- **Pros:** No request blocking; visibility into costs
- **Cons:** Cost overruns still possible; no enforcement
- **Decision:** Rejected

### Option C: Hard Limits with Fail-Closed ✅
- **Pros:** Financial protection; predictable costs; enforcement
- **Cons:** Request blocking when limits exceeded; Redis dependency
- **Decision:** Accepted

## Consequences

### Positive
- Financial protection — costs are bounded
- Per-tenant cost visibility
- Predictable AI spending
- Real-time cost dashboard for administrators
- Fail-closed prevents unlimited access on infrastructure failure

### Negative
- Redis dependency for cost tracking (degraded mode if unavailable)
- Legitimate requests may be blocked when limits exceeded
- Cost limits must be tuned per tenant

### Neutral
- Cost tracking adds minimal latency (~1ms per request)
- Dashboard provides cost optimization insights

## Compliance

- All AI requests must pass through cost limiter
- Cost limits configurable per tenant
- Cost dashboard accessible to administrators
- Cost alerts configured for threshold breaches
- Monthly cost review required
