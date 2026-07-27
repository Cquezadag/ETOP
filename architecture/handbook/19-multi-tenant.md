# Chapter 19 — Multi-Tenant Architecture

## 19.1 Tenant Isolation Model

ETOP supports **three isolation levels** depending on customer requirements:

```
┌─────────────────────────────────────────────────────────────────┐
│                     ISOLATION LEVELS                              │
│                                                                   │
│  Level 1: SHARED (Default)                                       │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │  All tenants share:                                         │ │
│  │  • Same database (row-level isolation)                      │ │
│  │  • Same Redis instance (namespaced keys)                    │ │
│  │  • Same application instances                               │ │
│  │  • Same message broker (exchange per tenant)                │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  Level 2: SCHEMA-BOUND                                           │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │  Per-tenant schemas in shared database:                     │ │
│  │  • Separate PostgreSQL schemas                              │ │
│  │  • Shared Redis (namespaced)                                │ │
│  │  • Shared application instances                             │ │
│  │  • Shared message broker                                    │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  Level 3: DEDICATED                                              │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │  Fully isolated per tenant:                                 │ │
│  │  • Separate database instance                               │ │
│  │  • Separate Redis instance                                  │ │
│  │  • Dedicated application pods                               │ │
│  │  • Separate message broker                                  │ │
│  └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## 19.2 Tenant Resolution

```
Request Flow:
Client → API Gateway → Resolve Tenant → Set Tenant Context → Process

Tenant Resolution Order:
1. JWT token claim: tenant_id
2. API Key metadata: tenant_id
3. Custom header: X-Tenant-Id (admin only)
4. Subdomain: {tenant}.etop.io
5. URL path: /api/v1/tenants/{tenantId}/...
```

### Tenant Context

```csharp
public interface ITenantContext
{
    TenantId TenantId { get; }
    OrganizationId OrganizationId { get; }
    TenantPlan Plan { get; }
    bool IsAuthenticated { get; }
    bool IsPlatformAdmin { get; }
}

// Scoped to each request
public class TenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITokenService _tokenService;
    
    public TenantId TenantId => ResolveTenantId();
    public OrganizationId OrganizationId => ResolveOrganizationId();
    public TenantPlan Plan => ResolvePlan();
    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
    public bool IsPlatformAdmin => _httpContextAccessor.HttpContext?.User?.IsInRole("platform_admin") ?? false;
    
    private TenantId ResolveTenantId()
    {
        // 1. From JWT
        var tenantClaim = _httpContextAccessor.HttpContext?.User?.FindFirst("tenant_id");
        if (tenantClaim != null) return new TenantId(tenantClaim.Value);
        
        // 2. From API Key
        // 3. From header
        // 4. From subdomain
        // 5. From URL
        throw new TenantNotFoundException("Unable to resolve tenant");
    }
}
```

## 19.3 Row-Level Security

```sql
-- PostgreSQL Row-Level Security
ALTER TABLE devices.devices ENABLE ROW LEVEL SECURITY;

CREATE POLICY tenant_isolation ON devices.devices
    USING (tenant_id = current_setting('app.current_tenant_id')::uuid);

-- Applied per connection
SET app.current_tenant_id = 'tenant-456';

-- Now all queries are automatically filtered by tenant
SELECT * FROM devices.devices;  -- Only returns devices for tenant-456
```

### Implementation

```csharp
public class TenantDbContextInterceptor : SaveChangesInterceptor
{
    private readonly ITenantContext _tenantContext;
    
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (_tenantContext.IsAuthenticated && !_tenantContext.IsPlatformAdmin)
        {
            eventData.Context.Database.ExecuteSqlRaw(
                $"SET app.current_tenant_id = '{_tenantContext.TenantId}'");
        }
        
        return base.SavingChangesAsync(eventData, result, ct);
    }
}
```

## 19.4 Quota Management

### Tenant Plans

| Plan | Devices | Users | API Calls/mo | Storage | Telemetry Retention |
|------|---------|-------|-------------|---------|---------------------|
| **Free** | 5 | 2 | 10,000 | 1 GB | 7 days |
| **Starter** | 50 | 10 | 100,000 | 10 GB | 30 days |
| **Professional** | 500 | 50 | 1,000,000 | 100 GB | 90 days |
| **Enterprise** | 5,000 | 200 | 10,000,000 | 1 TB | 365 days |
| **Unlimited** | Unlimited | Unlimited | Unlimited | Unlimited | Unlimited |

### Quota Enforcement

```csharp
public class QuotaEnforcementMiddleware
{
    private readonly ITenantContext _tenantContext;
    private readonly IQuotaService _quotaService;
    
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var tenantId = _tenantContext.TenantId;
        var quota = await _quotaService.GetQuotaAsync(tenantId);
        
        // Check API call quota
        if (quota.ApiCallsUsed >= quota.ApiCallsLimit)
        {
            context.Response.StatusCode = 429;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "quota_exceeded",
                message = "API call quota exceeded",
                retryAfter = quota.ResetAt
            });
            return;
        }
        
        // Increment usage
        await _quotaService.IncrementApiCallsAsync(tenantId);
        
        // Add quota headers
        context.Response.Headers["X-Quota-Limit"] = quota.ApiCallsLimit.ToString();
        context.Response.Headers["X-Quota-Remaining"] = (quota.ApiCallsLimit - quota.ApiCallsUsed - 1).ToString();
        context.Response.Headers["X-Quota-Reset"] = new DateTimeOffset(quota.ResetAt).ToUnixTimeSeconds().ToString();
        
        await next(context);
    }
}
```

## 19.5 Branding / White-Label

```json
{
  "tenantId": "tenant-456",
  "branding": {
    "companyName": "Acme Telecom",
    "logoUrl": "https://cdn.etop.io/tenants/tenant-456/logo.png",
    "faviconUrl": "https://cdn.etop.io/tenants/tenant-456/favicon.ico",
    "primaryColor": "#1E40AF",
    "secondaryColor": "#3B82F6",
    "loginBackground": "https://cdn.etop.io/tenants/tenant-456/bg.jpg",
    "customCss": ".sidebar { background: #1E40AF; }",
    "customDomain": "etop.acmetelecom.com",
    "emailFromName": "Acme Telecom Support",
    "emailFromAddress": "support@acmetelecom.com",
    "footerText": "Powered by Acme Telecom"
  }
}
```

## 19.6 Data Residency

```json
{
  "tenantId": "tenant-456",
  "dataResidency": {
    "region": "eu-west-1",
    "country": "Germany",
    "dataLocation": "Frankfurt",
    "compliance": ["GDPR", "ISO27001"],
    "encryptionKeyRegion": "eu-west-1",
    "backupRegion": "eu-central-1",
    "dataRetentionDays": 365,
    "allowedDataExportRegions": ["eu-west-1", "eu-central-1"]
  }
}
```

## 19.7 Tenant Provisioning

```
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│  Sign Up │────►│  Verify  │────►│Provision │────►│  Welcome │
│          │     │  Email   │     │  Tenant  │     │  Email   │
└──────────┘     └──────────┘     └──────────┘     └──────────┘
                                          │
                           ┌──────────────┼──────────────┐
                           ▼              ▼              ▼
                    ┌────────────┐ ┌────────────┐ ┌────────────┐
                    │ Create Org │ │ Create DB  │ │ Create     │
                    │ & Tenant   │ │ Schemas    │ │ Admin User │
                    └────────────┘ └────────────┘ └────────────┘
```

### Provisioning Steps

1. Create Organization aggregate
2. Create Tenant aggregate
3. Create database schemas for tenant
4. Create default admin user
5. Create default roles and permissions
6. Initialize default configuration
7. Create default device groups
8. Send welcome email with login credentials
9. Initialize usage tracking
10. Provision storage buckets
